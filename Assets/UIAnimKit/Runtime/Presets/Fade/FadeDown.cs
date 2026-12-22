using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Fade/Fade Down")]
    [AnimPreset("Fade Down", "Fade", "Aşağı süzülerek belirir.", Shape = PreviewShape.Panel)]
    public class FadeDown : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.4f, Ease.OutCubic);
            Configure(new Vector3(1f, 1f, 1f), 0f, new Vector3(0f, 60f, 0f), 0f);
        }
    }
}
