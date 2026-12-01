using System;

namespace NebulaSoft
{
    /// <summary>
    /// Consent management platform (CMP) port: Google UMP, AppLovin MAX CMP, IronSource, a custom
    /// GDPR form... One implementation per SDK; the startup consent task and
    /// <c>ConsentData</c> only talk to this interface.
    /// </summary>
    /// <remarks>Invoke every callback exactly once, on the Unity main thread.</remarks>
    public interface IConsentProvider
    {
        /// <summary>Stable id for logs, e.g. "ump", "max-cmp", "none".</summary>
        string Id { get; }

        /// <summary>Refreshes the stored consent state and shows the consent form when the
        /// player must answer it.</summary>
        void RequestConsent(Action<ConsentResult> completed);

        /// <summary>Ads may be requested with the current stored state.</summary>
        bool CanRequestAds { get; }

        /// <summary>The app must offer a privacy options entry point (EEA players).</summary>
        bool IsPrivacyOptionsRequired { get; }

        /// <summary>Shows the form that lets the player change an earlier answer.</summary>
        void ShowPrivacyOptions(Action<ConsentResult> closed);
    }

    public enum ConsentStatus
    {
        Unknown,
        NotRequired,
        Required,
        Obtained,
    }

    public sealed class ConsentResult
    {
        public ConsentResult(bool canRequestAds, ConsentStatus status, string error = null)
        {
            CanRequestAds = canRequestAds;
            Status = status;
            Error = error ?? string.Empty;
        }

        /// <summary>Ads may be requested. Can be true together with an <see cref="Error"/> when the
        /// refresh failed but a previously stored answer is still valid.</summary>
        public bool CanRequestAds { get; }
        public ConsentStatus Status { get; }
        public string Error { get; }
        public bool HasError => !string.IsNullOrEmpty(Error);
    }

    /// <summary>For builds without a CMP (regions or audiences where consent is not collected).</summary>
    public sealed class ConsentNotRequiredProvider : IConsentProvider
    {
        public string Id => "none";
        public bool CanRequestAds => true;
        public bool IsPrivacyOptionsRequired => false;

        public void RequestConsent(Action<ConsentResult> completed) =>
            completed?.Invoke(new ConsentResult(true, ConsentStatus.NotRequired));

        public void ShowPrivacyOptions(Action<ConsentResult> closed) =>
            closed?.Invoke(new ConsentResult(true, ConsentStatus.NotRequired, "No consent provider is configured."));
    }
}
