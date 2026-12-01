using UnityEngine;

namespace NebulaSoft
{
    [CreateAssetMenu(fileName = "Simulated IAP Store", menuName = "NebulaSoft/IAP Stores/Simulated Store")]
    public sealed class SimulatedIAPStoreConfig : IAPStoreConfig
    {
        [SerializeField, Tooltip("Report this error instead of connecting. Leave empty to connect.")]
        string initializationError;
        [SerializeField] bool failPurchases;
        [SerializeField] PurchaseFailureReason failureReason = PurchaseFailureReason.UserCancelled;
        [SerializeField] float price = 0.99f;
        [SerializeField] string isoCurrencyCode = "USD";

        public override IIAPStore CreateStore()
        {
            return new SimulatedIAPStore
            {
                InitializationError = initializationError,
                PurchaseFailure = failPurchases ? failureReason : (PurchaseFailureReason?)null,
                Price = (decimal)price,
                IsoCurrencyCode = isoCurrencyCode,
            };
        }
    }
}
