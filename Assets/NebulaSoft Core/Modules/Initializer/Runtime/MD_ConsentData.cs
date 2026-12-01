using System;
using UnityEngine;

#if MODULE_ADMOB
using GoogleMobileAds.Ump.Api;
#endif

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

        public static void SetATTStatus(NebulaSoft.AuthorizationTrackingStatus status)
        {
            ATTStatus = status;
        }

        public static void SetConsentGiven(bool consentGiven)
        {
            IsConsentGiven = consentGiven;
        }

        /// <summary>True when the consent SDK requires a privacy options entry point (for example a
        /// "Privacy settings" button in the Settings screen) for this player. Valid after the
        /// startup consent task ran. False when the consent SDK is not installed.</summary>
        public static bool IsPrivacyOptionsRequired
        {
            get
            {
#if MODULE_ADMOB
                return ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;
#else
                return false;
#endif
            }
        }

        /// <summary>Shows the consent SDK's privacy options form so the player can change their
        /// choice. <paramref name="onClosed"/> receives true when the form was shown without error.
        /// Without the consent SDK it reports false immediately.</summary>
        public static void ShowPrivacyOptions(Action<bool> onClosed = null)
        {
#if MODULE_ADMOB
            ConsentForm.ShowPrivacyOptionsForm((FormError error) =>
            {
                if (error != null) Debug.LogWarning("[Consent]: Privacy options form failed: " + error.Message);

                bool canRequestAds = ConsentInformation.CanRequestAds();
                SetConsentGiven(canRequestAds);
                if (error == null) NotifyConsentUpdated(canRequestAds);
                onClosed?.Invoke(error == null);
            });
#else
            onClosed?.Invoke(false);
#endif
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
        }
    }
}
