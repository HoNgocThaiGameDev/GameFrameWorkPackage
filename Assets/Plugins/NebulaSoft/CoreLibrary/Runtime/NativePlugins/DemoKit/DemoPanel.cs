using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NebulaSoft.CoreLibrary.NativePlugins.DemoKit
{
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, "VoxelBusters.CoreLibrary.NativePlugins.DemoKit", "VoxelBusters.CoreLibrary.NativePlugins", "DemoPanel")]
    public abstract class DemoPanel : MonoBehaviour
    {
        #region Methods

        public abstract void Rebuild();

        #endregion

    }
}