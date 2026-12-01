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
            var mapped = new Dictionary<string, PlacementMapping>(StringComparer.Ordinal);
            foreach (var mapping in mappings ?? Array.Empty<PlacementMapping>())
            {
                if (mapping == null || mapping.Placement == null || string.IsNullOrWhiteSpace(mapping.SdkPlacement))
                { yield return "Ads Kit mapping is incomplete."; continue; }
                if (string.IsNullOrWhiteSpace(mapping.Placement.Id)) continue;
                if (mapped.ContainsKey(mapping.Placement.Id)) yield return "Duplicate Ads Kit mapping: " + mapping.Placement.Id;
                else mapped.Add(mapping.Placement.Id, mapping);
            }
            foreach (var placement in catalog.Placements)
                if (placement != null && placement.IsEnabled && !mapped.ContainsKey(placement.Id)) yield return "Ads Kit mapping is missing: " + placement.Id;
#if MODULE_ADSKIT
            if (consentProvider == null) yield return "Ads Kit consent provider is missing.";
            var sdkSettings = VoxelBusters.AdsKit.AdsKitSettings.Instance;
            if (sdkSettings == null || !sdkSettings.IsEnabled) yield return "Ads Kit settings are missing or disabled.";
            else
            {
                if (sdkSettings.AutoInitOnStart) yield return "Turn off Ads Kit Auto Init On Start; AdsModule owns initialization after consent.";
                if (sdkSettings.LoadTimeoutSeconds <= 0) yield return "Ads load timeout must be positive.";
                foreach (var error in ValidateNetworks(sdkSettings, mapped, catalog)) yield return error;
                foreach (var mapping in mapped.Values)
                {
                    var meta = Array.Find(sdkSettings.PlacementMetaArray, item => item.Name == mapping.SdkPlacement);
                    if (meta == null) yield return "Placement is absent from AdsKitSettings: " + mapping.SdkPlacement;
                    else if (!AdsKitProvider.MatchesFormat(mapping.Placement.Format, meta.AdType)) yield return "Ads Kit placement format mismatch: " + mapping.SdkPlacement;
                }
            }
#else
            yield return "Ads Kit SDK is not installed; no SDK was imported by this module.";
#endif
        }

#if MODULE_ADSKIT
        private static IEnumerable<string> ValidateNetworks(VoxelBusters.AdsKit.AdsKitSettings settings,
            Dictionary<string, PlacementMapping> mapped, AdsCatalog catalog)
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
            foreach (var placement in catalog.Placements)
            {
                if (placement == null || !placement.IsEnabled || !mapped.TryGetValue(placement.Id, out var mapping)) continue;
                var order = placement.Format == AdFormat.Banner ? settings.NetworkPreferenceMeta.Banner :
                    placement.Format == AdFormat.Interstitial ? settings.NetworkPreferenceMeta.Interstitial : settings.NetworkPreferenceMeta.RewardedVideo;
                var seen = new HashSet<string>(StringComparer.Ordinal);
                bool found = false;
                foreach (var id in order ?? Array.Empty<string>())
                {
                    if (string.IsNullOrWhiteSpace(id)) { yield return "Empty network priority: " + placement.Id; continue; }
                    if (!seen.Add(id)) yield return "Duplicate network priority: " + placement.Id + "/" + id;
                    if (!networks.TryGetValue(id, out var network)) { yield return "Priority references a disabled or unknown network: " + id; continue; }
                    if (Array.Exists(network.AdMetaArray ?? Array.Empty<VoxelBusters.AdsKit.AdMeta>(), meta => meta.Placement == mapping.SdkPlacement)) found = true;
                }
                if (!found) yield return "No preferred enabled network maps placement: " + placement.Id;
            }
        }
#endif
    }
}
