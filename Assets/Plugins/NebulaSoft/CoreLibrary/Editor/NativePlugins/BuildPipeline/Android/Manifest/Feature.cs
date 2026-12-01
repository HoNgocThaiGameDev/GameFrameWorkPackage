using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NebulaSoft.CoreLibrary.Editor.NativePlugins.Build.Android
{
    public class Feature : Element
    {
        protected override string GetName()
        {
            return "uses-feature";
        }
    }
}
