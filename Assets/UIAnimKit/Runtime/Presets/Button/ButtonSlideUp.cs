using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Button/Button Slide Up")]
    [AnimPreset("Button Slide Up", "Button", "Aşağıdan süzülür.", Shape = PreviewShape.Button)]
    public class ButtonSlideUp : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.3f, Ease.OutCubic);
            Configure(new Vector3(1f, 1f, 1f), 0f, new Vector3(0f, -80f, 0f), 0f);
        }
    }
}
