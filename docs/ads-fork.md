# NebulaSoft Ads fork: 2.3.0-nebulasoft.3

Internal Assets-based fork of AdsKit 2.3.0. Unity baseline: **6000.6.8f1**. The maintained SDK uses `NebulaSoft.AdsKit` / `NebulaSoft.CoreLibrary` namespaces and assemblies under `Assets/Plugins/NebulaSoft`. Existing retained asset GUIDs and resource names are preserved. The studio maintains this version; it does not claim exclusive authorship of upstream code.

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
- Original Ads Kit settings own placements, formats, Auto Load, options and network priorities. Auto Load drives initial loading (including banners), reload and retry. Framework definitions are derived without generating catalog/placement assets; old mappings remain optional gameplay aliases. Legacy Load Ads On Start no longer overrides original Auto Load or automatically shows a banner for AdsKit; show actions remain explicit. One real-time retry schedule exists per placement; explicit Load cancels its outstanding scheduled retry.
- Show requires previously loaded content. SDK adapters do not silently load and later show after a failed show request. A started ad never triggers another fullscreen show as fallback.
- Fullscreen callback subscriptions are attached before native Show. Completion removes old manager content before observers can request the next ad. Fullscreen close is forwarded on the next service tick so a reward dispatched immediately after close remains attached to its original request. Native content and callbacks are disposed with their owner.

No Ads keeps the existing save key `advertisement_forced_ad` and permanent `-1` marker. It blocks banner/interstitial through the service and keeps rewarded available. Ads Kit's Is Enabled controls SDK availability. AdPlacement enabled/preload/format fields apply to catalog providers such as Dummy; they no longer override Ads Kit settings.

## Editor, no-code and sample

Open **Window → NebulaSoft → Ads → Open Settings**, or **Edit → Project Settings → NebulaSoft → Ads**. The NebulaSoft Ads header uses an NS badge and studio maintainer line; Help links to local framework documentation and third-party notices; original source credit and licenses are retained in those notices. The original 2.3.0 configuration controls remain: General/Services/Help, placement rows with Auto Load and banner options, network configuration panels, app/ad-unit IDs, network preferences and test devices. The version suffix identifies the maintained fork. The audit checks inspector/drawer/menu entry files against pinned upstream hashes after explicit namespace/header/help/menu substitutions.

The existing framework AdsSettings, AdsModuleSettings and AdsKitProviderConfig inspectors reuse that same inspector when AdsKit is selected. Framework integration and legacy aliases are collapsed underneath; no second catalog/mapping edit is required. Diagnostic state and SDK debuggers are separate at **Window → NebulaSoft → Ads → Advanced → Diagnostics**.

Original no-code component classes/GUIDs are retained; their menus are under **Add Component → NebulaSoft → Ads**. A configured AdsModule installs the bridge, so actions share its consent, No Ads and fullscreen policies. Initialise starts/awaits that service after startup consent; Load forwards the component's options asset. New original placement names work directly. Components retain their upstream path when no host bridge is installed. Video and Rewarded Interstitial keep their original SDK type/priority lists; host contracts classify them as interstitial and rewarded respectively. Serialized reward events retain SDK amount/type when supplied; unavailable metadata is reported as unavailable, not invented.

Open **Ads Fork Validation.unity** under Example 04 - Ads. It derives banner, interstitial and rewarded placements from the shared original Ads Kit settings and existing Google test inventory. It has its own UMP startup, manual load/show buttons, event trace, privacy options and an in-memory No Ads QA switch. Run the scene by itself with an Android/iOS Editor target. It is a developer sample, not an IAP entitlement implementation. SDK configuration remains shared with the template; select/configure MAX or LevelPlay in SDK settings before testing those backends.

Banner spacers use positive display-pixel measurements supplied by the provider. Unknown geometry reserves no invented height. Arbitrary banner placement, native safe-area behavior and backend-specific dimensions require device verification; Editor simulation is insufficient evidence.

## Namespace and asset migration (.3)

The plugin root moved from `Assets/Plugins/VoxelBusters` to `Assets/Plugins/NebulaSoft`, keeping each retained `.meta` GUID. Assembly names and namespace prefixes changed to `NebulaSoft.AdsKit` / `NebulaSoft.CoreLibrary`; framework references, link.xml, serialized editor class IDs and `ENABLE_NEBULASOFT_ADS_KIT` were updated together. The bundled adapter unitypackages contain the migrated paths and source, so installing a network cannot restore the old directory.

`MovedFrom` metadata records 74 original type/assembly identities. These old strings are intentional migration data, not active namespaces. Copyright comments, upstream source URLs, license/provenance records, audit comparisons and migration tests retain original names. The current package metadata identifies NebulaSoft as maintainer; third-party notices identify the upstream author.

When upgrading a project from .2, replace/move the old SDK tree with its `.meta` files; do not leave both trees installed. Custom scripts and assembly references using the old API prefix must be updated to `NebulaSoft`. Existing placement resource assets remain at their original Resources paths. The export targets an existing framework template; use the repository migration commit for the complete change including ProjectSettings and resource metadata.

`output/AdsKitFork/namespace-migration.json` records renamed types, retained GUIDs, reference files and intentional removals. The local pre-migration checkpoint is `Library/AdsKitFork/Before-namespace-migration.zip`. Roll back the whole migration together; restoring only an asmdef or the folder name will create inconsistent references.

## Reuse, upgrade and rollback

1. Start from a NebulaSoft framework template. This is not a standalone replacement for its initializer/save/foundation modules.
2. Install SDKs from their recorded official sources, keeping one EDM4U installation. LevelPlay is pinned in `Packages/manifest.json`; MAX import excludes its duplicate resolver. Do not install cross-mediation adapters automatically.
3. Import the fork/integration while retaining `.meta` files. Assign the game's SDK settings, platform app/unit IDs, CMP vendors and privacy options entry point. Configure `AdsModuleSettings` in Project Init Settings.
4. Run configuration validation and all Ads/Consent tests. Test device callbacks, reward/close, background/resume, orientation, safe area, No Ads and consent changes before release.
5. For an update, compare with the pinned source, review upstream changes and merge only intentional changes. Preserve retained GUIDs and the current NebulaSoft namespace/assembly identities. Update the manifest, notices, changelog and dependency locks together.
6. Rebuild adapter archives after editing generated adapters, then record and verify the reviewed inventory:

```powershell
python -X utf8 tools/AdsKitFork/repack_adapters.py
python -X utf8 tools/AdsKitFork/audit_fork.py --record
python -X utf8 tools/AdsKitFork/audit_fork.py
python -X utf8 tools/AdsKitFork/audit_fork.py --export output/AdsKitFork/nebula-ads-2.3.0-nebulasoft.3.zip
```

The initial checkpoint is `Library/AdsKitFork/Before-nebulasoft.1.zip`. Rollback the Ads/Consent integration, settings and SDK/package pins together from a reviewed version. Preserve unrelated user changes. Do not import the unpatched upstream adapter archives over this fork.

## Release verification

Verified on 2026-12-02: **141/141 selected Unity tests passed** on the Android Editor target, including four namespace/asset migration checks, eight original-authoring/no-code option regressions, real SDK Editor simulations for AdMob, MAX and LevelPlay, routing/consent/no-code regressions, IAP, Save and scene smoke tests. Both template and validation sample configuration validation passed. The migration retained 634 asset GUIDs; 14 unused assets/folders were intentionally retired. No duplicate GUIDs were found. All 23 retained SDK prefabs load without missing scripts, no VoxelBusters assembly is loaded, and no old vendor menu or settings provider is registered.

Automated evidence belongs in `output/AdsKitFork/verification.json`. **No player build was run, as requested by the user.** A passing Editor suite proves the exercised managed/simulation behavior. Android IL2CPP/AAB, iOS export/archive, physical-device delivery, consent presentation, native geometry and fresh-project native integration remain unverified release gates. No Android device was attached and this Windows Editor has no iOS support module or Xcode. The legacy standalone ModuleAudit harness also cannot compile because its existing source list omits `IIAPStore`; Unity's actual IAP regression tests passed.

Reference behavior: [AdsKit 2.3.0 release](https://github.com/voxelbusters/ads-kit/releases/tag/2.3.0), [Google UMP](https://developers.google.com/admob/unity/privacy), [MAX privacy](https://support.applovin.com/en/max/unity/overview/privacy), [LevelPlay package integration](https://docs.unity.com/grow/levelplay/sdk/unity/package-integration/).
