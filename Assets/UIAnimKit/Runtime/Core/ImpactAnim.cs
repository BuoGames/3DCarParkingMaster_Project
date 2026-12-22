using UnityEngine;

namespace UIAnimKit
{
    /// <summary>
    /// "Vuruş" tarzı efektler: obje işlem sonunda başladığı haline geri döner.
    /// Punch (büyüyüp küçülme), Jelly/Squash (esneme), Shake (sarsıntı), Swing (salınım),
    /// Heartbeat, Hop (sıçrama) ve Blink/Flash (yanıp sönme) bu sınıfın ayarlarıyla elde edilir.
    /// İlerleme: e = 0..1; dalga sin(2π·frequency·e), sönüm (1-e)^damping.
    /// En iyi sonuç için Ease = Linear kullan; frequency tam ya da yarım sayı olsun (efekt sıfıra bitsin).
    /// </summary>
    [AddComponentMenu("UIAnimKit/Impact/Custom Impact")]
    [AnimPreset("Custom Impact", "Impact", "Punch, shake, jelly, swing ve blink efektlerini tek preset'te birleştirir.", Shape = PreviewShape.Button)]
    public class ImpactAnim : UIAnimBase
    {
        [Header("Etki")]
        [SerializeField, Tooltip("Scale'e eklenen oran (x,y). 0.2 = %20 büyür. Zıt işaretler squash-stretch verir.")]
        Vector3 _scalePunch = new Vector3(0.2f, 0.2f, 0f);
        [SerializeField, Tooltip("Konum sarsıntısı (canvas birimi).")]
        Vector3 _shake = Vector3.zero;
        [SerializeField, Tooltip("Z ekseninde salınım (derece).")]
        float _rotation = 0f;
        [SerializeField, Range(0f, 1f), Tooltip("Alpha'nın ne kadar düşeceği (yanıp sönme / flash).")]
        float _alphaDip = 0f;

        [Header("Dalga")]
        [SerializeField, Min(0f), Tooltip("Dalga sayısı. 0.5 = tek tümsek; 2-6 = sönümlü salınım.")]
        float _frequency = 0.5f;
        [SerializeField, Min(0f), Tooltip("0 = sabit genlik; yükseldikçe etki daha hızlı söner.")]
        float _damping = 0f;
        [SerializeField, Tooltip("Dalganın mutlak değerini alır: sadece yukarı sıçrama / kalp atışı.")]
        bool _rectify = false;

        protected override bool UsesAlpha { get { return _alphaDip > 0.001f; } }

        protected override void Reset() { SetDefaults(0.3f, Ease.Linear); }

        protected void Configure(Vector3 scalePunch, Vector3 shake, float rotation, float alphaDip,
            float frequency, float damping, bool rectify)
        {
            _scalePunch = scalePunch;
            _shake = shake;
            _rotation = rotation;
            _alphaDip = alphaDip;
            _frequency = frequency;
            _damping = damping;
            _rectify = rectify;
        }

        protected override void OnApply(IAnimTarget t, float e)
        {
            float tau = 2f * Mathf.PI * _frequency;
            float env = _damping <= 0f ? 1f : Mathf.Pow(Mathf.Clamp01(1f - e), _damping);

            float wave = Mathf.Sin(tau * e);
            if (_rectify) wave = Mathf.Abs(wave);
            // Sarsıntıda y ekseni farklı fazda; rectify açıkken ikisi de aynı dalgayı kullanır (sıçrama)
            float waveY = _rectify ? wave : Mathf.Sin(tau * (_frequency + 0.5f) * e);   // faz 0'dan başlar, f+0.5 ile e=1'de de 0'a biter

            Vector3 s = t.OriginScale;
            t.SetScale(new Vector3(
                s.x * (1f + _scalePunch.x * env * wave),
                s.y * (1f + _scalePunch.y * env * wave),
                s.z * (1f + _scalePunch.z * env * wave)));

            Vector3 p = t.OriginPosition;
            t.SetPosition(new Vector3(
                p.x + _shake.x * env * wave,
                p.y + _shake.y * env * waveY,
                p.z + _shake.z * env * wave));

            t.SetRotation(t.OriginRotation + _rotation * env * wave);

            float a = t.OriginAlpha;
            float dip = _alphaDip * env * (0.5f - 0.5f * Mathf.Cos(tau * e));
            t.SetAlpha(a * (1f - dip));
        }
    }
}
