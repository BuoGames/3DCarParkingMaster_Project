using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Fade/Fade Left")]
    [AnimPreset("Fade Left", "Fade", "Soldan süzülerek belirir.", Shape = PreviewShape.Panel)]
    public class FadeLeft : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.4f, Ease.OutCubic);
            Configure(new Vector3(1f, 1f, 1f), 0f, new Vector3(-60f, 0f, 0f), 0f);
        }
    }
}
