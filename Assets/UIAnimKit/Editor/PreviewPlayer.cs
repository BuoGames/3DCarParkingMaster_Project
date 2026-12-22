using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace UIAnimKit.EditorTools
{
    /// <summary>
    /// Önizlemeleri sürer. Preset'ler gizli bir instance üzerinden çalışır ve pencere içindeki
    /// örnek (mock) VisualElement'lere uygulanır; sahne ve seçili obje hiç etkilenmez.
    /// </summary>
    public sealed class PreviewPlayer : IDisposable
    {
        public sealed class Session
        {
            public UIAnimBase Anim;
            public VisualElement Element;
            public IAnimTarget Target;
            public bool Reverse;
            public float Offset;       // başlangıca eklenen bekleme (sequence önizlemesi için)
            public float Period;       // > 0 ise bu periyotla döngüye girer (hold yok)
            public bool Paused;        // true: ManualTime anında donar (zaman çubuğu)
            public float ManualTime;
            public float Time;         // oynatma zamanı (hız çarpanı uygulanmış)
            public bool Captured, Hold;
            public float HoldLeft;
        }

        /// <summary>Canvas birimlerini (örn. 500px kaydırma) küçük önizleme alanına sığdırır.</summary>
        const float PositionScale = 0.25f;
        const float HoldSeconds = 0.7f;

        /// <summary>Önizleme hızı çarpanı (yavaş çekim için &lt; 1).</summary>
        public float Speed = 1f;

        readonly Dictionary<PresetInfo, UIAnimBase> _instances = new Dictionary<PresetInfo, UIAnimBase>();
        readonly List<Session> _sessions = new List<Session>();
        double _last;

        /// <summary>Preset'in önizleme instance'ı. Yan paneldeki ayarlar bu instance'ı düzenler.</summary>
        public UIAnimBase GetInstance(PresetInfo info)
        {
            UIAnimBase inst;
            if (_instances.TryGetValue(info, out inst) && inst != null) return inst;

            var go = new GameObject("UIAnimKit Preview " + info.Type.Name);
            go.hideFlags = HideFlags.HideAndDontSave;
            go.SetActive(false); // OnEnable çalışmasın, runner'a hiç girmesin
            inst = (UIAnimBase)go.AddComponent(info.Type);
            inst.ApplyDefaults();
            if (!string.IsNullOrEmpty(info.UserJson)) JsonUtility.FromJsonOverwrite(info.UserJson, inst);
            _instances[info] = inst;
            return inst;
        }

        public Session Begin(PresetInfo info, VisualElement element, float offset = 0f, float period = 0f)
        {
            var s = new Session
            {
                Anim = GetInstance(info),
                Element = element,
                Offset = offset,
                Period = period,
                Target = new PreviewTarget(new VisualElementAnimTarget(element), PositionScale)
            };
            _sessions.Add(s);
            return s;
        }

        public void End(Session s)
        {
            if (s == null) return;
            if (s.Captured && s.Element != null) s.Target.Restore();
            _sessions.Remove(s);
        }

        public void Tick()
        {
            double now = EditorApplication.timeSinceStartup;
            float dt = Mathf.Min(0.1f, (float)(now - _last));
            _last = now;
            if (_sessions.Count == 0) return;
            dt *= Speed;

            for (int i = _sessions.Count - 1; i >= 0; i--)
            {
                Session s = _sessions[i];
                if (s.Element == null || s.Element.panel == null || s.Anim == null) { _sessions.RemoveAt(i); continue; }

                if (!s.Captured)
                {
                    if (!LayoutReady(s.Element)) continue;
                    s.Target.Capture();
                    s.Captured = true;
                    s.Time = 0f;
                }

                if (s.Paused)
                {
                    s.Anim.Sample(s.Target, s.ManualTime, s.Reverse);
                    continue;
                }

                s.Time += dt;

                if (s.Period > 0f)
                {
                    float t = s.Time % s.Period;
                    s.Anim.Sample(s.Target, t - s.Offset, s.Reverse);
                    continue;
                }

                if (s.Hold)
                {
                    s.HoldLeft -= dt;
                    if (s.HoldLeft > 0f) continue;
                    s.Hold = false;
                    s.Time = 0f;
                }

                bool finished = s.Anim.Sample(s.Target, s.Time - s.Offset, s.Reverse);
                if (finished) { s.Hold = true; s.HoldLeft = HoldSeconds; }
            }
        }

        static bool LayoutReady(VisualElement e)
        {
            Rect r = e.layout;
            return e.panel != null && !float.IsNaN(r.width) && r.width > 0f;
        }

        public void Dispose()
        {
            for (int i = _sessions.Count - 1; i >= 0; i--) End(_sessions[i]);
            _sessions.Clear();
            foreach (var kv in _instances)
                if (kv.Value != null) UnityEngine.Object.DestroyImmediate(kv.Value.gameObject);
            _instances.Clear();
        }

        /// <summary>VisualElement hedefini sarar; konumu önizleme ölçeğine küçültür, referans boyut olarak telefon ekranı verir.</summary>
        sealed class PreviewTarget : IAnimTarget
        {
            readonly IAnimTarget _inner;
            readonly float _k;
            public PreviewTarget(IAnimTarget inner, float k) { _inner = inner; _k = k; }

            public bool IsValid { get { return _inner.IsValid; } }
            public void Capture() { _inner.Capture(); }
            public void Restore() { _inner.Restore(); }
            public Vector3 OriginPosition { get { return _inner.OriginPosition; } }
            public Vector3 OriginScale { get { return _inner.OriginScale; } }
            public float OriginRotation { get { return _inner.OriginRotation; } }
            public float OriginAlpha { get { return _inner.OriginAlpha; } }
            public Color OriginColor { get { return _inner.OriginColor; } }
            public Vector2 ReferenceSize { get { return new Vector2(1080f, 1920f); } }
            public void SetPosition(Vector3 p) { _inner.SetPosition(p * _k); }
            public void SetScale(Vector3 s) { _inner.SetScale(s); }
            public void SetRotation(float z) { _inner.SetRotation(z); }
            public void SetAlpha(float a) { _inner.SetAlpha(a); }
            public void SetColor(Color c) { _inner.SetColor(c); }
        }
    }
}
