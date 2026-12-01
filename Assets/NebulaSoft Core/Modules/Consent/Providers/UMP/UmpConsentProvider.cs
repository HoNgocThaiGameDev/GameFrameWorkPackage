using System;
using System.Collections.Generic;
using UnityEngine;

#if MODULE_ADMOB
using GoogleMobileAds.Ump.Api;
#endif

namespace NebulaSoft
{
    /// <summary>
    /// Google User Messaging Platform (UMP) adapter. Lives in the main assembly because the UMP
    /// plugin ships as precompiled DLLs; without <c>MODULE_ADMOB</c> it reports that UMP is missing.
    /// </summary>
    public sealed class UmpConsentProvider : IConsentProvider
    {
        private readonly bool tagForUnderAgeOfConsent;
        private readonly bool debugMode;
        private readonly UMPTaskBehavior.DebugGeography debugGeography;
        private readonly List<string> testDevices;

        public UmpConsentProvider(bool tagForUnderAgeOfConsent = false, bool debugMode = false,
            UMPTaskBehavior.DebugGeography debugGeography = UMPTaskBehavior.DebugGeography.Disabled, List<string> testDevices = null)
        {
            this.tagForUnderAgeOfConsent = tagForUnderAgeOfConsent;
            this.debugMode = debugMode;
            this.debugGeography = debugGeography;
            this.testDevices = testDevices ?? new List<string>();
        }

        public string Id => "ump";
        public bool TagForUnderAgeOfConsent => tagForUnderAgeOfConsent;

        /// <summary>True when the UMP SDK is compiled in (<c>MODULE_ADMOB</c>).</summary>
        public static bool IsAvailable
        {
            get
            {
#if MODULE_ADMOB
                return true;
#else
                return false;
#endif
            }
        }

        public bool CanRequestAds
        {
            get
            {
#if MODULE_ADMOB
                return ConsentInformation.CanRequestAds();
#else
                return false;
#endif
            }
        }

        public bool IsPrivacyOptionsRequired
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

        public void RequestConsent(Action<ConsentResult> completed)
        {
#if MODULE_ADMOB
            ConsentInformation.Update(GetRequestParameters(), (FormError updateError) =>
            {
                if (updateError != null)
                {
                    // UMP keeps consent from the previous session. If it is still valid, Google
                    // allows ad requests despite this launch's refresh failure.
                    completed?.Invoke(new ConsentResult(ConsentInformation.CanRequestAds(), CurrentStatus(), updateError.Message));
                    return;
                }

                ConsentForm.LoadAndShowConsentFormIfRequired((FormError showError) =>
                {
                    if (showError != null)
                    {
                        completed?.Invoke(new ConsentResult(ConsentInformation.CanRequestAds(), CurrentStatus(), showError.Message));
                        return;
                    }

                    completed?.Invoke(new ConsentResult(ConsentInformation.CanRequestAds(), CurrentStatus()));
                });

#if UNITY_EDITOR
                // Workaround for the AdMob UMP editor canvas sorting order.
                GameObject canvasObject = GameObject.Find("ConsentForm(Clone)");
                if (canvasObject != null)
                {
                    Canvas canvas = canvasObject.GetComponent<Canvas>();
                    if (canvas != null) canvas.sortingOrder = 9999;
                }
#endif
            });
#else
            completed?.Invoke(new ConsentResult(false, ConsentStatus.Unknown, "UMP SDK is not installed (MODULE_ADMOB)."));
#endif
        }

        public void ShowPrivacyOptions(Action<ConsentResult> closed)
        {
#if MODULE_ADMOB
            ConsentForm.ShowPrivacyOptionsForm((FormError error) =>
                closed?.Invoke(new ConsentResult(ConsentInformation.CanRequestAds(), CurrentStatus(), error?.Message)));
#else
            closed?.Invoke(new ConsentResult(false, ConsentStatus.Unknown, "UMP SDK is not installed (MODULE_ADMOB)."));
#endif
        }

#if MODULE_ADMOB
        private static ConsentStatus CurrentStatus()
        {
            // Mapped by name so the framework enum does not depend on UMP's numeric values.
            return Enum.TryParse(ConsentInformation.ConsentStatus.ToString(), out ConsentStatus status) ? status : ConsentStatus.Unknown;
        }

        private ConsentRequestParameters GetRequestParameters()
        {
            var requestParameters = new ConsentRequestParameters
            {
                TagForUnderAgeOfConsent = tagForUnderAgeOfConsent
            };

            if (debugMode)
            {
                requestParameters.ConsentDebugSettings = new ConsentDebugSettings()
                {
                    DebugGeography = (GoogleMobileAds.Ump.Api.DebugGeography)debugGeography,
                    TestDeviceHashedIds = testDevices
                };
            }

            return requestParameters;
        }
#endif
    }
}
