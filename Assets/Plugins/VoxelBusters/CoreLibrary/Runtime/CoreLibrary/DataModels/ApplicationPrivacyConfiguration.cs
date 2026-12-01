using UnityEngine;
using System.Collections;

namespace VoxelBusters.CoreLibrary
{
    public class ApplicationPrivacyConfiguration
    {
        #region Properties

        public ConsentStatus UsageConsent { get; private set; } //GDPR

        // NebulaSoft: permission to request an ad is distinct from permission to personalize it.
        public bool CanRequestAds { get; private set; }

        public bool UsesExternalCmp { get; private set; }
        public bool? IsUnderAgeOfConsent { get; private set; }

        public bool? IsAgeRestrictedUser { get; private set; } //COPPA  (Directed to children)

        public ContentRating? PreferredContentRating { get; private set; } 

        public bool? DoNotSell { get; set; } //U.S. State Privacy Laws

        public string Version { get; private set; }

        #endregion

        #region Constructors

        public ApplicationPrivacyConfiguration(ConsentStatus usageConsent,
                                               bool? isAgeRestrictedUser = null,
                                               ContentRating? preferredContentRating = null,
                                               bool? doNotSell = null,
                                               string version = null,
                                               bool? canRequestAds = null,
                                               bool usesExternalCmp = false,
                                               bool? underAgeOfConsent = null)
        {
            // Set properties
            UsageConsent            = usageConsent;
            IsAgeRestrictedUser     = isAgeRestrictedUser;
            PreferredContentRating  = preferredContentRating;
            DoNotSell               = doNotSell;
            Version                 = version;
            CanRequestAds           = canRequestAds ?? usageConsent == ConsentStatus.Authorized;
            UsesExternalCmp         = usesExternalCmp;
            IsUnderAgeOfConsent     = underAgeOfConsent ?? isAgeRestrictedUser;
        }

        #endregion

        #region Public methods

        public bool? IsCoppaApplicable()
        {
            if (IsAgeRestrictedUser == null) return null;

            // A GDPR decision does not determine whether the player is a child.
            return IsAgeRestrictedUser.Value;
        }

        #endregion

    }
}
