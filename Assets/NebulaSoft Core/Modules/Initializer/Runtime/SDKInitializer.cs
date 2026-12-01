using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NebulaSoft
{
    public class SDKInitializer : MonoBehaviour
    {
        private SDKBehavior[] behaviors;
        private ISDKTaskBehavior[] tasksBehaviors;

        private bool isCompleted;
        private readonly HashSet<SDKBehavior> notified = new HashSet<SDKBehavior>();
        private readonly HashSet<SDKBehavior> consentUnavailableNotified = new HashSet<SDKBehavior>();
        private readonly HashSet<SDKBehavior> startedBehaviors = new HashSet<SDKBehavior>();
        private readonly HashSet<ISDKTaskBehavior> startedTasks = new HashSet<ISDKTaskBehavior>();
        private readonly HashSet<LoadingTask> lateResultTasks = new HashSet<LoadingTask>();

        public void Init()
        {
            isCompleted = false;

            behaviors = GetComponents<SDKBehavior>();
            foreach (SDKBehavior behavior in behaviors)
            {
                if (behavior == null || startedBehaviors.Contains(behavior)) continue;
                behavior.Init();
                startedBehaviors.Add(behavior);
            }
            tasksBehaviors = GetComponents<ISDKTaskBehavior>();
            foreach (ISDKTaskBehavior taskBehavior in tasksBehaviors)
            {
                if (taskBehavior == null) continue;
                if (!startedTasks.Contains(taskBehavior) || taskBehavior.Task == null || taskBehavior.Task.Status == LoadingTask.CompleteStatus.Failed ||
                    taskBehavior.Task.Status == LoadingTask.CompleteStatus.TimedOut)
                {
                    taskBehavior.Init(this);
                    startedTasks.Add(taskBehavior);
                }
                if (taskBehavior.Task != null && lateResultTasks.Add(taskBehavior.Task))
                    taskBehavior.Task.OnLateResult += OnTaskLateResult;
                GameLoading.AddTask(taskBehavior.Task);
            }
            StopAllCoroutines();
            StartCoroutine(TasksCheck());
        }

        private IEnumerator TasksCheck()
        {
            while (!isCompleted)
            {
                yield return null;

                bool completed = true;
                foreach (ISDKTaskBehavior taskBehavior in tasksBehaviors)
                {
                    if(taskBehavior == null) continue;

                    if (!taskBehavior.Task.IsFinished)
                    {
                        taskBehavior.Task.CheckTimeout(Time.realtimeSinceStartupAsDouble);
                        completed = false;
                    }
                }

                if (completed)
                    OnTasksCompleted();
            }
        }

        private void OnTasksCompleted()
        {
            if (isCompleted) return;

            isCompleted = true;
            bool consentResolved = AreConsentTasksResolved(tasksBehaviors);
            foreach (SDKBehavior behavior in behaviors)
            {
                if (behavior == null || notified.Contains(behavior)) continue;
                try
                {
                    if (consentResolved)
                    {
                        behavior.OnUserConsentReceived();
                        notified.Add(behavior);
                    }
                    else if (consentUnavailableNotified.Add(behavior))
                    {
                        // Previously a failed consent task silently skipped every SDK, which also
                        // left consent-independent services such as IAP uninitialized.
                        behavior.OnConsentUnavailable();
                    }
                }
                catch (System.Exception exception) { Debug.LogWarning("[SDK Initializer] " + exception.Message); }
            }
        }

        // A consent task that timed out can still finish later (the player kept reading the form).
        // Once every task has a usable outcome, SDKs that only got OnConsentUnavailable are told.
        private void OnTaskLateResult(LoadingTask.CompleteStatus status)
        {
            if (!isCompleted) return; // OnTasksCompleted reads the late result itself.
            if (!AreConsentTasksResolved(tasksBehaviors)) return;
            foreach (SDKBehavior behavior in behaviors)
            {
                if (behavior == null || notified.Contains(behavior)) continue;
                try
                {
                    behavior.OnUserConsentReceived();
                    notified.Add(behavior);
                }
                catch (System.Exception exception) { Debug.LogWarning("[SDK Initializer] " + exception.Message); }
            }
        }

        /// <summary>False when any task failed or timed out. Skipped tasks (unsupported platform,
        /// feature disabled) do not block consent. A result reported after a timeout counts.</summary>
        public static bool AreConsentTasksResolved(IEnumerable<ISDKTaskBehavior> taskBehaviors)
        {
            if (taskBehaviors == null) return true;
            foreach (ISDKTaskBehavior taskBehavior in taskBehaviors)
            {
                if (taskBehavior == null) continue;
                if (!IsResolved(taskBehavior.Task)) return false;
            }
            return true;
        }

        public static bool IsResolved(LoadingTask task)
        {
            if (task == null) return true;
            LoadingTask.CompleteStatus status = task.EffectiveStatus;
            return status != LoadingTask.CompleteStatus.Failed && status != LoadingTask.CompleteStatus.TimedOut;
        }

        public void Shutdown()
        {
            StopAllCoroutines();
            if (behaviors != null)
                foreach (var behavior in behaviors)
                    if (behavior != null)
                        try { behavior.Shutdown(); }
                        catch (System.Exception exception) { Debug.LogException(exception); }
            startedBehaviors.Clear();
            startedTasks.Clear();
            notified.Clear();
            consentUnavailableNotified.Clear();
            foreach (LoadingTask task in lateResultTasks) task.OnLateResult -= OnTaskLateResult;
            lateResultTasks.Clear();
        }
    }
}
