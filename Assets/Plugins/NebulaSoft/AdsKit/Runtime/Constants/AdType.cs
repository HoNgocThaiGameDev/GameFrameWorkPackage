using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using NebulaSoft.CoreLibrary;

namespace NebulaSoft.AdsKit
{
    [IncludeInDocs]
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, "VoxelBusters.AdsKit", "VoxelBusters.AdsKit", "AdType")]
    public enum AdType
    {
        Banner = 1,

        Interstitial,

        Video,

        RewardedVideo,
        
        RewardedInterstitial,

        //AugmentedReality,

        //Playable,

        //IapPromo,
    }
}