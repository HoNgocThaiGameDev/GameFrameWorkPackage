using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NebulaSoft.AdsKit
{
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, "VoxelBusters.AdsKit", "VoxelBusters.AdsKit", "AdContentOptionsAsset")]
    public abstract class AdContentOptionsAsset : ScriptableObject
    {
        #region Abstract methods

        public abstract AdContentOptions GetRawData();

        #endregion
    }
}