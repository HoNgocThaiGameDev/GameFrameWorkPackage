# Consent module

The maintained Ads fork consumes this module's startup result. It never opens a second form. Privacy changes also gate requests and invalidate cached ads; see [Ads fork](ads-fork.md).

Startup consent (GDPR / CMP) runs as an SDK loading task before ads start. Since 1.7.0 the consent platform is a plug-in: the startup task, `ConsentData` and the privacy options API only talk to `IConsentProvider` (assembly `NebulaSoft.Consent.Contracts`).

## What runs today

The SDKs prefab keeps `UMPTaskBehavior` (Google UMP). It now builds a `UmpConsentProvider` from its Inspector settings and runs the shared `ConsentLoadingTask`, so existing projects need no change. Without `MODULE_ADMOB` the task is skipped as before.

## Use another CMP (AppLovin MAX, IronSource, a custom form)

1. Implement `IConsentProvider`:
   - `RequestConsent(completed)`: refresh the stored state, show the form when required, then call `completed` once on the main thread with a `ConsentResult`.
   - `CanRequestAds`, `IsPrivacyOptionsRequired`, `ShowPrivacyOptions(closed)`.
   - Return `CanRequestAds = true` together with an `Error` when the refresh failed but a stored answer is still valid.
2. Implement a `ConsentProviderConfig` subclass whose `CreateProvider()` returns it (return null to skip the step, for example when the SDK is missing).
3. Put both in their own folder. Use an asmdef that references `NebulaSoft.Consent.Contracts` plus `defineConstraints` when the SDK has assembly definitions; SDKs that ship only precompiled DLLs (like UMP) can live in the main assembly behind a define.
4. On the SDKs prefab, replace `UMPTaskBehavior` with `ConsentTaskBehavior` and assign the config asset.

`ConsentNotRequiredConfig` (**Create > NebulaSoft > Consent Providers > Not Required**) allows ads without a form, for builds that do not collect consent.

## Behavior shared by every provider

- Granted → task `Completed`, `ConsentData.IsConsentGiven = true`, SDKs get `OnUserConsentReceived`.
- Refused or error → task `Failed`, `IsConsentGiven = false`, SDKs get `OnConsentUnavailable` (IAP still starts, ads stay off).
- An answer after the 30 s loading timeout is reported as a late result; ads start in the same session.
- The provider used at startup is registered with `ConsentData`, so `ConsentData.IsPrivacyOptionsRequired` and `ConsentData.ShowPrivacyOptions` use the same CMP. A Settings button only needs:

```csharp
privacyButton.SetActive(ConsentData.IsPrivacyOptionsRequired);
privacyButton.onClick.AddListener(() => ConsentData.ShowPrivacyOptions());
```

ATT (iOS tracking permission) is a separate task (`ATTTaskBehavior`) and is not part of this port.

Tests: `ConsentProviderTests`, `SDKConsentTests`.
