#if MODULE_ADSKIT && MODULE_ADMOB
using System;
using System.Collections;
using System.Linq;
using System.Threading;
using NebulaSoft.Ads;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace NebulaSoft.Tests
{
    public sealed class AdsKitPlayModeTests
    {
        [UnityTest]
        public IEnumerator InstalledSdk_InitializesLoadsFormatsAndClearsBannerForNoAds()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android && EditorUserBuildSettings.activeBuildTarget != BuildTarget.iOS)
                Assert.Ignore("SDK simulation needs an Android or iOS build target.");
            yield return new EnterPlayMode();
            ConsentData.SetProvider(new ConsentNotRequiredProvider());
            ConsentData.SetConsentGiven(true);
            Application.runInBackground = true;
            EditorApplication.isPaused = false;
            Time.timeScale = 1;
            var config = AssetDatabase.LoadAssetAtPath<AdsModuleSettings>("Assets/Project Files/Data/Monetization/Ads/AdsModuleSettings.asset");
            Assert.That(config.Provider, Is.TypeOf<AdsKitProviderConfig>());
            Assert.That(config.ValidateSettings(), Is.Empty);
            Assert.That(VoxelBusters.AdsKit.AdsKitSettings.Instance.ForceTestMode, Is.True);
            // Enable all formats for this test without changing the template's placement assets.
            var definitions = config.Catalog.CreateDefinitions().Select(p => new AdPlacementDefinition(p.Id, p.Format, true, true)).ToArray();
            var failures = new System.Collections.Generic.List<string>();
            using (var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30)))
            using (var service = new AdsService(config.Provider.CreateProvider(), definitions, () => Time.realtimeSinceStartupAsDouble, error => failures.Add(error.ToString())))
            {
                service.SetConsentAllowed(true);
                var init = service.InitializeAsync(timeout.Token);
                while (!init.IsCompleted && !timeout.IsCancellationRequested) { EditorApplication.QueuePlayerLoopUpdate(); service.Tick(); yield return null; }
                Assert.That(init.IsCompleted, Is.True, "SDK initialization timed out. SDK ready: " + VoxelBusters.AdsKit.AdsManager.IsInitialised + "; frames: " + Time.frameCount);
                Assert.That(init.Result, Is.True, "SDK initialization failed. " + string.Join("\n", failures));
                service.ShowBanner(config.Banner);
                while ((VoxelBusters.AdsKit.AdsManager.GetAdPlacementState(config.Banner.Id) != VoxelBusters.AdsKit.AdPlacementState.Showing || service.GetState(config.Interstitial) != AdState.Ready ||
                        service.GetState(config.Rewarded) != AdState.Ready) && !timeout.IsCancellationRequested)
                { EditorApplication.QueuePlayerLoopUpdate(); service.Tick(); yield return null; }
                Assert.That(service.GetState(config.Interstitial), Is.EqualTo(AdState.Ready), "SDK state: " + VoxelBusters.AdsKit.AdsManager.GetAdPlacementState(config.Interstitial.Id) + "; frame " + Time.frameCount + "; " + string.Join("\n", failures));
                Assert.That(service.GetState(config.Rewarded), Is.EqualTo(AdState.Ready), "SDK state: " + VoxelBusters.AdsKit.AdsManager.GetAdPlacementState(config.Rewarded.Id));
                Assert.That(VoxelBusters.AdsKit.AdsManager.GetAdPlacementState(config.Banner.Id), Is.EqualTo(VoxelBusters.AdsKit.AdPlacementState.Showing));
                service.Tick();
                var size = VoxelBusters.AdsKit.AdsManager.AdMob.GetAdViewProxy(config.Banner.Id).Size;
                if (size.HasValue && size.Value.x > 0 && size.Value.y > 0)
                {
                    Assert.That(service.Banner.IsVisible, Is.True);
                    Assert.That(service.Banner.Height, Is.EqualTo(size.Value.y));
                }
                else Assert.That(service.Banner.IsVisible, Is.False, "Unknown SDK pixel geometry must not reserve an invented banner height.");
                service.SetForcedAdsDisabled(true);
                Assert.That(service.Banner.IsVisible, Is.False);
                Assert.That(service.ShowBanner(config.Banner), Is.False);
                Assert.That(service.GetState(config.Rewarded), Is.EqualTo(AdState.Ready));
            }
            yield return new ExitPlayMode();
        }

        [UnityTearDown]
        public IEnumerator ReturnToEditMode()
        {
            if (Application.isPlaying) yield return new ExitPlayMode();
        }
    }
}
#endif

#if MODULE_ADSKIT && MODULE_MAX && MODULE_LEVELPLAY && MODULE_ADMOB
namespace NebulaSoft.Tests
{
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using System.Threading;
using NebulaSoft.Ads;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using VoxelBusters.AdsKit;
using VoxelBusters.CoreLibrary;
using Assert = NUnit.Framework.Assert;
using SdkAds = VoxelBusters.AdsKit.AdsManager;
using SdkType = VoxelBusters.AdsKit.AdType;

    public sealed class AdsForkSdkPlayModeTests
    {
        [UnityTest] public IEnumerator Max_EditorLoadsAndShowsThroughFramework() => Exercise("AppLovin");
        [UnityTest] public IEnumerator LevelPlay_EditorLoadsAndShowsThroughFramework() => Exercise("LevelPlay");

        private IEnumerator Exercise(string network)
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android && EditorUserBuildSettings.activeBuildTarget != BuildTarget.iOS)
                Assert.Ignore("Real SDK Editor simulations require an Android or iOS build target.");
            yield return new EnterPlayMode();
            Application.runInBackground = true;
            Time.timeScale = 1;
            ConsentData.SetProvider(new ConsentNotRequiredProvider());
            ConsentData.SetConsentGiven(true);
            var settings = AssetDatabase.LoadAssetAtPath<AdsModuleSettings>("Assets/NebulaSoft Core/Examples/Example 04 - Ads/Validation/Validation Ads Module Settings.asset");
            var sdkSettings = UnityEngine.Object.Instantiate(AdsKitSettings.Instance);
            var bannerOptions = AssetDatabase.LoadAssetAtPath<BannerAdOptionsAsset>("Assets/Resources/DefaultBannerAdOptions.asset");
            var networkSettings = new AdNetworkSettings(network, true, runtimeApiKey: "editor-only-test-key",
                adMetaArray: settings.Catalog.Placements.Select(p => new AdMeta(p.Id,
                    new RuntimePlatformConstantSet(android: "editor-" + p.Id, ios: "editor-" + p.Id))).ToArray());
            Set(sdkSettings, "m_networkSettingsArray", new[] { networkSettings });
            Set(sdkSettings, "m_networkPreferenceMeta", new AdNetworkPreferenceMeta(banner: new[] { network }, interstitial: new[] { network }, rewardedVideo: new[] { network }));
            Set(sdkSettings, "m_placementMetaArray", new[]
            {
                new AdPlacementMeta(settings.Banner.Id, SdkType.Banner, false, bannerOptions),
                new AdPlacementMeta(settings.Interstitial.Id, SdkType.Interstitial, false),
                new AdPlacementMeta(settings.Rewarded.Id, SdkType.RewardedVideo, false)
            });
            var manager = UnityEngine.Object.FindAnyObjectByType<AdsManagerImpl>();
            Assert.That(manager, Is.Not.Null);
            Set(manager, "m_settings", sdkSettings);
            using (var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(40)))
            using (var service = new AdsService(settings.Provider.CreateProvider(), settings.Catalog.CreateDefinitions(), () => Time.realtimeSinceStartupAsDouble))
            {
                service.SetConsentAllowed(true);
                var init = service.InitializeAsync(timeout.Token);
                yield return Pump(() => init.IsCompleted, service, timeout);
                Assert.That(init.Result, Is.True, network + " SDK initialization");
                Assert.That(service.ShowBanner(settings.Banner), Is.True);
                yield return Pump(() => service.GetState(settings.Interstitial) == AdState.Ready && service.GetState(settings.Rewarded) == AdState.Ready &&
                    SdkAds.GetAdPlacementState(settings.Banner.Id) == AdPlacementState.Showing, service, timeout);
                service.HideBanner(true);
                Assert.That(service.Banner.IsVisible, Is.False);
                var interstitial = service.ShowAsync(settings.Interstitial);
                yield return Pump(() => service.IsFullscreenBusy, service, timeout);
                CloseSimulation(network, false);
                yield return Pump(() => interstitial.IsCompleted, service, timeout);
                Assert.That(interstitial.Result.Outcome, Is.EqualTo(AdOutcome.Completed));
                var rewarded = service.ShowAsync(settings.Rewarded);
                yield return Pump(() => service.IsFullscreenBusy, service, timeout);
                CloseSimulation(network, true);
                yield return Pump(() => rewarded.IsCompleted, service, timeout);
                Assert.That(rewarded.Result.RewardGranted, Is.True, "Includes LevelPlay's close-before-reward callback order.");
                service.SetForcedAdsDisabled(true);
                Assert.That(service.ShowBanner(settings.Banner), Is.False);
            }
            UnityEngine.Object.Destroy(sdkSettings);
            yield return new ExitPlayMode();
        }

        private static IEnumerator Pump(Func<bool> complete, AdsService service, CancellationTokenSource timeout)
        {
            do { EditorApplication.QueuePlayerLoopUpdate(); service.Tick(); yield return null; }
            while (!complete() && !timeout.IsCancellationRequested);
            Assert.That(complete(), Is.True, "SDK Editor callback timed out.");
        }

        private static void CloseSimulation(string network, bool rewarded)
        {
            if (network == "AppLovin")
            {
                if (rewarded) GameObject.Find("MaxRewardButton").GetComponent<Button>().onClick.Invoke();
                GameObject.Find(rewarded ? "MaxRewardedCloseButton" : "MaxInterstitialCloseButton").GetComponent<Button>().onClick.Invoke();
            }
            else
            {
                var typeName = rewarded ? "RewardedPrefab" : "InterstitialPrefab";
                var prefab = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Single(p => p.GetType().Name == typeName);
                prefab.GetType().GetMethod("HideAd", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(prefab, null);
            }
        }

        private static void Set(object target, string field, object value) =>
            target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);

        [UnityTearDown]
        public IEnumerator ReturnToEditMode()
        { if (Application.isPlaying) yield return new ExitPlayMode(); }
    }
}
#endif
