#if MODULE_MAX
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using VoxelBusters.CoreLibrary;
using static MaxSdkBase;

namespace VoxelBusters.AdsKit.Adapters
{
    public static class AppLovinUtility
    {
        #region Convert methods

        public static AdPlacementState ConvertToAdPlacementState(MaxSdkBase.ErrorCode code)
        {
            return AdPlacementState.LoadFailed;
        }

        public static AdViewPosition ConvertToMaxBannerPosition(AdPositionPreset value)
        {
            switch (value)
            {
                case AdPositionPreset.BottomCenter:
                    return AdViewPosition.BottomCenter;

                case AdPositionPreset.BottomLeft:
                    return AdViewPosition.BottomLeft;

                case AdPositionPreset.BottomRight:
                    return AdViewPosition.BottomRight;

                case AdPositionPreset.Center:
                    return AdViewPosition.Centered;

                case AdPositionPreset.TopCenter:
                    return AdViewPosition.TopCenter;

                case AdPositionPreset.TopLeft:
                    return AdViewPosition.TopLeft;

                case AdPositionPreset.TopRight:
                    return AdViewPosition.TopRight;

                default:
                    return AdViewPosition.Centered;
            }
        }
        
        public static AdTransaction.PrecisionType ConvertToNativeAdTransactionPrecisionType(string precision)
        {
            switch (precision)
            {
                case "publisher_defined":
                    return AdTransaction.PrecisionType.PublisherProvided;

                case "exact":
                    return AdTransaction.PrecisionType.Precise;

                case "estimated":
                    return AdTransaction.PrecisionType.Estimated;
                
                default:
                    return AdTransaction.PrecisionType.Unknown;
            }
        }

        #endregion
    }
}

#endif
