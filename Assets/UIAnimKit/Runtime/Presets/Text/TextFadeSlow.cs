using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Text/Text Fade Slow")]
    [AnimPreset("Text Fade Slow", "Text", "Yavaşça belirir.", Shape = PreviewShape.Text)]
    public class TextFadeSlow : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.8f, Ease.Linear);
            Configure(new Vector3(1f, 1f, 1f), 0f, new Vector3(0f, 0f, 0f), 0f);
        }
    }
}
