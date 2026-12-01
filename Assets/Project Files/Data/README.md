# Project Files/Data

Dữ liệu cấu hình riêng của game (ScriptableObject, JSON, settings của engine), nhóm theo vai trò. Asset được tham chiếu bằng GUID nên di chuyển trong Unity (kéo thả, giữ `.meta`) không làm mất liên kết; chỉ các đường dẫn ghi cứng trong editor tool và test phải sửa theo.

Bắt đầu từ `Bootstrap/Project Init Settings.asset`: hầu hết asset khác được gán vào một module trong đó.

```text
Data/
├── Bootstrap/      Khởi động: danh sách InitModule, Remote Config mặc định
├── Game/           Cấu hình chung của game và công cụ dev
├── Services/       Analytics, âm thanh
├── Economy/        Tiền tệ và phần thưởng miễn phí
├── Progression/    Mạng, nhiệm vụ, quà hằng ngày
├── Monetization/   IAP (sản phẩm + phần thưởng), Ads (placement + provider)
└── Engine/         URP, Input System
```

## Bootstrap

| Asset | Loại | Vai trò | Ai dùng |
| --- | --- | --- | --- |
| Project Init Settings | `ProjectInitSettings` | Danh sách InitModule chạy lúc khởi động, theo thứ tự; mỗi module trỏ tới asset cấu hình của nó | `Initializer.prefab` trong scene Init |
| Remote Config Defaults.json | JSON | Giá trị Remote Config mặc định khi chưa tải được bản online | Module Remote Config |

## Game

| Asset | Loại | Vai trò | Ai dùng |
| --- | --- | --- | --- |
| Game Data | `GameData` | Mặc định toàn game: thưởng, revive, ngưỡng quảng cáo | Module Game Settings |
| Dev Panel Settings | `DevPanelSettings` | Bật/tắt và cấu hình bảng công cụ dev | Module Dev Panel |

Skin database và level database của một game mới đặt ở đây.

## Services

| Asset | Loại | Vai trò | Ai dùng |
| --- | --- | --- | --- |
| Analytics Settings | `AnalyticsSettings` | Provider analytics, hàng đợi lúc khởi động, cầu nối Ads/IAP/UI | Module Analytics |
| Audio Clips | `AudioClips` | Thư viện âm thanh dùng chung | Module Audio Controller |

## Economy

| Asset | Loại | Vai trò | Ai dùng |
| --- | --- | --- | --- |
| Currency Database | `CurrencyDatabase` | Danh sách tiền tệ, số dư mặc định | Module Currencies |
| Coins Preview Settings | `CurrencyRewardPreviewSettings` | Cách hiển thị xem trước phần thưởng xu | Currency Database |
| Rewards/Reward Coins RV | `RewardsSet` | Xu nhận khi xem quảng cáo thưởng | `Ads Money.prefab` |
| Rewards/Reward Coins Timer | `RewardsSet` | Xu nhận theo giờ | `Timer Money.prefab` |

## Progression

| Asset | Loại | Vai trò | Ai dùng |
| --- | --- | --- | --- |
| Lives Data | `LivesData` | Số mạng tối đa, thời gian hồi một mạng | Module Lives System |
| Quest Database | `QuestDatabase` | Nhiệm vụ ngày, tuần, sự kiện và mốc thưởng | Module Quest, công cụ Quest setup |
| Daily Reward Database | `DailyRewardDatabase` | Lịch quà 7 ngày | Module Daily Reward |

## Monetization

| Asset | Loại | Vai trò | Ai dùng |
| --- | --- | --- | --- |
| Monetization Settings | `MonetizationSettings` | Bật/tắt monetization, tham chiếu cấu hình Ads và IAP cho luồng sau consent | `SDKs.prefab` |
| IAP/IAP Settings | `IAPSettings` | Catalog sản phẩm (key, store ID, loại, phần thưởng) và Store Config | Module IAP, Monetization Settings |
| IAP/Rewards/* | `RewardsSet` | Phần thưởng của từng gói mua: Coins Small/Medium/Big, No Ads, PU Pack, Starter Pack | IAP Settings, prefab gói tương ứng |
| Ads/AdsModuleSettings | `AdsModuleSettings` | Provider đang dùng, catalog, cấu hình mặc định | Module Ads, Monetization Settings |
| Ads/AdsCatalog | `AdsCatalog` | Placement cho Dummy/provider dùng catalog; AdsKit đọc settings gốc | AdsModuleSettings |
| Ads/Placements/ADP_* | `AdPlacement` | Từng vị trí quảng cáo: banner menu, interstitial chuyển màn, rewarded | AdsCatalog, AdsKitProvider |
| Ads/Providers/AdsKitProvider | `AdsKitProviderConfig` | Provider AdsKit, dùng settings gốc; mapping cũ chỉ là alias tùy chọn | AdsModuleSettings |
| Ads/Providers/AdsKitAdMobConsent | `AdsKitAdMobConsentConfig` | Bridge đọc kết quả CMP của framework, không mở form thứ hai | AdsKitProvider |
| Ads/Providers/DummyAdsProvider | `DummyAdsProviderConfig` | Provider giả cho Editor/test; gán vào AdsModuleSettings khi cần | Hiện chưa được gán |

Thêm gói IAP mới: tạo `RewardsSet` trong `IAP/Rewards`, thêm sản phẩm trong IAP Settings. Chỉnh AdsKit tại **Window → Voxel Busters → Ads Kit → Open Settings** bằng giao diện gốc; không cần thêm Catalog/Mapping cho placement mới. Thêm SDK quảng cáo: tạo asset provider trong `Ads/Providers` rồi gán vào AdsModuleSettings.

## Engine

| Asset | Loại | Vai trò | Ai dùng |
| --- | --- | --- | --- |
| Pipeline/URP Asset, URP Renderer, URP Global Settings | URP | Cấu hình render | Graphics/Quality Settings |
| Input/Input System, Input System Actions | Input System | Cấu hình và action map của Input System | Project Settings, `Initializer.prefab` |

## Đường dẫn ghi cứng

Các file sau tải asset ở đây theo đường dẫn; sửa chúng nếu di chuyển asset:

- `Assets/Project Files/Game/Editor/QuestDataSetupEditor.cs`: Quest Database, Project Init Settings
- `Assets/Tests/Editor`: `AdsModuleTests`, `AdsKitPlayModeTests`, `AnalyticsModuleTests`, `AnalyticsPlayModeTests`, `IAPModuleTests`, `QuestRotationTests`, `RemoteConfigModuleTests`
