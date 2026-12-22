using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace UIAnimKit
{
    /// <summary>
    /// Win panelinde yıldızların sırayla açılması. Kazanılan yıldızlar parlak, kazanılmayanlar sönük çıkar;
    /// her kazanılan yıldızda ses ve titreşim tetiklenir.
    /// Oyun kodundan: GetComponent&lt;UIStarRating&gt;().Play(2);
    /// Yıldızlar, adı "Star" ile başlayan çocuklardan otomatik toplanır.
    /// </summary>
    [AddComponentMenu("UIAnimKit/Win/UI Star Rating")]
    public class UIStarRating : MonoBehaviour, IAnimTickable
    {
        [Header("Yıldızlar")]
        [SerializeField] Graphic[] _stars;
        [SerializeField, Range(0, 5), Tooltip("Play On Enable ile kullanılan kazanılan yıldız sayısı.")] int _earned = 3;

        [Header("Zamanlama")]
        [SerializeField, Min(0f)] float _startDelay = 0.6f;
        [SerializeField, Min(0f)] float _interval = 0.35f;
        [SerializeField, Min(0.05f)] float _popDuration = 0.4f;
        [SerializeField, Tooltip("Kazanılmayan yıldızların renk çarpanı.")] Color _unearnedTint = new Color(0.25f, 0.25f, 0.3f, 0.6f);

        [Header("Ses & Haptik")]
        [SerializeField] AudioClip _starSound;
        [SerializeField, Range(0f, 1f)] float _volume = 1f;
        [SerializeField] HapticType _haptic = HapticType.Light;

        [Header("Davranış")]
        [SerializeField] bool _playOnEnable = true;
        [SerializeField] bool _ignoreTimeScale = true;

        public UnityEvent onComplete;
        public event System.Action Completed;

        Vector3[] _baseScale;
        Color[] _baseColor;
        bool[] _fired;
        bool _captured;
        float _time;
        internal bool Running;
        internal bool InList;

        bool IAnimTickable.Running { get { return Running; } }
        bool IAnimTickable.InList { get { return InList; } set { InList = value; } }
        void IAnimTickable.Step(float dt, float unscaledDt) { Step(dt, unscaledDt); }

        /// <summary>Adı "Star" ile başlayan çocuk grafikleri hiyerarşi sırasıyla toplar.</summary>
        public void Collect()
        {
            var found = new List<Graphic>();
            GetComponentsInChildren(true, found);
            var list = new List<Graphic>();
            for (int i = 0; i < found.Count; i++)
                if (found[i].gameObject != gameObject && found[i].name.StartsWith("Star")) list.Add(found[i]);
            _stars = list.ToArray();
        }

        void Reset() { Collect(); }

        void OnEnable() { if (_playOnEnable) Play(); }

        void OnDisable()
        {
            Running = false;
            RestoreAll();
        }

        void OnDestroy() { Running = false; }

        public void Play(int earned)
        {
            _earned = Mathf.Max(0, earned);
            Play();
        }

        public void Play()
        {
            if (!Application.isPlaying) return;
            if (_stars == null || _stars.Length == 0) Collect();
            int n = _stars.Length;
            if (n == 0) return;

            if (!_captured || _baseScale == null || _baseScale.Length != n)
            {
                _baseScale = new Vector3[n];
                _baseColor = new Color[n];
                _fired = new bool[n];
                for (int i = 0; i < n; i++)
                {
                    if (_stars[i] == null) continue;
                    _baseScale[i] = _stars[i].rectTransform.localScale;
                    _baseColor[i] = _stars[i].color;
                }
                _captured = true;
            }

            for (int i = 0; i < n; i++) _fired[i] = false;
            _time = 0f;
            ApplyAt(0f);
            Running = true;
            AnimRunner.Register(this);
        }

        void Step(float dt, float unscaledDt)
        {
            _time += _ignoreTimeScale ? unscaledDt : dt;
            ApplyAt(_time);

            float end = _startDelay + (_stars.Length - 1) * _interval + _popDuration;
            if (_time >= end)
            {
                Running = false;
                if (onComplete != null) onComplete.Invoke();
                if (Completed != null) Completed();
            }
        }

        void ApplyAt(float time)
        {
            for (int i = 0; i < _stars.Length; i++)
            {
                Graphic g = _stars[i];
                if (g == null) continue;

                float start = _startDelay + i * _interval;
                float t = (time - start) / _popDuration;
                bool earned = i < _earned;

                if (t <= 0f)
                {
                    g.rectTransform.localScale = Vector3.zero;
                    continue;
                }

                if (!_fired[i])
                {
                    _fired[i] = true;
                    if (earned)
                    {
                        AnimHooks.Sound(_starSound, _volume);
                        AnimHooks.Haptic(_haptic);
                    }
                }

                float k = Mathf.Clamp01(t);
                float e = EaseFunctions.Evaluate(Ease.OutBack, k);
                g.rectTransform.localScale = _baseScale[i] * e;

                Color c = earned ? _baseColor[i] : _baseColor[i] * _unearnedTint;
                c.a = _baseColor[i].a * (earned ? 1f : _unearnedTint.a) * Mathf.Clamp01(t * 3f);
                g.color = c;
            }
        }

        void RestoreAll()
        {
            if (!_captured || _stars == null) return;
            for (int i = 0; i < _stars.Length && i < _baseScale.Length; i++)
            {
                if (_stars[i] == null) continue;
                _stars[i].rectTransform.localScale = _baseScale[i];
                _stars[i].color = _baseColor[i];
            }
        }
    }
}
