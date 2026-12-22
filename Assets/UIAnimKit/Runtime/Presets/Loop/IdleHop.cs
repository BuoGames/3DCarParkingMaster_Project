using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Loop/Idle Hop")]
    [AnimPreset("Idle Hop", "Loop", "Küçük küçük zıplar.", Shape = PreviewShape.Icon)]
    public class IdleHop : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.35f, Ease.OutQuad);
            SetLoop(LoopType.PingPong);
            Configure(new Vector3(1f, 1f, 1f), 1f, new Vector3(0f, 20f, 0f), 0f);
        }
    }
}
