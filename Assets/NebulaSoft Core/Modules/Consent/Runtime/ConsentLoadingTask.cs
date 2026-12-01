using System;
using UnityEngine;

namespace NebulaSoft
{
    /// <summary>
    /// Startup task that gathers consent through any <see cref="IConsentProvider"/>. Registers the
    /// provider with <see cref="ConsentData"/> (privacy options) and reports an answer that arrives
    /// after the loading timeout as a late result, so ads can still start in the same session.
    /// </summary>
    public class ConsentLoadingTask : LoadingTask
    {
        private readonly Func<IConsentProvider> providerFactory;

        public ConsentLoadingTask(Func<IConsentProvider> providerFactory)
        {
            this.providerFactory = providerFactory;
        }

        protected ConsentLoadingTask() { }

        /// <summary>Provider used by this task, after activation.</summary>
        public IConsentProvider Provider { get; private set; }

        /// <summary>Returns null to skip the task.</summary>
        protected virtual IConsentProvider CreateProvider() => providerFactory?.Invoke();

        public override void OnTaskActivated()
        {
            IConsentProvider provider = CreateProvider();
            if (provider == null)
            {
                Debug.Log("[Loading]: No consent provider configured, skipping consent task.");
                CompleteTask(CompleteStatus.Skipped);
                return;
            }

            Provider = provider;
            ConsentData.SetProvider(provider);
            provider.RequestConsent(OnConsentResult);
        }

        private void OnConsentResult(ConsentResult result)
        {
            // After a timeout the form may still be on screen; its answer is reported late.
            if (IsFinished && Status != CompleteStatus.TimedOut) return;
            if (result == null) result = new ConsentResult(false, ConsentStatus.Unknown, "The consent provider returned no result.");

            string provider = Provider != null ? Provider.Id : "?";
            if (result.CanRequestAds)
            {
                if (result.HasError)
                    Debug.LogWarning($"[Loading]: Consent refresh failed ({provider}); using the stored consent state. {result.Error}");
                else
                    Debug.Log($"[Loading]: Consent completed ({provider}), status={result.Status}.");
            }
            else if (result.HasError)
            {
                Debug.LogError($"[Loading]: Failed to gather consent ({provider}): {result.Error}");
            }
            else
            {
                Debug.LogWarning($"[Loading]: Consent completed without permission to request ads ({provider}), status={result.Status}.");
            }

            ConsentData.SetConsentGiven(result.CanRequestAds);
            CompleteOrReportLate(result.CanRequestAds ? CompleteStatus.Completed : CompleteStatus.Failed);
        }
    }
}
