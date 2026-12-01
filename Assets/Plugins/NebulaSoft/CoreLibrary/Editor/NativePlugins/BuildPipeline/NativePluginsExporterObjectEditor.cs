using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using NebulaSoft.CoreLibrary.Editor;

namespace NebulaSoft.CoreLibrary.Editor.NativePlugins.Build
{
    [CustomEditor(typeof(NativePluginsExporterObject))]
    public class NativePluginsExporterObjectEditor : CustomInspector
    { }
}