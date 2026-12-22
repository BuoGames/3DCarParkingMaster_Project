using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace UIAnimKit
{
    /// <summary>
    /// Panel yöneticisi: Open() / Close(), arkada karartma (dim), geri tuşu desteği.
    /// Açılış/kapanış animasyonu olarak aynı objedeki preset'leri ve AnimSequence'i kullanır
    /// (Close() hepsini ters oynatır, bitince objeyi kapatır).
    /// </summary>
    [AddComponentMenu("UIAnimKit/UI Panel (Open-Close)")]
    public class UIPanel : MonoBehaviour, IAnimTickable
    {
        enum State { Closed, Opening, Open, Closing }

        [Header("Karartma (Dim)")]
        [SerializeField] bool _useDim = true;
        [SerializeField] Color _dimColor = new Color(0f, 0f, 0f, 0.65f);
        [SerializeField, Min(0f)] float _dimFade = 0.2f;
        [SerializeField, Tooltip("Karartmaya tıklayınca panel kapansın.")] bool _closeOnDimClick = false;

        [Header("Davranış")]
        [SerializeField, Tooltip("Geri tuşu (Android Back / Esc) ile kapansın.")] bool _closeOnBack = true;
        [SerializeField] bool _ignoreTimeScale = true;

        public UnityEvent onOpened;
        public UnityEvent onClosed;
        public event System.Action Opened;
        public event System.Action Closed;

        static readonly List<UIPanel> OpenPanels = new List<UIPanel>(8);
        static BackDriver _driver;

        State _state = State.Closed;
        Image _dim;
        float _dimFrom, _dimTo, _dimLeft, _timer;
        internal bool Running;
        internal bool InList;

        bool IAnimTickable.Running { get { return Running; } }
        bool IAnimTickable.InList { get { return InList; } set { InList = value; } }
        void IAnimTickable.Step(float dt, float unscaledDt) { Step(dt, unscaledDt); }

        public bool IsOpen { get { return _state == State.Open || _state == State.Opening; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { OpenPanels.Clear(); _driver = null; }

        // ------------------------------------------------------------ API
        public void Open()
        {
            if (IsOpen) return;
            if (!gameObject.activeSelf) gameObject.SetActive(true);   // OnEnable -> BeginOpen; preset'ler Play On Enable ile oynar
            else BeginOpen(true);
        }

        public void Close()
        {
            if (_state == State.Closed || _state == State.Closing) return;
            if (!gameObject.activeInHierarchy) { _state = State.Closed; return; }

            _state = State.Closing;
            FadeDim(false);
            PlayAnims(true);
            _timer = Mathf.Max(Estimate(), _dimFade);
            Running = true;
            AnimRunner.Register(this);
        }

        public void Toggle() { if (IsOpen) Close(); else Open(); }

        /// <summary>Android Back / Esc. Kendi input sisteminden çağırabilirsin. En üstteki panel kapanır.</summary>
        public static bool BackPressed()
        {
            for (int i = OpenPanels.Count - 1; i >= 0; i--)
            {
                UIPanel p = OpenPanels[i];
                if (p == null) { OpenPanels.RemoveAt(i); continue; }
                if (p._closeOnBack) p.Close();
                return true; // en üstteki panel geri tuşunu tüketir (kapanamıyorsa da alttakilere geçmez)
            }
            return false;
        }

        // ------------------------------------------------------------ Unity
        void OnEnable()
        {
            if (_state == State.Open || _state == State.Opening) return;
            BeginOpen(false);
        }

        void OnDisable()
        {
            Running = false;
            _state = State.Closed;
            OpenPanels.Remove(this);
            if (_dim != null) _dim.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            Running = false;
            OpenPanels.Remove(this);
            if (_dim != null) Destroy(_dim.gameObject);
        }

        // ------------------------------------------------------------ İç işleyiş
        void BeginOpen(bool playAnims)
        {
            _state = State.Opening;
            if (!OpenPanels.Contains(this)) OpenPanels.Add(this);
            EnsureDriver();
            EnsureDim();
            FadeDim(true);
            if (playAnims) PlayAnims(false);

            _timer = Estimate();
            Running = true;
            AnimRunner.Register(this);
        }

        void PlayAnims(bool reverse)
        {
            UIAnimBase[] anims = GetComponents<UIAnimBase>();
            for (int i = 0; i < anims.Length; i++) anims[i].Play(reverse);
            var seq = GetComponent<AnimSequence>();
            if (seq != null) seq.Play(reverse);
        }

        /// <summary>Açılış/kapanış animasyonlarının tahmini toplam süresi (sn).</summary>
        float Estimate()
        {
            float max = 0f;
            UIAnimBase[] anims = GetComponents<UIAnimBase>();
            for (int i = 0; i < anims.Length; i++)
                max = Mathf.Max(max, (anims[i].Delay + anims[i].Duration) / anims[i].Speed);

            var seq = GetComponent<AnimSequence>();
            if (seq != null)
            {
                IReadOnlyList<UIAnimBase> items = seq.Items;
                for (int i = 0; i < items.Count; i++)
                {
                    UIAnimBase a = items[i];
                    if (a == null) continue;
                    max = Mathf.Max(max, seq.StartDelay + i * seq.Stagger + (a.Delay + a.Duration) / a.Speed);
                }
            }
            return max;
        }

        void Step(float dt, float unscaledDt)
        {
            float d = _ignoreTimeScale ? unscaledDt : dt;
            bool busy = false;

            if (_dim != null && _dimLeft > 0f)
            {
                _dimLeft -= d;
                float k = _dimFade > 0f ? 1f - Mathf.Clamp01(_dimLeft / _dimFade) : 1f;
                SetDimAlpha(Mathf.Lerp(_dimFrom, _dimTo, k));
                if (_dimLeft > 0f) busy = true;
            }

            if (_timer > 0f)
            {
                _timer -= d;
                if (_timer <= 0f) { _timer = 0f; Complete(); return; }
                busy = true;
            }
            else if (_state == State.Opening || _state == State.Closing)
            {
                Complete();
                return;
            }

            if (!busy) Running = false;
        }

        void Complete()
        {
            if (_state == State.Opening)
            {
                _state = State.Open;
                if (onOpened != null) onOpened.Invoke();
                if (Opened != null) Opened();
            }
            else if (_state == State.Closing)
            {
                _state = State.Closed;
                if (onClosed != null) onClosed.Invoke();
                if (Closed != null) Closed();
                gameObject.SetActive(false);   // OnDisable temizliği yapar
            }
            else if (_dimLeft <= 0f) Running = false;
        }

        // ------------------------------------------------------------ Dim
        void EnsureDim()
        {
            if (!_useDim || _dim != null) return;
            Transform parent = transform.parent;
            if (parent == null) return;

            var go = new GameObject(name + "_Dim", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            rt.SetSiblingIndex(transform.GetSiblingIndex()); // paneli bir üste iter: dim panelin arkasında kalır

            _dim = go.GetComponent<Image>();
            _dim.raycastTarget = true; // arkadaki UI'a tıklamayı engeller
            SetDimAlpha(0f);

            if (_closeOnDimClick)
            {
                var b = go.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.onClick.AddListener(Close);
            }
        }

        void FadeDim(bool on)
        {
            if (!_useDim || _dim == null) return;
            _dimFrom = _dim.color.a;
            _dimTo = on ? _dimColor.a : 0f;
            if (on) _dim.gameObject.SetActive(true);
            if (_dimFade <= 0f) { SetDimAlpha(_dimTo); _dimLeft = 0f; }
            else _dimLeft = _dimFade;
        }

        void SetDimAlpha(float a)
        {
            Color c = _dimColor;
            c.a = a;
            _dim.color = c;
        }

        // ------------------------------------------------------------ Geri tuşu
        static void EnsureDriver()
        {
            if (_driver != null || !Application.isPlaying) return;
            var go = new GameObject("[UIAnimKit Back]");
            go.hideFlags = HideFlags.HideInHierarchy | HideFlags.DontSave;
            DontDestroyOnLoad(go);
            _driver = go.AddComponent<BackDriver>();
        }

        sealed class BackDriver : MonoBehaviour
        {
            void Update()
            {
#if ENABLE_LEGACY_INPUT_MANAGER
                if (Input.GetKeyDown(KeyCode.Escape)) BackPressed();
#endif
            }
        }
    }
}
