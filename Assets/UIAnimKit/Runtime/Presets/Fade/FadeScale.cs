using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Fade/Fade Scale")]
    [AnimPreset("Fade Scale", "Fade", "Hafif büyüyerek belirir.", Shape = PreviewShape.Panel)]
    public class FadeScale : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.3f, Ease.OutSine);
            Configure(new Vector3(0.85f, 0.85f, 1f), 0f, new Vector3(0f, 0f, 0f), 0f);
        }
    }
}
