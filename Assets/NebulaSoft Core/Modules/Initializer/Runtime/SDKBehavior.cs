using UnityEngine;

namespace NebulaSoft
{
    public abstract class SDKBehavior : MonoBehaviour
    {
        public virtual void Shutdown() { }
        public virtual void Init() { }

        /// <summary>Every startup consent task (UMP, ATT, ...) finished without failing or timing out.
        /// Can also arrive after <see cref="OnConsentUnavailable"/> when a timed-out task reports its
        /// answer later (the player kept reading the consent form). Called at most once per startup.</summary>
        public abstract void OnUserConsentReceived();

        /// <summary>At least one startup consent task failed or timed out (offline first launch,
        /// consent form error, or the player refused ad consent). Start only services that do not
        /// need advertising/tracking consent. Called at most once per startup; if a later retry
        /// succeeds, <see cref="OnUserConsentReceived"/> still follows.</summary>
        public virtual void OnConsentUnavailable() { }
    }
}
