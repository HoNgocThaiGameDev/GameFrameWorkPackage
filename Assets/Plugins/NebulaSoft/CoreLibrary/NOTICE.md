# CoreLibrary provenance

Author: Voxel Busters. Source: https://github.com/voxelbusters/core-library, commit `c13b2d9c1c7b31e836b553a8e10ddabae8df232d`, pinned by AdsKit 2.3.0.

The original `package.json` declares `"license": "MIT"` and identifies Voxel Busters as author. This distribution includes the MIT terms in `LICENSE`; no original copyright notice has been removed. Upstream metadata evidence is recorded in the AdsKit fork manifest. Lato is separately licensed under SIL OFL 1.1; see `Fonts/OFL.txt` and `Fonts/NOTICE.txt`.

NebulaSoft changes `ApplicationPrivacyConfiguration` to distinguish request eligibility from personalization, distinguish under-age consent from child-directed treatment, and preserve the original privacy API for upstream callers. Native importer metadata is retained from the existing project. Unrelated PluginProductFramework files absent from the installed baseline have not been added.

NebulaSoft also fixes `AsyncOperationManager`, `EditorScheduler` and `Scheduler` to detach Editor callbacks on play-mode transitions, tolerate cleared static state, and update scheduled operations safely when an operation completes during iteration. These changes are covered by the Ads routing regression suite and the combined Edit/Play Mode run.

In 2.3.0-nebulasoft.3 the maintained C# namespaces, assembly names and Assets root were migrated to NebulaSoft. Original type/assembly names survive only in MovedFrom migration metadata and provenance. Unused product-installation promotions, their empty experimental assembly, unused Essential Kit Java wrappers and the unused AdsKit logo were removed. The source licenses and copyright notices remain intact.
