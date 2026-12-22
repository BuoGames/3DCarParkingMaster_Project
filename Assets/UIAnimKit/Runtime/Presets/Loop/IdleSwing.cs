using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Loop/Idle Swing")]
    [AnimPreset("Idle Swing", "Loop", "Yavaşça sallanır.", Shape = PreviewShape.Icon)]
    public class IdleSwing : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.6f, Ease.InOutSine);
            SetLoop(LoopType.PingPong);
            Configure(new Vector3(1f, 1f, 1f), 1f, new Vector3(0f, 0f, 0f), 8f);
        }
    }
}
