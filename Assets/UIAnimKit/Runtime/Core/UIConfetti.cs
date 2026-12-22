using UnityEngine;
using UnityEngine.UI;

namespace UIAnimKit
{
    public enum ConfettiPreset { Confetti, GoldSparkles, FallingStars, CoinRain, Snow }

    /// <summary>
    /// Canvas modundan bağımsız çalışan, kod tabanlı UI parçacık efekti (ParticleSystem gerekmez).
    /// Parçacıklar ilk oynatmada bir kez oluşturulur ve havuzdan yeniden kullanılır: oynarken GC allocation yok.
    /// Bu objenin RectTransform alanı içinde çalışır (genelde panele stretch edilir).
    /// </summary>
    [AddComponentMenu("UIAnimKit/Effects/UI Confetti")]
    public class UIConfetti : MonoBehaviour, IAnimTickable
    {
        enum EmitMode { Burst, Rain }

        [Header("Parçacıklar")]
        [SerializeField, Range(4, 120)] int _count = 40;
        [SerializeField] EmitMode _mode = EmitMode.Burst;
        [SerializeField, Tooltip("Parçacık boyu (canvas birimi) min-max.")] Vector2 _sizeRange = new Vector2(14f, 26f);
        [SerializeField, Tooltip("Genişlik / yükseklik oranı.")] float _aspect = 0.5f;
        [SerializeField] Color[] _colors = { Color.white };
        [SerializeField, Tooltip("Boşsa düz renkli dikdörtgen çizilir.")] Sprite _sprite;

        [Header("Hareket")]
        [SerializeField, Tooltip("Burst başlangıç noktası, rect'in merkezine göre oran (-0.5..0.5).")] Vector2 _origin = new Vector2(0f, -0.25f);
        [SerializeField, Tooltip("Burst ana yönü (derece, 90 = yukarı).")] float _baseAngle = 90f;
        [SerializeField, Range(0f, 360f)] float _spread = 110f;
        [SerializeField] Vector2 _speedRange = new Vector2(900f, 1700f);
        [SerializeField] float _gravity = 1900f;
        [SerializeField] float _drag = 0.7f;
        [SerializeField] Vector2 _spinRange = new Vector2(-420f, 420f);
        [SerializeField] Vector2 _lifeRange = new Vector2(1.8f, 2.8f);
        [SerializeField, Tooltip("Burst'te parçacıkların başlama gecikmesi penceresi (sn).")] float _spawnWindow = 0.12f;

        [Header("Davranış")]
        [SerializeField, Tooltip("Parçacık ölünce yeniden doğsun (yağmur, sürekli efekt).")] bool _loop = false;
        [SerializeField] bool _playOnEnable = true;
        [SerializeField] bool _ignoreTimeScale = true;

        struct Particle
        {
            public RectTransform Rt;
            public Image Img;
            public Color Col;
            public Vector2 Pos, Vel;
            public float Rot, Spin, Age, Life, Delay;
            public bool Active;
        }

        Particle[] _ps;
        RectTransform _rect;
        internal bool Running;
        internal bool InList;

        bool IAnimTickable.Running { get { return Running; } }
        bool IAnimTickable.InList { get { return InList; } set { InList = value; } }
        void IAnimTickable.Step(float dt, float unscaledDt) { Step(dt, unscaledDt); }

        public Sprite Sprite { get { return _sprite; } set { _sprite = value; } }

        void Reset() { ApplyPreset(ConfettiPreset.Confetti); }

        static Color C(int r, int g, int b) { return new Color(r / 255f, g / 255f, b / 255f, 1f); }

        public void ApplyPreset(ConfettiPreset preset)
        {
            switch (preset)
            {
                case ConfettiPreset.GoldSparkles:
                    _count = 36; _mode = EmitMode.Burst;
                    _sizeRange = new Vector2(8f, 16f); _aspect = 1f;
                    _colors = new[] { C(255, 214, 102), C(255, 236, 170), C(255, 255, 255), C(240, 180, 60) };
                    _origin = new Vector2(0f, 0.1f); _baseAngle = 90f; _spread = 360f;
                    _speedRange = new Vector2(250f, 650f); _gravity = 0f; _drag = 2.2f;
                    _spinRange = new Vector2(-200f, 200f); _lifeRange = new Vector2(0.8f, 1.4f);
                    _spawnWindow = 0.05f; _loop = false;
                    break;

                case ConfettiPreset.FallingStars:
                    _count = 22; _mode = EmitMode.Rain;
                    _sizeRange = new Vector2(22f, 42f); _aspect = 1f;
                    _colors = new[] { C(255, 214, 102), C(255, 236, 170), C(255, 255, 255) };
                    _speedRange = new Vector2(250f, 450f); _gravity = 0f; _drag = 0f;
                    _spinRange = new Vector2(-90f, 90f); _lifeRange = new Vector2(4f, 6f);
                    _spawnWindow = 1f; _loop = true;
                    break;

                case ConfettiPreset.CoinRain:
                    _count = 28; _mode = EmitMode.Rain;
                    _sizeRange = new Vector2(34f, 54f); _aspect = 1f;
                    _colors = new[] { C(255, 202, 40), C(255, 179, 0), C(255, 224, 130) };
                    _speedRange = new Vector2(550f, 850f); _gravity = 0f; _drag = 0f;
                    _spinRange = new Vector2(-120f, 120f); _lifeRange = new Vector2(2.4f, 3.4f);
                    _spawnWindow = 1.2f; _loop = true;
                    break;

                case ConfettiPreset.Snow:
                    _count = 44; _mode = EmitMode.Rain;
                    _sizeRange = new Vector2(8f, 18f); _aspect = 1f;
                    _colors = new[] { C(255, 255, 255), C(220, 235, 255), C(200, 225, 255) };
                    _speedRange = new Vector2(90f, 170f); _gravity = 0f; _drag = 0f;
                    _spinRange = new Vector2(0f, 0f); _lifeRange = new Vector2(7f, 10f);
                    _spawnWindow = 3f; _loop = true;
                    break;

                default: // Confetti
                    _count = 40; _mode = EmitMode.Burst;
                    _sizeRange = new Vector2(14f, 26f); _aspect = 0.5f;
                    _colors = new[] { C(255, 92, 92), C(255, 196, 0), C(64, 196, 255), C(120, 220, 120), C(190, 120, 255), C(255, 255, 255) };
                    _origin = new Vector2(0f, -0.25f); _baseAngle = 90f; _spread = 110f;
                    _speedRange = new Vector2(900f, 1700f); _gravity = 1900f; _drag = 0.7f;
                    _spinRange = new Vector2(-420f, 420f); _lifeRange = new Vector2(1.8f, 2.8f);
                    _spawnWindow = 0.12f; _loop = false;
                    break;
            }
        }

        // ---- Oynatma ----
        public void Play()
        {
            if (!Application.isPlaying) return;
            EnsurePool();
            for (int i = 0; i < _ps.Length; i++) Spawn(ref _ps[i], true);
            Running = true;
            AnimRunner.Register(this);
        }

        public void Stop()
        {
            Running = false;
            HideAll();
        }

        void OnEnable() { if (_playOnEnable) Play(); }
        void OnDisable() { Stop(); }
        void OnDestroy() { Running = false; }

        [ContextMenu("Play")] void CtxPlay() { Play(); }

        // ---- Havuz ----
        void EnsurePool()
        {
            if (_rect == null) _rect = transform as RectTransform;
            if (_ps != null && _ps.Length == _count) return;

            if (_ps != null)
                for (int i = 0; i < _ps.Length; i++)
                    if (_ps[i].Rt != null) Destroy(_ps[i].Rt.gameObject);

            _ps = new Particle[_count];
            for (int i = 0; i < _count; i++)
            {
                var go = new GameObject("p", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var rt = (RectTransform)go.transform;
                rt.SetParent(transform, false);
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                rt.localScale = Vector3.zero;

                var img = go.GetComponent<Image>();
                img.raycastTarget = false;
                img.sprite = _sprite;

                _ps[i].Rt = rt;
                _ps[i].Img = img;
            }
        }

        void HideAll()
        {
            if (_ps == null) return;
            for (int i = 0; i < _ps.Length; i++)
            {
                _ps[i].Active = false;
                if (_ps[i].Rt != null) _ps[i].Rt.localScale = Vector3.zero;
            }
        }

        void Spawn(ref Particle p, bool first)
        {
            Vector2 size2 = _rect != null ? _rect.rect.size : new Vector2(600f, 800f);
            Vector2 half = size2 * 0.5f;

            p.Active = true;
            p.Age = 0f;
            p.Life = Random.Range(_lifeRange.x, _lifeRange.y);
            p.Spin = Random.Range(_spinRange.x, _spinRange.y);
            p.Rot = Random.Range(0f, 360f);
            p.Col = (_colors != null && _colors.Length > 0) ? _colors[Random.Range(0, _colors.Length)] : Color.white;

            float size = Random.Range(_sizeRange.x, _sizeRange.y);
            p.Rt.sizeDelta = new Vector2(size * _aspect, size);
            p.Rt.localScale = Vector3.zero; // gecikme bitene kadar görünmez

            if (_mode == EmitMode.Burst)
            {
                p.Pos = new Vector2(_origin.x * size2.x, _origin.y * size2.y);
                float ang = (_baseAngle + Random.Range(-_spread * 0.5f, _spread * 0.5f)) * Mathf.Deg2Rad;
                float sp = Random.Range(_speedRange.x, _speedRange.y);
                p.Vel = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * sp;
                p.Delay = first ? Random.Range(0f, _spawnWindow) : 0f;
            }
            else
            {
                float x = Random.Range(-half.x, half.x);
                float y = first ? Random.Range(-half.y, half.y + size) : half.y + size;
                p.Pos = new Vector2(x, y);
                p.Vel = new Vector2(Random.Range(-40f, 40f), -Random.Range(_speedRange.x, _speedRange.y));
                p.Delay = first ? Random.Range(0f, _spawnWindow) : 0f;
            }
        }

        void Step(float dt, float unscaledDt)
        {
            float d = _ignoreTimeScale ? unscaledDt : dt;
            bool any = false;

            for (int i = 0; i < _ps.Length; i++)
            {
                ref Particle p = ref _ps[i];
                if (!p.Active) continue;

                if (p.Delay > 0f) { p.Delay -= d; any = true; continue; }

                p.Age += d;
                if (p.Age >= p.Life)
                {
                    if (_loop) { Spawn(ref p, false); any = true; }
                    else { p.Active = false; p.Rt.localScale = Vector3.zero; }
                    continue;
                }
                any = true;

                p.Vel.y -= _gravity * d;
                p.Vel *= Mathf.Max(0f, 1f - _drag * d);
                p.Pos += p.Vel * d;
                p.Rot += p.Spin * d;

                float t = p.Age / p.Life;
                float alpha = t > 0.7f ? 1f - (t - 0.7f) / 0.3f : 1f;

                p.Rt.anchoredPosition = p.Pos;
                p.Rt.localEulerAngles = new Vector3(0f, 0f, p.Rot);
                p.Rt.localScale = Vector3.one;

                Color c = p.Col;
                c.a *= alpha;
                p.Img.color = c;
            }

            if (!any) Running = false;
        }
    }
}
