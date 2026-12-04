using UnityEngine;

namespace Ashbound.UI
{
    public static class GamePause
    {
        private static float runningScale;
        private static bool developerOpen, developerPause;
        private static bool ClockPaused => Active || developerPause;
        private static float pausedAt, pausedSeconds;
        internal static float CosmeticTime => (ClockPaused ? pausedAt : Time.unscaledTime) - pausedSeconds;
        private static int blockedUntil;
        public static bool Active { get; private set; }
        public static bool BlockGameplay => Active || developerOpen || (blockedUntil > 0 && Time.frameCount <= blockedUntil);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            Active = developerOpen = developerPause = false;
            blockedUntil = 0;
            pausedAt = pausedSeconds = 0;
        }

        public static void Open()
        {
            if (Active) return;
            bool wasPaused = ClockPaused;
            Active = true;
            if (!wasPaused) PauseClock();
        }

        internal static void Developer(bool open, bool pause)
        {
            bool wasPaused = ClockPaused;
            if (developerOpen && !open) blockedUntil = Time.frameCount + 1;
            developerOpen = open;
            developerPause = open && pause;
            if (!wasPaused && ClockPaused) PauseClock();
            if (wasPaused && !ClockPaused) ResumeClock();
        }

        private static void PauseClock()
        {
            runningScale = Time.timeScale;
            pausedAt = Time.unscaledTime;
            Time.timeScale = 0f;
        }

        public static void Close()
        {
            if (!Active) return;
            Active = false;
            blockedUntil = Time.frameCount + 1;
            if (!ClockPaused) ResumeClock();
        }

        private static void ResumeClock()
        {
            pausedSeconds += Time.unscaledTime - pausedAt;
            Time.timeScale = runningScale;
        }

        public static void SetRunningScale(float scale)
        {
            if (ClockPaused) runningScale = scale;
            else Time.timeScale = scale;
        }
    }
}
