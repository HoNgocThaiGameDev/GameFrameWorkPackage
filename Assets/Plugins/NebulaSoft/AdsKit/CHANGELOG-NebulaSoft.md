# NebulaSoft Ads fork

## 2.3.0-nebulasoft.3

- Changed the visible name, header/badge, menus and settings tree to NebulaSoft Ads; General/Services configuration controls retain the original layout.
- Migrated SDK namespaces and assembly identities to NebulaSoft.AdsKit / NebulaSoft.CoreLibrary, and moved the plugin tree with existing .meta files to Assets/Plugins/NebulaSoft. Updated asmdef/linker references, define symbols, reflection strings, YAML class identities and adapter installation archives.
- Added 74 MovedFrom mappings for serialized/runtime Unity types. Preserved 634 retained GUIDs; intentionally retired 14 unused assets/folders including upstream promotion providers, empty experimental assembly, logo, Essential Kit Java wrappers and a broken unused Tapjoy prefab.
- Replaced vendor sales/support buttons with local documentation/changelog/notices. Original copyright and licenses remain in source and notices.
- Verified 141 selected Unity tests, Editor compilation, original configuration-control audit, retained GUIDs and live Project Settings. Native build/device checks were not run at the user's request.

## 2.3.0-nebulasoft.2

- Restored the original Ads Kit name, component menus and unchanged 2.3.0 settings inspector/drawers/menu entry points. The visible fork version remains explicit.
- Reused that inspector for existing framework Ads settings assets; integration fields and legacy aliases are collapsed below it. Diagnostics moved under Advanced.
- Made original Ads Kit placements, formats, Auto Load, network priorities and banner option assets authoritative. Catalogs, mappings and a separate consent config are no longer required for AdsKit; old gameplay IDs remain optional aliases.
- Kept Video and Rewarded Interstitial native types/priority lists while translating them to fullscreen/rewarded host policies.
- Forwarded no-code banner load options through the framework policy gate, allowed its Initialise action to await initialization, and limited bridge registration to a configured module.
- Verified 137 selected Unity tests and original UI source hashes. No player build was run.

## 2.3.0-nebulasoft.1

Based on AdsKit tag 2.3.0 (`f5c8e81ed8f94b6cf6af915009ad4eb79210c1cd`). Copyright and MIT license retained. New integration/tooling belongs to the surrounding framework under its existing license.

- Added source provenance, dependency archive SHA-256, reviewed-file/GUID inventory, and separate SDK notices.
- Unified startup consent through the framework CMP result; request eligibility is separate from personalization, under-age consent, child-directed treatment, and do-not-sell.
- Added a closed-by-default service consent gate and same-session privacy updates without dismissing a native fullscreen ad.
- Bounded sequential/concurrent loads; priority is deterministic, event subscriptions are detached, timed-out requests are fenced until their terminal native callback drains.
- Deduplicated real-time auto-load retry schedules. Framework catalog owns initial preload; fork owns subsequent reload/retry.
- Fixed recursive LoadAdRequest.InternalOp; fixed ad-unit identity on content, duplicate terminal callbacks, prepare-before-show subscription ordering, and cleanup before completion observers.
- Added guarded MAX and LevelPlay integrations from the original adapter archives, fixed privacy flag mapping, and removed implicit untracked load-on-show.
- Fixed optional platform-key defaults, synchronous SDK initialization completion, MAX Input System compatibility in Editor stub views, and LevelPlay native dependency pinning.
- Preserved no-code serialized components and routed their actions through framework policy; added reward metadata to AdEvent without removing its existing constructor.
- Added diagnostics, mobile build validation, validation sample, regression tests, export/audit tooling, and upgrade/rollback instructions.
- Fixed CoreLibrary scheduler cleanup across Edit/Play Mode; preserved Info.plist dictionaries and deduplicated the fork's SKAdNetwork insertion. The existing tracking-text fallback defers to the fork processor.

Native device delivery and iOS archive certification remain separate release gates. SDK pins are compatibility baselines, not a promise that they meet future store requirements.
