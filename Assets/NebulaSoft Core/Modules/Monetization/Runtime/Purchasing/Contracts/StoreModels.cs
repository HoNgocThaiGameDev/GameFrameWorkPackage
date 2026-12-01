using System;

namespace NebulaSoft
{
    /// <summary>A catalog product as the store sees it.</summary>
    public sealed class StoreProductDefinition
    {
        public StoreProductDefinition(string key, string storeProductId, ProductType type)
        {
            if (string.IsNullOrWhiteSpace(storeProductId)) throw new ArgumentException("A store product ID is required.", nameof(storeProductId));
            Key = key;
            StoreProductId = storeProductId;
            Type = type;
        }

        /// <summary>Framework catalog key (IAPItem.Key).</summary>
        public string Key { get; }
        /// <summary>Platform store ID (Google Play / App Store product ID).</summary>
        public string StoreProductId { get; }
        public ProductType Type { get; }
    }

    /// <summary>Store metadata for one product.</summary>
    public sealed class StoreProductInfo
    {
        public StoreProductInfo(string storeProductId, ProductType type, decimal price, string isoCurrencyCode,
            string localizedPrice, bool isOwned = false, bool isSubscribed = false)
        {
            StoreProductId = storeProductId;
            Type = type;
            Price = price;
            IsoCurrencyCode = isoCurrencyCode ?? string.Empty;
            LocalizedPrice = localizedPrice ?? string.Empty;
            IsOwned = isOwned;
            IsSubscribed = isSubscribed;
        }

        public string StoreProductId { get; }
        public ProductType Type { get; }
        public decimal Price { get; }
        public string IsoCurrencyCode { get; }
        public string LocalizedPrice { get; }
        /// <summary>Non-consumable owned according to the store.</summary>
        public bool IsOwned { get; }
        public bool IsSubscribed { get; }
    }

    /// <summary>One transaction waiting to be granted and confirmed.</summary>
    public sealed class StorePurchase
    {
        public StorePurchase(string storeProductId, string transactionId, string receipt = null, bool isRestored = false, object nativeOrder = null)
        {
            if (string.IsNullOrWhiteSpace(storeProductId)) throw new ArgumentException("A store product ID is required.", nameof(storeProductId));
            if (string.IsNullOrWhiteSpace(transactionId)) throw new ArgumentException("A transaction ID is required.", nameof(transactionId));
            StoreProductId = storeProductId;
            TransactionId = transactionId;
            Receipt = receipt ?? string.Empty;
            IsRestored = isRestored;
            NativeOrder = nativeOrder;
        }

        public string StoreProductId { get; }
        /// <summary>Store transaction ID. The framework deduplicates grants by it.</summary>
        public string TransactionId { get; }
        public string Receipt { get; }
        public bool IsRestored { get; }
        /// <summary>Adapter-owned SDK object needed to confirm the order. The framework never reads it.</summary>
        public object NativeOrder { get; }
    }

    public sealed class StorePurchaseFailure
    {
        public StorePurchaseFailure(string storeProductId, PurchaseFailureReason reason, string message = null)
        {
            StoreProductId = storeProductId;
            Reason = reason;
            Message = message ?? string.Empty;
        }

        public string StoreProductId { get; }
        public PurchaseFailureReason Reason { get; }
        public string Message { get; }
    }

    public sealed class StoreRestoreResult
    {
        public StoreRestoreResult(bool success, string message = null)
        {
            Success = success;
            Message = message ?? string.Empty;
        }

        public bool Success { get; }
        public string Message { get; }
    }
}
