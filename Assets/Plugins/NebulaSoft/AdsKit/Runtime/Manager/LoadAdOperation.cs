// Based on AdsKit 2.3.0, Copyright (c) 2025 Voxel Busters (MIT).
// NebulaSoft: bounded loads, attempt fencing, deterministic priority, and subscription cleanup.
using System;
using System.Collections.Generic;
using UnityEngine;
using NebulaSoft.AdsKit.Adapters;
using NebulaSoft.CoreLibrary;

namespace NebulaSoft.AdsKit
{
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, "VoxelBusters.AdsKit", "VoxelBusters.AdsKit", "LoadAdMode")]
    public enum LoadAdMode { Sequential = 1, Concurrent }

    internal abstract class LoadAdOperation : AsyncOperation<LoadAdResult>
    {
        private sealed class PendingLoad
        {
            public AdNetworkAdapter Network;
            public long Attempt;
            public double Deadline;
            public AdNetworkAdapter.LoadAdStateChangeDelegate Handler;
        }

        private readonly Dictionary<string, PendingLoad> pending = new Dictionary<string, PendingLoad>();
        private readonly Dictionary<string, AdNetworkLoadAdStateInfo> states = new Dictionary<string, AdNetworkLoadAdStateInfo>();
        private Func<double> clock = () => Time.realtimeSinceStartupAsDouble;
        private bool initiated;
        public AdType AdType { get; private set; }
        public string Placement { get; }
        public AdNetworkAdapter[] AdNetworks { get; private set; } = Array.Empty<AdNetworkAdapter>();
        public AdContentOptions ContentOptions { get; set; }
        internal AdsManagerImpl Manager { get; }
        protected int AvailableAdNetworksCount => AdNetworks.Length;
        protected int CachedStateCount => states.Count;

        protected LoadAdOperation(string placement, AdsManagerImpl manager)
        { Placement = placement; Manager = manager; }

        protected abstract void PerformLoad();
        protected abstract void DidReceiveLoadAdResponse(AdNetworkAdapter network, AdNetworkLoadAdStateInfo state);
        protected override void OnStart() => TryPerformLoad();
        protected override void OnUpdate()
        {
            TryPerformLoad();
            if (IsDone) return;
            foreach (var load in new List<PendingLoad>(pending.Values))
            {
                if (IsDone) break;
                if (clock() < load.Deadline || !pending.ContainsKey(load.Network.NetworkId)) continue;
                Detach(load, abandon: true);
                DidReceiveLoadAdResponse(load.Network, Failure(load.Network, "Ad load timed out."));
            }
        }

        protected override void OnEnd()
        {
            foreach (var load in new List<PendingLoad>(pending.Values)) Detach(load, abandon: true);
        }

        private void TryPerformLoad()
        {
            if (initiated || !Manager.IsInitialised) return;
            initiated = true;
            if (!Manager.PreprocessAdRequest(out Error error)) { SetIsCompleted(error); return; }
            var placement = Manager.GetAdPlacementMetaWithPlacement(Placement);
            if (placement == null) { SetIsCompleted(AdError.ConfigurationNotFound("Unknown placement: " + Placement)); return; }
            AdType = placement.AdType;
            var networks = new List<AdNetworkAdapter>();
            foreach (var network in Manager.GetPreferredAdNetworks(AdType) ?? Array.Empty<AdNetworkAdapter>())
                if (network != null && !networks.Contains(network)) networks.Add(network);
            AdNetworks = networks.ToArray();
            if (AdNetworks.Length == 0) { SetIsCompleted(AdError.ConfigurationNotFound("No enabled network for " + Placement)); return; }
            if (ContentOptions == null || !ContentOptions.IsCompatibleWithAdType(AdType))
                ContentOptions = placement.ContentOptions ?? Manager.GetDefaultAdContentOptions(AdType);
            PerformLoad();
        }

        protected void StartLoadAdOn(AdNetworkAdapter network)
        {
            if (IsDone) return;
            if (!network.HasPlacement(Placement))
            { DidReceiveLoadAdResponse(network, Failure(network, "Placement mapping is missing.")); return; }
            if (!network.TryBeginLoad(Placement, out long attempt))
            { DidReceiveLoadAdResponse(network, Failure(network, "Previous native load has not drained.")); return; }
            var load = new PendingLoad { Network = network, Attempt = attempt, Deadline = clock() + Manager.LoadTimeoutSeconds };
            load.Handler = (sender, state) =>
            {
                if (IsDone || state.Placement != Placement || state.AttemptId != load.Attempt || !pending.ContainsKey(sender.NetworkId)) return;
                if (state.PlacementState != AdPlacementState.ReadyToShow && state.PlacementState != AdPlacementState.LoadFailed) return;
                Detach(load, abandon: false);
                DidReceiveLoadAdResponse(sender, state);
            };
            pending.Add(network.NetworkId, load);
            network.OnLoadAdStateChange += load.Handler;
            try { network.LoadAd(Placement, ContentOptions); }
            catch (Exception exception)
            {
                Detach(load, abandon: true);
                DidReceiveLoadAdResponse(network, Failure(network, exception.Message));
            }
        }

        private void Detach(PendingLoad load, bool abandon)
        {
            load.Network.OnLoadAdStateChange -= load.Handler;
            pending.Remove(load.Network.NetworkId);
            if (abandon) load.Network.AbandonLoad(Placement, load.Attempt);
        }

        private AdNetworkLoadAdStateInfo Failure(AdNetworkAdapter network, string message) =>
            new AdNetworkLoadAdStateInfo(null, AdType, network.NetworkId, Placement,
                AdPlacementState.LoadFailed, AdError.LoadFail(message));

        protected void UpdateCachedStateInfo(AdNetworkAdapter network, AdNetworkLoadAdStateInfo state) => states[network.NetworkId] = state;

        protected void ProcessLoadAdData()
        {
            var ordered = new List<AdNetworkLoadAdStateInfo>();
            AdNetworkLoadAdStateInfo preferred = null;
            foreach (var network in AdNetworks)
                if (states.TryGetValue(network.NetworkId, out var state))
                {
                    ordered.Add(state);
                    if (preferred == null && state.PlacementState == AdPlacementState.ReadyToShow && state.Error == null) preferred = state;
                }
            if (preferred == null) { SetIsCompleted(AdError.LoadFail("All networks failed for " + Placement)); return; }
            SetIsCompleted(new LoadAdResult(preferred.AdUnitId, AdType, Placement, AdPlacementState.ReadyToShow,
                ordered.ToArray(), preferred.NetworkId));
        }
    }

    internal sealed class SequentialLoadAdOperation : LoadAdOperation
    {
        private int next;
        public SequentialLoadAdOperation(string placement, AdsManagerImpl manager) : base(placement, manager) { }
        protected override void PerformLoad() => StartLoadAdOn(AdNetworks[next++]);
        protected override void DidReceiveLoadAdResponse(AdNetworkAdapter network, AdNetworkLoadAdStateInfo state)
        {
            UpdateCachedStateInfo(network, state);
            if (state.PlacementState == AdPlacementState.ReadyToShow || next == AvailableAdNetworksCount) ProcessLoadAdData();
            else StartLoadAdOn(AdNetworks[next++]);
        }
    }

    internal sealed class ConcurrentLoadAdOperation : LoadAdOperation
    {
        public ConcurrentLoadAdOperation(string placement, AdsManagerImpl manager) : base(placement, manager) { }
        protected override void PerformLoad()
        { foreach (var network in AdNetworks) StartLoadAdOn(network); }
        protected override void DidReceiveLoadAdResponse(AdNetworkAdapter network, AdNetworkLoadAdStateInfo state)
        {
            UpdateCachedStateInfo(network, state);
            if (CachedStateCount == AvailableAdNetworksCount) ProcessLoadAdData();
        }
    }
}
