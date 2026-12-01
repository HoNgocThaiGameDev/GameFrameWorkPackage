using UnityEngine;

namespace NebulaSoft
{
    public sealed class MonetizationSDKBehavior : SDKBehavior
    {
        [SerializeField] MonetizationSettings settings;

        // True once startup told this SDK how consent ended (received or unavailable).
        private bool startupHandled;

        public override void Init()
        {
            ConsentData.OnConsentUpdated -= OnConsentUpdated;
            ConsentData.OnConsentUpdated += OnConsentUpdated;
        }

        public override void Shutdown()
        {
            ConsentData.OnConsentUpdated -= OnConsentUpdated;
            startupHandled = false;
            AdsManager.Shutdown();
            IAPManager.Shutdown();
        }

        /// <remarks>Can follow <see cref="OnConsentUnavailable"/> when the player answers the consent
        /// form after the loading timeout. The store is already running then, so only ads start.</remarks>
        public override void OnUserConsentReceived()
        {
            Monetization.Init(settings);

            AdsManager.Init(settings);
            if (!startupHandled) IAPManager.Init(settings);
            startupHandled = true;
        }

        public override void OnConsentUnavailable()
        {
            // Purchases do not depend on advertising consent, so a refused, failed or timed-out
            // consent flow must not block the store. Ads stay off until consent is available.
            Debug.LogWarning("[Monetization]: Consent unavailable; starting IAP without ads.");
            Monetization.Init(settings);
            if (!startupHandled) IAPManager.Init(settings);
            startupHandled = true;
        }

        // The player changed their choice in the privacy options form.
        private void OnConsentUpdated(bool canRequestAds)
        {
            if (!startupHandled || !canRequestAds) return;
            AdsManager.Init(settings);
        }
    }
}
