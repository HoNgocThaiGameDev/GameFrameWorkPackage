using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using VoxelBusters.AdsKit.Adapters;
using VoxelBusters.CoreLibrary;

namespace VoxelBusters.AdsKit
{
    public class InitialiseAfterConsentOperation : AsyncOperation<InitialiseResult>
    {
        #region Fields

        private IConsentFormProvider m_consentFormProvider;
        private Func<ApplicationPrivacyConfiguration, IAsyncOperation<InitialiseResult>> m_initialiseFunc;


        #endregion

        #region Constructors

        internal InitialiseAfterConsentOperation(IConsentFormProvider consentFormProvider, Func<ApplicationPrivacyConfiguration, IAsyncOperation<InitialiseResult>> initialiseFunc)
        {
            Assert.IsArgNotNull(consentFormProvider, nameof(consentFormProvider));

            m_consentFormProvider   = consentFormProvider;
            m_initialiseFunc        = initialiseFunc;
        }

        #endregion

        #region Base class methods

        protected override void OnStart()
        {
            bool answered = false;
            m_consentFormProvider.ShowConsentForm(callback: (result, error) =>
            {
                if (answered || IsDone) return;
                answered = true;
                if (error != null) { SetIsCompleted(error); return; }
                if (result == null || !result.CanRequestAds) { SetIsCompleted(AdError.ConsentNotAvailable()); return; }
                var operation = m_initialiseFunc(result);
                if (operation == null) { SetIsCompleted(AdError.InitializationError("No initialization operation was created.")); return; }
                bool completed = false;
                void Complete(IAsyncOperation<InitialiseResult> value)
                {
                    if (completed || IsDone) return;
                    completed = true;
                    if (value.Error == null) SetIsCompleted(value.Result);
                    else SetIsCompleted(value.Error);
                }
                operation.OnComplete += Complete;
                if (operation.IsDone) Complete(operation);
            });
        }

        #endregion
    }
}