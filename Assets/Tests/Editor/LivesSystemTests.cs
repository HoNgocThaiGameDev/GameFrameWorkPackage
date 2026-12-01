using System;
using NUnit.Framework;

namespace NebulaSoft.Tests
{
    public sealed class LivesSystemTests
    {
        private static readonly DateTime Now = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        private static readonly TimeSpan Span = TimeSpan.FromMinutes(30);

        [Test]
        public void BeforeDueDate_KeepsLivesAndDate()
        {
            DateTime due = Now.AddMinutes(10);
            int lives = LivesSystem.CalculateRestoredLives(2, 5, due, Now, Span, out DateTime next);
            Assert.That(lives, Is.EqualTo(2));
            Assert.That(next, Is.EqualTo(due));
        }

        [Test]
        public void LongPause_RestoresEveryEarnedLife()
        {
            // 0/5 lives, next life due 2h ago: lives at -2h, -1.5h, -1h, -0.5h and now = 5 -> full.
            int full = LivesSystem.CalculateRestoredLives(0, 5, Now.AddHours(-2), Now, Span, out DateTime none);
            Assert.That(full, Is.EqualTo(5));
            Assert.That(none, Is.EqualTo(default(DateTime)));

            // Due 70 min ago: lives at -70, -40, -10 min -> 3 lives, next due in 20 min.
            int lives = LivesSystem.CalculateRestoredLives(0, 5, Now.AddMinutes(-70), Now, Span, out DateTime next);
            Assert.That(lives, Is.EqualTo(3));
            Assert.That(next, Is.EqualTo(Now.AddMinutes(20)));
        }

        [Test]
        public void ExactlyDue_GrantsOneLife()
        {
            int lives = LivesSystem.CalculateRestoredLives(1, 5, Now, Now, Span, out DateTime next);
            Assert.That(lives, Is.EqualTo(2));
            Assert.That(next, Is.EqualTo(Now + Span));
        }

        [Test]
        public void ClockMovedBack_WaitsAtMostOneLife()
        {
            int lives = LivesSystem.CalculateRestoredLives(1, 5, Now.AddDays(3), Now, Span, out DateTime next);
            Assert.That(lives, Is.EqualTo(1));
            Assert.That(next, Is.EqualTo(Now + Span));
        }

        [Test]
        public void FullOrMisconfigured_DoesNotLoop()
        {
            Assert.That(LivesSystem.CalculateRestoredLives(5, 5, Now.AddDays(-1), Now, Span, out _), Is.EqualTo(5));
            Assert.That(LivesSystem.CalculateRestoredLives(6, 5, Now, Now, Span, out _), Is.EqualTo(6));
            Assert.That(LivesSystem.CalculateRestoredLives(0, 5, Now, Now, TimeSpan.Zero, out _), Is.EqualTo(5));
            Assert.That(LivesSystem.CalculateRestoredLives(0, 5, DateTime.MinValue.AddDays(1), Now, TimeSpan.FromTicks(1), out _), Is.EqualTo(5));
        }

        [Test]
        public void InfiniteMode_CannotGrowWhenTheClockMovesBack()
        {
            DateTime end = Now.AddHours(25);
            Assert.That(LivesSystem.ClampRemaining(end, Now, TimeSpan.FromHours(1)), Is.EqualTo(TimeSpan.FromHours(1)));
            Assert.That(LivesSystem.ClampRemaining(Now.AddMinutes(20), Now, TimeSpan.FromHours(1)), Is.EqualTo(TimeSpan.FromMinutes(20)));
            Assert.That(LivesSystem.ClampRemaining(Now.AddMinutes(-5), Now, TimeSpan.MaxValue), Is.EqualTo(TimeSpan.Zero));
            // Saves from earlier releases have no stored remaining time.
            Assert.That(LivesSystem.ClampRemaining(end, Now, TimeSpan.MaxValue), Is.EqualTo(TimeSpan.FromHours(25)));
        }

        [Test]
        public void FormattedTime_ShowsDaysAsTotalHours()
        {
            Assert.That(LivesSystem.GetFormatedTime(TimeSpan.FromMinutes(5.5)), Is.EqualTo("05:30"));
            Assert.That(LivesSystem.GetFormatedTime(new TimeSpan(2, 3, 4)), Is.EqualTo("02:03:04"));
            Assert.That(LivesSystem.GetFormatedTime(new TimeSpan(1, 2, 3, 4)), Is.EqualTo("26:03:04"));
        }
    }
}
