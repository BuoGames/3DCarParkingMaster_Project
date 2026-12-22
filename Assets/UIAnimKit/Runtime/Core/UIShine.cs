using UnityEngine;
using UnityEngine.UI;

namespace UIAnimKit
{
    /// <summary>
    /// Butonun üzerinden periyodik olarak geçen parlama çizgisi. Butonun içine RectMask2D ile kırpılır.
    /// Parlama objesi ilk çalışmada bir kez oluşturulur.
    /// </summary>
    [AddComponentMenu("UIAnimKit/Effects/UI Shine")]
    public class UIShine : MonoBehaviour, IAnimTickable
    {
        [SerializeField, Min(0.2f)] float _interval = 2.5f;
        [SerializeField, Min(0.1f)] float _sweepDuration = 0.55f;
        [SerializeField, Min(0f)] float _firstDelay = 1f;
        [SerializeField, Range(0.05f, 0.6f), Tooltip("Çizgi genişliği (buton genişliğinin oranı).")] float _width = 0.2f;
        [SerializeField, Range(0f, 1f)] float _alpha = 0.35f;
        [SerializeField, Range(0f, 45f)] float _angle = 20f;
        [SerializeField] bool _ignoreTimeScale = true;

        RectTransform _rt, _bar;
        Image _img;
        float _timer;
        internal bool Running;
        internal bool InList;

        bool IAnimTickable.Running { get { return Running; } }
        bool IAnimTickable.InList { get { return InList; } set { InList = value; } }
        void IAnimTickable.Step(float dt, float unscaledDt) { Step(dt, unscaledDt); }

        void OnEnable()
        {
            if (!Application.isPlaying) return;
            Init();
            _timer = -_firstDelay;
            Running = true;
            AnimRunner.Register(this);
        }

        void OnDisable()
        {
            Running = false;
            if (_bar != null) _bar.localScale = Vector3.zero;
        }

        void OnDestroy() { Running = false; }

        void Init()
        {
            if (_bar != null) return;
            _rt = (RectTransform)transform;
            if (GetComponent<RectMask2D>() == null) gameObject.AddComponent<RectMask2D>();

            var go = new GameObject("Shine", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            _bar = (RectTransform)go.transform;
            _bar.SetParent(transform, false);
            _bar.SetAsFirstSibling(); // yazının arkasında kalsın
            _bar.anchorMin = _bar.anchorMax = _bar.pivot = new Vector2(0.5f, 0.5f);
            _bar.localRotation = Quaternion.Euler(0f, 0f, -_angle);
            _bar.localScale = Vector3.zero;

            _img = go.GetComponent<Image>();
            _img.raycastTarget = false;
            _img.color = new Color(1f, 1f, 1f, _alpha);
        }

        void Step(float dt, float unscaledDt)
        {
            _timer += _ignoreTimeScale ? unscaledDt : dt;
            if (_timer < 0f) return;

            float cycle = _interval + _sweepDuration;
            float local = _timer % cycle;
            if (local > _sweepDuration) { _bar.localScale = Vector3.zero; return; }

            Rect r = _rt.rect;
            float barW = Mathf.Max(4f, r.width * _width);
            _bar.sizeDelta = new Vector2(barW, r.height * 1.8f);

            float k = local / _sweepDuration;
            float half = r.width * 0.5f + barW;
            _bar.anchoredPosition = new Vector2(Mathf.Lerp(-half, half, k), 0f);
            _bar.localScale = Vector3.one;
        }
    }
}
