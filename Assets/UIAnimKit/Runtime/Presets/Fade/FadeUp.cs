using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Fade/Fade Up")]
    [AnimPreset("Fade Up", "Fade", "Yukarı süzülerek belirir.", Shape = PreviewShape.Panel)]
    public class FadeUp : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.4f, Ease.OutCubic);
            Configure(new Vector3(1f, 1f, 1f), 0f, new Vector3(0f, -60f, 0f), 0f);
        }
    }
}
