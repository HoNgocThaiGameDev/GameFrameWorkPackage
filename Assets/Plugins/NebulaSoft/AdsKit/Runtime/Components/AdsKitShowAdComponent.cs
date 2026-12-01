using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using NebulaSoft.CoreLibrary;

namespace NebulaSoft.AdsKit
{
    [AddComponentMenu("NebulaSoft/Ads/Show Ad")]
    [DisallowMultipleComponent]
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, "VoxelBusters.AdsKit", "VoxelBusters.AdsKit", "AdsKitShowAdComponent")]
    public class AdsKitShowAdComponent : ActionTriggerComponent
    {
        #region Fields

        [SerializeField, AdPlacement]
        private     string              m_placement;

        #endregion

        #region Events
        [Space]
        [Header("Events")]
        [Space]
        [SerializeField]
        private UnityEvent<string> m_onShow;

        [SerializeField]
        private UnityEvent<string> m_onFinish;

        [SerializeField]
        private UnityEvent<string> m_onClick;

        [SerializeField]
        private UnityEvent<string, AdReward> m_onReward;

        [SerializeField]
        private UnityEvent<string, Error> m_onError;

        #endregion


        #region Public methods

        public void ShowAd()
        {
            ShowAdInternal();
        }

        public override void ExecuteAction()
        {
            ShowAd();
        }

        #endregion

        #region Private methods

        private void ShowAdInternal()
        {
            if (AdsComponentBridge.Current != null)
            {
                AdsComponentBridge.Current.Show(m_placement,
                    () => { if (this) m_onShow?.Invoke(m_placement); },
                    () => { if (this) m_onClick?.Invoke(m_placement); },
                    reward => { if (this) m_onReward?.Invoke(m_placement, reward); },
                    () => { if (this) m_onFinish?.Invoke(m_placement); },
                    error => { if (this) SendErrorEvent(error); });
                IsDone = true;
                return;
            }
            if (string.IsNullOrEmpty(m_placement))
            {
                SendErrorEvent(new Error($"Placement is null or empty."));
                return;
            }

            if (!AdsManager.IsInitialised)
            {
                SendErrorEvent(new Error($"Ads Kit not initialised. Either initialise with AdsKitIniitialiseComponent or AdsKitManager.Initialise"));
                return;
            }

            IsDone = true;
            var operation = AdsManager.ShowAd(m_placement);

            operation.OnAdStart += (adContent) =>
            {
                m_onShow?.Invoke(adContent.Placement);
            };

            operation.OnAdClick += (adContent) =>
            {
                m_onClick?.Invoke(adContent.Placement);
            };

            operation.OnAdFinish += (adContent) =>
            {
                m_onFinish?.Invoke(adContent.Placement);
            };

            operation.OnAdReward += ((AdContent adContent, AdReward adReward) data) =>
            {
                m_onReward?.Invoke(data.adContent.Placement, data.adReward);
            };

            operation.OnComplete += (op) =>
            {
                if(op.Error != null)
                {
                    SendErrorEvent(((AdContent)op).Error);
                }
            };
        }

        private void SendErrorEvent(Error error)
        {
            DebugLogger.LogError(AdsKitSettings.Domain, error.Description);
            m_onError?.Invoke(m_placement, error);
        }

        #endregion
    }
}