using System;
using System.Collections.Generic;

namespace NebulaSoft
{
    /// <summary>
    /// Store adapter port. One implementation per purchasing SDK (Unity IAP, RevenueCat, a native
    /// store, a simulator). Adapters know nothing about rewards, saves or UI: the framework grants
    /// rewards, persists them and only then calls <see cref="ConfirmPurchase"/>.
    /// </summary>
    /// <remarks>
    /// Raise every event on the Unity main thread. A purchase that is never confirmed must be
    /// delivered again through <see cref="PurchasePending"/> (for example after the next
    /// <see cref="Initialize"/>), so a crash between payment and reward cannot lose the order.
    /// </remarks>
    public interface IIAPStore : IDisposable
    {
        /// <summary>Stable adapter id for logs and analytics, e.g. "unity-iap", "simulated".</summary>
        string Id { get; }

        event Action Initialized;
        event Action<string> InitializationFailed;

        /// <summary>A paid or restored transaction waiting for the framework to grant it.</summary>
        event Action<StorePurchase> PurchasePending;

        /// <summary>A purchase started with <see cref="Purchase"/> did not complete.</summary>
        event Action<StorePurchaseFailure> PurchaseFailed;

        /// <summary>Restore finished. Restored transactions arrive before this through <see cref="PurchasePending"/>.</summary>
        event Action<StoreRestoreResult> RestoreFinished;

        /// <summary>Connects to the store. Completes through <see cref="Initialized"/> or <see cref="InitializationFailed"/>.</summary>
        void Initialize(IReadOnlyList<StoreProductDefinition> products);

        void Purchase(string storeProductId);

        /// <summary>Acknowledges a transaction after its rewards were saved.</summary>
        void ConfirmPurchase(StorePurchase purchase);

        void RestorePurchases();

        /// <summary>Store metadata for a product, or null when the store does not know it.</summary>
        StoreProductInfo GetProduct(string storeProductId);
    }
}
