using UnityEngine;

namespace BlockBurst.Game.App
{
    /// <summary>Cài đặt chạy một lần khi mở game.</summary>
    public static class AppSettings
    {
        public const int TargetFps = 60;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Apply()
        {
            // Android mặc định giới hạn 30 FPS nếu không đặt targetFrameRate.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = TargetFps;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }
    }
}
