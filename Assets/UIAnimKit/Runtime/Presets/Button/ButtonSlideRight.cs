using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Button/Button Slide Right")]
    [AnimPreset("Button Slide Right", "Button", "Sağdan kayar.", Shape = PreviewShape.Button)]
    public class ButtonSlideRight : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.35f, Ease.OutCubic);
            Configure(new Vector3(1f, 1f, 1f), 0f, new Vector3(27.8f, 0f, 0f), 0f, true);
        }
    }
}
