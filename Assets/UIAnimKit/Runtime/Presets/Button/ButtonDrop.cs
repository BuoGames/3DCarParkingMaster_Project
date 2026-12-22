using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Button/Button Drop")]
    [AnimPreset("Button Drop", "Button", "Yukarıdan düşüp zıplar.", Shape = PreviewShape.Button)]
    public class ButtonDrop : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.55f, Ease.OutBounce);
            Configure(new Vector3(1f, 1f, 1f), 1f, new Vector3(0f, 13f, 0f), 0f, true);
        }
    }
}
