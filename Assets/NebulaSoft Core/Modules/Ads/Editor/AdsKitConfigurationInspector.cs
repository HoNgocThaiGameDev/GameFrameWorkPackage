#if MODULE_ADSKIT
using System;
using NebulaSoft.Ads;
using UnityEditor;
using VoxelBusters.AdsKit.Editor;

namespace NebulaSoft.Ads.EditorTools
{
    // Reuse the upstream inspector; do not maintain a second copy of its controls.
    internal sealed class AdsKitInspectorView : IDisposable
    {
        private UnityEditor.Editor inspector;

        public void Draw()
        {
            UnityEditor.Editor.CreateCachedEditor(AdsKitSettingsEditorUtility.DefaultSettings,
                typeof(AdsKitSettingsInspector), ref inspector);
            inspector.OnInspectorGUI();
        }

        public void Dispose()
        {
            if (inspector != null) UnityEngine.Object.DestroyImmediate(inspector);
            inspector = null;
        }

        [MenuItem("Window/NebulaSoft/Ads/Open Settings")]
        private static void OpenSettings() => AdsKitSettingsEditorUtility.OpenInProjectSettings();
    }

    [CustomEditor(typeof(AdsModuleSettings))]
    internal sealed class AdsModuleSettingsInspector : UnityEditor.Editor
    {
        private readonly AdsKitInspectorView view = new AdsKitInspectorView();
        private bool integration;
        private void OnDisable() => view.Dispose();

        public override void OnInspectorGUI()
        {
            if (((AdsModuleSettings)target).Provider is AdsKitProviderConfig)
            {
                view.Draw();
                integration = EditorGUILayout.Foldout(integration, "Framework integration", true);
                if (!integration) return;
            }
            DrawDefaultInspector();
        }
    }

    [CustomEditor(typeof(AdsKitProviderConfig))]
    internal sealed class AdsKitProviderConfigInspector : UnityEditor.Editor
    {
        private readonly AdsKitInspectorView view = new AdsKitInspectorView();
        private bool compatibility;
        private void OnDisable() => view.Dispose();

        public override void OnInspectorGUI()
        {
            view.Draw();
            compatibility = EditorGUILayout.Foldout(compatibility, "Legacy gameplay aliases", true);
            if (compatibility) DrawDefaultInspector();
        }
    }
}
#endif
