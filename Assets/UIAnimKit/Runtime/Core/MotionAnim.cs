using UnityEngine;

namespace UIAnimKit
{
    public enum OffsetSpace { CanvasUnits, ScreenPercent }

    /// <summary>
    /// Scale + kaydırma + dönme + alpha'yı tek preset'te birleştiren genel amaçlı animasyon.
    /// Hazır preset'lerin çoğu bu sınıftan türer; sadece Reset'te varsayılanları değiştirir.
    /// Animasyon "başlangıç durumundan" objenin orijinal durumuna doğru oynar.
    /// </summary>
    [AddComponentMenu("UIAnimKit/Basic/Custom Motion")]
    [AnimPreset("Custom Motion", "Basic", "Scale, kaydırma, dönme ve alpha'yı birleştirir. Tüm değerler ayarlanabilir.", Shape = PreviewShape.Panel)]
    public class MotionAnim : UIAnimBase
    {
        [Header("Başlangıç Durumu")]
        [SerializeField, Tooltip("Orijinal scale'in çarpanı. (1,1,1) = değişiklik yok.")]
        Vector3 _fromScale = new Vector3(0.5f, 0.5f, 1f);
        [SerializeField, Range(0f, 1f), Tooltip("Orijinal alpha'nın çarpanı. 1 = değişiklik yok.")]
        float _fromAlpha = 0f;
        [SerializeField, Tooltip("Orijinal konumdan uzaklık. +y yukarı.")]
        Vector3 _fromOffset = Vector3.zero;
        [SerializeField, Tooltip("Canvas Units: sabit birim. Screen Percent: ekran genişliği/yüksekliğinin yüzdesi (her çözünürlükte aynı görünür).")]
        OffsetSpace _offsetSpace = OffsetSpace.CanvasUnits;
        [SerializeField, Tooltip("Orijinal açıya eklenen Z dönüşü (derece).")]
        float _fromRotation = 0f;

        protected override bool UsesAlpha { get { return _fromAlpha < 0.999f; } }

        protected override void Reset() { SetDefaults(0.4f, Ease.OutBack); }

        protected void Configure(Vector3 scale, float alpha, Vector3 offset, float rotation, bool percent = false)
        {
            _fromScale = scale;
            _fromAlpha = alpha;
            _fromOffset = offset;
            _fromRotation = rotation;
            _offsetSpace = percent ? OffsetSpace.ScreenPercent : OffsetSpace.CanvasUnits;
        }

        protected override void OnApply(IAnimTarget t, float e)
        {
            Vector3 so = t.OriginScale;
            t.SetScale(Vector3.LerpUnclamped(Vector3.Scale(so, _fromScale), so, e));

            Vector3 off = _fromOffset;
            if (_offsetSpace == OffsetSpace.ScreenPercent)
            {
                Vector2 r = t.ReferenceSize;
                off = new Vector3(off.x * 0.01f * r.x, off.y * 0.01f * r.y, off.z);
            }
            Vector3 po = t.OriginPosition;
            t.SetPosition(Vector3.LerpUnclamped(po + off, po, e));

            float ro = t.OriginRotation;
            t.SetRotation(Mathf.LerpUnclamped(ro + _fromRotation, ro, e));

            float ao = t.OriginAlpha;
            t.SetAlpha(Mathf.LerpUnclamped(ao * _fromAlpha, ao, e));
        }
    }
}
