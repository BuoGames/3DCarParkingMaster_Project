using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace UIAnimKit
{
    /// <summary>
    /// Ödül ikonlarının (coin, gem...) bir kaynaktan hedefe (üst bar sayaç) yay çizerek uçması.
    /// Parçacıklar havuzdan yeniden kullanılır. Varışta hedef küçük bir "zıplama" yapar.
    /// Kod: GetComponent&lt;UICollectFly&gt;().Play();  veya Play(sourceRect, targetRect);
    /// </summary>
    [AddComponentMenu("UIAnimKit/Effects/UI Collect Fly")]
    public class UICollectFly : MonoBehaviour, IAnimTickable
    {
        [Header("Yol")]
        [SerializeField, Tooltip("Boşsa bu obje.")] RectTransform _source;
        [SerializeField] RectTransform _target;

        [Header("Parçacıklar")]
        [SerializeField, Range(1, 40)] int _count = 12;
        [SerializeField, Tooltip("Boşsa düz renkli kare çizilir.")] Sprite _sprite;
        [SerializeField] Color _color = new Color(1f, 0.82f, 0.25f, 1f);
        [SerializeField] Vector2 _sizeRange = new Vector2(40f, 60f);
        [SerializeField, Tooltip("Çıkışta kaynak çevresine saçılma yarıçapı (canvas birimi).")] float _scatter = 120f;
        [SerializeField] Vector2 _durationRange = new Vector2(0.6f, 0.9f);
        [SerializeField, Min(0f)] float _stagger = 0.03f;
        [SerializeField, Range(0f, 1f), Tooltip("Yolun ne kadar kavisli olacağı.")] float _arc = 0.35f;
        [SerializeField, Range(0f, 0.5f), Tooltip("Varışta hedefin zıplama miktarı.")] float _targetPunch = 0.15f;

        [Header("Ses & Haptik")]
        [SerializeField] AudioClip _arriveSound;
        [SerializeField, Range(0f, 1f)] float _volume = 0.7f;
        [SerializeField] HapticType _arriveHaptic = HapticType.Light;

        [Header("Eventler")]
        public UnityEvent onEachArrive;
        public UnityEvent onAllArrived;
        public event System.Action Arrived;
        public event System.Action AllArrived;

        [Header("Davranış")]
        [SerializeField] bool _ignoreTimeScale = true;

        struct Fly
        {
            public RectTransform Rt;
            public Image Img;
            public Vector3 P0, P1, P2;
            public float Delay, T, Dur;
            public bool Active;
        }

        Fly[] _fl;
        RectTransform _root;
        Vector3 _targetBase;
        float _punchTime = -1f;
        int _arrived, _total;
        internal bool Running;
        internal bool InList;

        bool IAnimTickable.Running { get { return Running; } }
        bool IAnimTickable.InList { get { return InList; } set { InList = value; } }
        void IAnimTickable.Step(float dt, float unscaledDt) { Step(dt, unscaledDt); }

        void OnDisable() { Stop(); }
        void OnDestroy() { Running = false; }

        public void Play(RectTransform source, RectTransform target)
        {
            _source = source;
            _target = target;
            Play();
        }

        public void Play()
        {
            if (!Application.isPlaying || _target == null) return;
            RectTransform src = _source != null ? _source : (RectTransform)transform;

            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;
            _root = (RectTransform)canvas.rootCanvas.transform;

            EnsurePool();
            float scale = _root.lossyScale.x;
            Vector3 end = _target.position;
            Vector3 start = src.position;

            if (_punchTime < 0f) _targetBase = _target.localScale;
            _punchTime = -1f;
            _arrived = 0;
            _total = _fl.Length;

            for (int i = 0; i < _fl.Length; i++)
            {
                ref Fly f = ref _fl[i];
                Vector2 off = Random.insideUnitCircle * _scatter * scale;
                f.P0 = start + new Vector3(off.x, off.y, 0f);
                f.P2 = end;

                Vector3 mid = (f.P0 + f.P2) * 0.5f;
                Vector3 dir = f.P2 - f.P0;
                Vector3 perp = new Vector3(-dir.y, dir.x, 0f);
                f.P1 = mid + perp * _arc * (Random.value > 0.5f ? 1f : -1f) * Random.Range(0.4f, 1f);

                f.Delay = i * _stagger;
                f.Dur = Random.Range(_durationRange.x, _durationRange.y);
                f.T = 0f;
                f.Active = true;

                f.Rt.sizeDelta = new Vector2(Random.Range(_sizeRange.x, _sizeRange.y), 0f);
                f.Rt.sizeDelta = new Vector2(f.Rt.sizeDelta.x, f.Rt.sizeDelta.x);
                f.Rt.position = f.P0;
                f.Rt.localScale = Vector3.zero;
            }

            Running = true;
            AnimRunner.Register(this);
        }

        public void Stop()
        {
            Running = false;
            if (_fl != null)
                for (int i = 0; i < _fl.Length; i++)
                {
                    _fl[i].Active = false;
                    if (_fl[i].Rt != null) _fl[i].Rt.localScale = Vector3.zero;
                }
            RestoreTarget();
        }

        void EnsurePool()
        {
            if (_fl != null && _fl.Length == _count) return;
            if (_fl != null)
                for (int i = 0; i < _fl.Length; i++)
                    if (_fl[i].Rt != null) Destroy(_fl[i].Rt.gameObject);

            _fl = new Fly[_count];
            for (int i = 0; i < _count; i++)
            {
                var go = new GameObject("fly", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var rt = (RectTransform)go.transform;
                rt.SetParent(_root, false);
                rt.SetAsLastSibling();
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                rt.localScale = Vector3.zero;

                var img = go.GetComponent<Image>();
                img.raycastTarget = false;
                img.sprite = _sprite;
                img.color = _color;

                _fl[i].Rt = rt;
                _fl[i].Img = img;
            }
        }

        void Step(float dt, float unscaledDt)
        {
            float d = _ignoreTimeScale ? unscaledDt : dt;
            bool any = false;

            for (int i = 0; i < _fl.Length; i++)
            {
                ref Fly f = ref _fl[i];
                if (!f.Active) continue;
                any = true;

                if (f.Delay > 0f) { f.Delay -= d; continue; }

                f.T += d / f.Dur;
                float t = Mathf.Clamp01(f.T);
                float e = EaseFunctions.Evaluate(Ease.InQuad, t);
                float u = 1f - e;
                f.Rt.position = u * u * f.P0 + 2f * u * e * f.P1 + e * e * f.P2;

                float pop = Mathf.Min(1f, t / 0.15f);
                float shrink = t > 0.9f ? 1f - (t - 0.9f) / 0.1f * 0.4f : 1f;
                f.Rt.localScale = Vector3.one * (pop * shrink);

                if (f.T >= 1f)
                {
                    f.Active = false;
                    f.Rt.localScale = Vector3.zero;
                    OnArrive();
                }
            }

            if (_punchTime >= 0f)
            {
                _punchTime += d;
                float p = Mathf.Clamp01(_punchTime / 0.25f);
                _target.localScale = _targetBase * (1f + _targetPunch * Mathf.Sin(p * Mathf.PI));
                if (p >= 1f) { RestoreTarget(); } else any = true;
            }

            if (!any) Running = false;
        }

        void OnArrive()
        {
            _arrived++;
            _punchTime = 0f;
            AnimHooks.Sound(_arriveSound, _volume);
            if (_arrived % 3 == 1) AnimHooks.Haptic(_arriveHaptic);
            if (onEachArrive != null) onEachArrive.Invoke();
            if (Arrived != null) Arrived();

            if (_arrived >= _total)
            {
                if (onAllArrived != null) onAllArrived.Invoke();
                if (AllArrived != null) AllArrived();
            }
        }

        void RestoreTarget()
        {
            if (_target != null && _punchTime >= 0f) _target.localScale = _targetBase;
            _punchTime = -1f;
        }
    }
}
