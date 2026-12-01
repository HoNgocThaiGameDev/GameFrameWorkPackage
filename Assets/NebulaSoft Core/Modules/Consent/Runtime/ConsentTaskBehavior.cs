using UnityEngine;

namespace NebulaSoft
{
    /// <summary>
    /// Startup consent step for any CMP. Add it to the SDKs prefab (in place of UMPTaskBehavior)
    /// and assign a <see cref="ConsentProviderConfig"/> asset.
    /// </summary>
    public sealed class ConsentTaskBehavior : MonoBehaviour, ISDKTaskBehavior
    {
        [SerializeField] bool isEnabled = true;
        [SerializeField] ConsentProviderConfig provider;

        public bool IsEnabled => isEnabled;
        public ConsentProviderConfig ProviderConfig => provider;

        public LoadingTask Task { get; private set; }

        public void Init(SDKInitializer initializer)
        {
            Task = new ConsentLoadingTask(CreateProvider);
        }

        private IConsentProvider CreateProvider()
        {
            if (!isEnabled)
            {
                Debug.Log("[Loading]: Consent step is disabled.");
                return null;
            }
            if (provider == null)
            {
                Debug.LogWarning("[Loading]: ConsentTaskBehavior has no provider asset.");
                return null;
            }
            return provider.CreateProvider();
        }
    }
}
