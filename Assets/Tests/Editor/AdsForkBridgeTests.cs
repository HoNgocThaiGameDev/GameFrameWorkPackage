#if MODULE_ADSKIT
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NebulaSoft.Ads;
using NUnit.Framework;
using UnityEditor;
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
