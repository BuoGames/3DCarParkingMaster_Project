using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Basic/Slide In")]
    [AnimPreset("Slide In", "Basic", "Soldan kayarak gelir.", Shape = PreviewShape.Panel)]
    public class SlideInAnim : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.4f, Ease.OutCubic);
            Configure(new Vector3(1f, 1f, 1f), 0f, new Vector3(-37.0f, 0.0f, 0f), 0f, true);
        }
    }
}
