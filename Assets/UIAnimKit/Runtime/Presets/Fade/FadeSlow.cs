using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Fade/Fade Slow")]
    [AnimPreset("Fade Slow", "Fade", "Yavaşça belirir.", Shape = PreviewShape.Panel)]
    public class FadeSlow : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.8f, Ease.Linear);
            Configure(new Vector3(1f, 1f, 1f), 0f, new Vector3(0f, 0f, 0f), 0f);
        }
    }
}
