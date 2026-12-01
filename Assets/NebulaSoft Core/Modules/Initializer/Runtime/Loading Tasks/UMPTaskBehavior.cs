using System.Collections.Generic;
using UnityEngine;


namespace NebulaSoft
{
    public sealed class UMPTaskBehavior : MonoBehaviour, ISDKTaskBehavior
    {
        [SerializeField] bool isUMPEnabled = true;
        public bool IsUMPEnabled => isUMPEnabled;

        [ShowIf("isUMPEnabled")]
        [Tooltip("Set TagForUnderAgeOfConsent (TFUA) to indicate whether a user is under the age of consent. Consent is not requested from the user when TFUA is set to true. Mixed audience apps should set this parameter for child users to ensure consent is not requested.")]
        [SerializeField] bool umpTagForUnderAgeOfConsent = false;
        public bool UMPTagForUnderAgeOfConsent => umpTagForUnderAgeOfConsent;

        [Space]
        [ShowIf("isUMPEnabled")]
        [SerializeField] bool umpDebugMode = false;
        public bool UMPDebugMode => umpDebugMode;

        [ShowIf("isUMPEnabled")]
        [SerializeField] DebugGeography umpDebugGeography;
        public DebugGeography UMPDebugGeography => umpDebugGeography;

        [ShowIf("isUMPEnabled")]
        [SerializeField] List<string> testDevices;
        public List<string> TestDevices => testDevices;

        private SDKInitializer initializer;

        private LoadingTask task;
        public LoadingTask Task => task;

        public void Init(SDKInitializer initializer)
        {
            this.initializer = initializer;

            task = new UMPLoadingTask(initializer, this);
        }

        /// <summary>UMP consent step. Runs the shared <see cref="ConsentLoadingTask"/> flow with a
        /// <see cref="UmpConsentProvider"/> built from this behavior's settings.</summary>
        public sealed class UMPLoadingTask : ConsentLoadingTask
        {
            private SDKInitializer initializer;
            private UMPTaskBehavior behavior;

            public UMPLoadingTask(SDKInitializer initializer, UMPTaskBehavior behavior) : base()
            {
                this.initializer = initializer;
                this.behavior = behavior;
            }

            public override void OnTaskActivated()
            {
                if(!behavior.isUMPEnabled)
                {
                    Debug.Log("[Loading]: UMP is disabled, skipping task.");

                    CompleteTask(CompleteStatus.Skipped);

                    return;
                }

                if (!UmpConsentProvider.IsAvailable)
                {
                    Debug.Log("[Loading]: UMP SDK is missing, skipping task.");

                    CompleteTask(CompleteStatus.Skipped);

                    return;
                }

                base.OnTaskActivated();
            }

            protected override IConsentProvider CreateProvider()
            {
                return behavior.CreateProvider();
            }
        }

        /// <summary>Provider with this behavior's UMP settings.</summary>
        public UmpConsentProvider CreateProvider()
        {
            return new UmpConsentProvider(umpTagForUnderAgeOfConsent, umpDebugMode, umpDebugGeography, testDevices);
        }

        public enum DebugGeography
        {
            Disabled = 0,
            EEA = 1,
            NotEEA = 2
        }
    }
}
