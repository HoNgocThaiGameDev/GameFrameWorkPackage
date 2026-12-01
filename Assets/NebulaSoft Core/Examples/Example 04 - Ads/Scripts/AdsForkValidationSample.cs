using System;
using System.Collections.Generic;
using System.Threading;
using NebulaSoft.Ads;
using UnityEngine;

namespace NebulaSoft.Examples
{
    /// <summary>Standalone manual QA scene. No Ads is an in-memory switch here, not a purchase.</summary>
    public sealed class AdsForkValidationSample : MonoBehaviour
    {
        [SerializeField] private AdsModuleSettings settings;
        private AdsService service;
        private IAdsProvider provider;
        private IConsentProvider previousConsent;
        private bool previousConsentGiven;
        private readonly List<string> events = new List<string>();
        private CancellationTokenSource lifetime;
        private string status = "Waiting for startup consent";
#if MODULE_ADSKIT
        private FrameworkAdsComponentBridge components;
#endif

        private void Start()
        {
            if (settings == null) { status = "Assign the validation Ads Module Settings asset."; return; }
            var errors = settings.ValidateSettings();
            if (errors.Count > 0) { status = string.Join("\n", errors); return; }
            lifetime = new CancellationTokenSource();
            previousConsent = ConsentData.Provider;
            previousConsentGiven = ConsentData.IsConsentGiven;
            var consent = new UmpConsentProvider();
            ConsentData.SetProvider(consent);
            ConsentData.SetConsentGiven(false);
            provider = settings.Provider.CreateProvider();
            service = new AdsService(provider, settings.CreateDefinitions(), () => Time.realtimeSinceStartupAsDouble, Debug.LogException);
            service.AdEvent += value =>
            {
                events.Add(value.PlacementId + " / " + value.ProviderId + " / " + value.Kind);
                if (events.Count > 12) events.RemoveAt(0);
            };
            ConsentData.OnConsentUpdated += OnConsentUpdated;
#if MODULE_ADSKIT
            components = new FrameworkAdsComponentBridge();
            components.Configure(settings, () => service, provider as AdsKitProvider);
            VoxelBusters.AdsKit.AdsComponentBridge.Current = components;
#endif
            consent.RequestConsent(result =>
            {
                if (!this || lifetime.IsCancellationRequested) return;
                ConsentData.SetConsentGiven(result.CanRequestAds);
                OnConsentUpdated(result.CanRequestAds);
            });
        }

        private async void OnConsentUpdated(bool allowed)
        {
            if (service == null) return;
            service.SetConsentAllowed(false);
#if MODULE_ADSKIT
            components?.CloseBanners();
            if (provider is AdsKitProvider kit) kit.ApplyConsentState(allowed);
#endif
            service.SetConsentAllowed(allowed);
            if (!allowed) { status = "CMP does not permit ad requests."; return; }
            bool ready = await service.InitializeAsync(lifetime.Token);
            if (this) status = ready ? "Ready — all three validation placements enabled" : "Initialization failed";
        }

        private void Update() => service?.Tick();

        private async void Show(string placement)
        {
            var result = await service.ShowAsync(placement);
            if (this) status = placement + ": " + result.Outcome;
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(20, 50, Mathf.Min(Screen.width - 40, 700), Screen.height - 100), GUI.skin.box);
            GUILayout.Label("NebulaSoft Ads — validation sample (test mode)");
            GUILayout.Label(status);
            if (service != null && settings != null)
            {
                GUILayout.Label("Status: " + service.Status + " · Fullscreen busy: " + service.IsFullscreenBusy);
                if (GUILayout.Button("Load all placements")) foreach (var placement in settings.CreateDefinitions()) service.Load(placement.Id);
                if (GUILayout.Button("Show banner")) service.ShowBanner(settings.GetDefaultPlacementId(AdFormat.Banner));
                if (GUILayout.Button("Hide / destroy banner")) service.HideBanner(true);
                if (GUILayout.Button("Show interstitial")) Show(settings.GetDefaultPlacementId(AdFormat.Interstitial));
                if (GUILayout.Button("Show rewarded")) Show(settings.GetDefaultPlacementId(AdFormat.Rewarded));
                bool noAds = GUILayout.Toggle(service.ForcedAdsDisabled, "No Ads (in-memory QA switch)");
                service.SetForcedAdsDisabled(noAds);
                if (ConsentData.IsPrivacyOptionsRequired && GUILayout.Button("Privacy options")) ConsentData.ShowPrivacyOptions();
                GUILayout.Label("Measured banner: " + service.Banner.Width + " x " + service.Banner.Height + " display pixels");
                foreach (var entry in events) GUILayout.Label(entry);
            }
            GUILayout.EndArea();
        }

        private void OnDestroy()
        {
            ConsentData.OnConsentUpdated -= OnConsentUpdated;
#if MODULE_ADSKIT
            components?.Dispose();
            if (VoxelBusters.AdsKit.AdsComponentBridge.Current == components)
                VoxelBusters.AdsKit.AdsComponentBridge.Current = null;
#endif
            lifetime?.Cancel();
            service?.Dispose();
            lifetime?.Dispose();
            if (lifetime != null) { ConsentData.SetProvider(previousConsent); ConsentData.SetConsentGiven(previousConsentGiven); }
        }
    }
}
