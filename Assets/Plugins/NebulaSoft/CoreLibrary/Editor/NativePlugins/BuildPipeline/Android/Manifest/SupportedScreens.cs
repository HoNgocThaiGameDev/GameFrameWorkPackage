using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NebulaSoft.CoreLibrary.Editor.NativePlugins.Build.Android
{
    public class SupportedScreens : Element
    {
        protected override string GetName()
        {
            return "compatible-screens";
        }
    }
}