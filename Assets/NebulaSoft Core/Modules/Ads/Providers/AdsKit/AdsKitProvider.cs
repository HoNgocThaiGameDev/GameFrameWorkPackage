#if MODULE_ADSKIT
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NebulaSoft.Ads;
using UnityEngine;
using VoxelBusters.AdsKit;
using VoxelBusters.AdsKit.Adapters;
using VoxelBusters.CoreLibrary;
using SdkAds = VoxelBusters.AdsKit.AdsManager;
using SdkAdType = VoxelBusters.AdsKit.AdType;

namespace NebulaSoft
{
    /// <summary>Translates framework contracts to the maintained, attributed AdsKit fork.</summary>
    public sealed class AdsKitProvider : IAdsProvider, IAdLifecycleEventListener
    {
        private readonly Dictionary<string, string> mappings = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<string, AdFormat> formats = new Dictionary<string, AdFormat>(StringComparer.Ordinal);
        private readonly Dictionary<string, AdContentOptions> loadOptions = new Dictionary<string, AdContentOptions>(StringComparer.Ordinal);
        private readonly Dictionary<string, AdNetworkAdapter> networks = new Dictionary<string, AdNetworkAdapter>(StringComparer.Ordinal);
        private readonly AdsKitConsentProviderConfig consent;
        private readonly List<Action> detachContentHandlers = new List<Action>();
        private readonly Queue<Action> terminalCallbacks = new Queue<Action>();
        private TaskCompletionSource<bool> initialization;
        private AdRequest? banner;
        private BannerAdContent bannerContent;
        private bool disposed, registered, bannerRequested, bannerShowing, bannerHidden;
        private bool bannerImpressionReported;
        public string Id => "AdsKit";
        public int CallbackOrder => 0;
        public event Action<AdEvent> AdEvent;
        public event Action<BannerInfo> BannerChanged;

        public AdsKitProvider(IEnumerable<AdsKitProviderConfig.PlacementMapping> mappings, AdsKitConsentProviderConfig consent)
        {
            this.consent = consent;
            foreach (var meta in AdsKitSettings.Instance.PlacementMetaArray)
            {
                this.mappings[meta.Name] = meta.Name;
                formats[meta.Name] = GetFormat(meta.AdType);
            }
            foreach (var mapping in mappings ?? Array.Empty<AdsKitProviderConfig.PlacementMapping>())
            {
                if (mapping?.Placement == null || string.IsNullOrWhiteSpace(mapping.Placement.Id) || !formats.ContainsKey(mapping.SdkPlacement ?? "") || this.mappings.ContainsKey(mapping.Placement.Id)) continue;
                this.mappings.Add(mapping.Placement.Id, mapping.SdkPlacement);
                formats[mapping.Placement.Id] = formats[mapping.SdkPlacement];
            }
        }

        private IConsentFormProvider CreateConsentProvider() => consent != null ? consent.CreateProvider() : new FrameworkConsentFormProvider();

        public async Task<bool> InitializeAsync(CancellationToken cancellation)
        {
            if (disposed || cancellation.IsCancellationRequested) return false;
            if (!registered) { SdkAds.RegisterListener(this); registered = true; }
            // Use the original settings for initial loads, reloads and retries, including banners.
            SdkAds.ConfigureFrameworkPlacements(null, null);
            if (SdkAds.IsInitialised)
            {
                if (CreateConsentProvider() is FrameworkConsentFormProvider bridge)
                    SdkAds.ApplyFrameworkPrivacy(bridge.CreateConfiguration());
                CacheNetwork(SdkAds.AdMob); CacheNetwork(SdkAds.AppLovin); CacheNetwork(SdkAds.LevelPlay);
                return true;
            }
            var completion = new TaskCompletionSource<bool>();
            initialization = completion;
            using (cancellation.Register(() => completion.TrySetCanceled()))
            {
                var operation = SdkAds.Initialise(CreateConsentProvider());
                if (operation == null) return false;
                operation.OnComplete += completed =>
                {
                    if (disposed) return;
                    if (completed.Error == null && completed.Result != null)
                        foreach (var network in completed.Result.SubscribedAdNetworks) CacheNetwork(network);
                    completion.TrySetResult(completed.Error == null && SdkAds.IsInitialised);
                };
                if (operation.IsDone)
                {
                    if (operation.Result != null)
                        foreach (var network in operation.Result.SubscribedAdNetworks) CacheNetwork(network);
                    completion.TrySetResult(operation.Error == null && SdkAds.IsInitialised);
                }
                return await completion.Task;
            }
        }

        private void CacheNetwork(AdNetworkAdapter network) { if (network != null) networks[network.NetworkId] = network; }

        public void ApplyConsentState(bool allowed)
        {
            if (disposed || !SdkAds.IsInitialised) return;
            HideBanner(true);
            var configuration = CreateConsentProvider() is FrameworkConsentFormProvider bridge
                ? bridge.CreateConfiguration()
                : new ApplicationPrivacyConfiguration(VoxelBusters.CoreLibrary.ConsentStatus.NotDetermined, canRequestAds: allowed);
            SdkAds.ApplyFrameworkPrivacy(configuration);
        }
        private string Resolve(AdPlacementDefinition placement) => mappings[placement.Id];

        public AdState GetState(AdPlacementDefinition placement)
        {
            if (disposed || !SdkAds.IsInitialised) return AdState.Unavailable;
            switch (SdkAds.GetAdPlacementState(Resolve(placement)))
            {
                case AdPlacementState.ReadyToShow: return AdState.Ready;
                case AdPlacementState.Loading: return AdState.Loading;
                case AdPlacementState.Showing: return AdState.Showing;

                default: return AdState.Unavailable;
            }
        }

        internal void SetLoadOptions(string placement, AdContentOptions options)
        {
            if (options == null) loadOptions.Remove(placement);
            else loadOptions[placement] = options;
        }

        public void Load(AdPlacementDefinition placement)
        {
            loadOptions.TryGetValue(placement.Id, out var options);
            loadOptions.Remove(placement.Id);
            SdkAds.LoadAd(Resolve(placement), options);
        }

        public void Show(AdRequest request)
        {
            var content = SdkAds.PrepareAdContent(Resolve(request.Placement));
            if (content == null) { Emit(request, AdEventKind.ShowFailed, null, "SDK did not accept the show request."); return; }
            bool started = false, ended = false, closing = false, impressed = false;
            networks.TryGetValue(content.ProviderId ?? "", out var network);
            AdNetworkAdapter.AdImpressionRecordedDelegate onImpression = (sender, info) =>
            {
                if (disposed || ended || impressed || !content.IsShowing || info.Placement != content.Placement || info.AdUnitId != content.AdUnitId) return;
                impressed = true;
                Emit(request, AdEventKind.Impression, content.ProviderId);
            };
            Callback<AdContent> onStart = value => { if (disposed || started) return; started = true; Emit(request, AdEventKind.Started, value.ProviderId); };
            Callback<AdContent> onClick = value => { if (!disposed && !ended) Emit(request, AdEventKind.Clicked, value.ProviderId); };
            Callback<(AdContent content, AdReward reward)> onReward = value =>
            { if (!disposed && !ended) Emit(request, AdEventKind.RewardGranted, value.content.ProviderId, rewardAmount: value.reward.Amount, rewardType: value.reward.Type); };
            Action detach = null;
            Callback<AdContent> onFinish = value =>
            {
                if (disposed || ended || closing) return;
                closing = true;
                // Some SDKs dispatch reward immediately after close. Keep this content's original
                // request handlers until the next service tick; never attach them to a newer show.
                terminalCallbacks.Enqueue(() =>
                { if (disposed || ended) return; ended = true; detach(); Emit(request, AdEventKind.Closed, value.ProviderId); });
            };
            Callback<AdContent> onFail = value =>
            { if (disposed || ended) return; ended = true; detach(); Emit(request, AdEventKind.ShowFailed, value.ProviderId, value.Error?.ToString()); };
            detach = () =>
            {
                content.OnAdStart -= onStart; content.OnAdClick -= onClick; content.OnAdReward -= onReward;
                content.OnAdFinish -= onFinish; content.OnAdFail -= onFail;
                if (network != null) network.OnAdImpressionRecorded -= onImpression;
                detachContentHandlers.Remove(detach);
            };
            detachContentHandlers.Add(detach);
            content.OnAdStart += onStart; content.OnAdClick += onClick; content.OnAdReward += onReward;
            content.OnAdFinish += onFinish; content.OnAdFail += onFail;
            if (network != null) network.OnAdImpressionRecorded += onImpression;
            if (!content.IsShowingOrWillShow) content.ShowAd();
            if (content.IsShowing) onStart(content);
            if (content.IsDone) { if (content.Error != null) onFail(content); else onFinish(content); }
        }

        public void ShowBanner(AdRequest request)
        {
            banner = request;
            bannerImpressionReported = false;
            bannerRequested = true;
            if ((bannerContent != null && bannerContent.Placement == Resolve(request.Placement) && bannerHidden) || GetState(request.Placement) == AdState.Ready) ShowLoadedBanner();
            else if (GetState(request.Placement) != AdState.Loading) Load(request.Placement);
        }

        private void ShowLoadedBanner()
        {
            if (disposed || !bannerRequested || !banner.HasValue || bannerShowing) return;
            var content = SdkAds.PrepareAdContent(Resolve(banner.Value.Placement)) as BannerAdContent;
            if (content == null) { var request = banner.Value; bannerRequested = false; Emit(request, AdEventKind.ShowFailed, null, "SDK did not accept the banner request."); return; }
            bannerContent = content;
            bannerHidden = false;
            if (!content.IsShowingOrWillShow) content.ShowAd();
            if (content.IsShowing) { bannerShowing = true; RefreshBannerGeometry(); }
        }

        public void HideBanner(bool destroy)
        {
            bannerRequested = false;
            bannerShowing = false;
            var previous = banner;
            banner = null;
            if (bannerContent != null)
            {
                SdkAds.HideAd(bannerContent.Placement, destroy);
                bannerHidden = !destroy;
                if (destroy) bannerContent = null;
            }
            else if (destroy && previous.HasValue) SdkAds.HideAd(Resolve(previous.Value.Placement), true);
            BannerChanged?.Invoke(BannerInfo.Hidden);
            if (previous.HasValue) Emit(previous.Value, AdEventKind.Closed, null);
        }

        private void RefreshBannerGeometry()
        {
            if (!bannerRequested || !bannerShowing || !banner.HasValue || bannerContent == null) return;
            if (networks.TryGetValue(bannerContent.ProviderId ?? "", out var network))
            {
                var size = network.GetAdViewProxy(Resolve(banner.Value.Placement))?.Size;
                if (size.HasValue) BannerChanged?.Invoke(new BannerInfo(network.NetworkId, size.Value.x, size.Value.y));
            }
            // No guessed 320x50 size: UI moves only when the SDK reports actual geometry.
        }

        public void Tick()
        {
            if (disposed) return;
            while (terminalCallbacks.Count > 0) terminalCallbacks.Dequeue()();
            RefreshBannerGeometry();
        }
        private void Emit(AdRequest request, AdEventKind kind, string network, string error = null, double? rewardAmount = null, string rewardType = null) =>
            AdEvent?.Invoke(new AdEvent(request.Id, request.Placement.Id, request.Placement.Format, kind, network ?? Id, error, rewardAmount, rewardType));

        public void OnInitialisationComplete(InitialiseResult result)
        {
            if (disposed) return;
            foreach (var network in result.SubscribedAdNetworks) CacheNetwork(network);
            initialization?.TrySetResult(true);
        }
        public void OnInitialisationFail(Error error) { if (!disposed) initialization?.TrySetResult(false); }
        public void OnLoadAdComplete(string placement, LoadAdResult result)
        {
            if (disposed) return;
            BroadcastLoad(placement, AdEventKind.Loaded, result.PreferredAdProvider, null);
            if (bannerRequested && banner.HasValue && Resolve(banner.Value.Placement) == placement) ShowLoadedBanner();
        }
        public void OnLoadAdFail(string placement, Error error)
        {
            if (disposed) return;
            BroadcastLoad(placement, AdEventKind.LoadFailed, Id, error?.ToString());
            // Release the banner request after a failed load so an explicit ShowBanner can retry.
            CloseBannerFromSdk(placement, error?.ToString() ?? "Banner load failed.");
        }
        private void BroadcastLoad(string sdkPlacement, AdEventKind kind, string network, string error)
        {
            foreach (var mapping in mappings)
                if (mapping.Value == sdkPlacement) AdEvent?.Invoke(new AdEvent(Guid.Empty, mapping.Key, formats[mapping.Key], kind, network ?? Id, error));
        }
        public void OnShowAdStart(string placement)
        {
            if (disposed || !bannerRequested || !banner.HasValue || Resolve(banner.Value.Placement) != placement) return;
            bannerShowing = true;
            Emit(banner.Value, AdEventKind.Started, bannerContent?.ProviderId);
        }
        public void OnShowAdComplete(string placement, ShowAdResult result) => CloseBannerFromSdk(placement, null);
        public void OnShowAdFail(string placement, Error error) => CloseBannerFromSdk(placement, error?.ToString());
        private void CloseBannerFromSdk(string placement, string error)
        {
            if (disposed || !bannerRequested || !banner.HasValue || Resolve(banner.Value.Placement) != placement) return;
            var request = banner.Value;
            bannerRequested = false; bannerShowing = false; banner = null;
            BannerChanged?.Invoke(BannerInfo.Hidden);
            Emit(request, error == null ? AdEventKind.Closed : AdEventKind.ShowFailed, null, error);
        }
        // Fullscreen reward/close callbacks use per-content handlers above, so late callbacks retain their original request ID.
        public void OnShowAdClick(string placement) { }
        public void OnAdReward(string placement, AdReward reward) { }
        public void OnAdImpressionRecorded(string placement)
        {
            if (disposed || !bannerRequested || !bannerShowing || !banner.HasValue || bannerImpressionReported ||
                bannerContent == null || !bannerContent.IsShowing || Resolve(banner.Value.Placement) != placement) return;
            bannerImpressionReported = true;
            Emit(banner.Value, AdEventKind.Impression, bannerContent.ProviderId);
        }
        public void OnAdPaid(string placement, AdTransaction transaction) { }

        public static bool MatchesFormat(AdFormat format, SdkAdType sdkType) => format == GetFormat(sdkType);

        public static AdFormat GetFormat(SdkAdType sdkType)
        {
            switch (sdkType)
            {
                case SdkAdType.Banner: return AdFormat.Banner;
                case SdkAdType.Interstitial:
                case SdkAdType.Video: return AdFormat.Interstitial;
                case SdkAdType.RewardedVideo:
                case SdkAdType.RewardedInterstitial: return AdFormat.Rewarded;
                default: throw new ArgumentOutOfRangeException(nameof(sdkType));
            }
        }

        public void Dispose()
        {
            if (disposed) return;
            HideBanner(true);
            if (SdkAds.IsInitialised)
            {
                SdkAds.ConfigureFrameworkPlacements(Array.Empty<string>(), Array.Empty<string>());
                SdkAds.ApplyFrameworkPrivacy(new ApplicationPrivacyConfiguration(VoxelBusters.CoreLibrary.ConsentStatus.NotDetermined, canRequestAds: false, usesExternalCmp: true));
            }
            disposed = true;
            foreach (var detach in detachContentHandlers.ToArray()) detach();
            if (registered) SdkAds.UnregisterListener(this);
            registered = false;
            initialization?.TrySetResult(false);
            terminalCallbacks.Clear();
            AdEvent = null; BannerChanged = null;
        }
    }
}
#endif
