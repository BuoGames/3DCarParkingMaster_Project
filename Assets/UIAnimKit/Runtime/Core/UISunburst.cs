using UnityEngine;
using UnityEngine.UI;

namespace UIAnimKit
{
    /// <summary>
    /// Arkada dönen ışık hüzmesi (Win panelleri için). Tek bir mesh çizer: sprite gerekmez, tek draw call, GC yok.
    /// Rengi (Color) ve alpha'sını Inspector'dan ayarla.
    /// </summary>
    [AddComponentMenu("UIAnimKit/Effects/UI Sunburst")]
    [RequireComponent(typeof(CanvasRenderer))]
    public class UISunburst : MaskableGraphic, IAnimTickable
    {
        [Header("Hüzme")]
        [SerializeField, Range(4, 32)] int _rays = 14;
        [SerializeField, Range(0.05f, 0.95f), Tooltip("Hüzmenin diliminin kaçını kapladığı.")] float _rayWidth = 0.45f;
        [SerializeField, Range(0f, 1f), Tooltip("Merkezdeki saydamsızlık. Kenara doğru sönümlenir.")] float _centerAlpha = 1f;
        [SerializeField, Tooltip("Derece/sn. Eksi değer ters yöne döner.")] float _spinSpeed = 18f;
        [SerializeField] bool _ignoreTimeScale = true;

        internal bool Running;
        internal bool InList;

        bool IAnimTickable.Running { get { return Running; } }
        bool IAnimTickable.InList { get { return InList; } set { InList = value; } }
        void IAnimTickable.Step(float dt, float unscaledDt) { Step(dt, unscaledDt); }

        protected override void OnEnable()
        {
            base.OnEnable();
            raycastTarget = false;
            if (!Application.isPlaying) return;
            Running = true;
            AnimRunner.Register(this);
        }

        protected override void OnDisable()
        {
            Running = false;
            base.OnDisable();
        }

        void Step(float dt, float unscaledDt)
        {
            float d = _ignoreTimeScale ? unscaledDt : dt;
            rectTransform.localRotation *= Quaternion.Euler(0f, 0f, -_spinSpeed * d);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            Vector2 c = r.center;
            float radius = Mathf.Max(r.width, r.height) * 0.5f;

            float slice = 2f * Mathf.PI / _rays;
            float half = slice * _rayWidth * 0.5f;

            Color inner = color; inner.a *= _centerAlpha;
            Color outer = color; outer.a = 0f;

            for (int i = 0; i < _rays; i++)
            {
                float a = i * slice;
                int idx = vh.currentVertCount;
                vh.AddVert(c, inner, Vector2.zero);
                vh.AddVert(c + new Vector2(Mathf.Cos(a - half), Mathf.Sin(a - half)) * radius, outer, Vector2.zero);
                vh.AddVert(c + new Vector2(Mathf.Cos(a + half), Mathf.Sin(a + half)) * radius, outer, Vector2.zero);
                vh.AddTriangle(idx, idx + 2, idx + 1);
            }
        }

#if UNITY_EDITOR
        protected override void OnValidate()
        {
            base.OnValidate();
            SetVerticesDirty();
        }
#endif
    }
}
