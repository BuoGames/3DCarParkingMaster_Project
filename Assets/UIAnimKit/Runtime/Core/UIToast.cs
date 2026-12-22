using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace UIAnimKit
{
    /// <summary>
    /// Kısa bildirim mesajı (toast): kayarak gelir, bekler, çıkar. Birden fazla mesaj sıraya girer.
    /// Kod: UIToast.Show("Item collected!");  UIToast.Show("Saved", 3f);
    /// Toast objesi sahnede aktif kalır (başlangıçta görünmez olur). Mesaj yazısı Text veya TMP olabilir.
    /// </summary>
    [AddComponentMenu("UIAnimKit/UI/UI Toast")]
    [RequireComponent(typeof(CanvasGroup))]
    public class UIToast : MonoBehaviour, IAnimTickable
    {
        enum Phase { Idle, In, Hold, Out }
        struct Item { public string Text; public float Hold; }

        [SerializeField] Graphic _label;
        [SerializeField, Tooltip("Başlangıç ofseti (canvas birimi). (0,140): aşağıdan yukarı kayar.")] Vector2 _slide = new Vector2(0f, 140f);
        [SerializeField, Min(0.05f)] float _inDuration = 0.35f;
        [SerializeField, Min(0.05f)] float _outDuration = 0.25f;
        [SerializeField, Min(0.2f)] float _defaultHold = 2f;
        [SerializeField, Range(1, 10)] int _maxQueue = 4;

        [Header("Ses & Haptik")]
        [SerializeField] AudioClip _showSound;
        [SerializeField, Range(0f, 1f)] float _volume = 0.8f;
        [SerializeField] HapticType _showHaptic = HapticType.None;

        [SerializeField] bool _ignoreTimeScale = true;

        static UIToast _inst;
        public static UIToast Instance
        {
            get
            {
                if (_inst == null) _inst = FindFirstObjectByType<UIToast>(FindObjectsInactive.Include);
                return _inst;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _inst = null; }

        public static void Show(string message, float hold = -1f)
        {
            UIToast t = Instance;
            if (t == null) { Debug.LogWarning("[UIAnimKit] Sahnede UIToast yok. Panel Templates > Toast ile oluştur."); return; }
            t.Enqueue(message, hold);
        }

        readonly Queue<Item> _queue = new Queue<Item>(4);
        RectTransform _rt;
        CanvasGroup _group;
        System.Action<string> _setText;
        Vector2 _base;
        Phase _phase = Phase.Idle;
        float _t, _hold;
        bool _init;
        internal bool Running;
        internal bool InList;

        bool IAnimTickable.Running { get { return Running; } }
        bool IAnimTickable.InList { get { return InList; } set { InList = value; } }
        void IAnimTickable.Step(float dt, float unscaledDt) { Step(dt, unscaledDt); }

        void EnsureInit()
        {
            if (_init) return;
            _init = true;
            _rt = (RectTransform)transform;
            _group = GetComponent<CanvasGroup>();
            _setText = UITextBinder.Bind(_label);
            _base = _rt.anchoredPosition;
        }

        void OnEnable()
        {
            _inst = this;
            EnsureInit();
            HideNow();
        }

        void OnDisable() { Running = false; }
        void OnDestroy() { Running = false; if (_inst == this) _inst = null; }

        public void Enqueue(string message, float hold = -1f)
        {
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            EnsureInit();
            if (_queue.Count >= _maxQueue) return;
            _queue.Enqueue(new Item { Text = message, Hold = hold > 0f ? hold : _defaultHold });
            if (_phase == Phase.Idle) Next();
        }

        /// <summary>Gösterilen mesajı hemen kapatır.</summary>
        public void Dismiss()
        {
            if (_phase == Phase.In || _phase == Phase.Hold) { _phase = Phase.Out; _t = 0f; }
        }

        void HideNow()
        {
            _phase = Phase.Idle;
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            _group.interactable = false;
            _rt.anchoredPosition = _base;
        }

        void Next()
        {
            if (_queue.Count == 0) { HideNow(); Running = false; return; }
            Item it = _queue.Dequeue();
            UITextBinder.Set(_setText, it.Text);
            _hold = it.Hold;
            _phase = Phase.In;
            _t = 0f;
            AnimHooks.Sound(_showSound, _volume);
            AnimHooks.Haptic(_showHaptic);
            Running = true;
            AnimRunner.Register(this);
        }

        void Step(float dt, float unscaledDt)
        {
            float d = _ignoreTimeScale ? unscaledDt : dt;

            switch (_phase)
            {
                case Phase.In:
                {
                    _t += d / _inDuration;
                    float k = Mathf.Clamp01(_t);
                    float e = EaseFunctions.Evaluate(Ease.OutBack, k);
                    _rt.anchoredPosition = _base + Vector2.LerpUnclamped(_slide, Vector2.zero, e);
                    _group.alpha = Mathf.Clamp01(k * 2.5f);
                    if (k >= 1f) { _phase = Phase.Hold; _t = 0f; }
                    break;
                }
                case Phase.Hold:
                    _t += d;
                    if (_t >= _hold) { _phase = Phase.Out; _t = 0f; }
                    break;

                case Phase.Out:
                {
                    _t += d / _outDuration;
                    float k = Mathf.Clamp01(_t);
                    float e = EaseFunctions.Evaluate(Ease.InQuad, k);
                    _rt.anchoredPosition = _base + Vector2.Lerp(Vector2.zero, _slide * 0.35f, e);
                    _group.alpha = 1f - k;
                    if (k >= 1f) Next();
                    break;
                }
            }
        }
    }
}
