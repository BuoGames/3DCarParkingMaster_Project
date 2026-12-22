using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UIElements;

namespace UIAnimKit
{
    public enum LoopType { None, Restart, PingPong }
    public enum TargetMode { GameObject, UIToolkit }

    /// <summary>
    /// Tüm animasyon preset'lerinin base component'i.
    /// Yeni preset yazmak için: bu sınıftan türet, OnApply'ı doldur, Reset'te varsayılanları ver.
    ///   OnApply(target, e): e = ease uygulanmış ilerleme (0 = başlangıç hali, 1 = bitiş hali).
    ///   Değerleri her zaman target.Origin* değerlerine göre hesapla.
    /// </summary>
    public abstract class UIAnimBase : MonoBehaviour, IAnimTickable
    {
        [Header("Zamanlama")]
        [SerializeField, Min(0f), Tooltip("Bir döngünün süresi (sn).")]
        float _duration = 0.4f;
        [SerializeField, Min(0f), Tooltip("Başlamadan önce beklenecek süre (sn). Beklerken obje başlangıç halinde durur.")]
        float _delay = 0f;
        [SerializeField, Min(0.01f), Tooltip("Oynatma hızı çarpanı.")]
        float _speed = 1f;
        [SerializeField] Ease _ease = Ease.OutBack;
        [SerializeField, Tooltip("Sadece Ease = Custom iken kullanılır.")]
        AnimationCurve _curve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [Header("Döngü")]
        [SerializeField] LoopType _loopType = LoopType.None;
        [SerializeField, Min(-1), Tooltip("-1 = sonsuz. Loop Type = None iken yok sayılır.")]
        int _loopCount = -1;

        [Header("Davranış")]
        [SerializeField, Tooltip("Açık: Time.timeScale = 0 iken de oynar (Win/Fail panelleri için ideal).")]
        bool _ignoreTimeScale = true;
        [SerializeField] bool _playOnEnable = true;
        [SerializeField, Tooltip("Obje kapanınca orijinal değerlerine dön (panelleri tekrar açmak için güvenli).")]
        bool _resetOnDisable = true;

        [Header("Hedef")]
        [SerializeField] TargetMode _targetMode = TargetMode.GameObject;
        [SerializeField, Tooltip("Sadece UI Toolkit modunda.")] UIDocument _document;
        [SerializeField, Tooltip("UI Toolkit'te animasyonlanacak elemanın name'i. Boşsa root eleman.")]
        string _elementName;

        [Header("Eventler")]
        public UnityEvent onStart;
        public UnityEvent onComplete;

        [Header("Ses & Haptik (opsiyonel)")]
        [SerializeField, Tooltip("Hareket başlarken çalar.")] AudioClip _startSound;
        [SerializeField, Tooltip("Animasyon bitince çalar.")] AudioClip _endSound;
        [SerializeField, Range(0f, 1f)] float _soundVolume = 1f;
        [SerializeField] HapticType _startHaptic = HapticType.None;
        [SerializeField] HapticType _endHaptic = HapticType.None;

        // Kod tarafı için allocation'sız alternatifler
        public event System.Action Started;
        public event System.Action Completed;

        // ---- Runtime durumu ----
        IAnimTarget _target;
        bool _hasOrigin, _reverse, _pendingStart, _pendingReverse, _startHooksFired;
        float _elapsed, _delayLeft, _pendingExtra;
        int _retryFrames;
        internal bool Running;
        internal bool InList;

        // IAnimTickable (AnimRunner için)
        bool IAnimTickable.Running { get { return Running; } }
        bool IAnimTickable.InList { get { return InList; } set { InList = value; } }
        void IAnimTickable.Step(float dt, float unscaledDt) { Step(dt, unscaledDt); }

        // ---- Public özellikler ----
        public bool IsPlaying { get { return Running && !_pendingStart; } }
        public bool IsInfiniteLoop { get { return _loopType != LoopType.None && _loopCount < 0; } }
        public float Duration { get { return _duration; } set { _duration = Mathf.Max(0f, value); } }
        public float Delay { get { return _delay; } set { _delay = Mathf.Max(0f, value); } }
        public float Speed { get { return _speed; } set { _speed = Mathf.Max(0.01f, value); } }
        public Ease EaseType { get { return _ease; } set { _ease = value; } }
        public bool IgnoreTimeScale { get { return _ignoreTimeScale; } set { _ignoreTimeScale = value; } }
        public bool PlayOnEnable { get { return _playOnEnable; } set { _playOnEnable = value; } }
        public AnimationCurve CustomCurve { get { return _curve; } }

        /// <summary>Bu preset alpha kullanıyor mu (editor önizlemesi için).</summary>
        public bool NeedsAlpha { get { return UsesAlpha; } }

        /// <summary>Bu preset alpha kullanıyorsa true döndür (UI'da CanvasGroup otomatik eklenir).</summary>
        protected virtual bool UsesAlpha { get { return false; } }

        /// <summary>e = ease uygulanmış ilerleme. 0 = başlangıç hali, 1 = bitiş hali (aşabilir).</summary>
        protected abstract void OnApply(IAnimTarget target, float e);

        /// <summary>Component eklenince çağrılır. Preset'ler varsayılan süre/ease'lerini burada verir.</summary>
        protected virtual void Reset() { }

        protected void SetDefaults(float duration, Ease ease, float delay = 0f)
        {
            _duration = duration;
            _ease = ease;
            _delay = delay;
        }

        protected void SetLoop(LoopType type, int count = -1)
        {
            _loopType = type;
            _loopCount = count;
        }

        /// <summary>Varsayılan değerleri yükler (editor araçları yeni instance oluştururken kullanır).</summary>
        public void ApplyDefaults() { Reset(); }

        /// <summary>
        /// Editor önizlemesi: verilen hedefte, başlangıçtan itibaren 'time' sn sonraki durumu uygular.
        /// Animasyon bittiyse true döner (sonsuz loop'larda hiç dönmez).
        /// </summary>
        public bool Sample(IAnimTarget target, float time, bool reverse)
        {
            float tt = time * _speed - _delay;
            float t = 0f;
            bool finished = false;
            if (tt > 0f) finished = EvaluateTime(tt, out t);
            float lin = reverse ? 1f - t : t;
            OnApply(target, EaseFunctions.Evaluate(_ease, lin, _curve));
            return finished;
        }

        // ---- Oynatma API'si ----
        public void Play() { Play(false); }
        public void PlayReverse() { Play(true); }

        /// <param name="reverse">true: animasyonu tersten oynatır (örn. panel kapanışı).</param>
        public void Play(bool reverse) { PlayInternal(reverse, 0f); }

        /// <summary>AnimSequence'in kullandığı giriş: ekstra bekleme süresiyle başlatır. Başladıysa true.</summary>
        internal bool PlayInternal(bool reverse, float extraDelay)
        {
            if (!isActiveAndEnabled) return false;
            _pendingStart = false;

            if (!EnsureTarget())
            {
                // UI Toolkit'te rootVisualElement ilk frame'lerde hazır olmayabilir: birkaç frame bekle.
                if (_targetMode == TargetMode.UIToolkit)
                {
                    _pendingStart = true;
                    _pendingReverse = reverse;
                    _pendingExtra = extraDelay;
                    _retryFrames = 0;
                    Running = true;
                    AnimRunner.Register(this);
                    return true;
                }
                return false;
            }
            Begin(reverse, extraDelay);
            return true;
        }

        /// <summary>Animasyonu bulunduğu yerde durdurur.</summary>
        public void Stop()
        {
            Running = false;
            _pendingStart = false;
        }

        /// <summary>Animasyonu anında bitirir (bitiş durumunu uygular, eventleri tetikler).</summary>
        public void Complete()
        {
            if (!Running || _pendingStart || _target == null) return;
            _delayLeft = 0f;
            float t;
            if (_loopType == LoopType.None || _loopCount < 0) t = 1f;
            else EvaluateTime(_duration * Mathf.Max(1, _loopCount), out t);
            ApplyAt(t);
            Finish();
        }

        /// <summary>Animasyonu durdurup objeyi orijinal haline döndürür.</summary>
        public void ResetToOrigin()
        {
            Stop();
            if (_hasOrigin && _target != null && _target.IsValid) _target.Restore();
        }

        // ---- Unity ----
        protected virtual void OnEnable() { if (_playOnEnable) Play(); }

        protected virtual void OnDisable()
        {
            if (_resetOnDisable) ResetToOrigin(); else Stop();
        }

        protected virtual void OnDestroy() { Running = false; }

        [ContextMenu("Play")] void CtxPlay() { Play(false); }
        [ContextMenu("Play Reverse")] void CtxPlayReverse() { Play(true); }
        [ContextMenu("Reset To Origin")] void CtxReset() { ResetToOrigin(); }

        // ---- İç işleyiş ----
        bool EnsureTarget()
        {
            if (_target != null && _target.IsValid) return true;
            _hasOrigin = false;
            _target = null;

            if (_targetMode == TargetMode.UIToolkit)
            {
                if (_document == null) { Debug.LogWarning("[UIAnimKit] UI Toolkit modunda UIDocument atanmamış.", this); return false; }
                VisualElement root = _document.rootVisualElement;
                if (root == null) return false;
                VisualElement ve = string.IsNullOrEmpty(_elementName) ? root : root.Q(_elementName);
                if (ve == null) return false;
                _target = new VisualElementAnimTarget(ve);
            }
            else
            {
                _target = new TransformAnimTarget(gameObject, UsesAlpha);
            }
            return _target.IsValid;
        }

        void Begin(bool reverse, float extraDelay)
        {
            // Önce eski orijinale dön, sonra yeniden yakala: kapanmış (gizli) bir panel tekrar açılırken doğru değerler okunur.
            if (_hasOrigin) _target.Restore();
            _target.Capture();
            _hasOrigin = true;

            _reverse = reverse;
            _elapsed = 0f;
            _delayLeft = _delay + extraDelay;
            _startHooksFired = false;
            Running = true;

            ApplyAt(0f); // Delay boyunca obje başlangıç halinde beklesin
            if (onStart != null) onStart.Invoke();
            if (Started != null) Started.Invoke();
            if (_delayLeft <= 0f) FireStartHooks();
            AnimRunner.Register(this);
        }

        void Step(float dt, float unscaledDt)
        {
            if (_pendingStart)
            {
                if (!EnsureTarget())
                {
                    if (++_retryFrames > 180)
                    {
                        _pendingStart = false;
                        Running = false;
                        Debug.LogWarning("[UIAnimKit] UI Toolkit elemanı bulunamadı: '" + _elementName + "'", this);
                    }
                    return;
                }
                _pendingStart = false;
                Begin(_pendingReverse, _pendingExtra);
                return;
            }

            float d = (_ignoreTimeScale ? unscaledDt : dt) * _speed;

            if (_delayLeft > 0f)
            {
                _delayLeft -= d;
                if (_delayLeft > 0f) return;
                d = -_delayLeft;
                _delayLeft = 0f;
            }
            if (!_startHooksFired) FireStartHooks();

            _elapsed += d;
            float t;
            bool finished = EvaluateTime(_elapsed, out t);
            ApplyAt(t);
            if (finished) Finish();
        }

        /// <summary>Geçen süreyi 0-1 lineer ilerlemeye çevirir. Animasyon bittiyse true döner.</summary>
        bool EvaluateTime(float elapsed, out float t)
        {
            if (_duration <= 0.0001f) { t = 1f; return true; }

            float p = elapsed / _duration;

            if (_loopType == LoopType.None)
            {
                bool done = p >= 1f;
                t = done ? 1f : p;
                return done;
            }

            if (_loopCount >= 0)
            {
                int n = Mathf.Max(1, _loopCount);
                if (p >= n)
                {
                    t = (_loopType == LoopType.PingPong && (n & 1) == 0) ? 0f : 1f;
                    return true;
                }
            }

            int cycle = (int)p;
            float local = p - cycle;
            if (_loopType == LoopType.PingPong && (cycle & 1) == 1) local = 1f - local;
            t = local;
            return false;
        }

        void ApplyAt(float linear)
        {
            float t = _reverse ? 1f - linear : linear;
            OnApply(_target, EaseFunctions.Evaluate(_ease, t, _curve));
        }

        void FireStartHooks()
        {
            _startHooksFired = true;
            AnimHooks.Sound(_startSound, _soundVolume);
            AnimHooks.Haptic(_startHaptic);
        }

        void Finish()
        {
            Running = false; // Önce kapat: callback içinden tekrar Play çağrılabilsin.
            AnimHooks.Sound(_endSound, _soundVolume);
            AnimHooks.Haptic(_endHaptic);
            if (onComplete != null) onComplete.Invoke();
            if (Completed != null) Completed.Invoke();
        }
    }
}
