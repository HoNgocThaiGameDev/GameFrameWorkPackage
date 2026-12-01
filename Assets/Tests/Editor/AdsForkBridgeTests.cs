#if MODULE_ADSKIT
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NebulaSoft.Ads;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using VoxelBusters.CoreLibrary;
using Assert = NUnit.Framework.Assert;

namespace NebulaSoft.Tests
{
    public sealed class AdsForkBridgeTests
    {
        private AdsService service;
        private BridgeProvider provider;
        private FrameworkAdsComponentBridge bridge;
        private AdsModuleSettings settings;

        [SetUp]
        public void SetUp()
        {
            settings = AssetDatabase.LoadAssetAtPath<AdsModuleSettings>("Assets/Project Files/Data/Monetization/Ads/AdsModuleSettings.asset");
            provider = new BridgeProvider();
            service = new AdsService(provider, settings.Catalog.CreateDefinitions().Select(p => new AdPlacementDefinition(p.Id, p.Format, true, false)), () => 0);
            service.SetConsentAllowed(true);
            Assert.That(service.InitializeAsync().Result, Is.True);
            bridge = new FrameworkAdsComponentBridge();
            bridge.Configure(settings, () => service);
        }

        [TearDown]
        public void TearDown()
        {
            bridge.Dispose(); service.Dispose();
            ConsentData.SetProvider(null); ConsentData.SetConsentGiven(false);
        }

        [Test]
        public void NoCode_RespectsNoAdsAndFullscreenLock()
        {
            int failures = 0, starts = 0;
            service.SetForcedAdsDisabled(true);
            bridge.Show(settings.Interstitial.Id, () => starts++, null, null, null, _ => failures++);
            bridge.Show(settings.Banner.Id, () => starts++, null, null, null, _ => failures++);
            Assert.That(starts, Is.Zero);
            Assert.That(failures, Is.EqualTo(2));
            bridge.Show(settings.Rewarded.Id, () => starts++, null, null, null, _ => failures++);
            bridge.Show(settings.Rewarded.Id, null, null, null, null, _ => failures++);
            Assert.That(starts, Is.EqualTo(1));
            Assert.That(failures, Is.EqualTo(3));
        }

        [Test]
        public void NoCode_ReceivesRewardMetadataOnceAndFinishesAfterNativeClose()
        {
            int rewards = 0, finishes = 0;
            double amount = 0;
            bridge.Show(settings.Rewarded.Id, null, null, value => { rewards++; amount = value.Amount; }, () => finishes++, _ => Assert.Fail("Unexpected show failure"));
            provider.Reward(); provider.Reward();
            Assert.That(rewards, Is.EqualTo(1));
            Assert.That(amount, Is.EqualTo(7));
            Assert.That(finishes, Is.Zero);
            provider.Close();
            Assert.That(finishes, Is.EqualTo(1));
        }

        [Test]
        public void NoCode_BannerHideDetachesCallbacksAndFinishesOnce()
        {
            int finishes = 0;
            bridge.Show(settings.Banner.Id, null, null, null, () => finishes++, _ => Assert.Fail("Unexpected banner failure"));
            bridge.Hide(settings.Banner.Id, true, _ => { });
            bridge.Hide(settings.Banner.Id, true, _ => { });
            Assert.That(finishes, Is.EqualTo(1));
        }

        [Test]
        public void ConsentBridge_UsesStartupResultWithoutRequestingAnotherForm()
        {
            var consent = new CountingConsent();
            ConsentData.SetProvider(consent);
            ConsentData.SetConsentGiven(true);
            var form = new FrameworkConsentFormProvider();
            bool allowed = false;
            form.ShowConsentForm(callback: (value, error) => { Assert.That(error, Is.Null); allowed = value.CanRequestAds; });
            Assert.That(allowed, Is.True);
            Assert.That(consent.Requests, Is.Zero);
            Assert.That(form.CreateConfiguration().UsageConsent, Is.EqualTo(VoxelBusters.CoreLibrary.ConsentStatus.NotDetermined));
            ConsentData.SetConsentGiven(false);
            form.ShowConsentForm(callback: (value, error) => Assert.That(error, Is.Not.Null));
        }

        [Test]
        public void InstalledAdapters_AreAvailableForAllThreeBackends()
        {
            foreach (var id in new[] { "AdMob", "AppLovin", "LevelPlay" })
                Assert.That(VoxelBusters.AdsKit.AdsManager.IsNetworkAvailable(id), Is.True, id + " SDK or adapter is missing");
        }

        private sealed class CountingConsent : IConsentProvider
        {
            public int Requests;
            public string Id => "test";
            public bool CanRequestAds => true;
            public bool IsPrivacyOptionsRequired => false;
            public void RequestConsent(Action<ConsentResult> completed) => Requests++;
            public void ShowPrivacyOptions(Action<ConsentResult> closed) { }
        }

        private sealed class BridgeProvider : IAdsProvider
        {
            public string Id => "Fake";
            public event Action<AdEvent> AdEvent;
            public event Action<BannerInfo> BannerChanged;
            private AdRequest request;
            public Task<bool> InitializeAsync(CancellationToken cancellation) => Task.FromResult(true);
            public AdState GetState(AdPlacementDefinition placement) => AdState.Ready;
            public void Load(AdPlacementDefinition placement) { }
            public void Show(AdRequest value) { request = value; Emit(AdEventKind.Started); }
            public void ShowBanner(AdRequest value) { request = value; BannerChanged?.Invoke(new BannerInfo(Id, 320, 50)); Emit(AdEventKind.Started); }
            public void HideBanner(bool destroy) => BannerChanged?.Invoke(BannerInfo.Hidden);
            public void Tick() { }
            public void Dispose() { }
            public void Reward() => Emit(AdEventKind.RewardGranted);
            public void Close() => Emit(AdEventKind.Closed);
            private void Emit(AdEventKind kind) => AdEvent?.Invoke(new AdEvent(request.Id, request.Placement.Id, request.Placement.Format, kind, Id, null, 7, "coins"));
        }
    }
}
#endif

#if MODULE_ADSKIT
namespace NebulaSoft.Tests
{
    public sealed class AdsKitAuthoringTests
    {
        private VoxelBusters.AdsKit.AdsKitSettings previous, sdk;
        private AdsKitProviderConfig provider;
        private AdsModuleSettings module;
        private AdPlacement alias;
        private static readonly System.Reflection.FieldInfo SharedSettings = typeof(VoxelBusters.AdsKit.AdsKitSettings)
            .GetField("s_sharedInstance", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);

        [SetUp]
        public void SetUp()
        {
            previous = VoxelBusters.AdsKit.AdsKitSettings.Instance;
            sdk = UnityEngine.Object.Instantiate(previous);
            SharedSettings.SetValue(null, sdk);
            provider = ScriptableObject.CreateInstance<AdsKitProviderConfig>();
            module = ScriptableObject.CreateInstance<AdsModuleSettings>();
            Set(module, "provider", provider);
        }

        [TearDown]
        public void TearDown()
        {
            SharedSettings.SetValue(null, previous);
            UnityEngine.Object.DestroyImmediate(module);
            UnityEngine.Object.DestroyImmediate(provider);
            UnityEngine.Object.DestroyImmediate(sdk);
            if (alias) UnityEngine.Object.DestroyImmediate(alias);
        }

        [Test]
        public void OriginalSettings_ValidateWithoutCatalogMappingsOrConsentAsset()
        {
            Assert.That(module.Catalog, Is.Null);
            Assert.That(provider.Mappings, Is.Empty);
            Assert.That(module.ValidateSettings(), Is.Empty);
            Assert.That(module.CreateDefinitions().Select(p => p.Id),
                Is.EquivalentTo(sdk.PlacementMetaArray.Select(p => p.Name)));
        }

        [Test]
        public void PlacementAndAutoLoadEdits_AreUsedWithoutCreatingFrameworkAssets()
        {
            SetPlacements(new VoxelBusters.AdsKit.AdPlacementMeta("new_reward", VoxelBusters.AdsKit.AdType.RewardedVideo, false));
            Assert.That(module.CreateDefinitions().Single().Preload, Is.False);
            SetPlacements(new VoxelBusters.AdsKit.AdPlacementMeta("new_reward", VoxelBusters.AdsKit.AdType.RewardedVideo, true));
            var definition = module.CreateDefinitions().Single();
            Assert.That(definition.Id, Is.EqualTo("new_reward"));
            Assert.That(definition.Format, Is.EqualTo(AdFormat.Rewarded));
            Assert.That(definition.Preload, Is.True);
            Assert.That(module.GetDefaultPlacementId(AdFormat.Rewarded), Is.EqualTo("new_reward"));
        }

        [Test]
        public void LegacyAlias_KeepsGameplayIdButUsesOriginalFormatAndAutoLoad()
        {
            SetPlacements(new VoxelBusters.AdsKit.AdPlacementMeta("native_reward", VoxelBusters.AdsKit.AdType.RewardedVideo, true));
            alias = ScriptableObject.CreateInstance<AdPlacement>();
            Set(alias, "id", "old_gameplay_id");
            Set(alias, "format", AdFormat.Interstitial);
            Set(alias, "isEnabled", false);
            Set(alias, "preload", false);
            var serialized = new SerializedObject(provider);
            var mappings = serialized.FindProperty("mappings");
            mappings.arraySize = 1;
            mappings.GetArrayElementAtIndex(0).FindPropertyRelative("placement").objectReferenceValue = alias;
            mappings.GetArrayElementAtIndex(0).FindPropertyRelative("sdkPlacement").stringValue = "native_reward";
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var definitions = module.CreateDefinitions();
            Assert.That(definitions.Length, Is.EqualTo(2));
            var definition = definitions.Single(p => p.Id == alias.Id);
            Assert.That(definition.Enabled && definition.Preload, Is.True);
            Assert.That(definition.Format, Is.EqualTo(AdFormat.Rewarded));
            SetPlacements();
            Assert.That(module.CreateDefinitions(), Is.Empty, "Removing a placement in Ads Kit must remove its stale alias too.");
        }

        [TestCase(VoxelBusters.AdsKit.AdType.Video, AdFormat.Interstitial)]
        [TestCase(VoxelBusters.AdsKit.AdType.RewardedInterstitial, AdFormat.Rewarded)]
        public void OriginalExtendedFormats_KeepTheirNativeSettings(VoxelBusters.AdsKit.AdType type, AdFormat format)
        {
            SetPlacements(new VoxelBusters.AdsKit.AdPlacementMeta("extended", type, false));
            Assert.That(module.CreateDefinitions().Single().Format, Is.EqualTo(format));
            using (var runtime = provider.CreateProvider()) Assert.That(runtime.Id, Is.EqualTo("AdsKit"));
            Assert.That(sdk.PlacementMetaArray.Single().AdType, Is.EqualTo(type));
        }

        [Test]
        public void DisabledInOriginalSettings_DisablesAllFrameworkPlacements()
        {
            Set(sdk, "m_isEnabled", false);
            Assert.That(module.CreateDefinitions().All(p => !p.Enabled), Is.True);
            Assert.That(module.ValidateSettings(), Is.Empty);
        }

        [Test]
        public void NoCode_NewPlacementWorksWithoutCatalogOrMapping()
        {
            SetPlacements(new VoxelBusters.AdsKit.AdPlacementMeta("new_reward", VoxelBusters.AdsKit.AdType.RewardedVideo, false));
            var backend = new AuthoringProvider();
            using (var service = new AdsService(backend, module.CreateDefinitions(), () => 0))
            {
                service.SetConsentAllowed(true);
                Assert.That(service.InitializeAsync().Result, Is.True);
                var bridge = new FrameworkAdsComponentBridge();
                bridge.Configure(module, () => service);
                int starts = 0;
                bridge.Show("new_reward", () => starts++, null, null, null, error => Assert.Fail(error.Description));
                Assert.That(starts, Is.EqualTo(1));
                Assert.That(backend.Placement, Is.EqualTo("new_reward"));
                bridge.Dispose();
            }
        }

        private void SetPlacements(params VoxelBusters.AdsKit.AdPlacementMeta[] placements) => Set(sdk, "m_placementMetaArray", placements);
        private static void Set(object target, string field, object value) => target.GetType()
            .GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(target, value);

        private sealed class AuthoringProvider : IAdsProvider
        {
            public string Placement;
            public string Id => "AuthoringTest";
            public event Action<AdEvent> AdEvent;
            public event Action<BannerInfo> BannerChanged { add { } remove { } }
            public Task<bool> InitializeAsync(CancellationToken cancellation) => Task.FromResult(true);
            public AdState GetState(AdPlacementDefinition placement) => AdState.Ready;
            public void Load(AdPlacementDefinition placement) { }
            public void Show(AdRequest request)
            {
                Placement = request.Placement.Id;
                AdEvent?.Invoke(new AdEvent(request.Id, Placement, request.Placement.Format, AdEventKind.Started, Id));
            }
            public void ShowBanner(AdRequest request) { }
            public void HideBanner(bool destroy) { }
            public void Tick() { }
            public void Dispose() { }
        }
    }
}
#endif
