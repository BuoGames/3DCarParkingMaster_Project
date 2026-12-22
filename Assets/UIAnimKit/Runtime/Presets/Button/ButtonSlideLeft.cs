using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Button/Button Slide Left")]
    [AnimPreset("Button Slide Left", "Button", "Soldan kayar.", Shape = PreviewShape.Button)]
    public class ButtonSlideLeft : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.35f, Ease.OutCubic);
            Configure(new Vector3(1f, 1f, 1f), 0f, new Vector3(-27.8f, 0f, 0f), 0f, true);
        }
    }
}
