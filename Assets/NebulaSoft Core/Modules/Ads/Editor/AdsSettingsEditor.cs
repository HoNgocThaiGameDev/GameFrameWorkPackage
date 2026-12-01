using UnityEngine;
using UnityEditor;

namespace NebulaSoft
{
    [CustomEditor(typeof(AdsSettings))]
    public class AdsSettingsEditor : CustomInspector
    {
#if MODULE_ADSKIT
        private readonly Ads.EditorTools.AdsKitInspectorView adsKitView = new Ads.EditorTools.AdsKitInspectorView();
        private bool integration;
        private void OnDestroy() => adsKitView.Dispose();
#endif
        private readonly EditorAdsContainer[] adsContainers = new EditorAdsContainer[]
        {
            new EditorDummyContainer("Dummy", "dummyContainer"),
        };

        protected override void OnEnable()
        {
            base.OnEnable();

            for (int i = 0; i < adsContainers.Length; i++)
            {
                adsContainers[i].Init(serializedObject);
            }

            serializedObject.ApplyModifiedProperties();
        }

        public override void OnInspectorGUI()
        {
#if MODULE_ADSKIT
            var module = serializedObject.FindProperty("moduleSettings").objectReferenceValue as Ads.AdsModuleSettings;
            if (module != null && module.Provider is AdsKitProviderConfig)
            {
                adsKitView.Draw();
                integration = EditorGUILayout.Foldout(integration, "Framework integration", true);
                if (!integration) return;
            }
#endif
            if (serializedObject.FindProperty("moduleSettings").objectReferenceValue != null)
            {
                serializedObject.Update();
                EditorGUILayout.PropertyField(serializedObject.FindProperty("moduleSettings"));
                EditorGUILayout.HelpBox("Provider integration and gameplay presentation settings. Configure Ads Kit networks and placements in Window > Voxel Busters > Ads Kit > Open Settings.", MessageType.Info);
                EditorGUILayout.PropertyField(serializedObject.FindProperty("noAdsRewardSprite"));
#if MODULE_ADSKIT
                if (module == null || !(module.Provider is AdsKitProviderConfig))
#endif
                    EditorGUILayout.PropertyField(serializedObject.FindProperty("loadAdsOnStart"));
                EditorGUILayout.PropertyField(serializedObject.FindProperty("interstitialFirstStartDelay"));
                EditorGUILayout.PropertyField(serializedObject.FindProperty("interstitialStartDelay"));
                EditorGUILayout.PropertyField(serializedObject.FindProperty("interstitialShowingDelay"));
                EditorGUILayout.PropertyField(serializedObject.FindProperty("loadingAdDuration"));
                EditorGUILayout.PropertyField(serializedObject.FindProperty("loadingMessage"));
                serializedObject.ApplyModifiedProperties();
                return;
            }
            base.OnInspectorGUI();

            serializedObject.Update();

            GUILayout.Space(8);

            for (int i = 0; i < adsContainers.Length; i++)
            {
                adsContainers[i].DrawContainer();
            }

            serializedObject.ApplyModifiedProperties();
        }
    }
}
