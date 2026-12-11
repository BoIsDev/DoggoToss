using UnityEngine;

namespace DoggoToss.Presentation
{
    public enum HapticKind { Light, Medium, Heavy }

    /// <summary>
    /// M35 (step 5): the Vibration setting's buzzes — light on a crit, medium on a leak, heavy on a boss kill, the wave's last
    /// kill and victory. Throttled so a crit storm never buzzes non-stop. Editor: counted only.
    /// </summary>
    public static class Haptics
    {
        public const float MinGap = 0.06f, LightGap = 0.15f;

        public static bool Enabled = true;
        public static int Count { get; private set; }
        public static HapticKind Last { get; private set; }
        static float _lastAny = float.NegativeInfinity, _lastLight = float.NegativeInfinity;
        static HapticKind _lastKind;

        public static void Reset()
        {
            Count = 0;
            _lastKind = HapticKind.Light;
            _lastAny = _lastLight = float.NegativeInfinity;
            Enabled = true;
        }

        public static bool Pulse(HapticKind kind) => Pulse(kind, Time.unscaledTime);

        public static bool Pulse(HapticKind kind, float now)
        {
            if (!Enabled) return false;
            if (now - _lastAny < MinGap && kind <= _lastKind) return false; // a stronger buzz always gets through
            if (kind == HapticKind.Light && now - _lastLight < LightGap) return false;
            _lastAny = now;
            _lastKind = kind;
            if (kind == HapticKind.Light) _lastLight = now;
            Count++;
            Last = kind;
            Device(kind);
            return true;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject _vibrator;
        static bool _noVibrator;
        // Referencing Handheld.Vibrate in Android code is what makes Unity add android.permission.VIBRATE to the manifest.
#endif

        static void Device(HapticKind kind)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (_noVibrator) return;
            try
            {
                if (_vibrator == null)
                    using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                        _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"); // looked up once
                _vibrator.Call("vibrate", (long)(kind == HapticKind.Heavy ? 50 : kind == HapticKind.Medium ? 25 : 12));
            }
            catch (System.Exception)
            {
                _noVibrator = true; // no vibrator or no permission: stop paying for the call
                if (kind == HapticKind.Heavy) Handheld.Vibrate();
            }
#elif UNITY_IOS && !UNITY_EDITOR
            if (kind == HapticKind.Heavy) Handheld.Vibrate(); // the only buzz iOS gives without a plugin: kept for the big moments
#endif
        }
    }
}
