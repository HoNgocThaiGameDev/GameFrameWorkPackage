using System;
using VoxelBusters.CoreLibrary;

namespace VoxelBusters.AdsKit
{
    /// <summary>The host installs this port so no-code actions use its policies and fullscreen lock.</summary>
    public interface IAdsComponentBridge
    {
        void Initialise(Action<Error> completed);
        void Load(string placement, Action<Error> completed, AdContentOptions options = null);
        void Show(string placement, Action started, Action clicked, Action<AdReward> rewarded, Action finished, Action<Error> failed);
        void Hide(string placement, bool destroy, Action<Error> completed);
    }

    public static class AdsComponentBridge
    {
        public static IAdsComponentBridge Current { get; set; }
    }
}
