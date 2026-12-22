using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace UIAnimKit.EditorTools
{
    /// <summary>
    /// Play'e basmadan, sahnedeki gerçek objenin animasyonunu oynatır ve bitince objeyi eski haline döndürür.
    /// Not: Parçacık/ses/haptik efektleri (UIConfetti, UICollectFly vb.) sadece Play modunda çalışır.
    /// </summary>
    static class ScenePreview
    {
        static readonly List<UIAnimBase> Involved = new List<UIAnimBase>();
        static readonly List<CanvasGroup> TempGroups = new List<CanvasGroup>();
        static bool _active, _waitingEnd, _hooked;
        static double _last, _endAt, _maxAt;

        public static bool Active { get { return _active; } }

        public static bool Play(GameObject root, bool reverse, out string error)
        {
            Stop();
            error = null;
            if (EditorApplication.isPlaying)
            {
                error = "Sahne önizlemesi Play modunda kapalı; oyunu zaten oynatabilirsin.";
                return false;
            }

            UIAnimBase[] all = root.GetComponentsInChildren<UIAnimBase>(false);
            if (all.Length == 0)
            {
                error = "Seçili objede ve altında (aktif) animasyon yok.";
                return false;
            }

            Involved.AddRange(all);

            // Alpha kullanan preset'ler için geçici CanvasGroup (bitince silinir; sahne kirlenmesin)
            foreach (UIAnimBase a in all)
            {
                if (!a.NeedsAlpha || !(a.transform is RectTransform)) continue;
                if (a.GetComponent<CanvasGroup>() != null) continue;
                TempGroups.Add(a.gameObject.AddComponent<CanvasGroup>());
            }

            var inSequence = new HashSet<UIAnimBase>();
            foreach (AnimSequence seq in root.GetComponentsInChildren<AnimSequence>(false))
            {
                foreach (UIAnimBase it in seq.Items) if (it != null) inSequence.Add(it);
                seq.Play(reverse);
            }
            foreach (UIAnimBase a in all)
                if (!inSequence.Contains(a)) a.Play(reverse);

            _last = EditorApplication.timeSinceStartup;
            _maxAt = _last + 8.0;
            _waitingEnd = false;
            _active = true;
            Hook(true);
            return true;
        }

        public static void Stop()
        {
            if (!_active && Involved.Count == 0 && TempGroups.Count == 0) return;

            foreach (UIAnimBase a in Involved)
                if (a != null) a.ResetToOrigin();

            AnimRunner.Tick(0f, 0f);   // listeden temizle

            foreach (CanvasGroup g in TempGroups)
                if (g != null) Object.DestroyImmediate(g);

            Involved.Clear();
            TempGroups.Clear();
            _active = false;
            Hook(false);
            InternalEditorUtility.RepaintAllViews();
        }

        static void Hook(bool on)
        {
            if (on && !_hooked)
            {
                EditorApplication.update += Tick;
                EditorApplication.playModeStateChanged += OnPlayMode;
                AssemblyReloadEvents.beforeAssemblyReload += Stop;
                _hooked = true;
            }
            else if (!on && _hooked)
            {
                EditorApplication.update -= Tick;
                EditorApplication.playModeStateChanged -= OnPlayMode;
                AssemblyReloadEvents.beforeAssemblyReload -= Stop;
                _hooked = false;
            }
        }

        static void OnPlayMode(PlayModeStateChange c) { Stop(); }

        static void Tick()
        {
            double now = EditorApplication.timeSinceStartup;
            float dt = Mathf.Min(0.1f, (float)(now - _last));
            _last = now;

            AnimRunner.Tick(dt, dt);
            InternalEditorUtility.RepaintAllViews();

            bool any = Involved.Any(a => a != null && a.IsPlaying);
            if (now >= _maxAt) { Stop(); return; }            // sonsuz loop'lara karşı üst sınır

            if (any) { _waitingEnd = false; return; }
            if (!_waitingEnd) { _waitingEnd = true; _endAt = now + 0.8; return; }  // bitiş halini kısa süre göster
            if (now >= _endAt) Stop();
        }
    }
}
