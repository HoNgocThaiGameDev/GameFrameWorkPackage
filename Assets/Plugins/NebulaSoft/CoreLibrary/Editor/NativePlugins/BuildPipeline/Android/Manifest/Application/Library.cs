using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NebulaSoft.CoreLibrary.Editor.NativePlugins.Build.Android
{
    public class Library : Element
    {
        protected override string GetName()
        {
            return "uses-library";
        }
    }
}

