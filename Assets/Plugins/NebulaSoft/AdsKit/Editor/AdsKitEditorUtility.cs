using System.IO;
using UnityEditor;
using UnityEngine;

namespace NebulaSoft.AdsKit.Editor
{
    public static class AdsKitEditorUtility
    {
        public static void OpenTutorialsPage() => Reveal("docs/ads-fork.md");
        public static void OpenSupportPage() => Reveal("CHANGELOG.md");
        public static void OpenProductPage() => Reveal("THIRD_PARTY_NOTICES.md");
        public static void OpenSubscribePage() => Reveal("docs/ads-module.md");

        private static void Reveal(string relativePath)
        {
            var root = Path.GetDirectoryName(Application.dataPath);
            EditorUtility.RevealInFinder(Path.Combine(root, relativePath));
        }
    }
}
