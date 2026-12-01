#if MODULE_ADSKIT
using VoxelBusters.AdsKit;
using VoxelBusters.CoreLibrary;

namespace NebulaSoft
{
    /// <summary>Consumes the startup CMP result; never requests consent or displays another form.</summary>
    public sealed class FrameworkConsentFormProvider : IConsentFormProvider
    {
        public int Priority => 1024;
        public bool? IsAgeRestrictedUser { get; set; }

        public ApplicationPrivacyConfiguration CreateConfiguration()
        {
            bool allowed = ConsentData.IsConsentGiven && ConsentData.Provider?.CanRequestAds == true;
            return new ApplicationPrivacyConfiguration(
                usageConsent: VoxelBusters.CoreLibrary.ConsentStatus.NotDetermined,
                isAgeRestrictedUser: IsAgeRestrictedUser,
                canRequestAds: allowed,
                usesExternalCmp: true,
                underAgeOfConsent: ConsentData.Provider is UmpConsentProvider ump ? ump.TagForUnderAgeOfConsent : (bool?)null);
        }

        public void ShowConsentForm(bool forceShow = false, CompletionCallback<ApplicationPrivacyConfiguration> callback = null)
        {
            var configuration = CreateConfiguration();
            callback?.Invoke(configuration, configuration.CanRequestAds ? null : new Error("Startup CMP does not permit ad requests."));
        }

        public void ResetConsentInformation() { }
    }
}
#endif
