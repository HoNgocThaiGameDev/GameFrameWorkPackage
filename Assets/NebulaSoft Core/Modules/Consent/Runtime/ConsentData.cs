using System;
using UnityEngine;


namespace NebulaSoft
{
    [StaticUnload]
    public static class ConsentData
    {
        public static bool IsConsentGiven { get; private set; } = false;
        public static NebulaSoft.AuthorizationTrackingStatus ATTStatus { get; private set; } = NebulaSoft.AuthorizationTrackingStatus.NOT_DETERMINED;

        /// <summary>Raised after the player closes the privacy options form. The argument is
        /// whether ads may be requested now.</summary>
        public static event Action<bool> OnConsentUpdated;

        private static IConsentProvider provider;

        /// <summary>Consent provider registered by the startup consent task. Without one, the
        /// Google UMP adapter is used when the UMP SDK is installed.</summary>
        public static IConsentProvider Provider
        {
            get
            {
                if (provider == null && UmpConsentProvider.IsAvailable) provider = new UmpConsentProvider();
                return provider;
            }
        }

        public static void SetProvider(IConsentProvider consentProvider)
        {
            provider = consentProvider;
        }

        public static void SetATTStatus(NebulaSoft.AuthorizationTrackingStatus status)
        {
            ATTStatus = status;
        }

        public static void SetConsentGiven(bool consentGiven)
        {
            IsConsentGiven = consentGiven;
        }

        /// <summary>True when the consent provider requires a privacy options entry point (for
        /// example a "Privacy settings" button in the Settings screen) for this player. Valid after
        /// the startup consent task ran. False when no consent provider is available.</summary>
        public static bool IsPrivacyOptionsRequired => Provider?.IsPrivacyOptionsRequired ?? false;

        /// <summary>Shows the consent provider's privacy options form so the player can change their
        /// choice. <paramref name="onClosed"/> receives true when the form was shown without error.
        /// Without a consent provider it reports false immediately.</summary>
        public static void ShowPrivacyOptions(Action<bool> onClosed = null)
        {
            IConsentProvider current = Provider;
            if (current == null)
            {
                onClosed?.Invoke(false);
                return;
            }

            current.ShowPrivacyOptions(result =>
            {
                bool shown = result != null && !result.HasError;
                if (!shown) Debug.LogWarning("[Consent]: Privacy options form failed: " + (result?.Error ?? "no result"));

                bool canRequestAds = result?.CanRequestAds ?? current.CanRequestAds;
                SetConsentGiven(canRequestAds);
                if (shown) NotifyConsentUpdated(canRequestAds);
                onClosed?.Invoke(shown);
            });
        }

        private static void NotifyConsentUpdated(bool canRequestAds)
        {
            Action<bool> handlers = OnConsentUpdated;
            if (handlers == null) return;
            foreach (Action<bool> handler in handlers.GetInvocationList())
            {
                try { handler(canRequestAds); }
                catch (Exception exception) { Debug.LogException(exception); }
            }
        }

        private static void UnloadStatic()
        {
            IsConsentGiven = false;
            ATTStatus = NebulaSoft.AuthorizationTrackingStatus.NOT_DETERMINED;
            OnConsentUpdated = null;
            provider = null;
        }
    }
}
