using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Button/Button Pop")]
    [AnimPreset("Button Pop", "Button", "Yoktan zıplayarak gelir.", Shape = PreviewShape.Button)]
    public class ButtonPop : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.35f, Ease.OutBack);
            Configure(new Vector3(0f, 0f, 1f), 1f, new Vector3(0f, 0f, 0f), 0f);
        }
    }
}
