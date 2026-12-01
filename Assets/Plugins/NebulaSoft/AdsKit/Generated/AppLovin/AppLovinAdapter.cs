#if MODULE_MAX
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using UnityEngine;
using NebulaSoft.AdsKit.Adapters;
using NebulaSoft.CoreLibrary;
using static MaxSdkBase;

namespace NebulaSoft.AdsKit.Adapters
{
    [UnityEngine.Scripting.Preserve]
    [AdNetwork(AdNetworkServiceId.kAppLovin)]
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, "VoxelBusters.AdsKit.Adapters", "Assembly-CSharp-firstpass", "AppLovingAdapter")]
    public class AppLovingAdapter : AdNetworkAdapter
    {
        private readonly HashSet<string> discarded = new HashSet<string>();
        private readonly Dictionary<string, BannerAdOptions> bannerOptions = new Dictionary<string, BannerAdOptions>();

        public override void DiscardAd(string placement)
        {
            discarded.Add(placement);
            if (GetAdPlacementMeta(placement)?.AdType == AdType.Banner) HideBanner(placement, true);
        }

        #region Unity methods

        protected override void OnDestroy()
        {
            base.OnDestroy();

            UnregisterEvents();
            foreach (var meta in AdMetaArray ?? System.Array.Empty<AdMeta>())
                if (GetAdPlacementMeta(meta.Placement)?.AdType == AdType.Banner) HideBanner(meta.Placement, true);
        }

        #endregion

        #region Base class methods

        public override bool IsInitialised => MaxSdk.IsInitialized();

        public override bool IsSupported => Application.isEditor || (Application.platform == RuntimePlatform.Android) || (Application.platform == RuntimePlatform.IPhonePlayer);

        public override void Initialise(AdNetworkInitialiseProperties properties)
        {
            m_isTestMode = properties.IsTestMode;

            bool isAgeRestrictedUser = properties.PrivacyConfiguration.IsAgeRestrictedUser ?? false;
            if (isAgeRestrictedUser)
            {
                DebugLogger.LogWarning("AppLovin is not allowed for initialisation for age restricted user.");
                ReportSdkInitialisationFailure();
                return;
            }
            
            
            RegisterForEvents();

            SetPrivacyConfiguration(properties.PrivacyConfiguration);
            var     user   = Manager.GetUser();
            if (user != null)
            {
                SetUser(user);
            }

            if (properties.IsTestMode && !MaxSdk.IsInitialized())
            {
                m_isTestMode = true;
                MaxSdk.SetTestDeviceAdvertisingIdentifiers(Manager.GetTestDeviceIds());
            }

            if (MaxSdk.IsInitialized())
                SendInitaliseStateChangeEvent(new AdNetworkInitialiseStateInfo(NetworkId, AdNetworkInitialiseStatus.Success));
            else MaxSdk.InitializeSdk();
        }

        public override AdPlacementState GetPlacementState(string placement)
        {
            if (discarded.Contains(placement)) return AdPlacementState.NoAdLoaded;
            var     placementMeta   = GetAdPlacementMeta(placement);
            var     adMeta          = GetAdMetaWithPlacement(placement);
            string  adUnitId        = adMeta.GetAdUnitIdForActiveOrSimulationPlatform(m_isTestMode);
            bool?   isAvailable     = null;
            switch (placementMeta.AdType)
            {
                case AdType.Interstitial:
                    isAvailable = MaxSdk.IsInterstitialReady(adUnitId);
                    break;

                case AdType.RewardedVideo:
                    isAvailable = MaxSdk.IsRewardedAdReady(adUnitId);
                    break;

                default:
                    break;
            }
            return (isAvailable == null)
                ? AdPlacementState.Unknown
                : isAvailable.Value
                    ? AdPlacementState.ReadyToShow
                    : AdPlacementState.NoAdLoaded;
        }

        public override void LoadAd(string placement, AdContentOptions options)
        {
            discarded.Remove(placement);
            var     placementMeta   = GetAdPlacementMeta(placement);
            var     adMeta          = GetAdMetaWithPlacement(placement);
            string  adUnitId        = adMeta.GetAdUnitIdForActiveOrSimulationPlatform(m_isTestMode);
            switch (placementMeta.AdType)
            {
                case AdType.Banner:
                    RequestBannerAd(adUnitId, options as BannerAdOptions);
                    break;

                case AdType.Interstitial:
                    RequestInterstitialAd(adUnitId);
                    break;

                case AdType.RewardedVideo:
                    RequestRewardedVideoAd(adUnitId);
                    break;

                default:
                    throw VBException.SwitchCaseNotImplemented(placementMeta.AdType);
            }
        }

        public override void ShowAd(string placement)
        {
            if (discarded.Contains(placement))
            {
                var meta = GetAdPlacementMeta(placement);
                SendShowAdStateChangeEvent(new AdNetworkShowAdStateInfo(null, meta.AdType, placement, NetworkId,
                    ShowAdState.Failed, error: AdError.ShowFail("Cached ad was invalidated.")));
                return;
            }
            var     placementMeta   = GetAdPlacementMeta(placement);
            var     adMeta          = GetAdMetaWithPlacement(placement);
            string  adUnitId        = adMeta.GetAdUnitIdForActiveOrSimulationPlatform(m_isTestMode);
            switch (placementMeta.AdType)
            {
                case AdType.Banner:
                    ShowBannerAd(adUnitId);
                    break;

                case AdType.Interstitial:
                    ShowInterstitialAd(adUnitId);
                    break;

                case AdType.RewardedVideo:
                    ShowRewardedVideoAd(adUnitId);
                    break;

                default:
                    throw VBException.SwitchCaseNotImplemented(placementMeta.AdType);
            }
        }

        public override void HideBanner(string placement, bool destroy = false)
        {
            var     adMeta      = GetAdMetaWithPlacement(placement);
            string  adUnitId    = adMeta.GetAdUnitIdForActiveOrSimulationPlatform(m_isTestMode);
            MaxSdk.HideBanner(adUnitId);

            if(destroy)
            {
                MaxSdk.DestroyBanner(adUnitId);
            }
        }

        public override void SetPaused(bool pauseStatus)
        { }

        public override void SetPrivacyConfiguration(ApplicationPrivacyConfiguration config)
        {

            if (!config.UsesExternalCmp && config.UsageConsent != NebulaSoft.CoreLibrary.ConsentStatus.NotDetermined)
                MaxSdk.SetHasUserConsent(config.UsageConsent == NebulaSoft.CoreLibrary.ConsentStatus.Authorized);
            // UMP supplies TCF/AC strings; CanRequestAds does not grant personalization.
            if (config.DoNotSell.HasValue) MaxSdk.SetDoNotSell(config.DoNotSell.Value);
        }

        public override void SetUser(User user)
        {
            if (user.UserId != null)
            {
                MaxSdk.SetUserId(userId: user.UserId);
            }
        }

        public override void SetUserSettings(UserSettings settings)
        {
            if (settings.Muted != null)
            {
                MaxSdk.SetMuted(settings.Muted.Value);
            }
        }

        public override void SetOrientation(ScreenOrientation orientation)
        { }

        public override void LaunchAdDebugger(EventCallback<bool> callback = null)
        {
            if (IsConfigValidForAdDebuggerUsage())
            {
                MaxSdk.ShowMediationDebugger();
                CallbackDispatcher.InvokeOnMainThread(() => callback?.Invoke(true, null));
            }
            else
            {
                CallbackDispatcher.InvokeOnMainThread(() => callback?.Invoke(false, AdError.NotTestMode()));
            }
        }

        #endregion

        #region Private methods
        
        private void ReportSdkInitialisationFailure()
        {
            IDictionary<string, object> values = new Dictionary<string, object>();
            values.Add("isSuccessfullyInitialized", false);
            HandleSdkInitialized(MaxSdkBase.SdkConfiguration.Create(values));
        }

        private void RegisterForEvents()
        {
            MaxSdkCallbacks.OnSdkInitializedEvent               += HandleSdkInitialized;

            MaxSdkCallbacks.Banner.OnAdLoadedEvent              += HandleAdLoadedEvent;
            MaxSdkCallbacks.Banner.OnAdLoadFailedEvent          += HandleAdLoadFailedEvent;
            MaxSdkCallbacks.Banner.OnAdClickedEvent             += HandleAdClickedEvent;
            MaxSdkCallbacks.Banner.OnAdRevenuePaidEvent         += HandleBannerAdRevenuePaidEvent;
            MaxSdkCallbacks.Banner.OnAdExpandedEvent            += HandleBannerAdExpandedEvent;
            MaxSdkCallbacks.Banner.OnAdCollapsedEvent           += HandleBannerAdCollapsedEvent;

            MaxSdkCallbacks.Interstitial.OnAdLoadedEvent        += HandleAdLoadedEvent;
            MaxSdkCallbacks.Interstitial.OnAdLoadFailedEvent    += HandleAdLoadFailedEvent;
            MaxSdkCallbacks.Interstitial.OnAdDisplayedEvent     += HandleAdDisplayedEvent;
            MaxSdkCallbacks.Interstitial.OnAdClickedEvent       += HandleAdClickedEvent;
            MaxSdkCallbacks.Interstitial.OnAdHiddenEvent        += HandleAdClosedEvent;
            MaxSdkCallbacks.Interstitial.OnAdDisplayFailedEvent += HandleAdFailedToDisplayEvent;
            MaxSdkCallbacks.Interstitial.OnAdRevenuePaidEvent += HandleAdRevenuePaidEvent;

            MaxSdkCallbacks.Rewarded.OnAdLoadedEvent            += HandleAdLoadedEvent;
            MaxSdkCallbacks.Rewarded.OnAdLoadFailedEvent        += HandleAdLoadFailedEvent;
            MaxSdkCallbacks.Rewarded.OnAdDisplayedEvent         += HandleAdDisplayedEvent;
            MaxSdkCallbacks.Rewarded.OnAdClickedEvent           += HandleAdClickedEvent;
            MaxSdkCallbacks.Rewarded.OnAdHiddenEvent            += HandleAdClosedEvent;
            MaxSdkCallbacks.Rewarded.OnAdDisplayFailedEvent     += HandleAdFailedToDisplayEvent;
            MaxSdkCallbacks.Rewarded.OnAdRevenuePaidEvent       += HandleAdRevenuePaidEvent;
            MaxSdkCallbacks.Rewarded.OnAdReceivedRewardEvent    += HandleAdReceivedRewardEvent;
        }

        private void UnregisterEvents()
        {
            MaxSdkCallbacks.OnSdkInitializedEvent               -= HandleSdkInitialized;

            MaxSdkCallbacks.Banner.OnAdLoadedEvent              -= HandleAdLoadedEvent;
            MaxSdkCallbacks.Banner.OnAdLoadFailedEvent          -= HandleAdLoadFailedEvent;
            MaxSdkCallbacks.Banner.OnAdClickedEvent             -= HandleAdClickedEvent;
            MaxSdkCallbacks.Banner.OnAdRevenuePaidEvent         -= HandleBannerAdRevenuePaidEvent;
            MaxSdkCallbacks.Banner.OnAdExpandedEvent            -= HandleBannerAdExpandedEvent;
            MaxSdkCallbacks.Banner.OnAdCollapsedEvent           -= HandleBannerAdCollapsedEvent;

            MaxSdkCallbacks.Interstitial.OnAdLoadedEvent        -= HandleAdLoadedEvent;
            MaxSdkCallbacks.Interstitial.OnAdLoadFailedEvent    -= HandleAdLoadFailedEvent;
            MaxSdkCallbacks.Interstitial.OnAdDisplayedEvent     -= HandleAdDisplayedEvent;
            MaxSdkCallbacks.Interstitial.OnAdClickedEvent       -= HandleAdClickedEvent;
            MaxSdkCallbacks.Interstitial.OnAdHiddenEvent        -= HandleAdClosedEvent;
            MaxSdkCallbacks.Interstitial.OnAdDisplayFailedEvent -= HandleAdFailedToDisplayEvent;
            MaxSdkCallbacks.Interstitial.OnAdRevenuePaidEvent -= HandleAdRevenuePaidEvent;

            MaxSdkCallbacks.Rewarded.OnAdLoadedEvent            -= HandleAdLoadedEvent;
            MaxSdkCallbacks.Rewarded.OnAdLoadFailedEvent        -= HandleAdLoadFailedEvent;
            MaxSdkCallbacks.Rewarded.OnAdDisplayedEvent         -= HandleAdDisplayedEvent;
            MaxSdkCallbacks.Rewarded.OnAdClickedEvent           -= HandleAdClickedEvent;
            MaxSdkCallbacks.Rewarded.OnAdHiddenEvent            -= HandleAdClosedEvent;
            MaxSdkCallbacks.Rewarded.OnAdDisplayFailedEvent     -= HandleAdFailedToDisplayEvent;
            MaxSdkCallbacks.Rewarded.OnAdRevenuePaidEvent       -= HandleAdRevenuePaidEvent;
            MaxSdkCallbacks.Rewarded.OnAdReceivedRewardEvent    -= HandleAdReceivedRewardEvent;
        }

        private void RequestBannerAd(string adUnitId, BannerAdOptions options)
        {
            bannerOptions[adUnitId] = options;
            if(options.Position.Preset.HasValue)
            {
                var maxPosition = AppLovinUtility.ConvertToMaxBannerPosition(options.Position.Preset ?? AdPositionPreset.BottomCenter);
                var config = new AdViewConfiguration(maxPosition);
                MaxSdk.CreateBanner(adUnitId, config);
            }
            else
            {
                Vector2Int position = options.Position.Absolute.Value;
                var config = new AdViewConfiguration(position.x, position.y);
                MaxSdk.CreateBanner(adUnitId, config);
            }
        }

        private void RequestInterstitialAd(string adUnitId)
        {
            MaxSdk.LoadInterstitial(adUnitId);
        }

        private void RequestRewardedVideoAd(string adUnitId)
        {
            MaxSdk.LoadRewardedAd(adUnitId);
        }

        private void ShowBannerAd(string adUnitId)
        {
            MaxSdk.ShowBanner(adUnitId);
            HandleBannerAdDisplayedEvent(adUnitId, null);
        }

        private void ShowInterstitialAd(string adUnitId)
        {
            MaxSdk.ShowInterstitial(adUnitId);
            RepairEditorInput("MaxInterstitialCloseButton");
        }

        private void ShowRewardedVideoAd(string adUnitId)
        {
            MaxSdk.ShowRewardedAd(adUnitId);
            RepairEditorInput("MaxRewardedCloseButton");
        }

        private static void RepairEditorInput(string buttonName)
        {
#if UNITY_EDITOR && ENABLE_INPUT_SYSTEM
            var button = GameObject.Find(buttonName);
            if (button == null) return;
            foreach (var legacy in button.transform.root.GetComponentsInChildren<UnityEngine.EventSystems.StandaloneInputModule>(true))
            {
                legacy.enabled = false;
                var owner = legacy.gameObject;
                UnityEngine.Object.Destroy(legacy);
                if (owner.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>() == null)
                    owner.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }
#endif
        }

        #endregion

        #region Event handler methods

        private void HandleSdkInitialized(MaxSdkBase.SdkConfiguration sdkConfiguration)
        {
            AdNetworkInitialiseStateInfo    stateInfo;
            if (sdkConfiguration.IsSuccessfullyInitialized)
            {
                stateInfo   = new AdNetworkInitialiseStateInfo(networkId: NetworkId,
                                                               status: AdNetworkInitialiseStatus.Success);
            }
            else
            {
                stateInfo   = new AdNetworkInitialiseStateInfo(networkId: NetworkId,
                                                               status: AdNetworkInitialiseStatus.Fail,
                                                               error: AdError.InitializationError());
            }
            SendInitaliseStateChangeEvent(stateInfo);
        }

        private void HandleAdLoadedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
        {
            var     placementMeta   = GetAdPlacementMetaWithAdUnitId(adUnitId: adUnitId);
            var     stateInfo       = new AdNetworkLoadAdStateInfo(adUnitId: adUnitId,
                                                                   adType: placementMeta.AdType,
                                                                   networkId: NetworkId,
                                                                   placement: placementMeta.Name,
                                                                   placementState: AdPlacementState.ReadyToShow);
            SendLoadAdStateChangeEvent(stateInfo);
        }

        private void HandleAdLoadFailedEvent(string adUnitId, MaxSdkBase.ErrorInfo errorInfo)
        {
            var     placementMeta   = GetAdPlacementMetaWithAdUnitId(adUnitId: adUnitId);
            var     stateInfo       = new AdNetworkLoadAdStateInfo(adUnitId: adUnitId,
                                                                   adType: placementMeta.AdType,
                                                                   networkId: NetworkId,
                                                                   placement: placementMeta.Name,
                                                                   placementState: AppLovinUtility.ConvertToAdPlacementState(errorInfo.Code),
                                                                   error: new Error(NetworkId, (int)errorInfo.Code, errorInfo.Message));
            SendLoadAdStateChangeEvent(stateInfo);
        }

        private void HandleAdDisplayedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
        {
            var     placementMeta   = GetAdPlacementMetaWithAdUnitId(adUnitId: adUnitId);
            ClearAdClicked(adUnitId);

            // Send event data
            var     stateInfo       = new AdNetworkShowAdStateInfo(adUnitId: adUnitId,
                                                                   adType: placementMeta.AdType,
                                                                   networkId: NetworkId,
                                                                   placement: placementMeta.Name,
                                                                   state: ShowAdState.Started);
            SendShowAdStateChangeEvent(stateInfo);
        }

        private void HandleAdClickedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
        {
            var     placementMeta   = GetAdPlacementMetaWithAdUnitId(adUnitId: adUnitId);
            MarkAdClicked(adUnitId);

            // Send event data
            var     stateInfo       = new AdNetworkShowAdStateInfo(adUnitId: adUnitId,
                                                                   adType: placementMeta.AdType,
                                                                   networkId: NetworkId,
                                                                   placement: placementMeta.Name,
                                                                   state: ShowAdState.Clicked);
            SendShowAdStateChangeEvent(stateInfo);
        }

        private void HandleAdClosedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
        {
            var     placementMeta   = GetAdPlacementMetaWithAdUnitId(adUnitId: adUnitId);

            // Send event data
            var     stateInfo       = new AdNetworkShowAdStateInfo(adUnitId: adUnitId,
                                                                   adType: placementMeta.AdType,
                                                                   networkId: NetworkId,
                                                                   placement: placementMeta.Name,
                                                                   state: ShowAdState.Finished,
                                                                   clicked: IsAdClicked(adUnitId));
            SendShowAdStateChangeEvent(stateInfo);
        }

        private void HandleAdFailedToDisplayEvent(string adUnitId, MaxSdkBase.ErrorInfo errorInfo, MaxSdkBase.AdInfo adInfo)
        {
            var     placementMeta   = GetAdPlacementMetaWithAdUnitId(adUnitId: adUnitId);
            var     stateInfo       = new AdNetworkShowAdStateInfo(adUnitId: adUnitId,
                                                                   adType: placementMeta.AdType,
                                                                   placement: placementMeta.Name,
                                                                   networkId: NetworkId,
                                                                   state: ShowAdState.Failed,
                                                                   error: new Error(NetworkId, (int)errorInfo.Code, errorInfo.Message));
            SendShowAdStateChangeEvent(stateInfo);
        }

        private void HandleBannerAdRevenuePaidEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
        {
            HandleAdRevenuePaidEvent(adUnitId, adInfo);
        }

        private void HandleBannerAdExpandedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo) { }

        private void HandleBannerAdCollapsedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo) { }

        private void HandleBannerAdDisplayedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
        {
            DebugLogger.Log("Banner display requested.");
            var placementMeta = GetAdPlacementMetaWithAdUnitId(adUnitId: adUnitId);
            ClearAdClicked(adUnitId);

            // Send event data
            var stateInfo = new AdNetworkShowAdStateInfo(adUnitId: adUnitId,
                                                                   adType: placementMeta.AdType,
                                                                   networkId: NetworkId,
                                                                   placement: placementMeta.Name,
                                                                   state: ShowAdState.Started);
            SendShowAdStateChangeEvent(stateInfo);
        }

        private void HandleAdReceivedRewardEvent(string adUnitId, MaxSdk.Reward reward, MaxSdkBase.AdInfo adInfo)
        { 
            var     placementMeta   = GetAdPlacementMetaWithAdUnitId(adUnitId: adUnitId);
            var     rewardInfo  = new AdReward(adUnitId: adUnitId,
                                                                    adType: placementMeta.AdType,
                                                                    placement: placementMeta.Name,
                                                                    networkId: NetworkId,
                                                                    amount: reward.Amount,
                                                                    type: reward.Label);
            SendAdRewardEvent(rewardInfo);
        }

        private void HandleAdRevenuePaidEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
        {
            var     placementMeta   = GetAdPlacementMetaWithAdUnitId(adUnitId: adUnitId);
            var     stateInfo       = new AdTransaction(adUnitId: adUnitId,
                                                       adType: placementMeta.AdType,
                                                       placement: placementMeta.Name,
                                                       networkId: NetworkId,
                                                       currencyCode: "USD",
                                                       value: adInfo.Revenue,
                                                       precision: AppLovinUtility.ConvertToNativeAdTransactionPrecisionType(adInfo.RevenuePrecision));
            
            SendAdPaidEvent(stateInfo);
            SendAdImpressionRecordedEvent(new AdNetworkAdImpressionInfo(adUnitId, placementMeta.AdType, placementMeta.Name, NetworkId));
        }
        
        public static string GetCurrencyCodeFromCountry(string countryCode)
        {
            try
            {
                var region = new RegionInfo(countryCode);
                return region.ISOCurrencySymbol;
            }
            catch
            {
                return null;
            }
        }

        #endregion
    }
}

#endif
