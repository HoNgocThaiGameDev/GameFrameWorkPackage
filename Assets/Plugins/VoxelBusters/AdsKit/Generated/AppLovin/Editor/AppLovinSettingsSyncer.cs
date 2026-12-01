#if MODULE_MAX
using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using VoxelBusters.AdsKit.Editor;
using VoxelBusters.CoreLibrary;

namespace VoxelBusters.AdsKit.Adapters.Editor
{
    public class AppLovinSettingsSyncer : AdNetworkSettingsSyncer
    {

        protected override string GetNetworkId() => AdNetworkServiceId.kAppLovin;
        
        protected override void Sync(string apiKey, string apiSecret)
        {
            if(!string.IsNullOrEmpty(apiKey))
            {
                DebugLogger.Log("Updating sdk key of Applovin to use from AdsKitSettings.");
                AppLovinSettings.Instance.SdkKey = apiKey;
                EditorUtility.SetDirty(AppLovinSettings.Instance);
                AssetDatabase.SaveAssets();
            }
        }
    }
}


#endif
