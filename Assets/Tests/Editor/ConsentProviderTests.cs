using System;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace NebulaSoft.Tests
{
    public sealed class ConsentProviderTests
    {
        [SetUp]
        public void SetUp() => ResetConsentData();

        [TearDown]
        public void TearDown() => ResetConsentData();

        [Test]
        public void Granted_CompletesTask_AndRegistersProvider()
        {
            var provider = new FakeConsentProvider();
            var task = new ConsentLoadingTask(() => provider);

            task.Activate();
            provider.Answer(new ConsentResult(true, ConsentStatus.Obtained));

            Assert.That(task.Status, Is.EqualTo(LoadingTask.CompleteStatus.Completed));
            Assert.That(ConsentData.IsConsentGiven, Is.True);
            Assert.That(ConsentData.Provider, Is.SameAs(provider));
        }

        [Test]
        public void Refused_FailsTask_AndKeepsAdsOff()
        {
            var provider = new FakeConsentProvider();
            var task = new ConsentLoadingTask(() => provider);
            LogAssert.Expect(LogType.Warning, new Regex("without permission to request ads"));

            task.Activate();
            provider.Answer(new ConsentResult(false, ConsentStatus.Required));

            Assert.That(task.Status, Is.EqualTo(LoadingTask.CompleteStatus.Failed));
            Assert.That(ConsentData.IsConsentGiven, Is.False);
        }

        [Test]
        public void RefreshError_WithStoredConsent_StillAllowsAds()
        {
            var provider = new FakeConsentProvider();
            var task = new ConsentLoadingTask(() => provider);
            LogAssert.Expect(LogType.Warning, new Regex("using the stored consent state"));

            task.Activate();
            provider.Answer(new ConsentResult(true, ConsentStatus.Obtained, "offline"));

            Assert.That(task.Status, Is.EqualTo(LoadingTask.CompleteStatus.Completed));
            Assert.That(ConsentData.IsConsentGiven, Is.True);
        }

        [Test]
        public void ProviderError_FailsTask()
        {
            var provider = new FakeConsentProvider();
            var task = new ConsentLoadingTask(() => provider);
            LogAssert.Expect(LogType.Error, new Regex("Failed to gather consent .*form error"));

            task.Activate();
            provider.Answer(new ConsentResult(false, ConsentStatus.Unknown, "form error"));

            Assert.That(task.Status, Is.EqualTo(LoadingTask.CompleteStatus.Failed));
        }

        [Test]
        public void AnswerAfterTimeout_IsReportedLate()
        {
            var provider = new FakeConsentProvider();
            var task = new ConsentLoadingTask(() => provider);
            task.Activate();
            task.CheckTimeout(double.MaxValue);
            Assert.That(task.Status, Is.EqualTo(LoadingTask.CompleteStatus.TimedOut));

            provider.Answer(new ConsentResult(true, ConsentStatus.Obtained));

            Assert.That(task.Status, Is.EqualTo(LoadingTask.CompleteStatus.TimedOut));
            Assert.That(task.LateStatus, Is.EqualTo(LoadingTask.CompleteStatus.Completed));
            Assert.That(ConsentData.IsConsentGiven, Is.True);
        }

        [Test]
        public void NoProvider_SkipsTask()
        {
            var task = new ConsentLoadingTask(() => null);
            task.Activate();
            Assert.That(task.Status, Is.EqualTo(LoadingTask.CompleteStatus.Skipped));
            Assert.That(SDKInitializer.IsResolved(task), Is.True);
        }

        [Test]
        public void PrivacyOptions_UseTheRegisteredProvider()
        {
            var provider = new FakeConsentProvider { PrivacyOptionsRequired = true };
            ConsentData.SetProvider(provider);
            bool? updated = null;
            bool? shown = null;
            ConsentData.OnConsentUpdated += value => updated = value;

            Assert.That(ConsentData.IsPrivacyOptionsRequired, Is.True);
            ConsentData.ShowPrivacyOptions(value => shown = value);
            provider.ClosePrivacyOptions(new ConsentResult(true, ConsentStatus.Obtained));

            Assert.That(shown, Is.True);
            Assert.That(updated, Is.True);
            Assert.That(ConsentData.IsConsentGiven, Is.True);
        }

        [Test]
        public void PrivacyOptionsError_DoesNotRaiseUpdate()
        {
            var provider = new FakeConsentProvider();
            ConsentData.SetProvider(provider);
            bool raised = false;
            bool? shown = null;
            ConsentData.OnConsentUpdated += _ => raised = true;
            LogAssert.Expect(LogType.Warning, new Regex("Privacy options form failed: not available"));

            ConsentData.ShowPrivacyOptions(value => shown = value);
            provider.ClosePrivacyOptions(new ConsentResult(false, ConsentStatus.Unknown, "not available"));

            Assert.That(shown, Is.False);
            Assert.That(raised, Is.False);
        }

        [Test]
        public void NotRequiredConfig_AllowsAdsWithoutAForm()
        {
            var config = ScriptableObject.CreateInstance<ConsentNotRequiredConfig>();
            try
            {
                var task = new ConsentLoadingTask(config.CreateProvider);
                task.Activate();
                Assert.That(task.Status, Is.EqualTo(LoadingTask.CompleteStatus.Completed));
                Assert.That(ConsentData.IsConsentGiven, Is.True);
                Assert.That(ConsentData.IsPrivacyOptionsRequired, Is.False);
            }
            finally { UnityEngine.Object.DestroyImmediate(config); }
        }

        private static void ResetConsentData() =>
            typeof(ConsentData).GetMethod("UnloadStatic", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);

        private sealed class FakeConsentProvider : IConsentProvider
        {
            private Action<ConsentResult> pendingRequest;
            private Action<ConsentResult> pendingPrivacy;

            public bool PrivacyOptionsRequired;
            public string Id => "fake";
            public bool CanRequestAds => false;
            public bool IsPrivacyOptionsRequired => PrivacyOptionsRequired;

            public void RequestConsent(Action<ConsentResult> completed) => pendingRequest = completed;
            public void ShowPrivacyOptions(Action<ConsentResult> closed) => pendingPrivacy = closed;

            public void Answer(ConsentResult result) => pendingRequest?.Invoke(result);
            public void ClosePrivacyOptions(ConsentResult result) => pendingPrivacy?.Invoke(result);
        }
    }
}
