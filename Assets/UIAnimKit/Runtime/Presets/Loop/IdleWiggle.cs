using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Loop/Idle Wiggle")]
    [AnimPreset("Idle Wiggle", "Loop", "Sağa sola sallanır.", Shape = PreviewShape.Icon)]
    public class IdleWiggle : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.25f, Ease.InOutSine);
            SetLoop(LoopType.PingPong);
            Configure(new Vector3(1f, 1f, 1f), 1f, new Vector3(0f, 0f, 0f), 7f);
        }
    }
}
