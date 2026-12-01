using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NebulaSoft.CoreLibrary.Editor.NativePlugins
{
    public static class NativePluginsPackageLayout
    {
        public static string ExtrasPath { get { return "Assets/Plugins/NebulaSoft/CoreLibrary"; } }

        public static string IosPluginPath { get { return ExtrasPath + "/Plugins/iOS"; } }
    }
}