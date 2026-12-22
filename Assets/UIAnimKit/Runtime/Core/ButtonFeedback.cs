using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UIAnimKit
{
    /// <summary>
    /// Basınca küçülüp bırakınca zıplayarak eski haline dönen buton geri bildirimi.
    /// EventTrigger gerekmez; sahnedeki EventSystem yeterli. Ses ve haptik hook'ları dahil.
    /// (uGUI içindir. UI Toolkit butonları için USS :active stilini kullan.)
    /// </summary>
    [AddComponentMenu("UIAnimKit/Button Feedback")]
    public class ButtonFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, IAnimTickable
    {
        [Header("Efekt")]
        [SerializeField, Range(0.5f, 1f), Tooltip("Basılıyken scale çarpanı.")] float _pressedScale = 0.92f;
        [SerializeField, Min(0.01f)] float _pressDuration = 0.08f;
        [SerializeField, Min(0.01f)] float _releaseDuration = 0.3f;
        [SerializeField] Ease _releaseEase = Ease.OutBack;
        [SerializeField] bool _ignoreTimeScale = true;
        [SerializeField, Tooltip("Buton Selectable.interactable = false ise çalışma.")] bool _respectInteractable = true;

        [Header("Ses & Haptik (opsiyonel)")]
        [SerializeField] AudioClip _downSound;
        [SerializeField] AudioClip _upSound;
        [SerializeField, Range(0f, 1f)] float _soundVolume = 1f;
        [SerializeField] HapticType _downHaptic = HapticType.Light;
        [SerializeField] HapticType _upHaptic = HapticType.None;

        Selectable _selectable;
        bool _selectableChecked;
        Vector3 _base;
        bool _baseValid, _pressed;
        Vector3 _from, _to;
        float _t, _dur;
        Ease _ease;
        internal bool Running;
        internal bool InList;

        bool IAnimTickable.Running { get { return Running; } }
        bool IAnimTickable.InList { get { return InList; } set { InList = value; } }
        void IAnimTickable.Step(float dt, float unscaledDt) { Step(dt, unscaledDt); }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!CanRun()) return;
            if (!_baseValid) { _base = transform.localScale; _baseValid = true; }
            _pressed = true;
            StartTween(transform.localScale, _base * _pressedScale, _pressDuration, Ease.OutQuad);
            AnimHooks.Sound(_downSound, _soundVolume);
            AnimHooks.Haptic(_downHaptic);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!_pressed) return;
            Release();
            AnimHooks.Sound(_upSound, _soundVolume);
            AnimHooks.Haptic(_upHaptic);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (_pressed) Release(); // parmak butondan kaydıysa sessizce eski haline dön
        }

        void Release()
        {
            _pressed = false;
            StartTween(transform.localScale, _base, _releaseDuration, _releaseEase);
        }

        bool CanRun()
        {
            if (!_respectInteractable) return true;
            if (!_selectableChecked) { _selectable = GetComponent<Selectable>(); _selectableChecked = true; }
            return _selectable == null || _selectable.interactable;
        }

        void StartTween(Vector3 from, Vector3 to, float dur, Ease ease)
        {
            _from = from; _to = to; _dur = dur; _ease = ease; _t = 0f;
            Running = true;
            AnimRunner.Register(this);
        }

        void Step(float dt, float unscaledDt)
        {
            _t += _ignoreTimeScale ? unscaledDt : dt;
            float p = Mathf.Clamp01(_t / _dur);
            transform.localScale = Vector3.LerpUnclamped(_from, _to, EaseFunctions.Evaluate(_ease, p));
            if (p >= 1f)
            {
                Running = false;
                if (!_pressed) _baseValid = false;
            }
        }

        void OnDisable()
        {
            if (_baseValid) transform.localScale = _base;
            _baseValid = false;
            _pressed = false;
            Running = false;
        }

        void OnDestroy() { Running = false; }
    }
}
