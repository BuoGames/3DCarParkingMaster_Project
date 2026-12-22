using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Basic/Scale In")]
    [AnimPreset("Scale In", "Basic", "Yoktan büyüyerek gelir.", Shape = PreviewShape.Panel)]
    public class ScaleInAnim : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.35f, Ease.OutBack);
            Configure(new Vector3(0f, 0f, 1f), 1f, new Vector3(0f, 0f, 0f), 0f);
        }
    }
}
