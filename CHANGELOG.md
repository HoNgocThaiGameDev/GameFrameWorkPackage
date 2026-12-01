# Changelog

## Unreleased — maintained Ads fork

- Added attributed AdsKit `2.3.0-nebulasoft.3` fork, pinned MAX/LevelPlay integrations and native dependencies, source provenance, separate third-party notices and GUID/file verification tooling.
- Unified startup consent and privacy changes; added request gating, deterministic fallback with bounded loads, callback fencing, scheduler lifecycle fixes, and framework policy for no-code actions.
- Kept original Ads Kit configuration controls with NebulaSoft branding; original settings own placements/Auto Load without duplicate catalog/mapping edits.
- Migrated SDK namespace/assembly/folder identities to NebulaSoft, retained asset GUIDs and type migration metadata, and removed unused upstream promotion/installer remnants.
- Added diagnostics, a validation scene, regression tests and migration/upgrade documentation in [Ads fork guide](docs/ads-fork.md).

Validation: 141/141 selected Unity Ads/Consent/IAP/Save/scene tests passed on Unity 6000.6.8f1, Android Editor target. No player build was run at the user's request; native delivery, device geometry and iOS archive remain unverified.

## 1.9.3 — 2026-12-01

`Assets/Project Files/Data` grouped by role. Assets moved with their `.meta` files, so every reference by GUID (modules, prefabs, Project Settings) is unchanged.

- New layout: `Bootstrap` (Project Init Settings, Remote Config defaults), `Game` (Game Data, Dev Panel), `Services` (Analytics, Audio Clips), `Economy` (Currency Database, coin preview, free rewards), `Progression` (Lives, Quest, Daily Reward), `Monetization` (Monetization Settings; `IAP/` with IAP Settings and product rewards; `Ads/` with settings, catalog, `Placements/`, `Providers/`), `Engine` (URP, Input System).
- `Reward Coins RV` and `Reward Coins Timer` moved out of the IAP rewards folder: they are rewarded-ad and timer rewards, not purchases.
- Removed the empty `Skins` folder.
- New `Assets/Project Files/Data/README.md` lists every asset, its type, what it controls and who uses it.
- Updated hard-coded paths in `QuestDataSetupEditor` and seven EditMode tests, and paths in the docs.

Validation: every hard-coded asset path in code resolves to an existing asset and every relative doc link resolves. Not yet run: the Unity EditMode suite and a check in the Editor that modules still show their assigned assets.

## 1.9.2 — 2026-12-01

- Removed `IDFALoadingTask` and `ConsentRequirementStatus` from `Modules/Consent/Runtime`; nothing referenced them in code or assets. `IDFALoadingTask` was an older copy of `ATTTaskBehavior` that called the missing `AdsManager.IsIDFADetermined()` and would have broken iOS builds once `MODULE_IDFA` was enabled. The iOS tracking prompt stays handled by `ATTTaskBehavior` on the SDKs prefab.

Validation: all assemblies compile with 0 errors. Not yet run: the Unity EditMode suite.

## 1.9.1 — 2026-12-01

Folder reorganization. Files moved with their `.meta` files, so GUIDs, assembly names, namespaces and class names are unchanged; assets and prefabs need no edits.

- IAP is its own module: `Modules/Purchasing/{Runtime, Contracts, Providers/Simulated, Editor}` (was `Modules/Monetization/Runtime/Purchasing` and `Editor/Purchasing`).
- Consent is gathered in `Modules/Consent`: `UMPTaskBehavior` in `Providers/UMP`; `ATTTaskBehavior`, `ConsentData` (file renamed from `MD_ConsentData.cs`), `AuthorizationTrackingStatus`, `ConsentRequirementStatus` and `IDFALoadingTask` in `Runtime`.
- Legacy Ads code moved to `Modules/Ads/Legacy` (`AdsManager`, `AdsSettings`, ...) and `Modules/Ads/Editor`. The two Dummy folders were merged into `Modules/Ads/Providers/Dummy`.
- `Integrations/Firebase` moved to `Integration/Firebase`; there is one `Integration` folder now.
- `SaveInitModule` moved to `Integration/Save/Runtime`, next to `TweenInitModule`.
- `Modules/Monetization` keeps only `MonetizationSettings`, `MonetizationSDKBehavior`, `Monetization` and the `UI/btn_close` resource.
- Updated hard-coded paths in `CloudModuleTests` and `tools/ModuleAudit` (its IAP enum paths had been stale since 1.6.0), and paths in the docs. `docs/project-structure.md` documents the shared layout of Ads, Purchasing and Consent and where InitModules go.

Validation: all assemblies, including `NebulaSoft.Firebase`, compile with 0 errors against the new layout. Not yet run: the Unity EditMode suite and a Unity reimport check for missing scripts. `tools/ModuleAudit` targets .NET 9 and was not built here.

## 1.9.0 — 2026-12-01

Removed legacy Ads code that nothing in the framework, game layer, tests or assets referenced (confirmed by code search and asset GUID search):

- `LevelPlayContainer` (runtime), `EditorLevelPlayContainer` and `EditorApplovinContainer` (editor). `AdsSettingsEditor` only draws the Dummy container.
- `AdsManager.GetAdProvider(AdProvider)` (always returned null) and `AdsManager.IsModuleInititalized(AdProvider)`. Use `AdsManager.Service.Status` or `AdsManager.ActiveProviderId` instead.

Breaking only for external code that called these members. Kept on purpose: `AdProviderHandler` (its `AdvertisementCallback` delegate is the parameter type of `ShowInterstitial` / `ShowRewardBasedVideo`), `ApplovinContainer` (serialized in `AdsSettings`), the `[Obsolete]` `Execute*Callback` methods and the `AdProvider` enum.

Validation: runtime, Editor and test assemblies compile with 0 errors. Not yet run: the Unity EditMode suite.

## 1.8.0 — 2026-12-01

Ads provider identity and SDK assemblies. Public APIs are kept.

- `AdsManager.ActiveProviderId` and `AdsManager.AdEventReceived` expose the provider as a string id together with the full `AdEvent`, so providers outside the legacy `AdProvider` enum are reported correctly.
- `BannerLayoutInfo.ProviderId` and a constructor overload that keeps the provider id string. The existing constructor fills it from the enum name.
- `DefineAttribute` moved from Assembly-CSharp to `NebulaSoft.Foundation` (same namespace and GUID) so an SDK adapter in its own assembly can declare its scripting define. The Define Manager already scans every assembly.
- Docs: `docs/ads-module.md` explains how to add an ads SDK in its own assembly.
- Tests: new `AdsProviderIdTests` (3).

Validation: runtime, Editor and test assemblies compile with 0 errors. Not yet run: the Unity EditMode suite.

## 1.7.0 — 2026-12-01

Consent providers: the consent platform (CMP) becomes a plug-in. Public APIs are kept; the SDKs prefab keeps working unchanged with Google UMP.

- New assembly `NebulaSoft.Consent.Contracts` with the port `IConsentProvider`, `ConsentResult`, `ConsentStatus`, `ConsentProviderConfig` (ScriptableObject factory) and `ConsentNotRequiredProvider` / `ConsentNotRequiredConfig` for builds without a form.
- `ConsentLoadingTask` runs any provider: registers it with `ConsentData`, maps the result to `Completed`/`Failed`, updates `ConsentData.IsConsentGiven` and reports answers after the loading timeout as late results.
- `ConsentTaskBehavior` puts any `ConsentProviderConfig` asset on the SDKs prefab.
- Google UMP moved into `UmpConsentProvider` and `UmpConsentProviderConfig`. `UMPTaskBehavior` keeps its Inspector fields and now runs the shared task with a `UmpConsentProvider` (`UMPLoadingTask` derives from `ConsentLoadingTask`; new `UMPTaskBehavior.CreateProvider()`).
- `ConsentData.IsPrivacyOptionsRequired` and `ShowPrivacyOptions` go through the registered provider (`ConsentData.Provider`, `SetProvider`), with UMP as the default when it is installed. `ConsentData` no longer references the UMP SDK directly.
- Docs: new `docs/consent-module.md`.
- Tests: new `ConsentProviderTests` (9).

Validation: runtime, Editor and test assemblies compile with 0 errors, with and without `MODULE_ADMOB`. Not yet run: the Unity EditMode suite and a device check of the UMP form (EEA debug geography).

## 1.6.0 — 2026-12-01

IAP store adapters: purchasing SDKs become plug-ins. Public APIs and overloads are kept; projects without a store asset behave as before.

- New assembly `NebulaSoft.Purchasing.Contracts` with the store port `IIAPStore`, SDK-free models (`StoreProductDefinition`, `StoreProductInfo`, `StorePurchase`, `StorePurchaseFailure`, `StoreRestoreResult`) and `IAPStoreConfig`, a ScriptableObject that creates an adapter. `ProductType` and `PurchaseFailureReason` moved into it (same namespace, same GUIDs).
- `IAPSettings.StoreConfig` selects the adapter by asset. `IAPManager.Init(IAPSettings, IIAPStore)` injects a store from code (tests, QA builds, custom startup). `IAPManager.StoreId` reports the active adapter. With no store asset the existing define-based selection is used.
- `IAPStoreWrapper` connects any adapter to `IAPManager` and owns the framework rules: grant and save before confirming, deduplicate by transaction, leave failed grants and unknown products unconfirmed for redelivery, restore entitlements without granting again, analytics without `MODULE_IAP`, and the loading panel.
- New assembly `NebulaSoft.Purchasing.Simulated` with `SimulatedIAPStore` and its config asset: the reference adapter and test double. It redelivers unconfirmed orders, replays owned products on restore and can simulate connection and purchase failures.
- `ProductData(StoreProductInfo)` constructor for adapter metadata.
- Docs: `docs/iap-module.md` explains how to add an IAP SDK without editing the core.
- Tests: new `IAPStorePortTests` (7) inject the store through the public API instead of reflection on `IAPManager`.

Validation: runtime, Editor and test assemblies compile with 0 errors, including the two new assemblies. `SimulatedIAPStore` checks passed 15/15 outside Unity. Not yet run: the Unity EditMode suite. The Unity IAP 4/5 wrappers are unchanged and still use the earlier `IAPWrapper` path because the Unity Purchasing package is not installed in this project, so their migration could not be compiled here.

## 1.5.1 — 2026-12-01

Lives fixes. Public APIs are kept; new members are additive.

- A long background pause now restores every life earned during the pause, the same as closing and reopening the game. Previously the refill timer restarted from "now" and granted a single life.
- Moving the device clock back no longer extends infinite lives (offline or while running) and no longer pushes the next life more than one refill period away. `LivesSave` stores the remaining infinite time (`InfiniteLivesRemainingSeconds`, `-1` for saves from earlier releases).
- `OverrideMaxLivesCount` starts or stops the refill timer and marks the save dirty, so a raised maximum refills on its own.
- Infinite mode that expires while the game is closed refills lives, matching expiry during play.
- Add `LivesSystem.ReloadFromSave` and `LivesSystem.IsInitialized`. The Firebase cloud restore calls it so restored lives are no longer overwritten by the pre-restore in-memory state.
- `GetFormatedTime` shows durations of a day or more as total hours (`26:03:04`) instead of dropping the days.
- Add public helpers `LivesSystem.CalculateRestoredLives` and `LivesSystem.ClampRemaining`, used by startup and the running timers.
- Tests: new `LivesSystemTests` (7).

Validation: runtime, Editor and test assemblies compile with 0 errors; the refill, clock and formatting checks passed 15/15 outside Unity. Not yet run: the Unity EditMode suite and an on-device background/clock-change check.

## 1.5.0 — 2026-12-01

Fix-focused release. Public APIs and overloads are kept; every change below is additive or a behavior fix.

### Network check
- Probe `https://www.gstatic.com/generate_204` by default instead of `example.com`. On WebGL, probe the page origin to avoid CORS failures. `NetworkConnection.ServiceProbeUrl` is now a static property (same name) and can be set per project via `NetworkCheckInitModule.probeUrl` or `NetworkConnection.SetProbeUrl` (HTTPS only).
- `NetworkCheckPopup` no longer stays in its loading state after a successful retry, shows immediately when there is no transport, polls every 5 s offline and 30 s online, restores `Time.timeScale` only when it paused the game, and cleans up its coroutine and listener on destroy.
- `NetworkCheckInitModule` validates the probe URL, warns about a missing prefab and destroys the popup on shutdown.

### Consent (UMP / ATT) and SDK startup
- A consent form answered after the 30 s loading timeout now starts ads in the same session. `LoadingTask` gains `ReportLateResult`, `CompleteOrReportLate`, `LateStatus`, `EffectiveStatus` and `OnLateResult`; `Status` stays `TimedOut` so loading order is unchanged.
- `SDKInitializer` notifies SDKs with `OnUserConsentReceived` after a late consent, once. New `SDKBehavior.OnConsentUnavailable` runs when consent failed or timed out, so consent-independent services can still start.
- Add `ConsentData.IsPrivacyOptionsRequired`, `ConsentData.ShowPrivacyOptions` and `ConsentData.OnConsentUpdated` for the privacy options entry point Google requires for EEA users. The game still needs a Settings button that calls them.
- `ConsentData.SetConsentGiven(false)` is now applied when UMP does not allow ad requests.
- ATT records `ConsentData.ATTStatus` when the status was already determined, keeps waiting (up to 10 min) after the loading timeout and reports the answer late. Removed the per-poll log spam.

### Monetization / IAP
- IAP starts even when ad consent is unavailable; ads stay off until consent arrives. A late consent starts only ads, IAP is not restarted.
- Reconnect the store after a failed initialization (offline launch): retries with backoff 10, 10, 20, 40, 80 s capped at 120 s, immediately on app focus, never during a purchase or restore. New `IAPManager.TryRestartInitialization`, `FailedInitializationAttempts`, `GetReconnectDelaySeconds` and internal `IAPReconnectAgent`.

### Save
- WebGL saves use the same versioned envelope as native saves, keep `LastExitTime`, refuse to overwrite saves from a newer client, keep a `.bak` copy and block writes when both copies are damaged instead of silently starting a new save. Saves written by earlier WebGL releases still load; keys stay `prefix_save`.
- `webgLibrary.jslib` guards every `localStorage` call. Blocked storage (sandboxed iframes, private mode, full quota) no longer aborts the wasm module; progress is kept for the session and failed writes are reported. Private externs renamed to `NebulaSave_*`; the prefix no longer leaks to `window.prefix`.
- New `IWebSaveStorage`, `MemoryWebSaveStorage`, `WebGLSaveWrapper(IWebSaveStorage)` and `IsUsingSessionFallback` for custom web storage backends and tests.
- `BaseSaveWrapper.IsWriteBlocked` (virtual) so `SaveController.IsWriteBlocked` is correct on every platform.
- `SaveController` raises `OnSaveLoaded` after a clean start (`cleanSaveStart`) as it does after a normal load.
- Warn at startup and before WebGL builds when the save prefix is still `gameName`. The prefix is not changed automatically because that would orphan released saves.

### Utilities
- `SetRandomSign` (int, float, double) returns the value with a random sign. Zero stays zero.

### Tests
- New: `WebGLSaveWrapperTests` (9), `SDKConsentTests` (12 cases incl. late consent), `CoreExtensionsTests` (1). Extended: `IAPModuleTests` (+4), `NetworkConnectionTests` (+3), `SaveModuleTests` (+1).

### Validation
Runtime, Editor and test assemblies compile with 0 errors against Unity 6000.6.8f1 assemblies, including the `UNITY_WEBGL` player path of the Save runtime. Logic checks run outside Unity passed (probe URL 9/9, consent/IAP backoff 12/12, late consent 11/11). **Not yet run:** the Unity EditMode test suite (the Editor had the project open), the iOS ATT path (`MODULE_IDFA` package not installed), WebGL and device builds.

### Known issues (not fixed in this release)
- Lives: a long background pause restores only one life; moving the device clock back extends infinite lives; `OverrideMaxLivesCount` does not start the refill timer or mark the save dirty; a cloud restore of `LivesSave` is overwritten by the in-memory state; infinite mode that expires while the app is closed does not refill lives.
- `UIProfilePopup.CheckFirebaseConnectionCoroutine` probes general internet access, not Firebase.
- Three duplicate network popup prefabs.
- `gstatic.com` is blocked in mainland China; set `probeUrl` for that market.
- Game UI calls `GameObject.Find` every frame, and the leaderboard reads the player name from the profile popup.
- `SaveController.GetSaveObject(int)` / `(string)` log and return `default` before initialization while the other overloads throw; kept for compatibility.

## 1.4.0 — 2026-11-07

- Introduce SDK-neutral Cloud Auth/document/transaction ports and isolate Firebase calls in the NebulaSoft.Firebase assembly. Share dependency initialization across Analytics/Auth/Firestore and bound Cloud startup with retry/shutdown isolation.
- Move profile, name registry, IAP history and entitlement orchestration onto neutral cloud snapshots, timestamps and error codes while preserving paths, schema, merge intent and transaction checks.
- Remove the unused native-handle compatibility API and centralize Firebase feature defines and provider creation in the adapter. Remove six standalone 13.4.0 native archives from Assets so platform dependencies come from the selected SDK installation.
- Add repeatable managed compatibility checks for multiple SDK releases, including Analytics-only and Auth/Firestore-only configurations, and document the SDK upgrade boundary and device validation limits.
- Add asset-based Analytics provider factories without changing legacy backend mappings or settings GUIDs. Configure startup queue capacity and opt into Ads, IAP and UI bridges independently.
- Discard buffered Analytics events and clear known user properties at identity boundaries; block delivery when applying user context fails to prevent attribution to the previous account.
- Expose local Analytics delivery diagnostics for overflow, identity/collection/shutdown discards, rejected events, send failures and failed initialization attempts. Document extension contracts and regression scenarios.
- Bound Analytics provider initialization with configurable timeouts, unblock cancellation even for unresponsive providers, isolate late initialization callbacks and release owned services through InitModule shutdown.
- Clear Remote Config snapshots between bootstrap sessions and on shutdown. Reject malformed, duplicate or negative currency defaults before bundled-key fallback.
- Expand Analytics and Remote Config integration documentation with lifecycle, provider ownership, queue behavior, typed schemas, fallback policy and regression coverage.

- Add versioned native JSON saves with legacy binary loading, per-model migration steps, constructor defaults, unknown-field preservation, backups and blocked writes after unrecoverable corruption.
- Clean up the Save Migration test fixture's registry entries so repeated EditMode runs in the same Unity session can register them again.
- Add opt-in extensible cloud models to the existing Firebase progress flow, transactional version checks, merge writes and Local/Cloud comparison.
- Support data-configured currencies, checked spending and atomic currency batches. Defer currency observers until IAP checkpoints are persisted.
- Fix per-page UI close callbacks, stable skin selection IDs and dirty tracking, pool capacity/lifetime, audio throttling/voice limits and per-key remote-config fallback.
- Add startup dependency validation, bounded SDK tasks, failure reporting, retry checkpoints and shutdown hooks.
- Move retention runtime features into core Features with preserved script GUIDs. Add shared clocks and isolate Save/Pool runtime assemblies from composition/editor integrations.
- Normalize module Runtime/Editor folders, collect framework-owned graphics under core, and group reference-game feature presentation under Game/Features and Game/UI. Preserve moved asset GUIDs and existing resource keys.
- Isolate Tween runtime/editor assemblies, keep its InitModule in composition, update path-based tools/tests, and consolidate documentation generators in tools/Documentation.


Validation on Unity 6000.6.8f1 passed all 244 EditMode tests in two consecutive runs in the same Editor session, including 39 Analytics tests and 19 Cloud tests. All 10 standalone audit assertions passed. Firebase compatibility checks passed all 18 managed compilations across SDK 13.4.0 and 14.1.0 and three feature configurations. Game and Editor compiled against the adapter with zero Firebase SDK references. Device builds, profiling and Firebase sandbox verification remain with the project owner.

## 1.3.0 — 2026-11-07

- Sync the template with Unity 6000.6.8f1 and the current project assets. Update the debug console package to v1.9.0 and adapt editor, URP, uGUI, UIEffect and UniTask calls to Unity 6.6.
- Store named save entries by string ID with lazy migration for legacy hash entries. Persist IAP reward checkpoints so a redelivered transaction resumes at the failed reward and publishes completion once after saving.
- Release the IAP purchase lock on deferred orders, retry analytics initialization on resume, and forward AdsKit impression callbacks to the framework analytics bridge.
- Fix player script imports, sound gain updates, popup wait completion, remote config parsing, Daily Reward repeat claims and redundant writes, and UMP consent refresh and age tagging.
- Move game-specific IAP and rewarded ad behavior to the game layer, resolve reward views from their registered types, and remove two stale asset references.

Validation on Unity 6000.6.8f1 covered 135 EditMode tests and Android player script compilation. The standalone audit passed all 10 assertions.
