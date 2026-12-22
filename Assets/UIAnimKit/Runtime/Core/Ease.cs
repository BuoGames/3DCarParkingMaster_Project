using UnityEngine;

namespace UIAnimKit
{
    /// <summary>Hazır ease eğrileri. Custom seçilirse Inspector'daki AnimationCurve kullanılır.</summary>
    public enum Ease
    {
        Linear,
        InSine, OutSine, InOutSine,
        InQuad, OutQuad, InOutQuad,
        InCubic, OutCubic, InOutCubic,
        InExpo, OutExpo, InOutExpo,
        InBack, OutBack, InOutBack,
        InElastic, OutElastic, InOutElastic,
        InBounce, OutBounce, InOutBounce,
        Custom
    }

    /// <summary>Allocation yapmayan ease fonksiyonları (Penner eşitlikleri).</summary>
    public static class EaseFunctions
    {
        const float C1 = 1.70158f;
        const float C2 = C1 * 1.525f;
        const float C3 = C1 + 1f;
        const float C4 = (2f * Mathf.PI) / 3f;
        const float C5 = (2f * Mathf.PI) / 4.5f;

        static float P2(float x) { return Mathf.Pow(2f, x); }

        /// <param name="t">0-1 arası lineer ilerleme</param>
        /// <returns>Ease uygulanmış değer (Back/Elastic için 0-1 dışına taşabilir)</returns>
        public static float Evaluate(Ease ease, float t, AnimationCurve curve = null)
        {
            t = Mathf.Clamp01(t);
            float u;
            switch (ease)
            {
                case Ease.Linear: return t;

                case Ease.InSine: return 1f - Mathf.Cos(t * Mathf.PI * 0.5f);
                case Ease.OutSine: return Mathf.Sin(t * Mathf.PI * 0.5f);
                case Ease.InOutSine: return -(Mathf.Cos(Mathf.PI * t) - 1f) * 0.5f;

                case Ease.InQuad: return t * t;
                case Ease.OutQuad: u = 1f - t; return 1f - u * u;
                case Ease.InOutQuad:
                    if (t < 0.5f) return 2f * t * t;
                    u = -2f * t + 2f; return 1f - u * u * 0.5f;

                case Ease.InCubic: return t * t * t;
                case Ease.OutCubic: u = 1f - t; return 1f - u * u * u;
                case Ease.InOutCubic:
                    if (t < 0.5f) return 4f * t * t * t;
                    u = -2f * t + 2f; return 1f - u * u * u * 0.5f;

                case Ease.InExpo: return t <= 0f ? 0f : P2(10f * t - 10f);
                case Ease.OutExpo: return t >= 1f ? 1f : 1f - P2(-10f * t);
                case Ease.InOutExpo:
                    if (t <= 0f) return 0f;
                    if (t >= 1f) return 1f;
                    return t < 0.5f ? P2(20f * t - 10f) * 0.5f : (2f - P2(-20f * t + 10f)) * 0.5f;

                case Ease.InBack: return C3 * t * t * t - C1 * t * t;
                case Ease.OutBack: u = t - 1f; return 1f + C3 * u * u * u + C1 * u * u;
                case Ease.InOutBack:
                    if (t < 0.5f)
                    {
                        u = 2f * t;
                        return (u * u * ((C2 + 1f) * u - C2)) * 0.5f;
                    }
                    u = 2f * t - 2f;
                    return (u * u * ((C2 + 1f) * u + C2) + 2f) * 0.5f;

                case Ease.InElastic:
                    if (t <= 0f) return 0f;
                    if (t >= 1f) return 1f;
                    return -P2(10f * t - 10f) * Mathf.Sin((t * 10f - 10.75f) * C4);
                case Ease.OutElastic:
                    if (t <= 0f) return 0f;
                    if (t >= 1f) return 1f;
                    return P2(-10f * t) * Mathf.Sin((t * 10f - 0.75f) * C4) + 1f;
                case Ease.InOutElastic:
                    if (t <= 0f) return 0f;
                    if (t >= 1f) return 1f;
                    return t < 0.5f
                        ? -(P2(20f * t - 10f) * Mathf.Sin((20f * t - 11.125f) * C5)) * 0.5f
                        : (P2(-20f * t + 10f) * Mathf.Sin((20f * t - 11.125f) * C5)) * 0.5f + 1f;

                case Ease.InBounce: return 1f - OutBounce(1f - t);
                case Ease.OutBounce: return OutBounce(t);
                case Ease.InOutBounce:
                    return t < 0.5f
                        ? (1f - OutBounce(1f - 2f * t)) * 0.5f
                        : (1f + OutBounce(2f * t - 1f)) * 0.5f;

                case Ease.Custom:
                    return curve != null ? curve.Evaluate(t) : t;

                default: return t;
            }
        }

        static float OutBounce(float t)
        {
            const float n1 = 7.5625f;
            const float d1 = 2.75f;
            if (t < 1f / d1) return n1 * t * t;
            if (t < 2f / d1) { t -= 1.5f / d1; return n1 * t * t + 0.75f; }
            if (t < 2.5f / d1) { t -= 2.25f / d1; return n1 * t * t + 0.9375f; }
            t -= 2.625f / d1; return n1 * t * t + 0.984375f;
        }
    }
}
