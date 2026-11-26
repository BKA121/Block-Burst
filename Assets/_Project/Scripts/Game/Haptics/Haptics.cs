using BlockBurst.Game.App;
using UnityEngine;

namespace BlockBurst.Game.Feedback
{
    /// <summary>Rung ngắn trên Android. Tôn trọng công tắc Vibration trong Settings.</summary>
    public static class Haptics
    {
        const long PulseMs = 28;

#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject _vibrator;
        static AndroidJavaObject _effect;
        static bool _ready;
#endif
        static int _lastFrame = -1;

        public static void Pulse()
        {
            // Nhiều rung cùng một khung hình được gộp làm một.
            if (!ProgressStore.VibrationEnabled || _lastFrame == Time.frameCount) return;
            _lastFrame = Time.frameCount;

#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                Prepare();
                if (_effect != null) _vibrator.Call("vibrate", _effect);
                else _vibrator.Call("vibrate", PulseMs);
            }
            catch (AndroidJavaException)
            {
                // Dự phòng; lời gọi này cũng khiến Unity khai báo quyền VIBRATE.
                Handheld.Vibrate();
            }
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static void Prepare()
        {
            if (_ready) return;
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");

            using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
            {
                if (version.GetStatic<int>("SDK_INT") >= 26)
                {
                    using (var effects = new AndroidJavaClass("android.os.VibrationEffect"))
                        _effect = effects.CallStatic<AndroidJavaObject>("createOneShot", PulseMs, 160);
                }
            }
            _ready = true;
        }
#endif
    }
}
