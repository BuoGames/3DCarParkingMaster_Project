using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace UIAnimKit
{
    /// <summary>
    /// Animasyonlu ilerleme çubuğu: yumuşak dolum, gecikmeli "hasar" çubuğu, yüzde yazısı, renk gradyanı, dolunca vurgu.
    /// Kod: bar.SetValue(0.7f);  bar.AddValue(-0.1f);  bar.SetValue(1f, instant: true);
    /// Fill: Image.Type = Filled ise fillAmount, değilse sol çıpalı genişlik (anchorMax.x) kullanılır.
    /// </summary>
    [AddComponentMenu("UIAnimKit/UI/UI Progress Bar")]
    public class UIProgressBar : MonoBehaviour, IAnimTickable
    {
        [Header("Referanslar")]
        [SerializeField] Image _fill;
        [SerializeField, Tooltip("Opsiyonel: değer düşünce gecikmeyle azalan arka çubuk (hasar efekti).")] Image _trail;
        [SerializeField] Graphic _label;
        [SerializeField, Tooltip("{0} = yüzde (0-100).")] string _labelFormat = "{0}%";

        [Header("Değer ve hareket")]
        [SerializeField, Range(0f, 1f)] float _value = 0f;
        [SerializeField, Min(0f)] float _smoothTime = 0.35f;
        [SerializeField] Ease _ease = Ease.OutCubic;
        [SerializeField, Min(0f)] float _trailDelay = 0.4f;
        [SerializeField, Min(0.01f), Tooltip("Hasar çubuğunun saniyedeki azalma hızı.")] float _trailSpeed = 0.8f;
        [SerializeField] bool _useGradient = false;
        [SerializeField] Gradient _colorByValue = new Gradient();

        [Header("Dolunca")]
        [SerializeField] bool _punchOnFull = true;
        [SerializeField] AudioClip _fullSound;
        [SerializeField, Range(0f, 1f)] float _volume = 1f;
        [SerializeField] HapticType _fullHaptic = HapticType.Light;
        public UnityEvent onFull;
        public event System.Action Full;

        [Header("Davranış")]
        [SerializeField] bool _ignoreTimeScale = true;

        System.Action<string> _setLabel;
        bool _bound, _moving, _wasFull;
        float _from, _to, _t, _shown, _trailShown, _trailWait, _punch = -1f;
        int _lastPercent = -1;
        Vector3 _baseScale;
        internal bool Running;
        internal bool InList;

        bool IAnimTickable.Running { get { return Running; } }
        bool IAnimTickable.InList { get { return InList; } set { InList = value; } }
        void IAnimTickable.Step(float dt, float unscaledDt) { Step(dt, unscaledDt); }

        public float Value { get { return _to; } }

        public void SetFill(Image fill, Image trail, Graphic label)
        {
            _fill = fill; _trail = trail; _label = label; _bound = false;
        }

        void OnEnable()
        {
            Bind();
            _shown = _trailShown = _to = _from = _value;
            _wasFull = _value >= 0.9999f;
            ApplyVisual();
        }

        void OnDisable() { Running = false; if (_punch >= 0f) { transform.localScale = _baseScale; _punch = -1f; } }
        void OnDestroy() { Running = false; }

        void Bind()
        {
            if (_bound) return;
            _bound = true;
            _setLabel = UITextBinder.Bind(_label);
        }

        public void AddValue(float delta, bool instant = false) { SetValue(_to + delta, instant); }

        public void SetValue(float v, bool instant = false)
        {
            Bind();
            v = Mathf.Clamp01(v);
            _value = v;

            if (instant || !Application.isPlaying)
            {
                _from = _to = _shown = _trailShown = v;
                _moving = false;
                _wasFull = v >= 0.9999f;
                ApplyVisual();
                return;
            }

            if (v < _to) _trailWait = _trailDelay;   // düşüşte hasar çubuğu bir süre bekler
            if (v < 0.9999f) _wasFull = false;
            _from = _shown;
            _to = v;
            _t = 0f;
            _moving = true;
            Running = true;
            AnimRunner.Register(this);
        }

        void Step(float dt, float unscaledDt)
        {
            float d = _ignoreTimeScale ? unscaledDt : dt;
            bool busy = false;

            if (_moving)
            {
                _t += d / Mathf.Max(0.0001f, _smoothTime);
                float k = Mathf.Clamp01(_t);
                _shown = Mathf.LerpUnclamped(_from, _to, EaseFunctions.Evaluate(_ease, k));
                if (k >= 1f)
                {
                    _moving = false;
                    _shown = _to;
                    if (_to >= 0.9999f && !_wasFull) { _wasFull = true; OnFull(); }
                }
                else busy = true;
            }

            if (_trail != null)
            {
                if (_trailShown > _shown)
                {
                    if (_trailWait > 0f) _trailWait -= d;
                    else _trailShown = Mathf.MoveTowards(_trailShown, _shown, _trailSpeed * d);
                    busy = true;
                }
                else _trailShown = _shown;
            }
            else _trailShown = _shown;

            if (_punch >= 0f)
            {
                _punch += d;
                float p = Mathf.Clamp01(_punch / 0.28f);
                transform.localScale = _baseScale * (1f + 0.08f * Mathf.Sin(p * Mathf.PI));
                if (p >= 1f) { transform.localScale = _baseScale; _punch = -1f; }
                else busy = true;
            }

            ApplyVisual();
            if (!busy) Running = false;
        }

        void OnFull()
        {
            AnimHooks.Sound(_fullSound, _volume);
            AnimHooks.Haptic(_fullHaptic);
            if (_punchOnFull) { _baseScale = transform.localScale; _punch = 0f; }
            if (onFull != null) onFull.Invoke();
            if (Full != null) Full();
        }

        void ApplyVisual()
        {
            SetAmount(_fill, _shown);
            SetAmount(_trail, _trailShown);
            if (_useGradient && _fill != null) _fill.color = _colorByValue.Evaluate(_shown);

            if (_setLabel != null)
            {
                int pct = Mathf.RoundToInt(_shown * 100f);
                if (pct != _lastPercent)
                {
                    _lastPercent = pct;
                    _setLabel(string.Format(_labelFormat, pct));
                }
            }
        }

        static void SetAmount(Image img, float v)
        {
            if (img == null) return;
            if (img.type == Image.Type.Filled) { img.fillAmount = v; return; }
            RectTransform rt = img.rectTransform;
            Vector2 max = rt.anchorMax;
            max.x = v;
            rt.anchorMax = max;
        }
    }
}
