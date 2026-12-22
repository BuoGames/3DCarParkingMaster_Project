using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Button/Button Flip")]
    [AnimPreset("Button Flip", "Button", "Dikeyde açılır.", Shape = PreviewShape.Button)]
    public class ButtonFlipY : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.35f, Ease.OutBack);
            Configure(new Vector3(1f, 0f, 1f), 1f, new Vector3(0f, 0f, 0f), 0f);
        }
    }
}
