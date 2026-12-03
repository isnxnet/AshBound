using UnityEngine;

namespace Ashbound.UI
{
    public static class GamePause
    {
        private static float runningScale;
        private static float pausedAt, pausedSeconds;
        internal static float CosmeticTime => (Active ? pausedAt : Time.unscaledTime) - pausedSeconds;
        private static int blockedUntil;
        public static bool Active { get; private set; }
        public static bool BlockGameplay => Active || (blockedUntil > 0 && Time.frameCount <= blockedUntil);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            Active = false;
            blockedUntil = 0;
            pausedAt = pausedSeconds = 0;
        }

        public static void Open()
        {
            if (Active) return;
            Active = true;
            runningScale = Time.timeScale;
            pausedAt = Time.unscaledTime;
            Time.timeScale = 0f;
        }

        public static void Close()
        {
            if (!Active) return;
            Active = false;
            blockedUntil = Time.frameCount + 1;
            pausedSeconds += Time.unscaledTime - pausedAt;
            Time.timeScale = runningScale;
        }

        public static void SetRunningScale(float scale)
        {
            if (Active) runningScale = scale;
            else Time.timeScale = scale;
        }
    }
}
