using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NebulaSoft.Ads;
using UnityEngine;

namespace NebulaSoft
{
    /// <summary>Application lifetime owner. Consent is supplied by the existing SDKInitializer before InitializeAsync.</summary>
    public sealed class AdsModule : MonoBehaviour
    {
        private CancellationTokenSource lifetime;
        private AdsService service;
        private IAdsProvider provider;
        private readonly Dictionary<AdFormat, string> defaultPlacements = new Dictionary<AdFormat, string>();
#if MODULE_ADSKIT
        private FrameworkAdsComponentBridge componentBridge;
#endif
        public IAdsService Service => service;
        public AdsSaveBridge Save { get; private set; }
        public AdsModuleSettings Settings { get; private set; }
        public string ProviderId { get; private set; }
        public string GetDefaultPlacementId(AdFormat format) => defaultPlacements[format];

        public void Configure(AdsModuleSettings settings)
        {
            Settings = settings;
            lifetime = new CancellationTokenSource();
            provider = settings.Provider.CreateProvider();
            ProviderId = provider.Id;
            foreach (AdFormat format in Enum.GetValues(typeof(AdFormat)))
                defaultPlacements[format] = settings.GetDefaultPlacementId(format);
            service = new AdsService(provider, settings.CreateDefinitions(),
                () => Time.realtimeSinceStartupAsDouble, Debug.LogException);
            Save = new AdsSaveBridge(service, () => TimeUtils.GetCurrentUnixTimestamp());
            ConsentData.OnConsentUpdated += ApplyConsentState;
            ApplyConsentState(ConsentData.IsConsentGiven);
#if MODULE_ADSKIT
            componentBridge = VoxelBusters.AdsKit.AdsComponentBridge.Current as FrameworkAdsComponentBridge ?? new FrameworkAdsComponentBridge();
            componentBridge.Configure(settings, () => service, provider as AdsKitProvider);
            VoxelBusters.AdsKit.AdsComponentBridge.Current = componentBridge;
#endif
        }

        public void ApplyConsentState(bool canRequestAds)
        {
            if (service == null) return;
            service.SetConsentAllowed(false);
#if MODULE_ADSKIT
            componentBridge?.CloseBanners();
#endif
#if MODULE_ADSKIT
            if (provider is AdsKitProvider adsKit) adsKit.ApplyConsentState(canRequestAds);
#endif
            service.SetConsentAllowed(canRequestAds);
        }

        public Task<bool> InitializeAsync() => service.InitializeAsync(lifetime.Token);

        private void Update()
        {
            if (service == null) return;
            Save.Tick();
            service.Tick();
            AdsManager.TickCompatibility();
        }

        public void Shutdown()
        {
            if (service == null) return;
            ConsentData.OnConsentUpdated -= ApplyConsentState;
#if MODULE_ADSKIT
            componentBridge?.Dispose();
            componentBridge = null;
#endif
            lifetime.Cancel();
            service.Dispose();
            service = null;
            provider = null;
            lifetime.Dispose();
            lifetime = null;
        }

        private void OnDestroy() => Shutdown();
    }
}
