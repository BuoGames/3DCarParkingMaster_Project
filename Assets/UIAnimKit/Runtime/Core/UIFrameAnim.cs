using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace UIAnimKit
{
    /// <summary>
    /// Sprite'lardan kod tabanlı kare kare animasyon (flipbook): coin dönmesi, loading spinner, patlama...
    /// Animator gerekmez. Image veya SpriteRenderer üzerinde çalışır; oynarken GC üretmez.
    /// </summary>
    [AddComponentMenu("UIAnimKit/Sprite/UI Frame Anim")]
    public class UIFrameAnim : MonoBehaviour, IAnimTickable
    {
        public enum LoopMode { Once, Loop, PingPong }

        [SerializeField] Sprite[] _frames;
        [SerializeField, Min(1f)] float _fps = 12f;
        [SerializeField] LoopMode _loop = LoopMode.Loop;
        [SerializeField, Tooltip("Her karede Image.SetNativeSize çağırır (farklı boyutlu kareler için).")] bool _setNativeSize = false;
        [SerializeField] bool _playOnEnable = true;
        [SerializeField] bool _ignoreTimeScale = true;

        public UnityEvent onComplete;
        public event System.Action Completed;

        Image _img;
        SpriteRenderer _sr;
        float _time;
        int _last = -1;
        internal bool Running;
        internal bool InList;

        bool IAnimTickable.Running { get { return Running; } }
        bool IAnimTickable.InList { get { return InList; } set { InList = value; } }
        void IAnimTickable.Step(float dt, float unscaledDt) { Step(dt, unscaledDt); }

        public bool IsPlaying { get { return Running; } }
        public float Fps { get { return _fps; } set { _fps = Mathf.Max(1f, value); } }

        public void SetFrames(Sprite[] frames)
        {
            _frames = frames;
            _last = -1;
        }

        void OnEnable() { if (_playOnEnable) Play(); }
        void OnDisable() { Running = false; }
        void OnDestroy() { Running = false; }

        public void Play()
        {
            if (_frames == null || _frames.Length == 0) return;
            if (_img == null && _sr == null)
            {
                _img = GetComponent<Image>();
                if (_img == null) _sr = GetComponent<SpriteRenderer>();
                if (_img == null && _sr == null) return;
            }

            _time = 0f;
            _last = -1;
            Apply(0);
            if (!Application.isPlaying) return;
            Running = true;
            AnimRunner.Register(this);
        }

        public void Stop() { Running = false; }

        void Step(float dt, float unscaledDt)
        {
            _time += _ignoreTimeScale ? unscaledDt : dt;
            int n = _frames.Length;
            int step = (int)(_time * _fps);
            int idx;

            switch (_loop)
            {
                case LoopMode.Once:
                    if (step >= n)
                    {
                        Apply(n - 1);
                        Running = false;
                        if (onComplete != null) onComplete.Invoke();
                        if (Completed != null) Completed();
                        return;
                    }
                    idx = step;
                    break;

                case LoopMode.PingPong:
                {
                    int period = Mathf.Max(1, 2 * n - 2);
                    int k = step % period;
                    idx = k < n ? k : period - k;
                    break;
                }

                default:
                    idx = step % n;
                    break;
            }
            Apply(idx);
        }

        void Apply(int idx)
        {
            if (idx == _last || idx < 0 || idx >= _frames.Length) return;
            _last = idx;
            Sprite s = _frames[idx];
            if (_img != null)
            {
                _img.sprite = s;
                if (_setNativeSize) _img.SetNativeSize();
            }
            else if (_sr != null) _sr.sprite = s;
        }
    }
}
