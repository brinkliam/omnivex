using UnityEngine;

namespace OMX.Game
{
    /// <summary>Short vibrations that make bites and hits land in the hand. Off in Settings; silent where there is no motor.</summary>
    public static class Haptics
    {
        public static bool Enabled = true;
        static float _next;

        public static void Tap() => Play(14, 70, 0.07f);
        public static void Bump() => Play(26, 150, 0.09f);
        public static void Thud() => Play(60, 255, 0.05f);

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void OMX_Vibrate(int ms);
#elif UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject _motor; static AndroidJavaClass _effect; static bool _asked, _amplitude;
        static void Ask()
        {
            _asked = true;
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var act = player.GetStatic<AndroidJavaObject>("currentActivity");
                var m = act.Call<AndroidJavaObject>("getSystemService", "vibrator");
                if (m == null || !m.Call<bool>("hasVibrator")) return;
                _effect = new AndroidJavaClass("android.os.VibrationEffect"); _amplitude = m.Call<bool>("hasAmplitudeControl"); _motor = m;   // Android 8 and up (our minimum is newer)
            }
            catch (System.Exception e) { Debug.LogWarning("[OMX] No vibration: " + e.Message); _motor = null; }
        }
#endif

        static void Play(int ms, int strength, float gap)
        {
            if (!Enabled || Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + gap + ms * 0.001f;
#if UNITY_WEBGL && !UNITY_EDITOR
            OMX_Vibrate(ms);
#elif UNITY_ANDROID && !UNITY_EDITOR
            if (!_asked) Ask();
            if (_motor == null) return;
            try { using var fx = _effect.CallStatic<AndroidJavaObject>("createOneShot", (long)ms, _amplitude ? strength : -1); _motor.Call("vibrate", fx); }
            catch (System.Exception e) { Debug.LogWarning("[OMX] Vibration failed: " + e.Message); _motor = null; }
#endif
        }

        /// <summary>Never called. It should make Unity add the VIBRATE permission, but does not: Editor/AndroidPermissions.cs does it.</summary>
        static void KeepPermission()
        {
#if UNITY_ANDROID
            Handheld.Vibrate();
#endif
        }
    }
}
