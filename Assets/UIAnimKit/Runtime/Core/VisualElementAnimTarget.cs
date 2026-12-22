using UnityEngine;
using UnityEngine.UIElements;

namespace UIAnimKit
{
    /// <summary>
    /// UI Toolkit hedefi (VisualElement). Inline style üzerinden çalışır;
    /// Restore() elemanın orijinal inline style değerlerini geri yükler.
    /// Color: backgroundColor'a uygulanır.
    /// Yön kuralları uGUI ile aynıdır: +y yukarı, +rotasyon saat yönünün tersi.
    /// </summary>
    public sealed class VisualElementAnimTarget : IAnimTarget
    {
        readonly VisualElement _ve;

        StyleTranslate _inlineTranslate;
        StyleScale _inlineScale;
        StyleRotate _inlineRotate;
        StyleFloat _inlineOpacity;
        StyleColor _inlineBg;

        Vector3 _originPos, _originScale = Vector3.one;
        float _originRot, _originAlpha = 1f;
        Color _originColor = Color.clear;
        Vector2 _refSize = new Vector2(1080f, 1920f);

        public VisualElementAnimTarget(VisualElement ve) { _ve = ve; }

        public bool IsValid { get { return _ve != null && _ve.panel != null; } }

        public Vector3 OriginPosition { get { return _originPos; } }
        public Vector3 OriginScale { get { return _originScale; } }
        public float OriginRotation { get { return _originRot; } }
        public float OriginAlpha { get { return _originAlpha; } }
        public Color OriginColor { get { return _originColor; } }
        public Vector2 ReferenceSize { get { return _refSize; } }

        public void Capture()
        {
            if (_ve.panel != null)
            {
                Vector2 vs = _ve.panel.visualTree.layout.size;
                if (!float.IsNaN(vs.x) && vs.x > 1f) _refSize = vs;
            }

            IStyle s = _ve.style;
            _inlineTranslate = s.translate;
            _inlineScale = s.scale;
            _inlineRotate = s.rotate;
            _inlineOpacity = s.opacity;
            _inlineBg = s.backgroundColor;

            IResolvedStyle r = _ve.resolvedStyle;
            _originPos = new Vector3(r.translate.x, -r.translate.y, r.translate.z);
            _originScale = r.scale.value;
            _originRot = -r.rotate.angle.ToDegrees();
            _originAlpha = r.opacity;
            _originColor = r.backgroundColor;
        }

        public void Restore()
        {
            if (_ve == null) return;
            IStyle s = _ve.style;
            s.translate = _inlineTranslate;
            s.scale = _inlineScale;
            s.rotate = _inlineRotate;
            s.opacity = _inlineOpacity;
            s.backgroundColor = _inlineBg;
        }

        public void SetPosition(Vector3 p) { _ve.style.translate = new Translate(p.x, -p.y); }
        public void SetScale(Vector3 s) { _ve.style.scale = new Scale(s); }
        public void SetRotation(float z) { _ve.style.rotate = new Rotate(new Angle(-z, AngleUnit.Degree)); }
        public void SetAlpha(float a) { _ve.style.opacity = Mathf.Clamp01(a); }
        public void SetColor(Color c) { _ve.style.backgroundColor = c; }
    }
}
