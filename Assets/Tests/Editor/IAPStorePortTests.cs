using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace NebulaSoft.Tests
{
    /// <summary>IAP through the <see cref="IIAPStore"/> port, with the store injected (no reflection on IAPManager).</summary>
    public sealed class IAPStorePortTests
    {
        private const BindingFlags Flags = BindingFlags.Static | BindingFlags.NonPublic;
        private IAPSettings settings;
        private RewardsSet rewards;
        private CountingStoreReward reward;
        private IAPItem consumable;
        private IAPItem noAds;
        private SimulatedIAPStore store;
        private string directory;
        private object previousSave, previousLoaded, previousPath, previousSaveRequired;

        [SetUp]
        public void SetUp()
        {
            Unload();
            previousSave = typeof(SaveController).GetField("globalSave", Flags).GetValue(null);
            previousLoaded = typeof(SaveController).GetField("isSaveLoaded", Flags).GetValue(null);
            previousSaveRequired = typeof(SaveController).GetField("isSaveRequired", Flags).GetValue(null);
            previousPath = typeof(Serializer).GetField("persistentDataPath", Flags).GetValue(null);
            var global = new GlobalSave();
            global.Init(0);
            SetStatic(typeof(SaveController), "globalSave", global);
            SetStatic(typeof(SaveController), "isSaveLoaded", true);
            directory = Path.Combine(Path.GetTempPath(), "NebulaIAPPort_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            SetStatic(typeof(Serializer), "persistentDataPath", directory);

            // Catalog fixture: serialized fields have no public setters.
            rewards = ScriptableObject.CreateInstance<RewardsSet>();
            reward = new CountingStoreReward();
            rewards.Rewards.Add(reward);
            consumable = Item("{\"key\":\"coins\",\"useLegacyKey\":false,\"androidID\":\"com.test.coins\",\"iOSID\":\"com.test.coins.ios\",\"productType\":0}", rewards);
            noAds = Item("{\"key\":\"no_ads\",\"useLegacyKey\":false,\"androidID\":\"com.test.noads\",\"iOSID\":\"com.test.noads.ios\",\"productType\":1}", null);
            settings = ScriptableObject.CreateInstance<IAPSettings>();
            typeof(IAPSettings).GetField("storeItems", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(settings, new[] { consumable, noAds });

            store = new SimulatedIAPStore();
            IAPManager.Init(settings, store);
        }

        [TearDown]
        public void TearDown()
        {
            Unload();
            store.Dispose();
            UnityEngine.Object.DestroyImmediate(settings);
            UnityEngine.Object.DestroyImmediate(rewards);
            SetStatic(typeof(SaveController), "globalSave", previousSave);
            SetStatic(typeof(SaveController), "isSaveLoaded", previousLoaded);
            SetStatic(typeof(Serializer), "persistentDataPath", previousPath);
            SetStatic(typeof(SaveController), "isSaveRequired", previousSaveRequired);
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }

        [Test]
        public void InjectedStore_ConnectsWithThePlatformCatalog()
        {
            Assert.That(IAPManager.IsInitialized, Is.True);
            Assert.That(IAPManager.StoreId, Is.EqualTo("simulated"));
            Assert.That(store.GetProduct(consumable.ID), Is.Not.Null);
            Assert.That(IAPManager.GetProductData("coins").GetLocalPrice(), Is.EqualTo("USD 0.99"));
        }

        [Test]
        public void Purchase_GrantsOnce_ThenConfirmsTheStore()
        {
            string completed = null;
            IAPManager.ProductPurchaseCompleted += key => completed = key;

            IAPManager.BuyProduct("coins");

            Assert.That(reward.Count, Is.EqualTo(1));
            Assert.That(store.ConfirmedCount, Is.EqualTo(1));
            Assert.That(store.UnconfirmedPurchases, Is.Empty);
            Assert.That(completed, Is.EqualTo("coins"));
            Assert.That(IAPManager.IsPurchaseInProgress, Is.False);
        }

        [Test]
        public void FailedGrant_LeavesTheOrderUnconfirmed_AndRedeliveryGrantsOnce()
        {
            reward.Fail = true;
            PurchaseFailureReason? failure = null;
            IAPManager.ProductPurchaseFailed += (_, reason) => failure = reason;
            UnityEngine.TestTools.LogAssert.Expect(LogType.Exception, new System.Text.RegularExpressions.Regex("reward failed"));

            IAPManager.BuyProduct("coins");

            Assert.That(failure, Is.EqualTo(PurchaseFailureReason.Unknown));
            Assert.That(store.ConfirmedCount, Is.Zero);
            Assert.That(store.UnconfirmedPurchases, Has.Count.EqualTo(1));
            Assert.That(IAPManager.IsPurchaseInProgress, Is.False);

            // The store redelivers on the next connection; the grant resumes and confirms once.
            reward.Fail = false;
            store.Initialize(IAPStoreWrapper.BuildCatalog(settings));
            store.Initialize(IAPStoreWrapper.BuildCatalog(settings));

            Assert.That(reward.Count, Is.EqualTo(1));
            Assert.That(store.ConfirmedCount, Is.EqualTo(1));
            Assert.That(store.UnconfirmedPurchases, Is.Empty);
        }

        [Test]
        public void StoreFailure_ReportsReason_AndReleasesThePurchaseLock()
        {
            store.PurchaseFailure = PurchaseFailureReason.UserCancelled;
            PurchaseFailureReason? failure = null;
            IAPManager.ProductPurchaseFailed += (_, reason) => failure = reason;

            IAPManager.BuyProduct("coins");

            Assert.That(failure, Is.EqualTo(PurchaseFailureReason.UserCancelled));
            Assert.That(reward.Count, Is.Zero);
            Assert.That(IAPManager.IsPurchaseInProgress, Is.False);
        }

        [Test]
        public void NonConsumable_IsOwnedAfterPurchase_AndRestoreDoesNotGrantAgain()
        {
            IAPManager.BuyProduct("no_ads");
            Assert.That(IAPManager.IsPurchased("no_ads"), Is.True);

            int restored = 0;
            IAPManager.PurchasesRestored += () => restored++;
            IAPManager.RestorePurchases();

            Assert.That(restored, Is.EqualTo(1));
            Assert.That(IAPManager.IsRestoreInProgress, Is.False);
            Assert.That(noAds.TimesPurchased, Is.EqualTo(1));
        }

        [Test]
        public void ConnectionFailure_IsReportedAndCounted()
        {
            Unload();
            var offline = new SimulatedIAPStore { InitializationError = "offline" };
            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Initialization failed: offline"));

            IAPManager.Init(settings, offline);

            Assert.That(IAPManager.IsInitialized, Is.False);
            Assert.That(IAPManager.IsInitializing, Is.False);
            Assert.That(IAPManager.FailedInitializationAttempts, Is.EqualTo(1));
            Unload();
            offline.Dispose();
        }

        [Test]
        public void StoreConfigAsset_CreatesTheConfiguredAdapter()
        {
            var config = ScriptableObject.CreateInstance<SimulatedIAPStoreConfig>();
            try
            {
                IIAPStore created = config.CreateStore();
                Assert.That(created, Is.InstanceOf<SimulatedIAPStore>());
                Assert.That(config.Validate(), Is.Empty);
                created.Dispose();
            }
            finally { UnityEngine.Object.DestroyImmediate(config); }
        }

        private static IAPItem Item(string json, RewardsSet set)
        {
            var item = JsonUtility.FromJson<IAPItem>(json);
            if (set != null) typeof(IAPItem).GetField("rewardsSet", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(item, set);
            return item;
        }

        private static void SetStatic(Type type, string field, object value) => type.GetField(field, Flags).SetValue(null, value);
        private static void Unload() => typeof(IAPManager).GetMethod("UnloadStatic", Flags).Invoke(null, null);

        [Serializable]
        private sealed class CountingStoreReward : Reward
        {
            public int Count;
            public bool Fail;
            public override void ApplyReward()
            {
                if (Fail) throw new InvalidOperationException("reward failed");
                Count++;
            }
        }
    }
}
