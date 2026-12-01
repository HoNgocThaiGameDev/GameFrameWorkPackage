#if MODULE_ADSKIT
using System;
using System.Collections.Generic;
using System.Reflection;
using NebulaSoft.Ads;
using NUnit.Framework;
using UnityEngine;
using VoxelBusters.AdsKit;
using VoxelBusters.AdsKit.Adapters;
using VoxelBusters.CoreLibrary;
using SdkConsent = VoxelBusters.CoreLibrary.ConsentStatus;
using Assert = NUnit.Framework.Assert;

namespace NebulaSoft.Tests
{
    public sealed class AdsForkRoutingTests
    {
        private AdsManagerImpl manager;
        private AdsKitSettings settings;
        private readonly List<GameObject> objects = new List<GameObject>();
        private ForkTestNetwork first, second;
        private double now;

        [SetUp]
        public void SetUp()
        {
            now = Time.realtimeSinceStartupAsDouble;
            settings = ScriptableObject.CreateInstance<AdsKitSettings>();
            manager = AdsManagerImpl.Create("Ads fork routing test", settings);
            objects.Add(manager.gameObject);
            manager.GetAdPlacementMetaWithPlacement("test");
            Set(manager, "m_placementMetaArray", new[] { new AdPlacementMeta("test", VoxelBusters.AdsKit.AdType.Interstitial, false) });
            Set(manager, "m_privacyConfig", new ApplicationPrivacyConfiguration(SdkConsent.NotDetermined, canRequestAds: true));
            Set(manager, "<IsInitialised>k__BackingField", true);
            first = Network("First"); second = Network("Second");
            Set(manager, "m_activeNetworks", new AdNetworkAdapter[] { first, second });
            Set(manager, "m_networkPreferenceMap", new Dictionary<VoxelBusters.AdsKit.AdType, AdNetworkAdapter[]>
            { [VoxelBusters.AdsKit.AdType.Interstitial] = new AdNetworkAdapter[] { first, second } });
            manager.PreferredLoadAdMode = LoadAdMode.Sequential;
        }

        [TearDown]
        public void TearDown()
        {
            manager.InvalidateLoadedAds();
            foreach (var instance in objects) if (instance) UnityEngine.Object.DestroyImmediate(instance);
            objects.Clear();
            UnityEngine.Object.DestroyImmediate(settings);
        }

        private ForkTestNetwork Network(string id)
        {
            var instance = new GameObject(id); objects.Add(instance);
            var network = instance.AddComponent<ForkTestNetwork>();
            network.UseSynchronousCallbacks();
            network.AdMetaArray = new[] { new AdMeta("test", null) };
            typeof(AdNetworkAdapter).GetMethod("SetInternalProperties", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(network, new object[] { id, id, manager });
            return network;
        }

        private LoadAdRequest Load()
        {
            var request = manager.LoadAd("test");
            var operation = ((AsyncOperationHandle<LoadAdResult>)request).InternalOp;
            operation.GetType().BaseType.GetField("clock", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(operation, new Func<double>(() => now));
            return request;
        }

        private static void Set(object target, string field, object value) =>
            target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);

        [Test]
        public void NoCode_BannerOptionsReachSdkWithoutCatalogOrMappings()
        {
            var sharedSettings = typeof(AdsKitSettings).GetField("s_sharedInstance", BindingFlags.NonPublic | BindingFlags.Static);
            var sharedManager = typeof(VoxelBusters.AdsKit.AdsManager).GetProperty("SharedInstance", BindingFlags.NonPublic | BindingFlags.Static);
            var oldSettings = sharedSettings.GetValue(null);
            var oldManager = sharedManager.GetValue(null);
            var oldConsent = ConsentData.IsConsentGiven;
            var oldConsentProvider = ConsentData.Provider;
            var providerConfig = ScriptableObject.CreateInstance<AdsKitProviderConfig>();
            var module = ScriptableObject.CreateInstance<AdsModuleSettings>();
            var meta = new[] { new AdPlacementMeta("test", VoxelBusters.AdsKit.AdType.Banner, false) };
            Set(settings, "m_placementMetaArray", meta);
            Set(settings, "m_isEnabled", true);
            Set(manager, "m_placementMetaArray", meta);
            Set(manager, "m_networkPreferenceMap", new Dictionary<VoxelBusters.AdsKit.AdType, AdNetworkAdapter[]>
                { [VoxelBusters.AdsKit.AdType.Banner] = new AdNetworkAdapter[] { first, second } });
            Set(module, "provider", providerConfig);
            try
            {
                sharedSettings.SetValue(null, settings);
                sharedManager.SetValue(null, manager);
                ConsentData.SetProvider(new ConsentNotRequiredProvider());
                ConsentData.SetConsentGiven(true);
                var provider = (AdsKitProvider)providerConfig.CreateProvider();
                using (var service = new AdsService(provider, module.CreateDefinitions(), () => now))
                {
                    service.SetConsentAllowed(true);
                    Assert.That(service.InitializeAsync().Result, Is.True);
                    var bridge = new FrameworkAdsComponentBridge();
                    bridge.Configure(module, () => service, provider);
                    var options = new BannerAdOptions(AdPosition.Create(AdPositionPreset.TopCenter), AdSize.Banner());
                    bridge.Load("test", _ => { }, options);
                    Assert.That(first.Loads, Is.EqualTo(1));
                    Assert.That(first.LastOptions, Is.SameAs(options));
                    bridge.Dispose();
                }
            }
            finally
            {
                sharedSettings.SetValue(null, oldSettings);
                sharedManager.SetValue(null, oldManager);
                ConsentData.SetProvider(oldConsentProvider);
                ConsentData.SetConsentGiven(oldConsent);
                UnityEngine.Object.DestroyImmediate(module);
                UnityEngine.Object.DestroyImmediate(providerConfig);
            }
        }

        [Test]
        public void Sequential_FailedNetworkFallsBackAndStopsAfterFirstSuccess()
        {
            var request = Load();
            Assert.That(first.Loads, Is.EqualTo(1));
            Assert.That(second.Loads, Is.Zero);
            first.Respond(false);
            Assert.That(second.Loads, Is.EqualTo(1));
            second.Respond(true);
            Assert.That(request.Result.PreferredAdProvider, Is.EqualTo("Second"));
            Assert.That(request.PlacementId, Is.EqualTo("test"), "LoadAdRequest must not recursively call its own property.");
        }

        [Test]
        public void Concurrent_ReverseCallbackOrderStillSelectsConfiguredPriority()
        {
            manager.PreferredLoadAdMode = LoadAdMode.Concurrent;
            var request = Load();
            second.Respond(true);
            Assert.That(request.IsDone, Is.False);
            first.Respond(true);
            Assert.That(request.Result.PreferredAdProvider, Is.EqualTo("First"));
            Assert.That(request.Result.LoadStateArray[0].NetworkId, Is.EqualTo("First"));
        }

        [Test]
        public void Timeout_FallsBackAndDiscardsLateNativeResponse()
        {
            var request = Load();
            now += 31;
            ((IAsyncOperationUpdateHandler)((AsyncOperationHandle<LoadAdResult>)request).InternalOp).Update();
            second.Respond(true);
            Assert.That(request.Result.PreferredAdProvider, Is.EqualTo("Second"));
            int before = first.Discards;
            first.Respond(true);
            Assert.That(first.Discards, Is.EqualTo(before + 1));
            Assert.That(request.Result.PreferredAdProvider, Is.EqualTo("Second"));
        }

        [Test]
        public void TimedOutNetwork_IsNotReusedBeforeItsNativeCallbackDrains()
        {
            var request = Load();
            now += 31;
            ((IAsyncOperationUpdateHandler)((AsyncOperationHandle<LoadAdResult>)request).InternalOp).Update();
            second.Respond(true);
            manager.InvalidateLoadedAds();
            var retry = Load();
            Assert.That(first.Loads, Is.EqualTo(1));
            Assert.That(second.Loads, Is.EqualTo(2));
            first.Respond(true);
            Assert.That(retry.IsDone, Is.False);
            second.Respond(true);
            Assert.That(retry.Result.PreferredAdProvider, Is.EqualTo("Second"));
        }

        [Test]
        public void AllNetworksFail_CompletesWithFailure()
        {
            var request = Load(); first.Respond(false); second.Respond(false);
            Assert.That(request.IsDone, Is.True);
            Assert.That(request.Error, Is.Not.Null);
        }

        [Test]
        public void MissingMapping_FallsBackWithoutCallingThatSdk()
        {
            first.AdMetaArray = Array.Empty<AdMeta>();
            var request = Load(); second.Respond(true);
            Assert.That(first.Loads, Is.Zero);
            Assert.That(request.Result.PreferredAdProvider, Is.EqualTo("Second"));
        }

        [Test]
        public void PrivacyChange_AbortsLoadsAndCannotPublishLateReadyState()
        {
            var request = Load();
            manager.ApplyFrameworkPrivacy(new ApplicationPrivacyConfiguration(SdkConsent.Denied, canRequestAds: false));
            Assert.That(request.IsDone, Is.True);
            Assert.That(request.Error, Is.Not.Null);
            first.Respond(true);
            Assert.That(request.Result, Is.Null);
        }

        [Test]
        public void PermissionToRequest_DoesNotGrantPersonalizationOrDetermineAge()
        {
            var privacy = new ApplicationPrivacyConfiguration(SdkConsent.Denied, isAgeRestrictedUser: false, canRequestAds: true, usesExternalCmp: true);
            Assert.That(privacy.CanRequestAds, Is.True);
            Assert.That(privacy.UsageConsent, Is.EqualTo(SdkConsent.Denied));
            Assert.That(privacy.IsCoppaApplicable(), Is.False);
        }

        [Test]
        public void NetworkSettings_OptionalPlatformOverridesUseConfiguredDefaultKeys()
        {
            var config = new AdNetworkSettings("test", true, runtimeApiKey: "default-key", runtimeApiSecret: "default-secret");
            config.GetApiKeysForPlatform(RuntimePlatform.Android, true, out var key, out var secret);
            Assert.That(key, Is.EqualTo("default-key"));
            Assert.That(secret, Is.EqualTo("default-secret"));
        }

        [Test]
        public void Scheduler_HandlesReloadAndDoesNotSkipNextOperationWhenCurrentCompletes()
        {
            var type = typeof(VoxelBusters.CoreLibrary.AsyncOperation<LoadAdResult>).Assembly.GetType("VoxelBusters.CoreLibrary.AsyncOperationManager");
            var targetsField = type.GetField("s_targets", BindingFlags.NonPublic | BindingFlags.Static);
            var update = type.GetMethod("UpdateTargets", BindingFlags.NonPublic | BindingFlags.Static);
            var previous = targetsField.GetValue(null);
            try
            {
                targetsField.SetValue(null, null);
                Assert.DoesNotThrow(() => update.Invoke(null, null));
                var targets = new List<IAsyncOperationUpdateHandler>();
                var removeSelf = new UpdateHandler();
                int nextCalls = 0;
                removeSelf.Action = () => targets.Remove(removeSelf);
                targets.Add(removeSelf);
                targets.Add(new UpdateHandler { Action = () => nextCalls++ });
                targetsField.SetValue(null, targets);
                update.Invoke(null, null);
                Assert.That(nextCalls, Is.EqualTo(1));
            }
            finally { targetsField.SetValue(null, previous); }
        }

        private sealed class UpdateHandler : IAsyncOperationUpdateHandler
        {
            public Action Action;
            public void Update() => Action();
        }
    }

    public sealed class ForkTestNetwork : AdNetworkAdapter
    {
        public int Loads, Discards;
        public AdContentOptions LastOptions;
        public void UseSynchronousCallbacks() => ForceSendEventOnMainThread = false;
        public override bool IsInitialised => true;
        public override bool IsSupported => true;
        public override void Initialise(AdNetworkInitialiseProperties properties) { }
        public override void LaunchAdDebugger(EventCallback<bool> callback = null) { }
        public override AdPlacementState GetPlacementState(string placement) => AdPlacementState.NoAdLoaded;
        public override void LoadAd(string placement, AdContentOptions options = null) { Loads++; LastOptions = options; }
        public override void ShowAd(string placement) { }
        public override void HideBanner(string placement, bool destroy = false) { }
        public override void DiscardAd(string placement) => Discards++;
        public override void SetPaused(bool paused) { }
        public override void SetPrivacyConfiguration(ApplicationPrivacyConfiguration config) { }
        public override void SetUser(VoxelBusters.CoreLibrary.User user) { }
        public override void SetUserSettings(UserSettings settings) { }
        public override void SetOrientation(ScreenOrientation orientation) { }
        public void Respond(bool success) => SendLoadAdStateChangeEvent(new AdNetworkLoadAdStateInfo("unit", VoxelBusters.AdsKit.AdType.Interstitial,
            NetworkId, "test", success ? AdPlacementState.ReadyToShow : AdPlacementState.LoadFailed,
            success ? null : VoxelBusters.AdsKit.AdError.LoadFail("no fill")));
    }
}
#endif
