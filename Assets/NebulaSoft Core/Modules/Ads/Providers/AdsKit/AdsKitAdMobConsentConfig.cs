#if MODULE_ADSKIT
using System;
using UnityEngine;
using VoxelBusters.AdsKit;

namespace NebulaSoft
{
    [Define("MODULE_ADMOB", "GoogleMobileAds.Api.MobileAds", "GoogleMobileAds.Unity.dll")]
    [CreateAssetMenu(menuName = "NebulaSoft/Ads/Providers/Ads Kit AdMob Consent")]
    public sealed class AdsKitAdMobConsentConfig : AdsKitConsentProviderConfig
    {
        [SerializeField] bool ageRestricted;
        public override IConsentFormProvider CreateProvider()
        {
            return new FrameworkConsentFormProvider { IsAgeRestrictedUser = ageRestricted };
        }
    }
}
#endif
