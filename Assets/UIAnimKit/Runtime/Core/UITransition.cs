using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace UIAnimKit
{
    public enum TransitionType { Fade, SlideLeft, SlideRight, SlideUp, SlideDown, CircleWipe }

    /// <summary>
    /// Sahne geçişleri. Kapanır (cover) -> onCovered çağrılır (sahne yükle vb.) -> açılır (reveal).
    /// Kod: UITransition.LoadScene("Game", TransitionType.CircleWipe);
    ///      UITransition.Run(TransitionType.Fade, 0.3f, 0.3f, onCovered: () => ...);
    /// Overlay canvas ilk kullanımda bir kez oluşturulur ve sahneler arası korunur. Time.timeScale = 0 iken de çalışır.
    /// </summary>
    public class UITransition : MonoBehaviour, IAnimTickable
    {
        enum Phase { Idle, Cover, Hold, Reveal }

        static UITransition _inst;

        public static bool IsBusy { get { return _inst != null && _inst._phase != Phase.Idle; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _inst = null; }

        public static void Run(TransitionType type, float coverDuration = 0.35f, float revealDuration = 0.35f,
            Action onCovered = null, Action onDone = null, Color? color = null)
        {
            if (!Application.isPlaying) return;
            Instance().Begin(type, coverDuration, revealDuration, onCovered, onDone, color.HasValue ? color.Value : Color.black);
        }

        public static void LoadScene(string sceneName, TransitionType type = TransitionType.Fade,
            float coverDuration = 0.35f, float revealDuration = 0.35f)
        {
            Run(type, coverDuration, revealDuration, () => SceneManager.LoadScene(sceneName));
        }

        public static void LoadScene(int buildIndex, TransitionType type = TransitionType.Fade,
            float coverDuration = 0.35f, float revealDuration = 0.35f)
        {
            Run(type, coverDuration, revealDuration, () => SceneManager.LoadScene(buildIndex));
        }

        static UITransition Instance()
        {
            if (_inst != null) return _inst;

            var go = new GameObject("[UIAnimKit Transition]");
            DontDestroyOnLoad(go);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            go.AddComponent<GraphicRaycaster>();

            _inst = go.AddComponent<UITransition>();
            _inst.Build(go.transform);
            go.SetActive(false);
            return _inst;
        }

        // ------------------------------------------------------------ Durum
        Phase _phase = Phase.Idle;
        TransitionType _type;
        float _coverDur, _revealDur, _t;
        int _holdFrames;
        Action _onCovered, _onDone;
        RectTransform _canvasRt, _slide;
        Image _slideImg;
        CircleWipeGraphic _wipe;
        internal bool Running;
        internal bool InList;

        bool IAnimTickable.Running { get { return Running; } }
        bool IAnimTickable.InList { get { return InList; } set { InList = value; } }
        void IAnimTickable.Step(float dt, float unscaledDt) { Step(unscaledDt); }

        void Build(Transform root)
        {
            _canvasRt = (RectTransform)root;

            var s = new GameObject("Slide", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            _slide = (RectTransform)s.transform;
            _slide.SetParent(root, false);
            _slide.anchorMin = Vector2.zero; _slide.anchorMax = Vector2.one;
            _slide.offsetMin = Vector2.zero; _slide.offsetMax = Vector2.zero;
            _slideImg = s.GetComponent<Image>();

            var w = new GameObject("Wipe", typeof(RectTransform), typeof(CanvasRenderer), typeof(CircleWipeGraphic));
            var wrt = (RectTransform)w.transform;
            wrt.SetParent(root, false);
            wrt.anchorMin = Vector2.zero; wrt.anchorMax = Vector2.one;
            wrt.offsetMin = Vector2.zero; wrt.offsetMax = Vector2.zero;
            _wipe = w.GetComponent<CircleWipeGraphic>();
        }

        void Begin(TransitionType type, float cover, float reveal, Action onCovered, Action onDone, Color color)
        {
            gameObject.SetActive(true);
            _type = type;
            _coverDur = Mathf.Max(0.01f, cover);
            _revealDur = Mathf.Max(0.01f, reveal);
            _onCovered = onCovered;
            _onDone = onDone;
            _phase = Phase.Cover;
            _t = 0f;

            bool circle = type == TransitionType.CircleWipe;
            _slide.gameObject.SetActive(!circle);
            _wipe.gameObject.SetActive(circle);
            _slideImg.color = color;
            _slideImg.raycastTarget = true;
            _wipe.color = color;
            _wipe.raycastTarget = true;

            Apply(0f);
            Running = true;
            AnimRunner.Register(this);
        }

        void Step(float unscaledDt)
        {
            switch (_phase)
            {
                case Phase.Cover:
                    _t += unscaledDt / _coverDur;
                    Apply(Mathf.Clamp01(_t));
                    if (_t >= 1f) { _phase = Phase.Hold; _holdFrames = 2; }
                    break;

                case Phase.Hold:
                    Apply(1f);
                    if (--_holdFrames <= 0)
                    {
                        Action cb = _onCovered;
                        _onCovered = null;
                        if (cb != null) cb();
                        _phase = Phase.Reveal;
                        _t = 0f;
                    }
                    break;

                case Phase.Reveal:
                    _t += unscaledDt / _revealDur;
                    Apply(1f - Mathf.Clamp01(_t));
                    if (_t >= 1f)
                    {
                        _phase = Phase.Idle;
                        Running = false;
                        gameObject.SetActive(false);
                        Action done = _onDone;
                        _onDone = null;
                        if (done != null) done();
                    }
                    break;
            }
        }

        /// <param name="p">0 = tamamen açık, 1 = ekranı tamamen kapatmış.</param>
        void Apply(float p)
        {
            float e = EaseFunctions.Evaluate(Ease.InOutCubic, p);
            Rect r = _canvasRt.rect;
            bool revealing = _phase == Phase.Reveal;

            switch (_type)
            {
                case TransitionType.Fade:
                {
                    Color c = _slideImg.color; c.a = e; _slideImg.color = c;
                    _slide.anchoredPosition = Vector2.zero;
                    break;
                }
                // İsim hareket yönünü belirtir: SlideLeft = sağdan girip sola doğru ilerler.
                case TransitionType.SlideLeft:  _slide.anchoredPosition = new Vector2(Slide(r.width, e, revealing, 1f), 0f); break;
                case TransitionType.SlideRight: _slide.anchoredPosition = new Vector2(Slide(r.width, e, revealing, -1f), 0f); break;
                case TransitionType.SlideUp:    _slide.anchoredPosition = new Vector2(0f, Slide(r.height, e, revealing, -1f)); break;
                case TransitionType.SlideDown:  _slide.anchoredPosition = new Vector2(0f, Slide(r.height, e, revealing, 1f)); break;
                case TransitionType.CircleWipe:
                    _wipe.Set(Mathf.Lerp(r.size.magnitude * 0.5f, 0f, e));
                    break;
            }
            if (_type != TransitionType.Fade && _type != TransitionType.CircleWipe && e >= 0.999f) _slide.anchoredPosition = Vector2.zero;
        }

        // Kapanırken 'dir' tarafından girer (e: 0 -> 1), açılırken aynı yönde devam edip karşı kenardan çıkar.
        static float Slide(float size, float e, bool revealing, float dir)
        {
            float away = size * (1f - e);
            return revealing ? -dir * away : dir * away;
        }

        // ------------------------------------------------------------ Daire geçişi
        /// <summary>Ortası delik, kenarları dolu bir çerçeve çizer. Delik küçüldükçe ekran kapanır.</summary>
        internal sealed class CircleWipeGraphic : MaskableGraphic
        {
            const int Segments = 48;
            float _radius;

            public void Set(float radius) { _radius = radius; SetVerticesDirty(); }

            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                Rect r = rectTransform.rect;
                Vector2 c = r.center;
                float big = r.size.magnitude * 2f;

                for (int i = 0; i < Segments; i++)
                {
                    float a0 = i * 2f * Mathf.PI / Segments;
                    float a1 = (i + 1) * 2f * Mathf.PI / Segments;
                    Vector2 d0 = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0));
                    Vector2 d1 = new Vector2(Mathf.Cos(a1), Mathf.Sin(a1));

                    int idx = vh.currentVertCount;
                    vh.AddVert(c + d0 * _radius, color, Vector2.zero);
                    vh.AddVert(c + d0 * big, color, Vector2.zero);
                    vh.AddVert(c + d1 * big, color, Vector2.zero);
                    vh.AddVert(c + d1 * _radius, color, Vector2.zero);
                    vh.AddTriangle(idx, idx + 1, idx + 2);
                    vh.AddTriangle(idx, idx + 2, idx + 3);
                }
            }
        }
    }
}
