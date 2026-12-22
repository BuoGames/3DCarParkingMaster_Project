using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Zoom/Squash In")]
    [AnimPreset("Squash In", "Zoom", "Basık gelip toparlanır.", Shape = PreviewShape.Panel)]
    public class SquashIn : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.45f, Ease.OutBack);
            Configure(new Vector3(1.3f, 0.5f, 1f), 0f, new Vector3(0f, 0f, 0f), 0f);
        }
    }
}
