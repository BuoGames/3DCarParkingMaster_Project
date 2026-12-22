using UnityEngine;
using UnityEngine.UI;

namespace UIAnimKit
{
    /// <summary>
    /// GameObject hedefi: RectTransform (uGUI/TMP) veya Transform (world).
    /// Alpha: CanvasGroup > Graphic (Image, RawImage, TMP_Text) > SpriteRenderer.
    /// Color: Graphic (TMP dahil) > SpriteRenderer.
    /// </summary>
    public sealed class TransformAnimTarget : IAnimTarget
    {
        readonly Transform _transform;
        readonly RectTransform _rect;
        readonly Graphic _graphic;
        readonly SpriteRenderer _sprite;
        readonly CanvasGroup _group;

        Vector3 _originPos, _originScale, _originEuler;
        float _originAlpha = 1f;
        Color _originColor = Color.white;
        Vector2 _refSize = new Vector2(1080f, 1920f);

        public TransformAnimTarget(GameObject go, bool needsAlpha)
        {
            _transform = go.transform;
            _rect = _transform as RectTransform;
            _graphic = go.GetComponent<Graphic>();
            _sprite = go.GetComponent<SpriteRenderer>();
            _group = go.GetComponent<CanvasGroup>();

            // Panel gibi alt objeleri olan UI elemanları için tüm hiyerarşiyi soldurmak adına CanvasGroup şart.
            if (_group == null && needsAlpha && _rect != null)
                _group = go.AddComponent<CanvasGroup>();
        }

        public bool IsValid { get { return _transform != null; } }

        public Vector3 OriginPosition { get { return _originPos; } }
        public Vector3 OriginScale { get { return _originScale; } }
        public float OriginRotation { get { return _originEuler.z; } }
        public float OriginAlpha { get { return _originAlpha; } }
        public Color OriginColor { get { return _originColor; } }
        public Vector2 ReferenceSize { get { return _refSize; } }

        public void Capture()
        {
            Canvas canvas = _transform.GetComponentInParent<Canvas>();
            if (canvas != null)
            {
                var crt = canvas.rootCanvas.transform as RectTransform;
                if (crt != null && crt.rect.width > 1f) _refSize = crt.rect.size;
            }
            else _refSize = new Vector2(Screen.width, Screen.height);

            _originPos = _rect != null ? _rect.anchoredPosition3D : _transform.localPosition;
            _originScale = _transform.localScale;
            _originEuler = _transform.localEulerAngles;

            if (_group != null) _originAlpha = _group.alpha;
            else if (_graphic != null) _originAlpha = _graphic.color.a;
            else if (_sprite != null) _originAlpha = _sprite.color.a;
            else _originAlpha = 1f;

            if (_graphic != null) _originColor = _graphic.color;
            else if (_sprite != null) _originColor = _sprite.color;
            else _originColor = Color.white;
        }

        public void Restore()
        {
            if (_transform == null) return;
            SetPosition(_originPos);
            _transform.localScale = _originScale;
            _transform.localEulerAngles = _originEuler;
            SetColor(_originColor);
            SetAlpha(_originAlpha);
        }

        public void SetPosition(Vector3 p)
        {
            if (_rect != null) _rect.anchoredPosition3D = p;
            else _transform.localPosition = p;
        }

        public void SetScale(Vector3 s) { _transform.localScale = s; }

        public void SetRotation(float z)
        {
            _transform.localEulerAngles = new Vector3(_originEuler.x, _originEuler.y, z);
        }

        public void SetAlpha(float a)
        {
            a = Mathf.Clamp01(a);
            if (_group != null) { _group.alpha = a; return; }
            if (_graphic != null) { Color c = _graphic.color; c.a = a; _graphic.color = c; return; }
            if (_sprite != null) { Color c = _sprite.color; c.a = a; _sprite.color = c; }
        }

        public void SetColor(Color c)
        {
            if (_graphic != null) _graphic.color = c;
            else if (_sprite != null) _sprite.color = c;
        }
    }
}
