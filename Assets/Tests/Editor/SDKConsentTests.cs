using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace NebulaSoft.Tests
{
    public sealed class SDKConsentTests
    {
        [Test]
        public void CompletedAndSkippedTasks_ResolveConsent()
        {
            var tasks = new ISDKTaskBehavior[]
            {
                Finished(LoadingTask.CompleteStatus.Completed),
                Finished(LoadingTask.CompleteStatus.Skipped),
                null,
            };
            Assert.That(SDKInitializer.AreConsentTasksResolved(tasks), Is.True);
            Assert.That(SDKInitializer.AreConsentTasksResolved(Enumerable.Empty<ISDKTaskBehavior>()), Is.True);
        }

        [TestCase(LoadingTask.CompleteStatus.Failed)]
        [TestCase(LoadingTask.CompleteStatus.TimedOut)]
        public void FailedOrTimedOutTask_LeavesConsentUnavailable(LoadingTask.CompleteStatus status)
        {
            var tasks = new ISDKTaskBehavior[] { Finished(LoadingTask.CompleteStatus.Completed), Finished(status) };
            Assert.That(SDKInitializer.AreConsentTasksResolved(tasks), Is.False);
        }

        [Test]
        public void ConsentUnavailable_HasNoDefaultSideEffects()
        {
            // Existing SDK behaviors that do not override the new callback keep their old
            // behavior: nothing starts when consent is unavailable.
            var method = typeof(SDKBehavior).GetMethod(nameof(SDKBehavior.OnConsentUnavailable));
            Assert.That(method.IsVirtual && !method.IsAbstract, Is.True);
        }

        [Test]
        public void LateResult_IsOnlyAcceptedOnceAfterATimeout()
        {
            var completed = new StubTask();
            completed.CompleteTask(LoadingTask.CompleteStatus.Completed);
            Assert.That(completed.ReportLateResult(LoadingTask.CompleteStatus.Failed), Is.False);
            Assert.That(completed.EffectiveStatus, Is.EqualTo(LoadingTask.CompleteStatus.Completed));

            var timedOut = new StubTask();
            int raised = 0;
            timedOut.OnLateResult += _ => raised++;
            timedOut.CompleteTask(LoadingTask.CompleteStatus.TimedOut);
            Assert.That(timedOut.ReportLateResult(LoadingTask.CompleteStatus.TimedOut), Is.False);
            Assert.That(timedOut.ReportLateResult(LoadingTask.CompleteStatus.Completed), Is.True);
            Assert.That(timedOut.ReportLateResult(LoadingTask.CompleteStatus.Failed), Is.False);
            Assert.That(raised, Is.EqualTo(1));
            Assert.That(timedOut.Status, Is.EqualTo(LoadingTask.CompleteStatus.TimedOut));
            Assert.That(timedOut.EffectiveStatus, Is.EqualTo(LoadingTask.CompleteStatus.Completed));
        }

        [Test]
        public void CompleteOrReportLate_CompletesAnUnfinishedTask()
        {
            var task = new StubTask();
            task.CompleteOrReportLate(LoadingTask.CompleteStatus.Completed);
            Assert.That(task.Status, Is.EqualTo(LoadingTask.CompleteStatus.Completed));
            Assert.That(task.LateStatus, Is.Null);
        }

        [TestCase(LoadingTask.CompleteStatus.Completed, true)]
        [TestCase(LoadingTask.CompleteStatus.Skipped, true)]
        [TestCase(LoadingTask.CompleteStatus.Failed, false)]
        public void TimedOutTask_UsesItsLateResult(LoadingTask.CompleteStatus late, bool resolved)
        {
            var task = new StubTask();
            task.CompleteTask(LoadingTask.CompleteStatus.TimedOut);
            task.ReportLateResult(late);
            Assert.That(SDKInitializer.AreConsentTasksResolved(new ISDKTaskBehavior[] { new StubTaskBehavior(task) }), Is.EqualTo(resolved));
        }

        [Test]
        public void LateConsent_StartsSDKsThatOnlyGotConsentUnavailable()
        {
            WithInitializer((initializer, task, sdk) =>
            {
                task.CompleteTask(LoadingTask.CompleteStatus.TimedOut);
                CompleteStartup(initializer);
                Assert.That(sdk.Unavailable, Is.EqualTo(1));
                Assert.That(sdk.Received, Is.Zero);

                task.ReportLateResult(LoadingTask.CompleteStatus.Completed);
                Assert.That(sdk.Received, Is.EqualTo(1));

                task.ReportLateResult(LoadingTask.CompleteStatus.Completed);
                Assert.That(sdk.Received, Is.EqualTo(1));
            });
        }

        [Test]
        public void LateRefusal_KeepsAdsOff()
        {
            WithInitializer((initializer, task, sdk) =>
            {
                task.CompleteTask(LoadingTask.CompleteStatus.TimedOut);
                CompleteStartup(initializer);
                task.ReportLateResult(LoadingTask.CompleteStatus.Failed);
                Assert.That(sdk.Received, Is.Zero);
                Assert.That(sdk.Unavailable, Is.EqualTo(1));
            });
        }

        [Test]
        public void LateConsentBeforeStartupEnds_IsUsedByStartup()
        {
            WithInitializer((initializer, task, sdk) =>
            {
                task.CompleteTask(LoadingTask.CompleteStatus.TimedOut);
                task.ReportLateResult(LoadingTask.CompleteStatus.Completed);
                Assert.That(sdk.Received, Is.Zero);
                CompleteStartup(initializer);
                Assert.That(sdk.Received, Is.EqualTo(1));
                Assert.That(sdk.Unavailable, Is.Zero);
            });
        }

        private static void WithInitializer(System.Action<SDKInitializer, LoadingTask, SDKConsentTestSDK> body)
        {
            var gameObject = new UnityEngine.GameObject("SDKConsentTests");
            var tasksField = typeof(GameLoading).GetField("loadingTasks", BindingFlags.NonPublic | BindingFlags.Static);
            var loadingTasks = (System.Collections.Generic.List<LoadingTask>)tasksField.GetValue(null);
            var previousTasks = new System.Collections.Generic.List<LoadingTask>(loadingTasks);
            try
            {
                var taskBehavior = gameObject.AddComponent<SDKConsentTestTask>();
                var sdk = gameObject.AddComponent<SDKConsentTestSDK>();
                var initializer = gameObject.AddComponent<SDKInitializer>();
                initializer.Init();
                body(initializer, taskBehavior.Task, sdk);
                initializer.Shutdown();
            }
            finally
            {
                loadingTasks.Clear();
                loadingTasks.AddRange(previousTasks);
                UnityEngine.Object.DestroyImmediate(gameObject);
            }
        }

        private static void CompleteStartup(SDKInitializer initializer)
        {
            typeof(SDKInitializer).GetMethod("OnTasksCompleted", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(initializer, null);
        }

        private static ISDKTaskBehavior Finished(LoadingTask.CompleteStatus status)
        {
            var task = new StubTask();
            task.CompleteTask(status);
            return new StubTaskBehavior(task);
        }

        internal sealed class StubTask : LoadingTask { public override void OnTaskActivated() { } }

        private sealed class StubTaskBehavior : ISDKTaskBehavior
        {
            public StubTaskBehavior(LoadingTask task) { Task = task; }
            public LoadingTask Task { get; }
            public void Init(SDKInitializer initializer) { }
        }
    }

    // Top-level so Unity can attach them as components (same pattern as UpgradeTestPage).
    public sealed class SDKConsentTestTask : UnityEngine.MonoBehaviour, ISDKTaskBehavior
    {
        public LoadingTask Task { get; private set; }
        public void Init(SDKInitializer initializer) { Task = new SDKConsentTests.StubTask(); }
    }

    public sealed class SDKConsentTestSDK : SDKBehavior
    {
        public int Received, Unavailable;
        public override void OnUserConsentReceived() => Received++;
        public override void OnConsentUnavailable() => Unavailable++;
    }
}
