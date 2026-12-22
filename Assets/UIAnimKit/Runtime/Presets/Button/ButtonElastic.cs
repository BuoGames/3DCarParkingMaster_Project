using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Button/Button Elastic")]
    [AnimPreset("Button Elastic", "Button", "Elastik büyüme.", Shape = PreviewShape.Button)]
    public class ButtonElastic : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.6f, Ease.OutElastic);
            Configure(new Vector3(0.5f, 0.5f, 1f), 1f, new Vector3(0f, 0f, 0f), 0f);
        }
    }
}
