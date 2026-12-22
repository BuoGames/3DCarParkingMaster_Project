using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Rotate/Roll In Right")]
    [AnimPreset("Roll In Right", "Rotate", "Sağdan yuvarlanarak gelir.", Shape = PreviewShape.Panel)]
    public class RollInRight : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.65f, Ease.OutCubic);
            Configure(new Vector3(1f, 1f, 1f), 1f, new Vector3(46.3f, 0f, 0f), 360f, true);
        }
    }
}
