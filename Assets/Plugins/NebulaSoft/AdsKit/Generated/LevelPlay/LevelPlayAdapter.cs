#if MODULE_LEVELPLAY
using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Services.LevelPlay;
using UnityEngine;
using NebulaSoft.CoreLibrary;

namespace NebulaSoft.AdsKit.Adapters
{
    [UnityEngine.Scripting.Preserve]
    [AdNetwork(AdNetworkServiceId.kLevelPlay)]
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, "VoxelBusters.AdsKit.Adapters", "Assembly-CSharp-firstpass", "LevelPlayAdapter")]
    public class LevelPlayAdapter : AdNetworkAdapter
    {
        #region Fields

        private bool m_isInitialised;

        private Dictionary<string, AdInstanceInfo> m_adInstances = new(); //Stores ad instances created with placementId as key

        #endregion
        #region Properties

        private User GameUser { get; set; }

        #endregion

        #region Base class methods

        public override bool IsInitialised => m_isInitialised;

        public override bool IsSupported => Application.isEditor || (Application.platform == RuntimePlatform.Android) || (Application.platform == RuntimePlatform.IPhonePlayer);

        public override void Initialise(AdNetworkInitialiseProperties properties)
        {
            m_isTestMode = properties.IsTestMode;

            RegisterForEvents();

            SetPrivacyConfiguration(properties.PrivacyConfiguration);


            if (m_isTestMode)
            {
                LevelPlay.ValidateIntegration();
                LevelPlay.SetMetaData("is_test_suite", "enable");
            }

            LevelPlay.Init(properties.ApiKey); //TODO: Consider passing user id param as well


        }

        public override AdPlacementState GetPlacementState(string placement)
        {
            return AdPlacementState.Unknown;
        }

        public override void LoadAd(string placement, AdContentOptions options = null)
        {
            var placementMeta   = GetAdPlacementMeta(placement);
            string adUnitId     = GetAdUnitId(placementMeta);

            switch (placementMeta.AdType)
            {
                case AdType.Banner:
                    LoadBannerAd(adUnitId, placementMeta, options as BannerAdOptions);
                    break;

                case AdType.Interstitial:
                    LoadInterstitialAd(adUnitId, placementMeta);
                    break;

                case AdType.RewardedVideo:
                    LoadRewardedVideoAd(adUnitId, placementMeta);
                    break;

                default:
                    throw VBException.SwitchCaseNotImplemented(placementMeta.AdType);
            }
        }

        public override void ShowAd(string placement)
        {
            var placementMeta = GetAdPlacementMeta(placement);
            var adMeta = GetAdMetaWithPlacement(placement);
            string adUnitId = adMeta.GetAdUnitIdForActiveOrSimulationPlatform(m_isTestMode);

            switch (placementMeta.AdType)
            {
                case AdType.Banner:
                    ShowBannerAd(adUnitId, placementMeta);
                    break;

                case AdType.Interstitial:
                    ShowInterstitialAd(adUnitId, placementMeta);
                    break;

                case AdType.RewardedVideo:
                    ShowRewardedVideoAd(adUnitId, placementMeta);
                    break;

                default:
                    throw VBException.SwitchCaseNotImplemented(placementMeta.AdType);
            }
        }

        public override void HideBanner(string placement, bool destroy = false)
        {
            var placementMeta   = GetAdPlacementMeta(placement);
            if (m_adInstances.TryGetValue(placement, out AdInstanceInfo adInstanceInfo))
            {
                var ad = adInstanceInfo.Instance as LevelPlayBannerAd;
                if (ad == null)
                    return;

                ad.HideAd();

                if (!destroy)
                    return;

                m_adInstances.Remove(placementMeta.Name);
                HandleAdShowComplete(placementMeta);
                ad.DestroyAd();
            }
        }

        public override void SetPaused(bool pauseStatus)
        {
            LevelPlay.SetPauseGame(pauseStatus);
        }

        public override void SetPrivacyConfiguration(ApplicationPrivacyConfiguration config)
        {
            if (!config.UsesExternalCmp && config.UsageConsent != NebulaSoft.CoreLibrary.ConsentStatus.NotDetermined)
                LevelPlay.SetConsent(config.UsageConsent == NebulaSoft.CoreLibrary.ConsentStatus.Authorized);

            // COPPA compliance
            if (config.IsCoppaApplicable() != null)
            {
                LevelPlay.SetMetaData("is_child_directed", (bool)config.IsCoppaApplicable() ? "true" : "false");
            }

            if (config.DoNotSell != null)
            {
                LevelPlay.SetMetaData("do_not_sell", (bool)config.DoNotSell ? "true" : "false");
            }
        }

        public override void SetUser(User user)
        {
            // Cache information
            GameUser = user;

            // Set LevelPlay user
            LevelPlay.SetDynamicUserId(user.UserId);
        }

        public override void SetUserSettings(UserSettings settings)
        { }

        public override void SetOrientation(ScreenOrientation orientation)
        { }

        #endregion

        #region Public methods

        public void SetMetaData(string key, params string[] values)
        {
            LevelPlay.SetMetaData(key, values);
        }

        #endregion

        #region Private methods

        private void OnImpression(LevelPlayImpressionData impression)
        {
            var meta = GetAdMetaWithAdUnitId(impression.MediationAdUnitId);
            if (meta == null) return;
            var placement = GetAdPlacementMeta(meta.Placement);
            SendAdImpressionRecordedEvent(new AdNetworkAdImpressionInfo(impression.MediationAdUnitId, placement.AdType, placement.Name, NetworkId));
            if (impression.Revenue.HasValue)
                SendAdPaidEvent(new AdTransaction(impression.MediationAdUnitId, placement.AdType, placement.Name, NetworkId,
                    "USD", impression.Revenue.Value, AdTransaction.PrecisionType.Unknown));
        }

        private void OnInitSuccess(LevelPlayConfiguration configuration) => HandleSdkInitialized(configuration, null);
        private void OnInitFailed(LevelPlayInitError error) => HandleSdkInitialized(null, error);

        protected override void OnDestroy()
        {
            LevelPlay.OnInitSuccess -= OnInitSuccess;
            LevelPlay.OnInitFailed -= OnInitFailed;
            LevelPlay.OnImpressionDataReady -= OnImpression;
            foreach (var placement in new List<string>(m_adInstances.Keys)) DiscardAd(placement);
            base.OnDestroy();
        }

        public override void DiscardAd(string placement)
        {
            if (!m_adInstances.TryGetValue(placement, out var info)) return;
            m_adInstances.Remove(placement);
            if (info.Instance is LevelPlayBannerAd banner) banner.DestroyAd();
            else if (info.Instance is LevelPlayInterstitialAd interstitial) interstitial.DestroyAd();
            else if (info.Instance is LevelPlayRewardedAd rewarded) rewarded.DestroyAd();
        }

        private void RegisterForEvents()
        {
            LevelPlay.OnInitSuccess += OnInitSuccess;
            LevelPlay.OnInitFailed += OnInitFailed;
            LevelPlay.OnImpressionDataReady += OnImpression;
        }


        private void LoadBannerAd(string adUnitId, AdPlacementMeta placementMeta, BannerAdOptions bannerAdOptions, Action<Error> callback = null)
        {
            //CacheContentOption(adUnitId, bannerAdOptions);

            var adSize = LevelPlayUtility.ConvertToNativeAdSize(bannerAdOptions.Size);
            var adPosition = LevelPlayUtility.ConvertToNativePosition(bannerAdOptions?.Position);
            var config = new LevelPlayBannerAd.Config.Builder()
                .SetSize(adSize)
                .SetPosition(adPosition)
                .SetDisplayOnLoad(false)
                .SetRespectSafeArea(true)
                .Build();

            DiscardAd(placementMeta.Name);
            var bannerAd = new LevelPlayBannerAd(adUnitId, config);

            //Cache the instance to not get GC Collected until the ad is done
            var adInstanceInfo = new AdInstanceInfo(bannerAd);
            m_adInstances[placementMeta.Name] = adInstanceInfo;

            //Register for events
            bannerAd.OnAdLoaded += (adInfo) => HandleAdLoaded(placementMeta, callback);
            bannerAd.OnAdLoadFailed += (error) => HandleAdLoadFailed(placementMeta, AdError.LoadFail(error.ErrorMessage), callback);

            bannerAd.OnAdDisplayed += (adInfo) => HandleAdDisplayed(placementMeta);
            bannerAd.OnAdDisplayFailed += (adInfo, error) => HandleAdDisplayFailed(placementMeta, AdError.ShowFail(error.ErrorMessage));
            bannerAd.OnAdClicked += (adInfo) => HandleAdClicked(placementMeta);
            bannerAd.OnAdExpanded += (adInfo) => HandleAdExpanded(placementMeta);
            bannerAd.OnAdCollapsed += (adInfo) => HandleAdCollapsed(placementMeta);
            bannerAd.OnAdLeftApplication += (adInfo) => HandleAdLeftApplication(placementMeta);

            //Start loading the ad
            bannerAd.LoadAd();
        }

        private void ShowBannerAd(string adUnitId, AdPlacementMeta placementMeta)
        {
            if (m_adInstances.TryGetValue(placementMeta.Name, out AdInstanceInfo adInstanceInfo))
            {
                var bannerAd = adInstanceInfo.Instance as LevelPlayBannerAd;
                bannerAd.ShowAd();
            }
            else HandleAdDisplayFailed(placementMeta, AdError.ShowFail("No loaded ad is ready to show."));
        }

        private void LoadInterstitialAd(string adUnitId, AdPlacementMeta placementMeta, Action<Error> callback = null)
        {
            DiscardAd(placementMeta.Name);
            var ad = new LevelPlayInterstitialAd(adUnitId);

            //Cache the instance to not get GC Collected until the ad is done
            m_adInstances[placementMeta.Name] = new AdInstanceInfo(ad);

            //Register for events
            ad.OnAdLoaded += (adInfo) => HandleAdLoaded(placementMeta, callback);
            ad.OnAdLoadFailed += (error) => HandleAdLoadFailed(placementMeta, AdError.LoadFail(error.ErrorMessage), callback);

            ad.OnAdDisplayed += (adInfo) => HandleAdDisplayed(placementMeta);
            ad.OnAdDisplayFailed += (adInfo, error) => HandleAdDisplayFailed(placementMeta, AdError.ShowFail(error.ErrorMessage));
            ad.OnAdClicked += (adInfo) => HandleAdClicked(placementMeta);
            ad.OnAdClosed += (adInfo) => HandleAdClosed(placementMeta);
            ad.OnAdInfoChanged += (adInfo) => HandleAdInfoChanged(placementMeta);


            //Start loading the ad
            ad.LoadAd();
        }

        private void ShowInterstitialAd(string adUnitId, AdPlacementMeta placementMeta)
        {
            LevelPlayInterstitialAd ad = null;
            if (m_adInstances.TryGetValue(placementMeta.Name, out AdInstanceInfo adInstanceInfo))
            {
                ad = adInstanceInfo.Instance as LevelPlayInterstitialAd;
            }

            if (ad != null && ad.IsAdReady())
            {
                ad.ShowAd();
            }
            else HandleAdDisplayFailed(placementMeta, AdError.ShowFail("No loaded ad is ready to show."));
        }

        private void LoadRewardedVideoAd(string adUnitId, AdPlacementMeta placementMeta, Action<Error> callback = null)
        {
            DiscardAd(placementMeta.Name);
            var ad = new LevelPlayRewardedAd(adUnitId);

            //Cache the instance to not get GC Collected until the ad is done
            m_adInstances[placementMeta.Name] = new AdInstanceInfo(ad);

            //Register for events
            ad.OnAdLoaded += (adInfo) => HandleAdLoaded(placementMeta, callback);
            ad.OnAdLoadFailed += (error) => HandleAdLoadFailed(placementMeta, AdError.LoadFail(error.ErrorMessage), callback);

            ad.OnAdDisplayed += (adInfo) => HandleAdDisplayed(placementMeta);
            ad.OnAdDisplayFailed += (adInfo, error) => HandleAdDisplayFailed(placementMeta, AdError.ShowFail(error.ErrorMessage));
            ad.OnAdClicked += (adInfo) => HandleAdClicked(placementMeta);
            ad.OnAdClosed += (adInfo) => HandleAdClosed(placementMeta);

            ad.OnAdRewarded += (adInfo, reward) => HandleAdRewarded(placementMeta, reward);
            ad.OnAdInfoChanged += (adInfo) => HandleAdInfoChanged(placementMeta);

            //Start loading the ad
            ad.LoadAd();
        }

        private void ShowRewardedVideoAd(string adUnitId, AdPlacementMeta placementMeta)
        {
            LevelPlayRewardedAd ad = null;
            if (m_adInstances.TryGetValue(placementMeta.Name, out AdInstanceInfo adInstanceInfo))
            {
                ad = adInstanceInfo.Instance as LevelPlayRewardedAd;
            }

            if (ad != null && ad.IsAdReady())
            {
                ad.ShowAd();
            }
            else HandleAdDisplayFailed(placementMeta, AdError.ShowFail("No loaded ad is ready to show."));
        }

        #endregion

        #region Initialization event handling

        private void HandleSdkInitialized(LevelPlayConfiguration configuration, LevelPlayInitError error)
        {
            m_isInitialised = (error == null);
            OnInitializationComplete(error);
        }

        private void OnInitializationComplete(LevelPlayInitError error)
        {
            AdNetworkInitialiseStateInfo stateInfo;
            if (error == null)
            {
                stateInfo = new AdNetworkInitialiseStateInfo(networkId: NetworkId,
                    status: AdNetworkInitialiseStatus.Success);
            }
            else
            {
                stateInfo = new AdNetworkInitialiseStateInfo(networkId: NetworkId,
                    status: AdNetworkInitialiseStatus.Fail,
                    error: AdError.InitializationError(error?.ErrorMessage));
            }

            SendInitaliseStateChangeEvent(stateInfo);
        }

        #endregion

        #region Event handling
        private void HandleAdLoaded(AdPlacementMeta placementMeta, Action<Error> callback)
        {
            string adUnitId = GetAdUnitId(placementMeta);
            DebugLogger.Log($"HandleAdLoaded. AdUnitId: {adUnitId}. PlacementName: {placementMeta.Name}.");

            var stateInfo = new AdNetworkLoadAdStateInfo(adUnitId: adUnitId,
                adType: placementMeta.AdType,
                networkId: NetworkId,
                placement: placementMeta.Name,
                placementState: AdPlacementState.ReadyToShow);
            SendLoadAdStateChangeEvent(stateInfo);

            callback?.Invoke(null);
        }
        private void HandleAdLoadFailed(AdPlacementMeta placementMeta, Error error, Action<Error> callback)
        {
            string adUnitId = GetAdUnitId(placementMeta);
            DebugLogger.Log($"HandleAdLoadFailed. AdUnitId: {adUnitId}. PlacementName: {placementMeta.Name}.");
            var stateInfo = new AdNetworkLoadAdStateInfo(adUnitId: adUnitId,
                adType: placementMeta.AdType,
                networkId: NetworkId,
                placement: placementMeta.Name,
                placementState: AdPlacementState.LoadFailed,
                error: error);
            SendLoadAdStateChangeEvent(stateInfo);
            callback?.Invoke(error);
        }

        private void HandleAdClicked(AdPlacementMeta placementMeta)
        {
            string adUnitId = GetAdUnitId(placementMeta);
            DebugLogger.Log($"HandleAdClicked. AdUnitId: {adUnitId}. PlacementName: {placementMeta.Name}.");
            MarkAdClicked(adUnitId);
            var stateInfo = new AdNetworkShowAdStateInfo(adUnitId: adUnitId,
                adType: placementMeta.AdType,
                placement: placementMeta.Name,
                networkId: NetworkId,
                state: ShowAdState.Clicked);
            SendShowAdStateChangeEvent(stateInfo);
        }

        private void HandleAdDisplayed(AdPlacementMeta placementMeta)
        {
            string adUnitId = GetAdUnitId(placementMeta);
            DebugLogger.Log($"HandleAdDisplayed. AdUnitId: {adUnitId}. PlacementName: {placementMeta.Name}.");
            ClearAdClicked(adUnitId);
            var stateInfo = new AdNetworkShowAdStateInfo(adUnitId: adUnitId,
                adType: placementMeta.AdType,
                placement: placementMeta.Name,
                networkId: NetworkId,
                state: ShowAdState.Started);
            SendShowAdStateChangeEvent(stateInfo);
        }

        private void HandleAdDisplayFailed(AdPlacementMeta placementMeta, Error error)
        {
            string adUnitId = GetAdUnitId(placementMeta);
            DebugLogger.LogError($"HandleAdDisplayFailed. AdUnitId: {adUnitId}. PlacementName: {placementMeta.Name}. Error: {error}.");
            var stateInfo = new AdNetworkShowAdStateInfo(adUnitId: adUnitId,
                adType: placementMeta.AdType,
                placement: placementMeta.Name,
                networkId: NetworkId,
                state: ShowAdState.Failed,
                error: error);
            SendShowAdStateChangeEvent(stateInfo);
        }
        private void HandleAdClosed(AdPlacementMeta placementMeta)
        {
            string adUnitId = GetAdUnitId(placementMeta);
            DebugLogger.Log($"HandleAdClosed. AdUnitId: {adUnitId}. PlacementName: {placementMeta.Name}.");
            var stateInfo = new AdNetworkShowAdStateInfo(adUnitId: adUnitId,
                adType: placementMeta.AdType,
                placement: placementMeta.Name,
                networkId: NetworkId,
                state: ShowAdState.Finished,
                clicked: IsAdClicked(adUnitId),
                resultCode: ShowAdResultCode.Finished);
            SendShowAdStateChangeEvent(stateInfo);
        }
        private void HandleAdRewarded(AdPlacementMeta placementMeta, LevelPlayReward reward)
        {
            string adUnitId = GetAdUnitId(placementMeta);
            DebugLogger.Log($"HandleAdRewarded. AdUnitId: {adUnitId}. PlacementName: {placementMeta.Name}.");
            var rewardInfo = new AdReward(adUnitId: adUnitId,
                adType: placementMeta.AdType,
                placement: placementMeta.Name,
                networkId: NetworkId,
                amount: reward.Amount,
                type: reward.Name);
            SendAdRewardEvent(rewardInfo);
        }

        private void HandleAdShowComplete(AdPlacementMeta placementMeta)
        {
            string adUnitId = GetAdUnitId(placementMeta);
            DebugLogger.Log($"HandleAdShowComplete. AdUnitId: {adUnitId}. PlacementName: {placementMeta.Name}.");
            var stateInfo = new AdNetworkShowAdStateInfo(adUnitId: adUnitId,
                adType: placementMeta.AdType,
                placement: placementMeta.Name,
                networkId: NetworkId,
                state: ShowAdState.Finished,
                clicked: IsAdClicked(adUnitId),
                resultCode: ShowAdResultCode.Finished);
            SendShowAdStateChangeEvent(stateInfo);
        }

        private void HandleAdExpanded(AdPlacementMeta placementMeta)
        {
            string adUnitId = GetAdUnitId(placementMeta);
            DebugLogger.Log($"Not handling HandleAdExpanded event for {Name} Adapter. AdUnitId: {adUnitId}. PlacementName: {placementMeta.Name}.");
        }

        private void HandleAdCollapsed(AdPlacementMeta placementMeta)
        {
            string adUnitId = GetAdUnitId(placementMeta);
            DebugLogger.Log($"Not handling HandleAdCollapsed event for {Name} Adapter. AdUnitId: {adUnitId}. PlacementName: {placementMeta.Name}.");
        }

        private void HandleAdLeftApplication(AdPlacementMeta placementMeta)
        {
            string adUnitId = GetAdUnitId(placementMeta);
            DebugLogger.Log($"Not handling HandleAdLeftApplication event for {Name} Adapter. AdUnitId: {adUnitId}. PlacementName: {placementMeta.Name}.");
        }

        private void HandleAdInfoChanged(AdPlacementMeta placementMeta)
        {
            string adUnitId = GetAdUnitId(placementMeta);
            DebugLogger.Log($"Not handling HandleAdInfoChanged event for {Name} Adapter. AdUnitId: {adUnitId}. PlacementName: {placementMeta.Name}.");
        }

        private string GetAdUnitId(AdPlacementMeta placementMeta)
        {
            var adMeta = GetAdMetaWithPlacement(placementMeta.Name);
            var adUnitId = adMeta.GetAdUnitIdForActiveOrSimulationPlatform(m_isTestMode);
            return adUnitId;
        }

        public override void LaunchAdDebugger(EventCallback<bool> callback = null)
        {
            if (IsConfigValidForAdDebuggerUsage())
            {
                LevelPlay.LaunchTestSuite();
                CallbackDispatcher.InvokeOnMainThread(() => callback?.Invoke(true, null));
            }
            else
            {
                CallbackDispatcher.InvokeOnMainThread(() => callback?.Invoke(false, AdError.NotTestMode()));
            }
        }

        #endregion
    }

    internal class AdInstanceInfo
    {
        public object Instance { get; }

        public AdInstanceInfo(object instance)
        {
            Instance = instance;
        } 
    }
}

#endif
