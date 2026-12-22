using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace UIAnimKit
{
    /// <summary>
    /// Bir yazıyı sayarak artırır (0 -> +250). Text ve TextMeshPro ile çalışır.
    /// Oyun kodundan: GetComponent&lt;UICountUp&gt;().Play(1250);
    /// Format: "{0}", "+{0}", "x{0}", "{0:N0}" gibi.
    /// </summary>
    [AddComponentMenu("UIAnimKit/Win/UI Count Up")]
    public class UICountUp : MonoBehaviour, IAnimTickable
    {
        [SerializeField, Tooltip("Boşsa bu objedeki Text/TMP kullanılır.")] Graphic _text;
        [SerializeField] int _from = 0;
        [SerializeField] int _to = 250;
        [SerializeField, Min(0.05f)] float _duration = 0.9f;
        [SerializeField, Min(0f)] float _delay = 0.9f;
        [SerializeField] Ease _ease = Ease.OutCubic;
        [SerializeField] string _format = "{0}";

        [Header("Ses & Haptik (bitişte)")]
        [SerializeField] AudioClip _endSound;
        [SerializeField, Range(0f, 1f)] float _volume = 1f;
        [SerializeField] HapticType _endHaptic = HapticType.None;

        [Header("Davranış")]
        [SerializeField] bool _playOnEnable = true;
        [SerializeField] bool _ignoreTimeScale = true;

        public UnityEvent onComplete;
        public event System.Action Completed;

        System.Action<string> _set;
        int _last;
        float _time;
        internal bool Running;
        internal bool InList;

        bool IAnimTickable.Running { get { return Running; } }
        bool IAnimTickable.InList { get { return InList; } set { InList = value; } }
        void IAnimTickable.Step(float dt, float unscaledDt) { Step(dt, unscaledDt); }

        public void Configure(Graphic text, int from, int to, string format)
        {
            _text = text; _from = from; _to = to; _format = format;
        }

        void OnEnable() { if (_playOnEnable) Play(); }
        void OnDisable() { Running = false; }
        void OnDestroy() { Running = false; }

        public void Play(int to) { _to = to; Play(); }
        public void Play(int from, int to) { _from = from; _to = to; Play(); }

        public void Play()
        {
            if (!Application.isPlaying || !Bind()) return;
            _time = 0f;
            _last = int.MinValue;
            Show(_from);
            Running = true;
            AnimRunner.Register(this);
        }

        // Text ve TMP_Text'e yazan delegate'i bir kez bağlar (UITextBinder: reflection yok, IL2CPP stripping'e güvenli).
        bool Bind()
        {
            if (_set != null) return true;
            if (_text == null) _text = GetComponent<Graphic>();
            _set = UITextBinder.Bind(_text);
            return _set != null;
        }

        void Show(int v)
        {
            if (v == _last) return;
            _last = v;
            _set(string.Format(_format, v));
        }

        void Step(float dt, float unscaledDt)
        {
            _time += _ignoreTimeScale ? unscaledDt : dt;
            float t = Mathf.Clamp01((_time - _delay) / _duration);
            float e = EaseFunctions.Evaluate(_ease, t);
            Show(Mathf.RoundToInt(Mathf.Lerp(_from, _to, e)));

            if (t >= 1f)
            {
                Running = false;
                AnimHooks.Sound(_endSound, _volume);
                AnimHooks.Haptic(_endHaptic);
                if (onComplete != null) onComplete.Invoke();
                if (Completed != null) Completed();
            }
        }
    }
}
