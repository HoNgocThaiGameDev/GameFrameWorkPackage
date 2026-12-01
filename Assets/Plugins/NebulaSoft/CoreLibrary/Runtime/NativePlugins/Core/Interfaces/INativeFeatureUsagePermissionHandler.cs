using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using NebulaSoft.CoreLibrary;

namespace NebulaSoft.CoreLibrary.NativePlugins
{
    public interface INativeFeatureUsagePermissionHandler
    {
        void ShowPrepermissionDialog(string permissionType, Callback onAllowCallback, Callback onDenyCallback);
    }
}