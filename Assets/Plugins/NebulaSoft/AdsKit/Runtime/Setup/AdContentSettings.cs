using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NebulaSoft.AdsKit
{
    [System.Serializable]
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, "VoxelBusters.AdsKit", "VoxelBusters.AdsKit", "AdContentSettings")]
    public class AdContentSettings
    {
        #region Fields

        [SerializeField]
        private     BannerAdOptionsAsset   m_banner;

        #endregion

        #region Properties

        public BannerAdOptions Banner => m_banner;

        #endregion

        #region Constructors

        public AdContentSettings(BannerAdOptionsAsset banner = null)
        {
            // Set properties
            m_banner  = banner;
        }

        #endregion
    }
}