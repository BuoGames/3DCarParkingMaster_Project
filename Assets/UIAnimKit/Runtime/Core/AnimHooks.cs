using System;
using UnityEngine;

namespace UIAnimKit
{
    public enum HapticType { None, Light, Medium, Heavy }

    /// <summary>
    /// Animasyonların ses ve titreşim çıkışı. Varsayılan davranış:
    ///  - Ses: tek bir gizli AudioSource ile PlayOneShot (GC yok).
    ///  - Haptik: Android'de VibrationEffect, iOS'ta Handheld.Vibrate.
    /// Kendi sistemini bağlamak için SoundHandler / HapticHandler'ı ata, örn:
    ///   AnimHooks.SoundHandler = (clip, vol) => MyAudio.PlaySfx(clip, vol);
    /// Ayarlar menüsü için SoundEnabled / HapticsEnabled'ı kullan.
    /// </summary>
    public static class AnimHooks
    {
        public static bool SoundEnabled = true;
        public static bool HapticsEnabled = true;
        public static Action<AudioClip, float> SoundHandler;
        public static Action<HapticType> HapticHandler;

        static AudioSource _source;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _source = null;
            SoundEnabled = true;
            HapticsEnabled = true;
            SoundHandler = null;
            HapticHandler = null;
        }

        public static void Sound(AudioClip clip, float volume = 1f)
        {
            if (clip == null || !SoundEnabled) return;
            if (SoundHandler != null) { SoundHandler(clip, volume); return; }

            EnsureSource();
            if (_source != null) _source.PlayOneShot(clip, volume);
        }

        public static void Haptic(HapticType type)
        {
            if (type == HapticType.None || !HapticsEnabled) return;
            if (HapticHandler != null) { HapticHandler(type); return; }
            Haptics.Play(type);
        }

        static void EnsureSource()
        {
            if (_source != null || !Application.isPlaying) return;
            var go = new GameObject("[UIAnimKit Audio]");
            go.hideFlags = HideFlags.HideInHierarchy | HideFlags.DontSave;
            UnityEngine.Object.DontDestroyOnLoad(go);
            _source = go.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            _source.ignoreListenerPause = true;
        }
    }

    static class Haptics
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject _vibrator;
        static int _sdk;
        static bool _init, _failed;

        static void Init()
        {
            _init = true;
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                    _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                using (var ver = new AndroidJavaClass("android.os.Build$VERSION"))
                    _sdk = ver.GetStatic<int>("SDK_INT");
            }
            catch (Exception) { _failed = true; }
        }

        public static void Play(HapticType type)
        {
            if (!_init) Init();
            // Handheld.Vibrate referansı Unity'nin manifest'e VIBRATE iznini eklemesini sağlar.
            if (_failed || _vibrator == null) { Handheld.Vibrate(); return; }

            long ms; int amp;
            switch (type)
            {
                case HapticType.Light: ms = 15; amp = 60; break;
                case HapticType.Medium: ms = 30; amp = 130; break;
                default: ms = 50; amp = 255; break;
            }

            try
            {
                if (_sdk >= 26)
                {
                    using (var cls = new AndroidJavaClass("android.os.VibrationEffect"))
                    using (var effect = cls.CallStatic<AndroidJavaObject>("createOneShot", ms, amp))
                        _vibrator.Call("vibrate", effect);
                }
                else _vibrator.Call("vibrate", ms);
            }
            catch (Exception) { Handheld.Vibrate(); }
        }
#elif UNITY_IOS && !UNITY_EDITOR
        public static void Play(HapticType type) { Handheld.Vibrate(); }
#else
        public static void Play(HapticType type) { }
#endif
    }
}
