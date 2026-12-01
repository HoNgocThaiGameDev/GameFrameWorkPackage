using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace NebulaSoft
{
    /// <summary>
    /// Connects any <see cref="IIAPStore"/> adapter to <see cref="IAPManager"/>. The adapter only
    /// talks to its SDK; this class owns the framework rules: grant and save rewards before the
    /// store confirms, deduplicate by transaction, restore entitlements without granting rewards
    /// again, analytics and the loading panel.
    /// </summary>
    public sealed class IAPStoreWrapper : IAPWrapper
    {
        private const float RESTORE_MESSAGE_SECONDS = 1.25f;

        private readonly IIAPStore store;
        private readonly bool ownsStore;
        private bool disposed;
        private int restoredEntitlements;

        /// <param name="ownsStore">Dispose the store with this wrapper. False for a store injected by the caller.</param>
        public IAPStoreWrapper(IIAPStore store, bool ownsStore = true)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            this.ownsStore = ownsStore;
            store.Initialized += OnInitialized;
            store.InitializationFailed += OnInitializationFailed;
            store.PurchasePending += OnPurchasePending;
            store.PurchaseFailed += OnPurchaseFailed;
            store.RestoreFinished += OnRestoreFinished;
        }

        public IIAPStore Store => store;

        public override Task Init(IAPSettings settings)
        {
            store.Initialize(BuildCatalog(settings));
            return Task.CompletedTask;
        }

        /// <summary>Store definitions for the current platform's product IDs.</summary>
        public static List<StoreProductDefinition> BuildCatalog(IAPSettings settings)
        {
            var catalog = new List<StoreProductDefinition>();
            if (settings?.StoreItems == null) return catalog;
            foreach (IAPItem item in settings.StoreItems)
                if (item != null && !string.IsNullOrWhiteSpace(item.ID))
                    catalog.Add(new StoreProductDefinition(item.Key, item.ID, item.ProductType));
            return catalog;
        }

        public override void BuyProduct(string key)
        {
            IAPItem item = IAPManager.GetIAPItemByKey(key);
            if (item == null || string.IsNullOrWhiteSpace(item.ID))
            {
                IAPManager.OnPurchaseFailed(key, PurchaseFailureReason.ProductUnavailable);
                EndActivePurchase();
                return;
            }

            IAPManager.Safely(() => AnalyticsController.OnIAPClicked(item));
            IAPManager.Safely(() =>
            {
                SystemMessage.ShowLoadingPanel();
                SystemMessage.ChangeLoadingMessage("Payment in progress..");
            });
            store.Purchase(item.ID);
        }

        public override void RestorePurchases()
        {
            restoredEntitlements = 0;
            IAPManager.Safely(() =>
            {
                SystemMessage.ShowLoadingPanel();
                SystemMessage.ChangeLoadingMessage("Checking purchases..");
            });
            store.RestorePurchases();
        }

        public override ProductData GetProductData(string key)
        {
            IAPItem item = IAPManager.GetIAPItemByKey(key);
            if (item == null) return null;
            StoreProductInfo info = store.GetProduct(item.ID);
            return info != null ? new ProductData(info) : new ProductData(item.ProductType);
        }

        public override bool IsSubscribed(string key)
        {
            IAPItem item = IAPManager.GetIAPItemByKey(key);
            return item != null && (store.GetProduct(item.ID)?.IsSubscribed ?? false);
        }

        public override bool IsPurchased(string id)
        {
            return store.GetProduct(id)?.IsOwned ?? false;
        }

        public override void Dispose()
        {
            if (disposed) return;
            disposed = true;
            store.Initialized -= OnInitialized;
            store.InitializationFailed -= OnInitializationFailed;
            store.PurchasePending -= OnPurchasePending;
            store.PurchaseFailed -= OnPurchaseFailed;
            store.RestoreFinished -= OnRestoreFinished;
            if (ownsStore) store.Dispose();
        }

        private void OnInitialized()
        {
            if (!disposed) IAPManager.OnModuleInitialized();
        }

        private void OnInitializationFailed(string message)
        {
            if (!disposed) IAPManager.OnInitializationFailed(message);
        }

        private void OnPurchasePending(StorePurchase purchase)
        {
            if (disposed || purchase == null) return;
            IAPItem item = IAPManager.GetIAPItem(purchase.StoreProductId);
            if (item == null)
            {
                // Left unconfirmed so a later build that knows the product can still grant it.
                Debug.LogWarning("[IAP]: Store delivered an unknown product: " + purchase.StoreProductId);
                return;
            }

            if (purchase.IsRestored)
            {
                RestoreEntitlement(item, purchase);
                return;
            }

            bool active = IAPManager.ActivePurchaseKey == item.Key;
            string transactionHash = IAPIntegration.GetTransactionIdHash(purchase.TransactionId) + ":" + purchase.StoreProductId;
            bool alreadyGranted = IAPManager.IsIAPTransactionFulfilled(transactionHash);
            bool granted = false;
            try
            {
                granted = IAPManager.TryFulfillPurchase(item, transactionHash);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }

            if (granted)
            {
                if (!alreadyGranted) IAPManager.Safely(() => TrackPurchase(item, purchase));
                ConfirmSafely(purchase);
            }
            else if (active)
            {
                // Not confirmed: the store delivers the order again and the grant is retried.
                IAPManager.OnPurchaseFailed(item.Key, PurchaseFailureReason.Unknown);
            }

            if (active) EndActivePurchase();
        }

        private void RestoreEntitlement(IAPItem item, StorePurchase purchase)
        {
            if (item.ProductType != ProductType.Consumable)
            {
                IAPManager.Safely(item.OnProductRestored);
                restoredEntitlements++;
            }
            ConfirmSafely(purchase);
        }

        private void OnPurchaseFailed(StorePurchaseFailure failure)
        {
            if (disposed || failure == null) return;
            IAPItem item = IAPManager.GetIAPItem(failure.StoreProductId);
            // TrackEvent directly: AnalyticsController.OnIAPFailed only exists with MODULE_IAP.
            if (item != null)
                IAPManager.Safely(() => AnalyticsController.TrackEvent(AnalyticsEventType.IAPFailed,
                    new PurchaseFailEvent { Item = item, FailureReason = failure.Reason }));
            if (!string.IsNullOrEmpty(failure.Message))
                Debug.LogWarning("[IAP]: Purchase failed (" + failure.Reason + "): " + failure.Message);

            IAPManager.OnPurchaseFailed(item?.Key ?? IAPManager.ActivePurchaseKey, failure.Reason);
            if (IAPManager.IsPurchaseInProgress) EndActivePurchase();
        }

        private void OnRestoreFinished(StoreRestoreResult result)
        {
            if (disposed || result == null || !IAPManager.IsRestoreInProgress) return;
            if (result.Success)
            {
                IAPManager.Safely(SaveController.SaveChecked);
                IAPManager.FinishRestorePurchases();
                IAPManager.OnPurchasesRestored();
                ShowRestoreMessage(restoredEntitlements > 0 ? "Purchases restored!" : "No previous purchases found.");
            }
            else
            {
                IAPManager.FinishRestorePurchases();
                string reason = string.IsNullOrWhiteSpace(result.Message) ? "Please try again." : result.Message;
                ShowRestoreMessage("Could not restore purchases: " + reason);
            }
        }

        private void ConfirmSafely(StorePurchase purchase)
        {
            try { store.ConfirmPurchase(purchase); }
            catch (Exception exception)
            {
                // Rewards are already saved; the store retries the acknowledgement.
                Debug.LogWarning("[IAP]: Store confirmation remains pending: " + exception.Message);
            }
        }

        private void TrackPurchase(IAPItem item, StorePurchase purchase)
        {
            StoreProductInfo info = store.GetProduct(purchase.StoreProductId);
            var data = new PurchaseEvent
            {
                Item = item,
                Receipt = purchase.Receipt,
                StoreSpecificId = purchase.StoreProductId,
                LocalizedPrice = info != null ? (float)info.Price : 0f,
                IsoCurrencyCode = info?.IsoCurrencyCode ?? string.Empty,
            };
            AnalyticsController.TrackEvent(AnalyticsEventType.IAPPurchased, data);
        }

        private static void EndActivePurchase()
        {
            IAPManager.FinishPurchase();
            IAPManager.Safely(SystemMessage.HideLoadingPanel);
        }

        private static void ShowRestoreMessage(string message)
        {
            try
            {
                SystemMessage.ChangeLoadingMessage(message);
                Tween.DelayedCall(RESTORE_MESSAGE_SECONDS, SystemMessage.HideLoadingPanel, unscaledTime: true);
            }
            catch (Exception exception)
            {
                // Without a running Tween (tests, early shutdown) hide right away instead.
                Debug.LogWarning("[IAP]: Restore message could not be scheduled: " + exception.Message);
                IAPManager.Safely(SystemMessage.HideLoadingPanel);
            }
        }
    }
}
