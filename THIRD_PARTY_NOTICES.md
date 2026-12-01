# Ads dependency notices

This inventory covers the Ads fork and its dependencies; it is not a license audit of every unrelated framework module.

| Component | Version / source | Terms and retained notices |
|---|---|---|
| AdsKit | [2.3.0](https://github.com/voxelbusters/ads-kit/tree/2.3.0), NebulaSoft fork `2.3.0-nebulasoft.1` | MIT; Copyright (c) 2025 Voxel Busters. Full license: `Assets/Plugins/VoxelBusters/AdsKit/LICENSE`. |
| CoreLibrary | Pinned commit recorded in fork manifest | MIT declaration in original package metadata; author Voxel Busters. See its `LICENSE` and `NOTICE.md`. |
| Lato-Regular | Original unmodified font embedded in CoreLibrary | SIL OFL 1.1. Embedded 2010–2011 tyPoland Lukasz Dziedzic copyright retained; see `CoreLibrary/Fonts/OFL.txt`. |
| Google Mobile Ads Unity | [11.0.0](https://github.com/googleads/googleads-mobile-unity/releases/tag/v11.0.0) | Unity wrapper Apache 2.0; original `Assets/GoogleMobileAds/LICENSE` retained. Native SDKs and ad service have separate terms. |
| AppLovin MAX Unity | [8.6.2](https://github.com/AppLovin/AppLovin-MAX-Unity-Plugin/releases/tag/release_8_6_2) | SDK and service terms apply; copyright headers retained. This SDK is not relicensed as MIT. MiniJSON's MIT notice remains in its source. [AppLovin terms](https://www.applovin.com/terms/). |
| Unity LevelPlay | `com.unity.services.levelplay@9.3.0` | Package `LICENSE.md` and `Third Party Notices.md` retained through UPM. Subject to Unity/ironSource service terms, not the AdsKit MIT license. |
| EDM4U | 1.2.187 | Original Apache 2.0 notice in `Assets/ExternalDependencyManager/Editor/LICENSE`. One installation is retained. |

Downloaded archive URLs and SHA-256 values are recorded in `Assets/Plugins/VoxelBusters/AdsKit/fork-manifest.json`. SDK account credentials and app/ad-unit IDs remain project configuration. Export tooling excludes SDK distributions; install those from their official sources in a new project.

The surrounding framework retains its root Apache 2.0 license. That license does not replace the component licenses above. No claim of exclusive ownership of upstream code or branding is made.
