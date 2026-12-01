using System;

namespace NebulaSoft
{
    public abstract class LoadingTask
    {
        public bool IsActive { get; private set; }
        public bool IsFinished { get; private set; }

        public CompleteStatus Status { get; private set; }
        public virtual float TimeoutSeconds => 30f;
        public virtual bool IsRequired => false;
        private double activatedAt;
        public void CheckTimeout(double realtime)
        {
            if (IsActive && !IsFinished && realtime - activatedAt >= TimeoutSeconds)
                CompleteTask(CompleteStatus.TimedOut);
        }

        public event Action<CompleteStatus> OnTaskCompleted;

        public LoadingTask()
        {
            IsActive = false;
            IsFinished = false;
        }

        public void CompleteTask(CompleteStatus status)
        {
            if (IsFinished) return;

            Status = status;
            IsFinished = true;

            OnTaskCompleted?.Invoke(status);
        }

        /// <summary>Result that arrived after the task timed out (for example the player answered a
        /// consent form after the loading screen moved on). Null until such a result is reported.</summary>
        public CompleteStatus? LateStatus { get; private set; }

        /// <summary>Raised once when <see cref="ReportLateResult"/> records a result.</summary>
        public event Action<CompleteStatus> OnLateResult;

        /// <summary>Records the real outcome of a task that already timed out. <see cref="Status"/>
        /// stays <see cref="CompleteStatus.TimedOut"/> so loading order is unaffected. Returns false
        /// when the task did not time out or a late result was already recorded.</summary>
        public bool ReportLateResult(CompleteStatus status)
        {
            if (!IsFinished || Status != CompleteStatus.TimedOut || LateStatus.HasValue) return false;
            if (status == CompleteStatus.TimedOut) return false;
            LateStatus = status;
            OnLateResult?.Invoke(status);
            return true;
        }

        /// <summary>Completes the task, or reports a late result when it already timed out.</summary>
        public void CompleteOrReportLate(CompleteStatus status)
        {
            if (!IsFinished) CompleteTask(status);
            else ReportLateResult(status);
        }

        /// <summary>Final outcome: the late result when one arrived after a timeout, otherwise <see cref="Status"/>.</summary>
        public CompleteStatus EffectiveStatus => LateStatus ?? Status;

        public void Activate()
        {
            if (IsActive || IsFinished) return;
            IsActive = true;
            activatedAt = UnityEngine.Time.realtimeSinceStartupAsDouble;

            try
            {
                OnTaskActivated();
            }
            catch
            {
                CompleteTask(CompleteStatus.Failed);
            }
        }

        public abstract void OnTaskActivated();

        public enum CompleteStatus { Skipped, Completed, Failed, TimedOut }
    }
}
