using System.Collections.Generic;
using UnityEngine;

namespace UIAnimKit
{
    /// <summary>
    /// Tüm aktif animasyonları tek bir Update döngüsünde süren merkezi motor.
    /// Tween nesnesi üretilmez, bu yüzden oynatma sırasında GC allocation yoktur.
    /// Editor önizlemesi (oyun çalışmıyorken) Tick'i kendisi çağırır.
    /// </summary>
    public static class AnimRunner
    {
        /// <summary>Uygulama dönüşü gibi büyük frame sıçramalarında animasyonun atlamasını engeller.</summary>
        public const float MaxDelta = 0.1f;

        static readonly List<IAnimTickable> List = new List<IAnimTickable>(64);
        static AnimRunnerDriver _driver;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            List.Clear();
            _driver = null;
        }

        internal static void Register(IAnimTickable anim)
        {
            if (!anim.InList)
            {
                anim.InList = true;
                List.Add(anim);
            }
            EnsureDriver();
        }

        static void EnsureDriver()
        {
            if (_driver != null || !Application.isPlaying) return;
            var go = new GameObject("[UIAnimKit Runner]");
            go.hideFlags = HideFlags.HideInHierarchy | HideFlags.DontSave;
            UnityEngine.Object.DontDestroyOnLoad(go);
            _driver = go.AddComponent<AnimRunnerDriver>();
        }

        /// <summary>Animasyonları ilerletir. Runtime'da driver, editor önizlemesinde EditorWindow çağırır.</summary>
        public static void Tick(float deltaTime, float unscaledDeltaTime)
        {
            int n = List.Count;
            for (int i = 0; i < n; i++)
            {
                IAnimTickable a = List[i];
                if (a != null && a.Running) a.Step(deltaTime, unscaledDeltaTime);
            }

            // Biten/durdurulanları temizle (callback içinde eklenenler listenin sonunda korunur).
            int w = 0;
            for (int r = 0; r < List.Count; r++)
            {
                IAnimTickable a = List[r];
                if (a != null && a.Running) List[w++] = a;
                else if (a != null) a.InList = false;
            }
            if (w < List.Count) List.RemoveRange(w, List.Count - w);
        }

        public static int ActiveCount { get { return List.Count; } }
    }

    sealed class AnimRunnerDriver : MonoBehaviour
    {
        void Update()
        {
            AnimRunner.Tick(
                Mathf.Min(Time.deltaTime, AnimRunner.MaxDelta),
                Mathf.Min(Time.unscaledDeltaTime, AnimRunner.MaxDelta));
        }
    }
}
