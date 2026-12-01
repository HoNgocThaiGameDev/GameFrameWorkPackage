using System;
using System.Collections.Generic;
using System.Linq;
using NebulaSoft.Ads;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace NebulaSoft.Ads.EditorTools
{
    public sealed class AdsForkDiagnostics : EditorWindow
    {
        private AdsModuleSettings settings;
        private Vector2 scroll;

        [MenuItem("Window/NebulaSoft/Ads/Diagnostics")]
        private static void Open() => GetWindow<AdsForkDiagnostics>("NebulaSoft Ads");

        private void OnGUI()
        {
            EditorGUILayout.LabelField("NebulaSoft Ads — based on AdsKit", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Fork 2.3.0-nebulasoft.1 · MIT attribution retained");
            EditorGUILayout.LabelField("SDK baseline: GMA 11.0.0 / MAX 8.6.2 / LevelPlay 9.3.0");
            EditorGUILayout.LabelField("Target", EditorUserBuildSettings.activeBuildTarget.ToString());
            settings = (AdsModuleSettings)EditorGUILayout.ObjectField("Module Settings", settings, typeof(AdsModuleSettings), false);
            if (settings == null)
                EditorGUILayout.HelpBox("Select the Ads Module Settings used by Project Init Settings. SDK keys and ad-unit values are not printed here.", MessageType.Info);
            else
            {
                scroll = EditorGUILayout.BeginScrollView(scroll);
                var errors = settings.ValidateSettings();
                if (errors.Count == 0) EditorGUILayout.HelpBox("Configuration validation passed. Native delivery and geometry still require device checks.", MessageType.Info);
                foreach (var error in errors) EditorGUILayout.HelpBox(error, MessageType.Error);
                if (settings.Catalog != null)
                    foreach (var placement in settings.Catalog.Placements)
                        if (placement != null)
                            EditorGUILayout.LabelField(placement.Id, placement.Format + " · " + (placement.IsEnabled ? "Enabled" : "Disabled") +
                                " · " + (AdsManager.Service?.GetState(placement.Id).ToString() ?? "Not running"));
                EditorGUILayout.EndScrollView();
            }
#if MODULE_ADSKIT
            if (GUILayout.Button("Select SDK settings")) Selection.activeObject = VoxelBusters.AdsKit.AdsKitSettings.Instance;
            if (Application.isPlaying && VoxelBusters.AdsKit.AdsManager.IsInitialised)
            {
                if (GUILayout.Button("AdMob Inspector")) VoxelBusters.AdsKit.AdsManager.AdMob?.LaunchAdDebugger();
                if (GUILayout.Button("MAX Mediation Debugger")) VoxelBusters.AdsKit.AdsManager.AppLovin?.LaunchAdDebugger();
                if (GUILayout.Button("LevelPlay Test Suite")) VoxelBusters.AdsKit.AdsManager.LevelPlay?.LaunchAdDebugger();
            }
#endif
        }
    }

    public sealed class AdsForkBuildValidation : IPreprocessBuildWithReport
    {
        public int callbackOrder => -1000;
        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.Android && report.summary.platform != BuildTarget.iOS) return;
            foreach (var guid in AssetDatabase.FindAssets("t:ProjectInitSettings"))
            {
                var init = AssetDatabase.LoadAssetAtPath<ProjectInitSettings>(AssetDatabase.GUIDToAssetPath(guid));
                foreach (var module in init.Modules ?? Array.Empty<InitModule>())
                {
                    if (!(module is AdsInitModule ads) || ads.Settings == null || !ads.Settings.IsEnabled) continue;
                    var errors = ads.Settings.ValidateSettings();
                    if (errors.Count > 0) throw new BuildFailedException("Ads configuration is invalid:\n" + string.Join("\n", errors));
#if MODULE_ADSKIT
                    if (ads.Settings.Provider is AdsKitProviderConfig && !System.IO.File.Exists("Assets/LevelPlay/Editor/IronSourceSDKDependencies.xml"))
                    {
                        bool levelPlayEnabled = VoxelBusters.AdsKit.AdsKitSettings.Instance.NetworkSettingsArray.Any(n => n.IsEnabled && n.NetworkId == "LevelPlay");
                        if (levelPlayEnabled) throw new BuildFailedException("LevelPlay is enabled but its pinned native SDK dependencies are missing. Restore IronSourceSDKDependencies.xml.");
                    }
#if MODULE_MAX
                    if (ads.Settings.Provider is AdsKitProviderConfig && AppLovinMax.Scripts.IntegrationManager.Editor.AppLovinInternalSettings.Instance.ConsentFlowEnabled)
                        throw new BuildFailedException("Disable MAX Terms and Privacy Policy Flow: framework UMP owns startup consent.");
#endif
                    if (ads.Settings.Provider is AdsKitProviderConfig && !report.summary.options.HasFlag(BuildOptions.Development) &&
                        VoxelBusters.AdsKit.AdsKitSettings.Instance.ForceTestMode)
                        throw new BuildFailedException("Release ads build still uses Force Test Mode. Configure this game's app/ad-unit IDs before release.");
#endif
                }
            }
        }
    }
}
