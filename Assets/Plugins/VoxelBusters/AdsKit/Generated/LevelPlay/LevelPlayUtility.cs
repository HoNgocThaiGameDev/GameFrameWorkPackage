#if MODULE_LEVELPLAY

using Unity.Services.LevelPlay;
using UnityEngine;
using VoxelBusters.CoreLibrary;
namespace VoxelBusters.AdsKit.Adapters
{
    public static class LevelPlayUtility
    {
        #region Static methods
        
        public static LevelPlayAdSize ConvertToNativeAdSize(AdSize size)
        {
            int widthToRequest = size.Width <= 0 ? -1 : size.Width;

            LevelPlayAdSize requiredAdSize;

            switch (size.Type)
            {
                case AdSize.AdSizeType.AnchoredAdaptive:
                    requiredAdSize = LevelPlayAdSize.CreateAdaptiveAdSize(widthToRequest);
                    break;

                case AdSize.AdSizeType.Fixed:
                default:
                    if (size.Equals(AdSize.Banner()))
                    {
                        return LevelPlayAdSize.BANNER;
                    }
                    else if (size.Equals(AdSize.LargeBanner()))
                    {
                        return LevelPlayAdSize.LARGE;
                    }
                    else if (size.Equals(AdSize.MediumRectangle()))
                    {
                        return LevelPlayAdSize.MEDIUM_RECTANGLE;
                    }
                    else if (size.Equals(AdSize.Leaderboard()))
                    {
                        return LevelPlayAdSize.LEADERBOARD;
                    }
                    else
                    {
                        requiredAdSize = LevelPlayAdSize.CreateCustomBannerSize(size.Width, size.Height);
                    }
                    break;

            }
            
            return requiredAdSize;
        }

        public static LevelPlayBannerPosition ConvertToNativePosition(AdPosition position)
        {
            if (position?.Absolute.HasValue == true) return new LevelPlayBannerPosition(position.Absolute.Value);
            switch (position?.Preset ?? AdPositionPreset.BottomCenter)
            {
                case AdPositionPreset.BottomLeft: return LevelPlayBannerPosition.BottomLeft;
                case AdPositionPreset.BottomRight: return LevelPlayBannerPosition.BottomRight;
                case AdPositionPreset.TopLeft: return LevelPlayBannerPosition.TopLeft;
                case AdPositionPreset.TopCenter: return LevelPlayBannerPosition.TopCenter;
                case AdPositionPreset.TopRight: return LevelPlayBannerPosition.TopRight;
                case AdPositionPreset.Center: return LevelPlayBannerPosition.Center;
                default: return LevelPlayBannerPosition.BottomCenter;
            }
        }

        #endregion
    }
}
#endif
