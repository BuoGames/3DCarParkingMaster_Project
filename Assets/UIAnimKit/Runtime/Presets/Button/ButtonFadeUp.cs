using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Button/Button Fade Up")]
    [AnimPreset("Button Fade Up", "Button", "Yukarı süzülerek belirir.", Shape = PreviewShape.Button)]
    public class ButtonFadeUp : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.3f, Ease.OutCubic);
            Configure(new Vector3(1f, 1f, 1f), 0f, new Vector3(0f, -40f, 0f), 0f);
        }
    }
}
