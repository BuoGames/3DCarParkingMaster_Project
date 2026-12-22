using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Rotate/Roll In Left")]
    [AnimPreset("Roll In Left", "Rotate", "Soldan yuvarlanarak gelir.", Shape = PreviewShape.Panel)]
    public class RollInLeft : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.65f, Ease.OutCubic);
            Configure(new Vector3(1f, 1f, 1f), 1f, new Vector3(-46.3f, 0f, 0f), -360f, true);
        }
    }
}
