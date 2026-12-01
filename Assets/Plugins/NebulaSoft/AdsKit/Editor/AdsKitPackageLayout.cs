namespace NebulaSoft.AdsKit.Editor
{
    internal static class AdsKitPackageLayout
    {
        public static string ExtrasPath => "Assets/Plugins/NebulaSoft/AdsKit/Essentials";

        public static string EditorExtrasPath => $"{ExtrasPath}/Editor";

        public static string IosPluginPath => $"{ExtrasPath}/Plugins/iOS";
        public static string AndroidPluginPath => $"Assets/Plugins/NebulaSoft/AdsKit/Plugins/Android";
        public static string AndroidProjectRootNamespace => "com.nebulasoft.adskit";
        public static string AndroidProjectFolderName => $"{AndroidProjectRootNamespace}.androidlib";
        public static string AndroidProjectPath => $"{AndroidPluginPath}/{AndroidProjectFolderName}";
    }
}