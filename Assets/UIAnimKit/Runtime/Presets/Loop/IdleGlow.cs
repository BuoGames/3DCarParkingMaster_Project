using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Loop/Idle Glow")]
    [AnimPreset("Idle Glow", "Loop", "Hafifçe sönüp parlar.", Shape = PreviewShape.Icon)]
    public class IdleGlow : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.8f, Ease.InOutSine);
            SetLoop(LoopType.PingPong);
            Configure(new Vector3(1f, 1f, 1f), 0.55f, new Vector3(0f, 0f, 0f), 0f);
        }
    }
}
