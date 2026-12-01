using System;

namespace NebulaSoft
{
    [System.Serializable]
    [SaveModel("Lives", CloudSync = true)]
    public class LivesSave : ISaveObject
    {
        public int LivesCount = -1;
        public int MaxLivesCount = -1;

        public bool LifeLocked = false;
        public long NewLifeDateBinary;

        public bool InfiniteLives = false;
        public long InfiniteLivesDateBinary;
        // Infinite-mode time left at the last save; -1 when unknown (saves from earlier releases).
        // Bounds the restored time if the device clock was moved back while the game was closed.
        public double InfiniteLivesRemainingSeconds = -1;

        [NonSerialized] LivesStatus status;

        public void Init(LivesStatus status)
        {
            this.status = status;
        }

        public void Flush()
        {
            if (status == null) return;

            LivesCount = status.LivesCount;

            InfiniteLives = status.InfiniteMode;
            InfiniteLivesDateBinary = status.InfiniteModeDate.ToBinary();
            InfiniteLivesRemainingSeconds = status.InfiniteMode ? status.InfiniteModeTime.TotalSeconds : -1;

            if(status.NewLifeTimerEnabled)
            {
                NewLifeDateBinary = status.NewLifeDate.ToBinary();
            }
            else
            {
                NewLifeDateBinary = (LivesSystem.Clock.UtcNow + LivesSystem.OneLifeSpan).ToBinary();
            }
        }
    }
}