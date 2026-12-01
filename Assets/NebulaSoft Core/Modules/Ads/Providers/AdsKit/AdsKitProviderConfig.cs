using System;
using System.Collections.Generic;
using NebulaSoft.Ads;
using UnityEngine;

namespace NebulaSoft
{
    [Define("MODULE_ADSKIT", "VoxelBusters.AdsKit.AdsManager", "Assets/Plugins/VoxelBusters/AdsKit")]
    [Define("MODULE_MAX", "MaxSdk", "Assets/MaxSdk")]
    [Define("MODULE_LEVELPLAY", "Unity.Services.LevelPlay.LevelPlay", "Packages/com.unity.services.levelplay")]
    [CreateAssetMenu(menuName = "NebulaSoft/Ads/Providers/Ads Kit")]
    public sealed class AdsKitProviderConfig : AdsProviderConfig
    {
        [Serializable]
        public sealed class PlacementMapping
        {
            [SerializeField] AdPlacement placement;
            [SerializeField] string sdkPlacement;
            public AdPlacement Placement => placement;
            public string SdkPlacement => sdkPlacement;
        }

        [SerializeField] PlacementMapping[] mappings = Array.Empty<PlacementMapping>();
#if MODULE_ADSKIT
        [SerializeField] AdsKitConsentProviderConfig consentProvider;
#endif
        public IReadOnlyList<PlacementMapping> Mappings => mappings;
        public override bool RequiresCatalog => false;

        public override AdPlacementDefinition[] CreateDefinitions(AdsCatalog catalog)
        {
#if MODULE_ADSKIT
            var result = new List<AdPlacementDefinition>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var settings = VoxelBusters.AdsKit.AdsKitSettings.Instance;
            foreach (var meta in settings.PlacementMetaArray)
            {
                if (string.IsNullOrWhiteSpace(meta.Name) || !ids.Add(meta.Name)) continue;
                result.Add(new AdPlacementDefinition(meta.Name, AdsKitProvider.GetFormat(meta.AdType), settings.IsEnabled, meta.AutoLoad));
            }
            // Existing gameplay IDs remain aliases. Ads Kit owns format and Auto Load.
            foreach (var mapping in mappings ?? Array.Empty<PlacementMapping>())
            {
                if (mapping?.Placement == null || string.IsNullOrWhiteSpace(mapping.Placement.Id)) continue;
                var meta = Array.Find(settings.PlacementMetaArray, item => item.Name == mapping.SdkPlacement);
                if (meta == null || !ids.Add(mapping.Placement.Id)) continue;
                result.Add(new AdPlacementDefinition(mapping.Placement.Id, AdsKitProvider.GetFormat(meta.AdType),
                    settings.IsEnabled, meta.AutoLoad, mapping.Placement.ToDefinition().CooldownSeconds));
            }
            return result.ToArray();
#else
            return Array.Empty<AdPlacementDefinition>();
#endif
        }

        public override IAdsProvider CreateProvider()
        {
#if MODULE_ADSKIT
            return new AdsKitProvider(mappings, consentProvider);
#else
            throw new InvalidOperationException("Ads Kit is not installed. Select Dummy for editor testing, or install the SDK separately.");
#endif
        }

        public override IEnumerable<string> ValidateProvider(AdsCatalog catalog)
        {
#if MODULE_ADSKIT
            var sdkSettings = VoxelBusters.AdsKit.AdsKitSettings.Instance;
            if (sdkSettings == null) yield return "Ads Kit settings are missing.";
            else if (!sdkSettings.IsEnabled) yield break;
            else
            {
                if (sdkSettings.AutoInitOnStart) yield return "Turn off Ads Kit Auto Init On Start; AdsModule owns initialization after consent.";
                if (sdkSettings.LoadTimeoutSeconds <= 0) yield return "Ads load timeout must be positive.";
                var names = new HashSet<string>(StringComparer.Ordinal);
                foreach (var meta in sdkSettings.PlacementMetaArray)
                {
                    if (string.IsNullOrWhiteSpace(meta.Name)) yield return "Ads Kit placement name is missing.";
                    else if (!names.Add(meta.Name)) yield return "Duplicate Ads Kit placement: " + meta.Name;
                }
                foreach (var error in ValidateNetworks(sdkSettings)) yield return error;
            }
#else
            yield return "Ads Kit SDK is not installed; no SDK was imported by this module.";
#endif
        }

#if MODULE_ADSKIT
        private static IEnumerable<string> ValidateNetworks(VoxelBusters.AdsKit.AdsKitSettings settings)
        {
            var networks = new Dictionary<string, VoxelBusters.AdsKit.AdNetworkSettings>(StringComparer.Ordinal);
            var platform = VoxelBusters.CoreLibrary.ApplicationServices.GetActiveOrSimulationPlatform();
            bool mobile = platform == RuntimePlatform.Android || platform == RuntimePlatform.IPhonePlayer;
            foreach (var network in settings.NetworkSettingsArray)
            {
                if (!network.IsEnabled) continue;
                if (networks.ContainsKey(network.NetworkId)) { yield return "Duplicate network: " + network.NetworkId; continue; }
                networks.Add(network.NetworkId, network);
                if (!VoxelBusters.AdsKit.AdsManager.IsNetworkAvailable(network.NetworkId))
                    yield return "Enabled ads network is missing its SDK or adapter: " + network.NetworkId;
                if (mobile)
                {
                    network.GetApiKeysForPlatform(platform, settings.IsTestMode, out var key, out _);
                    if (string.IsNullOrWhiteSpace(key)) yield return "App/SDK key is missing for " + network.NetworkId + " on " + platform;
                    var units = new HashSet<string>(StringComparer.Ordinal);
                    foreach (var meta in network.AdMetaArray ?? Array.Empty<VoxelBusters.AdsKit.AdMeta>())
                    {
                        var unit = meta.GetAdUnitIdForPlatform(platform, settings.IsTestMode);
                        if (string.IsNullOrWhiteSpace(unit)) yield return "Ad unit ID is missing: " + network.NetworkId + "/" + meta.Placement;
                        else if (!units.Add(unit)) yield return "Ad unit IDs must be unique per placement for callback correlation: " + network.NetworkId;
                    }
                }
            }
            if (networks.Count == 0) yield return "Enable at least one ads network.";
            foreach (var placement in settings.PlacementMetaArray)
            {
                var order = placement.AdType == VoxelBusters.AdsKit.AdType.Banner ? settings.NetworkPreferenceMeta.Banner :
                    placement.AdType == VoxelBusters.AdsKit.AdType.Interstitial ? settings.NetworkPreferenceMeta.Interstitial :
                    placement.AdType == VoxelBusters.AdsKit.AdType.Video ? settings.NetworkPreferenceMeta.Video :
                    placement.AdType == VoxelBusters.AdsKit.AdType.RewardedInterstitial ? settings.NetworkPreferenceMeta.RewardedInterstitial : settings.NetworkPreferenceMeta.RewardedVideo;
                var seen = new HashSet<string>(StringComparer.Ordinal);
                bool found = false;
                foreach (var id in order ?? Array.Empty<string>())
                {
                    if (string.IsNullOrWhiteSpace(id)) { yield return "Empty network priority: " + placement.Name; continue; }
                    if (!seen.Add(id)) yield return "Duplicate network priority: " + placement.Name + "/" + id;
                    if (!networks.TryGetValue(id, out var network)) { yield return "Priority references a disabled or unknown network: " + id; continue; }
                    if (Array.Exists(network.AdMetaArray ?? Array.Empty<VoxelBusters.AdsKit.AdMeta>(), meta => meta.Placement == placement.Name)) found = true;
                }
                if (!found) yield return "No preferred enabled network maps placement: " + placement.Name;
            }
        }
#endif
    }
}
