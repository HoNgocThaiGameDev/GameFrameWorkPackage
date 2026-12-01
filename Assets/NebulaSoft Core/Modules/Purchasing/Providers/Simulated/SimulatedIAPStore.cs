using System;
using System.Collections.Generic;

namespace NebulaSoft
{
    /// <summary>
    /// In-memory store for the Editor, QA builds and tests. While the instance lives it behaves like
    /// a real store: unconfirmed purchases are delivered again on the next <see cref="Initialize"/>,
    /// and restore replays the original transaction of each owned non-consumable. Nothing persists
    /// across app launches.
    /// </summary>
    public sealed class SimulatedIAPStore : IIAPStore
    {
        private readonly Dictionary<string, StoreProductDefinition> products = new Dictionary<string, StoreProductDefinition>(StringComparer.Ordinal);
        private readonly Dictionary<string, StorePurchase> unconfirmed = new Dictionary<string, StorePurchase>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> ownedTransactions = new Dictionary<string, string>(StringComparer.Ordinal);
        private bool disposed;

        public string Id => "simulated";

        /// <summary>When set, <see cref="Initialize"/> reports this failure instead of connecting.</summary>
        public string InitializationError { get; set; }
        /// <summary>When set, purchases fail with this reason.</summary>
        public PurchaseFailureReason? PurchaseFailure { get; set; }
        public decimal Price { get; set; } = 0.99m;
        public string IsoCurrencyCode { get; set; } = "USD";

        public bool IsInitialized { get; private set; }
        public int ConfirmedCount { get; private set; }
        public IReadOnlyCollection<StorePurchase> UnconfirmedPurchases => unconfirmed.Values;

        public event Action Initialized;
        public event Action<string> InitializationFailed;
        public event Action<StorePurchase> PurchasePending;
        public event Action<StorePurchaseFailure> PurchaseFailed;
        public event Action<StoreRestoreResult> RestoreFinished;

        public void Initialize(IReadOnlyList<StoreProductDefinition> catalog)
        {
            if (disposed) return;
            if (!string.IsNullOrEmpty(InitializationError))
            {
                InitializationFailed?.Invoke(InitializationError);
                return;
            }

            products.Clear();
            if (catalog != null)
                foreach (StoreProductDefinition product in catalog)
                    if (product != null) products[product.StoreProductId] = product;

            IsInitialized = true;
            Initialized?.Invoke();

            // A real store redelivers orders that were paid but never acknowledged.
            foreach (StorePurchase purchase in new List<StorePurchase>(unconfirmed.Values))
                PurchasePending?.Invoke(purchase);
        }

        public void Purchase(string storeProductId)
        {
            if (disposed) return;
            if (!IsInitialized)
            {
                PurchaseFailed?.Invoke(new StorePurchaseFailure(storeProductId, PurchaseFailureReason.StoreNotConnected));
                return;
            }
            if (storeProductId == null || !products.ContainsKey(storeProductId))
            {
                PurchaseFailed?.Invoke(new StorePurchaseFailure(storeProductId, PurchaseFailureReason.ProductUnavailable));
                return;
            }
            if (PurchaseFailure.HasValue)
            {
                PurchaseFailed?.Invoke(new StorePurchaseFailure(storeProductId, PurchaseFailure.Value, "Simulated failure."));
                return;
            }

            var purchase = new StorePurchase(storeProductId, "sim_" + Guid.NewGuid().ToString("N"));
            unconfirmed[purchase.TransactionId] = purchase;
            PurchasePending?.Invoke(purchase);
        }

        public void ConfirmPurchase(StorePurchase purchase)
        {
            if (purchase == null || !unconfirmed.Remove(purchase.TransactionId)) return;
            ConfirmedCount++;
            if (products.TryGetValue(purchase.StoreProductId, out StoreProductDefinition product) && product.Type != ProductType.Consumable)
                ownedTransactions[purchase.StoreProductId] = purchase.TransactionId;
        }

        public void RestorePurchases()
        {
            if (disposed) return;
            if (!IsInitialized)
            {
                RestoreFinished?.Invoke(new StoreRestoreResult(false, "Store is not connected."));
                return;
            }
            foreach (KeyValuePair<string, string> owned in new List<KeyValuePair<string, string>>(ownedTransactions))
                PurchasePending?.Invoke(new StorePurchase(owned.Key, owned.Value, isRestored: true));
            RestoreFinished?.Invoke(new StoreRestoreResult(true));
        }

        public StoreProductInfo GetProduct(string storeProductId)
        {
            if (storeProductId == null || !products.TryGetValue(storeProductId, out StoreProductDefinition product)) return null;
            bool owned = ownedTransactions.ContainsKey(storeProductId);
            return new StoreProductInfo(storeProductId, product.Type, Price, IsoCurrencyCode,
                IsoCurrencyCode + " " + Price.ToString(System.Globalization.CultureInfo.InvariantCulture),
                isOwned: owned && product.Type == ProductType.NonConsumable,
                isSubscribed: owned && product.Type == ProductType.Subscription);
        }

        public void Dispose()
        {
            disposed = true;
            IsInitialized = false;
            Initialized = null;
            InitializationFailed = null;
            PurchasePending = null;
            PurchaseFailed = null;
            RestoreFinished = null;
        }
    }
}
