#if MODULE_ADSKIT
using System;
using System.Collections.Generic;
using NebulaSoft.Ads;
using UnityEngine;
using VoxelBusters.AdsKit;
using VoxelBusters.CoreLibrary;
using FrameworkAds = NebulaSoft.AdsManager;
using SdkType = VoxelBusters.AdsKit.AdType;

namespace NebulaSoft
{
    public sealed class FrameworkAdsComponentBridge : IAdsComponentBridge
    {
        private readonly List<Action> subscriptions = new List<Action>();
        private readonly List<Action> bannerClosures = new List<Action>();
        private AdsKitProvider provider;
        private readonly Dictionary<string, SdkType> rewardTypes = new Dictionary<string, SdkType>();
        private AdPlacementDefinition[] placements = Array.Empty<AdPlacementDefinition>();
        private Func<IAdsService> getService = () => FrameworkAds.Service;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Reset() => AdsComponentBridge.Current = null;

        public void Configure(AdsModuleSettings configuration, Func<IAdsService> service, AdsKitProvider adsKit = null)
        {
            provider = adsKit; placements = configuration.CreateDefinitions(); getService = service;
            rewardTypes.Clear();
            if (configuration.Provider is AdsKitProviderConfig kit)
            {
                foreach (var meta in AdsKitSettings.Instance.PlacementMetaArray) rewardTypes[meta.Name] = meta.AdType;
                foreach (var mapping in kit.Mappings)
                    if (mapping?.Placement != null && !string.IsNullOrWhiteSpace(mapping.Placement.Id) &&
                        !rewardTypes.ContainsKey(mapping.Placement.Id) && rewardTypes.TryGetValue(mapping.SdkPlacement ?? "", out var type))
                        rewardTypes[mapping.Placement.Id] = type;
            }
        }

        public void Dispose()
        {
            foreach (var unsubscribe in subscriptions.ToArray()) unsubscribe();
            subscriptions.Clear();
            bannerClosures.Clear();
            provider = null;
            rewardTypes.Clear();
            placements = Array.Empty<AdPlacementDefinition>();
            getService = () => null;
            if (ReferenceEquals(AdsComponentBridge.Current, this)) AdsComponentBridge.Current = null;
        }

        public void CloseBanners()
        {
            foreach (var close in bannerClosures.ToArray()) close();
        }

        private AdPlacementDefinition FindPlacement(string id)
        {
            foreach (var placement in placements)
                if (placement.Id == id) return placement;
            return null;
        }

        public async void Initialise(Action<Error> completed)
        {
            var service = getService();
            if (service == null) { completed?.Invoke(new Error("Wait for framework bootstrap and startup consent before using ads components.")); return; }
            try { completed?.Invoke(await service.InitializeAsync() ? null : new Error("Ads initialization is unavailable. Resolve startup consent first.")); }
            catch (Exception exception) { completed?.Invoke(new Error(exception.Message)); }
        }

        public void Load(string id, Action<Error> completed, AdContentOptions options = null)
        {
            var service = getService();
            var placement = FindPlacement(id);
            if (service == null || placement == null) { completed?.Invoke(new Error("Framework ads placement is unavailable: " + id)); return; }
            if (service.GetState(placement.Id) == AdState.Ready) { completed?.Invoke(null); return; }
            Action<AdEvent> handler = null;
            Action detach = null;
            detach = () => { service.AdEvent -= handler; subscriptions.Remove(detach); };
            handler = value =>
            {
                if (value.PlacementId != placement.Id || value.Kind != AdEventKind.Loaded && value.Kind != AdEventKind.LoadFailed) return;
                detach();
                completed?.Invoke(value.Kind == AdEventKind.Loaded ? null : new Error(value.Error ?? "Load failed."));
            };
            service.AdEvent += handler;
            subscriptions.Add(detach);
            provider?.SetLoadOptions(placement.Id, options);
            try
            {
                if (!service.Load(placement.Id)) { detach(); completed?.Invoke(new Error("Load was rejected by framework policy.")); }
            }
            finally { provider?.SetLoadOptions(placement.Id, null); }
        }

        public async void Show(string id, Action started, Action clicked, Action<AdReward> rewarded, Action finished, Action<Error> failed)
        {
            var service = getService();
            var placement = FindPlacement(id);
            if (service == null || placement == null) { failed?.Invoke(new Error("Framework ads placement is unavailable: " + id)); return; }
            Guid requestId = Guid.Empty;
            bool ended = false;
            Action<AdEvent> handler = null;
            Action detach = null;
            Action closeBanner = null;
            closeBanner = () => { if (ended) return; detach(); finished?.Invoke(); };
            detach = () => { service.AdEvent -= handler; subscriptions.Remove(detach); bannerClosures.Remove(closeBanner); ended = true; };
            handler = value =>
            {
                if (ended || value.PlacementId != placement.Id || value.RequestId == Guid.Empty) return;
                if (requestId == Guid.Empty) requestId = value.RequestId;
                if (requestId != value.RequestId) return;
                if (value.Kind == AdEventKind.Started) started?.Invoke();
                else if (value.Kind == AdEventKind.Clicked) clicked?.Invoke();
                else if (value.Kind == AdEventKind.RewardGranted)
                    rewarded?.Invoke(new AdReward(null, rewardTypes.TryGetValue(id, out var type) ? type : SdkType.RewardedVideo,
                        id, value.ProviderId, value.RewardAmount ?? -1, value.RewardType));
                else if (placement.Format == AdFormat.Banner && (value.Kind == AdEventKind.Closed || value.Kind == AdEventKind.ShowFailed))
                {
                    detach();
                    if (value.Kind == AdEventKind.ShowFailed) failed?.Invoke(new Error(value.Error ?? "Banner failed."));
                    else finished?.Invoke();
                }
            };
            if (service.IsFullscreenBusy && placement.Format != AdFormat.Banner) { failed?.Invoke(new Error("Fullscreen ads are busy.")); return; }
            service.AdEvent += handler;
            subscriptions.Add(detach);
            try
            {
                if (placement.Format == AdFormat.Banner)
                {
                    bannerClosures.Add(closeBanner);
                    if (!service.ShowBanner(placement.Id)) { detach(); failed?.Invoke(new Error("Banner was rejected by framework policy.")); }
                    return;
                }
                var result = await service.ShowAsync(placement.Id);
                if (ended) return;
                detach();
                if (result.Succeeded || result.Outcome == AdOutcome.ClosedWithoutReward) finished?.Invoke();
                else failed?.Invoke(new Error(result.Error ?? result.Outcome.ToString()));
            }
            catch (Exception exception) { if (!ended) { detach(); failed?.Invoke(new Error(exception.Message)); } }
        }

        public void Hide(string id, bool destroy, Action<Error> completed)
        {
            var service = getService();
            var placement = FindPlacement(id);
            if (service == null || placement?.Format != AdFormat.Banner) { completed?.Invoke(new Error("Banner placement is unavailable: " + id)); return; }
            service.HideBanner(destroy);
            CloseBanners();
            completed?.Invoke(null);
        }
    }
}
#endif
