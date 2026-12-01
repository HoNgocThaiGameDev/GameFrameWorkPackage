using UnityEngine;

namespace NebulaSoft
{
    /// <summary>Retries the store connection after IAP initialization fails, with backoff, and
    /// immediately when the app regains focus. Lives on the Initializer object and disables
    /// itself once IAP is initialized, so it costs nothing while the store is healthy.</summary>
    [AddComponentMenu("")]
    [DisallowMultipleComponent]
    internal sealed class IAPReconnectAgent : MonoBehaviour
    {
        // While the device reports no network at all, re-check cheaply instead of burning a
        // backoff step on an attempt that cannot succeed.
        private const float OFFLINE_RECHECK_SECONDS = 5f;

        private static IAPReconnectAgent instance;

        private double nextAttemptAt = double.MaxValue;

        internal static bool IsScheduled => instance != null && instance.enabled;

        internal static void Schedule(float delaySeconds)
        {
            GameObject host = Initializer.GameObject;
            if (host == null) return; // No bootstrap (edit-mode tests, custom hosts): nothing to drive retries.

            if (instance == null)
            {
                instance = host.GetComponent<IAPReconnectAgent>();
                if (instance == null) instance = host.AddComponent<IAPReconnectAgent>();
            }

            instance.nextAttemptAt = Time.realtimeSinceStartupAsDouble + Mathf.Max(0f, delaySeconds);
            instance.enabled = true;
        }

        internal static void Stop()
        {
            if (instance == null) return;
            instance.nextAttemptAt = double.MaxValue;
            instance.enabled = false;
        }

        private void Update()
        {
            if (Time.realtimeSinceStartupAsDouble >= nextAttemptAt) TryNow();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            // Returning from settings (Wi-Fi turned on, store account fixed) retries at once.
            if (hasFocus && enabled) TryNow();
        }

        private void TryNow()
        {
            double now = Time.realtimeSinceStartupAsDouble;

            if (IAPManager.IsInitialized) { Stop(); return; }

            if (Application.internetReachability == NetworkReachability.NotReachable)
            {
                nextAttemptAt = now + OFFLINE_RECHECK_SECONDS;
                return;
            }

            // Wait for the result: OnInitializationFailed schedules the next attempt and
            // OnModuleInitialized stops the agent.
            nextAttemptAt = double.MaxValue;
            if (IAPManager.TryRestartInitialization()) return;

            // Not started (purchase/restore in progress, already connecting, or misconfigured):
            // look again after the current backoff step.
            if (!IAPManager.IsInitializing)
                nextAttemptAt = now + IAPManager.GetReconnectDelaySeconds(IAPManager.FailedInitializationAttempts);
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;
    }
}
