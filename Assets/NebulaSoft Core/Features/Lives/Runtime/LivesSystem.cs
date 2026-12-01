using System;
using System.Collections;
using UnityEngine;

namespace NebulaSoft
{
    [StaticUnload]
    public static class LivesSystem
    {
        public const string TEXT_FULL = "FULL!";
        public static IClock Clock { get; set; } = SystemClock.Instance;
        public const string TEXT_TIMESPAN_FORMAT = "{0:mm\\:ss}";
        public const string TEXT_LONG_TIMESPAN_FORMAT = "{0:hh\\:mm\\:ss}";

        private static LivesSave save;

        public static LivesStatus Status { get; private set; }

        public static int Lives { get => Status.LivesCount; private set => Status.SetLives(value); }
        public static int MaxLivesCount { get; private set; }

        public static bool InfiniteMode { get => Status.InfiniteMode; }

        public static bool IsFull { get => Lives >= MaxLivesCount; }
        public static bool IsLocked { get => save.LifeLocked; }

        public static TimeSpan OneLifeSpan { get; private set; }

        public static LivesRemoteConfigData RemoteConfigData { get; private set; }

        private static Coroutine infiniteModeCoroutine;
        private static Coroutine newLifeCoroutine;

        public static LivesData Data { get; private set; }

        public static bool IsInitialized => Status != null && save != null;

        public static event StatusChangedDelegate StatusChanged;

        public static void Init(LivesData livesData)
        {
            Data = livesData;

            RemoteConfigData = RemoteConfigController.TryGetConfig<LivesRemoteConfigData>("lives");

            int oneLifeRestorationDuration = livesData.OneLifeRestorationDuration;
            if(RemoteConfigData != null)
                oneLifeRestorationDuration = RemoteConfigData.resetTime;

            OneLifeSpan = TimeSpan.FromSeconds(oneLifeRestorationDuration);

            Status = new LivesStatus();

            save = SaveController.GetSaveObject<LivesSave>("Lives");
            save.Init(Status);

            if(save.MaxLivesCount == -1)
            {
                int maxLivesCount = livesData.MaxLivesCount;

                if(RemoteConfigData != null)
                    maxLivesCount = RemoteConfigData.maxCount;

                save.MaxLivesCount = maxLivesCount;
            }

            MaxLivesCount = save.MaxLivesCount;

            // Prepare save
            if (save.LivesCount == -1)
            {
                save.LivesCount = MaxLivesCount;
                save.LifeLocked = false;
            }

            // If game was left during the lock of live, decrease lives count
            if (save.LifeLocked)
            {
                save.LivesCount = Mathf.Clamp(save.LivesCount - 1, 0, int.MaxValue);
                save.LifeLocked = false;
            }

            Lives = save.LivesCount;

            if (save.InfiniteLives)
            {
                DateTime date = DateTime.FromBinary(save.InfiniteLivesDateBinary).ToUniversalTime();
                // Remaining time can only shrink while the game is closed. A larger value means
                // the device clock was moved back, so the saved remaining time is used instead.
                TimeSpan savedRemaining = save.InfiniteLivesRemainingSeconds >= 0
                    ? TimeSpan.FromSeconds(save.InfiniteLivesRemainingSeconds)
                    : TimeSpan.MaxValue;
                TimeSpan span = ClampRemaining(date, Clock.UtcNow, savedRemaining);
                if (span > TimeSpan.Zero)
                {
                    EnableInfiniteMode(span.TotalSeconds);
                }
                else
                {
                    Status.SetInfiniteModeState(false);

                    // Same outcome as infinite mode ending while the game is running.
                    if (Lives < MaxLivesCount)
                        Lives = MaxLivesCount;
                }
            }

            if (!Status.InfiniteMode && Lives < MaxLivesCount)
            {
                DateTime lastSavedDate = DateTime.FromBinary(save.NewLifeDateBinary).ToUniversalTime();

                Lives = CalculateRestoredLives(Lives, MaxLivesCount, lastSavedDate, Clock.UtcNow, OneLifeSpan, out DateTime nextLifeDate);

                if (Lives < MaxLivesCount)
                {
                    Status.SetNewLifeDate(nextLifeDate);
                    Status.SetNewLifeTimerState(true);

                    // Start the coroutine to handle the life restoration process
                    newLifeCoroutine = Tween.InvokeCoroutine(LivesCoroutine());
                }
            }

            UpdateStatus();
        }

        public static void AddLife(int amount = 1, bool overrideMax = false)
        {
            if(overrideMax)
            {
                Lives += amount;
            }
            else
            {
                int livesDiff = (Lives + amount) - MaxLivesCount;
                if (livesDiff <= 0)
                {
                    Lives += amount;
                }
                else
                {
                    Lives += amount - livesDiff;
                }
            }

            SaveController.MarkAsSaveIsRequired();

            UpdateNewLife();
        }

        public static void RefillLifes()
        {
            Lives = MaxLivesCount;

            SaveController.MarkAsSaveIsRequired();

            UpdateNewLife();
        }

        public static void LockLife()
        {
            save.LifeLocked = true;

            SaveController.MarkAsSaveIsRequired();
        }

        public static void UnlockLife(bool decrease)
        {
            if (!save.LifeLocked) return;

            save.LifeLocked = false;

            SaveController.MarkAsSaveIsRequired();

            if (decrease)
                TakeLife();
        }

        private static void UpdateNewLife()
        {
            if (!InfiniteMode)
            {
                if (Lives >= MaxLivesCount)
                {
                    if (newLifeCoroutine != null)
                    {
                        Tween.StopCustomCoroutine(newLifeCoroutine);

                        newLifeCoroutine = null;
                    }

                    Status.SetNewLifeTimerState(false);
                }
                else
                {
                    if (newLifeCoroutine == null)
                    {
                        Status.SetNewLifeDate(Clock.UtcNow + OneLifeSpan);
                        Status.SetNewLifeTimerState(true);

                        newLifeCoroutine = Tween.InvokeCoroutine(LivesCoroutine());
                    }
                }
            }

            SaveController.MarkAsSaveIsRequired();

            UpdateStatus();
        }

        public static void TakeLife(int amount = 1)
        {
            if (InfiniteMode) return;

            Lives -= amount;

            if (Lives < 0)
                Lives = 0;

            SaveController.MarkAsSaveIsRequired();

            UpdateNewLife();
        }

        public static void OverrideMaxLivesCount(int livesCount, bool refillCurrentLives = false)
        {
            save.MaxLivesCount = livesCount;
            MaxLivesCount = livesCount;

            if(refillCurrentLives)
            {
                Lives = MaxLivesCount;
            }

            Status.RequestUpdate();

            // Starts the refill timer when the new maximum is above the current lives (and stops
            // it when lives are now full), then saves and notifies listeners.
            UpdateNewLife();
        }

        public static void EnableInfiniteMode(double seconds)
        {
            if (InfiniteMode)
            {
                TimeSpan time = TimeSpan.FromSeconds(seconds) + Status.InfiniteModeTime;

                Status.SetInfiniteModeTime(time);
                Status.SetInfiniteModeDate(Clock.UtcNow + time);
            }
            else
            {
                TimeSpan time = TimeSpan.FromSeconds(seconds);

                Status.SetInfiniteModeState(true);
                Status.SetInfiniteModeTime(time);
                Status.SetInfiniteModeDate(Clock.UtcNow + time);

                Status.SetNewLifeTimerState(false);

                infiniteModeCoroutine = Tween.InvokeCoroutine(InfiniteLivesCoroutine());
            }
        }

        public static void DisableInfiniteMode()
        {
            if (!InfiniteMode) return;

            Status.SetInfiniteModeState(false);

            if(infiniteModeCoroutine != null)
            {
                Tween.StopCustomCoroutine(infiniteModeCoroutine);

                infiniteModeCoroutine = null;
            }

            UpdateNewLife();
        }

        private static IEnumerator InfiniteLivesCoroutine()
        {
            WaitForSecondsRealtime wait = new WaitForSecondsRealtime(0.25f);
            while (Clock.UtcNow < Status.InfiniteModeDate)
            {
                DateTime utcNow = Clock.UtcNow;

                // The remaining time only grows through EnableInfiniteMode. A jump here means the
                // device clock moved back; keep the previous remaining time instead.
                if (Status.InfiniteModeDate - utcNow > Status.InfiniteModeTime)
                    Status.SetInfiniteModeDate(utcNow + Status.InfiniteModeTime);

                TimeSpan time = Status.InfiniteModeDate - utcNow;

                Status.SetInfiniteModeTime(time);

                UpdateStatus();

                SaveController.MarkAsSaveIsRequired();

                yield return wait;
            }

            Status.SetInfiniteModeState(false);

            if(Lives < MaxLivesCount)
                Status.SetLives(MaxLivesCount);

            UpdateStatus();

            SaveController.MarkAsSaveIsRequired();

            infiniteModeCoroutine = null;
        }

        private static IEnumerator LivesCoroutine()
        {
            WaitForSecondsRealtime wait = new WaitForSecondsRealtime(0.25f);

            while (Lives < MaxLivesCount)
            {
                DateTime utcNow = Clock.UtcNow;

                // Counts every life earned since the scheduled date, so a long background pause
                // restores the same lives as closing and reopening the game.
                int restoredLives = CalculateRestoredLives(Lives, MaxLivesCount, Status.NewLifeDate, utcNow, OneLifeSpan, out DateTime nextLifeDate);
                if (restoredLives != Lives)
                    Lives = restoredLives;

                if (Lives >= MaxLivesCount)
                    break;

                if (nextLifeDate != Status.NewLifeDate)
                    Status.SetNewLifeDate(nextLifeDate);

                Status.SetNewLifeTime(utcNow - Status.NewLifeDate);

                UpdateStatus();

                SaveController.MarkAsSaveIsRequired();

                yield return wait;
            }

            Status.SetNewLifeTimerState(false);

            UpdateStatus();

            SaveController.MarkAsSaveIsRequired();

            newLifeCoroutine = null;
        }

        /// <summary>
        /// Lives after refilling from <paramref name="newLifeDate"/> (when the next life is due) up to
        /// <paramref name="utcNow"/>. <paramref name="nextLifeDate"/> is when the following life is due,
        /// or default when lives are full. A due date further away than one life (device clock moved
        /// back) is pulled in to one life from now.
        /// </summary>
        public static int CalculateRestoredLives(int lives, int maxLives, DateTime newLifeDate, DateTime utcNow, TimeSpan oneLifeSpan, out DateTime nextLifeDate)
        {
            nextLifeDate = default;
            if (lives >= maxLives)
                return lives;

            if (oneLifeSpan <= TimeSpan.Zero)
                return maxLives;

            if (newLifeDate - utcNow > oneLifeSpan)
                newLifeDate = utcNow + oneLifeSpan;

            if (utcNow < newLifeDate)
            {
                nextLifeDate = newLifeDate;
                return lives;
            }

            long gained = 1 + (utcNow - newLifeDate).Ticks / oneLifeSpan.Ticks;
            long restored = Math.Min((long)maxLives, lives + gained);
            if (restored < maxLives)
                nextLifeDate = newLifeDate + TimeSpan.FromTicks(gained * oneLifeSpan.Ticks);

            return (int)restored;
        }

        /// <summary>Time left until <paramref name="endUtc"/>, never negative and never above
        /// <paramref name="maxRemaining"/>.</summary>
        public static TimeSpan ClampRemaining(DateTime endUtc, DateTime utcNow, TimeSpan maxRemaining)
        {
            TimeSpan remaining = endUtc - utcNow;
            if (remaining < TimeSpan.Zero) return TimeSpan.Zero;
            return remaining > maxRemaining ? maxRemaining : remaining;
        }

        /// <summary>
        /// Rebuilds the runtime state from the save, for example after cloud progress replaced the
        /// local lives save. Listeners stay subscribed and receive the new status.
        /// </summary>
        public static void ReloadFromSave()
        {
            if (!IsInitialized || Data == null)
            {
                Debug.LogWarning("[Lives]: ReloadFromSave was called before LivesSystem.Init.");
                return;
            }

            StopCoroutines();
            Init(Data);
        }

        private static void StopCoroutines()
        {
            if (infiniteModeCoroutine != null) Tween.StopCustomCoroutine(infiniteModeCoroutine);
            if (newLifeCoroutine != null) Tween.StopCustomCoroutine(newLifeCoroutine);
            infiniteModeCoroutine = null;
            newLifeCoroutine = null;
        }

        public static string GetFormatedTime(TimeSpan time)
        {
            // hh only holds 0-23, so a duration of a day or more is shown in total hours.
            if (time.TotalHours >= 24)
                return string.Format("{0}:{1:mm\\:ss}", (int)time.TotalHours, time);

            if (time.Hours > 0)
                return string.Format(TEXT_LONG_TIMESPAN_FORMAT, time);

            return string.Format(TEXT_TIMESPAN_FORMAT, time);
        }

        private static void UpdateStatus()
        {
            if (!Status.RequireUpdate) return;

            Status.MarkAsUpdated();

            StatusChanged?.Invoke(Status);
        }

        public static void Shutdown()
        {
            StopCoroutines();
            UnloadStatic();
        }

        private static void UnloadStatic()
        {
            Clock = SystemClock.Instance;
            StatusChanged = null;
            Status = null;
            save = null;

            infiniteModeCoroutine = null;
            newLifeCoroutine = null;
        }

        public delegate void StatusChangedDelegate(LivesStatus status);
    }
}
