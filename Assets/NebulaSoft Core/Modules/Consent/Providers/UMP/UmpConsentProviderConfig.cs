using System.Collections.Generic;
using UnityEngine;

namespace NebulaSoft
{
    [CreateAssetMenu(fileName = "UMP Consent Provider", menuName = "NebulaSoft/Consent Providers/Google UMP")]
    public sealed class UmpConsentProviderConfig : ConsentProviderConfig
    {
        [Tooltip("Set TagForUnderAgeOfConsent (TFUA) for users under the age of consent. Consent is not requested when true.")]
        [SerializeField] bool tagForUnderAgeOfConsent;
        [Space]
        [SerializeField] bool debugMode;
        [SerializeField] UMPTaskBehavior.DebugGeography debugGeography;
        [SerializeField] List<string> testDevices = new List<string>();

        public override IConsentProvider CreateProvider()
        {
            if (!UmpConsentProvider.IsAvailable)
            {
                Debug.Log("[Consent]: UMP SDK is missing (MODULE_ADMOB); consent step skipped.");
                return null;
            }
            return new UmpConsentProvider(tagForUnderAgeOfConsent, debugMode, debugGeography, testDevices);
        }
    }
}
