using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Loop/Idle Sway")]
    [AnimPreset("Idle Sway", "Loop", "Sağa sola salınır.", Shape = PreviewShape.Icon)]
    public class IdleSway : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(1f, Ease.InOutSine);
            SetLoop(LoopType.PingPong);
            Configure(new Vector3(1f, 1f, 1f), 1f, new Vector3(10f, 0f, 0f), 0f);
        }
    }
}
