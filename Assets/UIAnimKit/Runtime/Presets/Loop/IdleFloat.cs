using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Loop/Idle Float")]
    [AnimPreset("Idle Float", "Loop", "Havada süzülür.", Shape = PreviewShape.Icon)]
    public class IdleFloat : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.9f, Ease.InOutSine);
            SetLoop(LoopType.PingPong);
            Configure(new Vector3(1f, 1f, 1f), 1f, new Vector3(0f, 14f, 0f), 0f);
        }
    }
}
