using UnityEngine;

namespace Ojas.Systems
{
    /// <summary>
    /// Short vibration taps on Android (dash, dash hit, hard landing). Uses the Vibrator service with a one-shot
    /// effect of a few milliseconds (Handheld.Vibrate is far too long). Off in the Editor and on other platforms.
    /// Player setting: <see cref="Enabled"/> (saved). Calls happen on events only, never every frame. Never throws.
    /// </summary>
    public static class Haptics
    {
        private const string PrefKey = "ojas.settings.haptics";
        private const float MinGap = 0.04f; // don't stack taps closer than this

        private static bool? enabledCache;
        private static float lastPulse = -1f;
        private static bool broken;

#if UNITY_ANDROID && !UNITY_EDITOR
        // Raw JNI with cached method ids and argument arrays: no managed allocation per tap.
        private static AndroidJavaObject vibrator;
        private static AndroidJavaClass effectClass;
        private static bool hasAmplitude;
        private static System.IntPtr createOneShot, vibrateEffect, vibrateMs;
        private static readonly jvalue[] oneShotArgs = new jvalue[2];
        private static readonly jvalue[] oneArg = new jvalue[1];
#endif

        public static bool Enabled
        {
            get
            {
                if (enabledCache == null) enabledCache = PlayerPrefs.GetInt(PrefKey, 1) == 1;
                return enabledCache.Value;
            }
            set
            {
                enabledCache = value;
                PlayerPrefs.SetInt(PrefKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            enabledCache = null;
            lastPulse = -1f;
        }

        /// <summary>A short tap: duration in ms (about 10-40), strength 1-255.</summary>
        public static void Pulse(int milliseconds, int amplitude)
        {
            if (broken || !Enabled) return;
            float now = Time.unscaledTime;
            if (now - lastPulse < MinGap) return;
            lastPulse = now;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                if (vibrator == null) Init();
                if (vibrator == null) return;
                System.IntPtr vib = vibrator.GetRawObject();
                if (hasAmplitude)
                {
                    oneShotArgs[0].j = milliseconds;
                    oneShotArgs[1].i = Mathf.Clamp(amplitude, 1, 255);
                    System.IntPtr effect = AndroidJNI.CallStaticObjectMethod(effectClass.GetRawClass(), createOneShot, oneShotArgs);
                    oneArg[0].l = effect;
                    AndroidJNI.CallVoidMethod(vib, vibrateEffect, oneArg);
                    AndroidJNI.DeleteLocalRef(effect);
                }
                else
                {
                    oneArg[0].j = milliseconds;
                    AndroidJNI.CallVoidMethod(vib, vibrateMs, oneArg);
                }
                if (AndroidJNI.ExceptionOccurred() != System.IntPtr.Zero) { AndroidJNI.ExceptionClear(); broken = true; }
            }
            catch (System.Exception e)
            {
                broken = true; // never retry a failing device every hit
                Debug.LogWarning("[Haptics] Vibration unavailable: " + e.Message);
            }
#endif
        }

#if UNITY_ANDROID
        // Never called: referencing Handheld.Vibrate makes Unity add the VIBRATE permission to the Android manifest.
        private static void KeepVibratePermission() => Handheld.Vibrate();
#endif

#if UNITY_ANDROID && !UNITY_EDITOR
        private static void Init()
        {
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            {
                vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
            }
            using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                hasAmplitude = version.GetStatic<int>("SDK_INT") >= 26;
            System.IntPtr vibClass = AndroidJNI.GetObjectClass(vibrator.GetRawObject());
            if (hasAmplitude)
            {
                effectClass = new AndroidJavaClass("android.os.VibrationEffect");
                createOneShot = AndroidJNI.GetStaticMethodID(effectClass.GetRawClass(), "createOneShot", "(JI)Landroid/os/VibrationEffect;");
                vibrateEffect = AndroidJNI.GetMethodID(vibClass, "vibrate", "(Landroid/os/VibrationEffect;)V");
            }
            else vibrateMs = AndroidJNI.GetMethodID(vibClass, "vibrate", "(J)V");
            AndroidJNI.DeleteLocalRef(vibClass);
        }
#endif
    }
}
