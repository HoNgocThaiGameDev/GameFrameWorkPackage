# NebulaSoft Ads fork: 2.3.0-nebulasoft.1

Internal Assets-based fork of AdsKit 2.3.0. Unity baseline: **6000.6.8f1**. Upstream namespaces, assemblies, resource names and existing GUIDs are retained. The studio maintains this version; it does not claim exclusive authorship of upstream code.

## Source and dependency ownership

- AdsKit commit: `f5c8e81ed8f94b6cf6af915009ad4eb79210c1cd`.
- CoreLibrary submodule commit: `c13b2d9c1c7b31e836b553a8e10ddabae8df232d`; existing installed subset and iOS importer metadata retained.
- LevelPlay native SDK is pinned separately via the official `Assets/LevelPlay/Editor/IronSourceSDKDependencies.xml` (Android 9.3.0, iOS 9.3.0.0); installing its UPM wrapper alone is insufficient.
- SDK baselines: GMA **11.0.0**, MAX **8.6.2**, LevelPlay **9.3.0**, EDM4U **1.2.187**. These are pinned compatibility baselines. Upgrade them in a separate change when platform requirements change.
- `fork-manifest.json` records source, checksums and imported subsets. `upstream-files.json` records unmodified source hashes; `fork-files.json` records the reviewed fork and GUIDs.
- See [third-party notices](../THIRD_PARTY_NOTICES.md), the scoped MIT licenses and Lato's OFL. SDK/service licenses remain separate. Export excludes SDK distributions.

The original AdsKit source matched the tag before modifications. CoreLibrary source matched its pinned revision for the installed subset. Two pre-existing Google Editor placeholder prefab differences were retained; Google runtime DLLs/source matched the official 11.0.0 archive.

## Runtime ownership

`SDKInitializer → framework CMP task → MonetizationSDKBehavior → AdsModule → AdsService → AdsKitProvider → maintained AdsKit fork → SDK`

The framework is the only startup consent owner. `FrameworkConsentFormProvider` consumes `ConsentData`; it never opens or resets a form. `AdsKitAdMobConsentConfig` retains its serialized identity for migration but now creates that bridge. Real ads have no always-authorized Editor bypass. Disable MAX Terms and Privacy Policy Flow when using this framework; mobile build validation rejects a second enabled CMP flow. Tests install their own explicit consent simulation.

A new `AdsService` has a closed consent gate. Its composition root calls `SetConsentAllowed` with the resolved result before initialization. `IAdsService`/`IAdsProvider` signatures stay unchanged. `AdEvent` adds optional reward amount/type while preserving its original constructor. New game code still grants a reward only on `AdResult.RewardGranted`.

Request eligibility is independent of personalized-ad consent. UMP's TCF/AC state is left to the SDK integrations; the bridge does not convert `CanRequestAds` into `SetHasUserConsent(true)` or `SetConsent(true)`. Under-age-of-consent and child-directed treatment are separate fields. Do-not-sell is never derived from either age or a GDPR refusal. Configure all participating vendors in the CMP/dashboard for the actual game.

After privacy options close, the service blocks requests while provider privacy is reapplied. Banner views, cached loads and retry schedules are invalidated. An existing native fullscreen ad remains alive, retains its original request ID and completes on its own terminal callback. Consent refusal does not block IAP; valid late startup results can start ads in the same session.

## Routing and loading

- **Sequential** is the default. A failed load or 30-second timeout advances to the next configured network for that format.
- **Concurrent** waits for terminal results or per-network timeout, then chooses the first successful network in configured priority order. Callback arrival order does not choose the winner.
- Native callbacks that contain only an ad-unit ID cannot safely distinguish overlapping requests. A timed-out backend is quarantined for that placement until its terminal callback drains. The late ad is discarded. If the SDK never calls back, other backends remain available, but that backend is not retried for the placement during that adapter lifetime.
- An ad-unit ID must be unique per placement within a backend. Share one placement across callers instead of assigning the same unit to multiple placements.
- Framework catalog owns initial preload. Fork runtime mirrors enabled/preload settings to subsequent reload/retry policy without modifying ScriptableObject assets. One real-time retry schedule exists per placement; explicit Load cancels its outstanding scheduled retry.
- Show requires previously loaded content. SDK adapters do not silently load and later show after a failed show request. A started ad never triggers another fullscreen show as fallback.
- Fullscreen callback subscriptions are attached before native Show. Completion removes old manager content before observers can request the next ad. Fullscreen close is forwarded on the next service tick so a reward dispatched immediately after close remains attached to its original request. Native content and callbacks are disposed with their owner.

No Ads keeps the existing save key `advertisement_forced_ad` and permanent `-1` marker. It blocks banner/interstitial through the service and keeps rewarded available. The template's existing placement enable flags are unchanged.

## Editor, no-code and sample

Open **Window → NebulaSoft → Ads → Diagnostics** for configuration errors, placement state, SDK settings and SDK debuggers. Original vendor settings access remains available for compatibility.

Original no-code component classes/GUIDs are retained under **Add Component → NebulaSoft → Ads**. Their actions use the framework component bridge and share its consent, placement, No Ads and fullscreen policies. Run them after framework startup is ready; they do not initialize a second SDK lifecycle. Serialized reward events retain SDK amount/type when supplied; unavailable metadata is reported as unavailable, not invented.

Open **Ads Fork Validation.unity** under Example 04 - Ads. Its separate settings enable banner, interstitial and rewarded using the existing Google test inventory. It has its own UMP startup, manual load/show buttons, event trace, privacy options and an in-memory No Ads QA switch. Run the scene by itself with an Android/iOS Editor target. It is a developer sample, not an IAP entitlement implementation. SDK configuration remains shared with the template; select/configure MAX or LevelPlay in SDK settings before testing those backends.

Banner spacers use positive display-pixel measurements supplied by the provider. Unknown geometry reserves no invented height. Arbitrary banner placement, native safe-area behavior and backend-specific dimensions require device verification; Editor simulation is insufficient evidence.

## Reuse, upgrade and rollback

1. Start from a NebulaSoft framework template. This is not a standalone replacement for its initializer/save/foundation modules.
2. Install SDKs from their recorded official sources, keeping one EDM4U installation. LevelPlay is pinned in `Packages/manifest.json`; MAX import excludes its duplicate resolver. Do not install cross-mediation adapters automatically.
3. Import the fork/integration while retaining `.meta` files. Assign the game's SDK settings, platform app/unit IDs, CMP vendors and privacy options entry point. Configure `AdsModuleSettings` in Project Init Settings.
4. Run configuration validation and all Ads/Consent tests. Test device callbacks, reward/close, background/resume, orientation, safe area, No Ads and consent changes before release.
5. For an update, compare with the pinned source, review upstream changes and merge only intentional changes. Preserve GUIDs and namespace/assembly identities. Update the manifest, notices, changelog and dependency locks together.
6. Rebuild adapter archives after editing generated adapters, then record and verify the reviewed inventory:

```powershell
python -X utf8 tools/AdsKitFork/repack_adapters.py
python -X utf8 tools/AdsKitFork/audit_fork.py --record
python -X utf8 tools/AdsKitFork/audit_fork.py
python -X utf8 tools/AdsKitFork/audit_fork.py --export output/AdsKitFork/nebula-ads-2.3.0-nebulasoft.1.zip
```

The initial checkpoint is `Library/AdsKitFork/Before-nebulasoft.1.zip`. Rollback the Ads/Consent integration, settings and SDK/package pins together from a reviewed version. Preserve unrelated user changes. Do not import the unpatched upstream adapter archives over this fork.

## Release verification

Verified on 2026-12-01: **129/129 selected Unity tests passed** on the Android Editor target, including real SDK Editor simulations for AdMob, MAX and LevelPlay, routing/consent/no-code regressions, IAP, Save and scene smoke tests. Both template and validation sample configuration validation passed. Existing upstream GUIDs are unchanged and no duplicate GUIDs were found.

Automated evidence belongs in `output/AdsKitFork/verification.json`. **No player build was run, as requested by the user.** A passing Editor suite proves the exercised managed/simulation behavior. Android IL2CPP/AAB, iOS export/archive, physical-device delivery, consent presentation, native geometry and fresh-project native integration remain unverified release gates. No Android device was attached and this Windows Editor has no iOS support module or Xcode. The legacy standalone ModuleAudit harness also cannot compile because its existing source list omits `IIAPStore`; Unity's actual IAP regression tests passed.

Reference behavior: [AdsKit 2.3.0 release](https://github.com/voxelbusters/ads-kit/releases/tag/2.3.0), [Google UMP](https://developers.google.com/admob/unity/privacy), [MAX privacy](https://support.applovin.com/en/max/unity/overview/privacy), [LevelPlay package integration](https://docs.unity.com/grow/levelplay/sdk/unity/package-integration/).
