using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Loop/Idle Blink")]
    [AnimPreset("Idle Blink", "Loop", "Yanıp söner.", Shape = PreviewShape.Text)]
    public class IdleBlink : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.5f, Ease.InOutSine);
            SetLoop(LoopType.PingPong);
            Configure(new Vector3(1f, 1f, 1f), 0.35f, new Vector3(0f, 0f, 0f), 0f);
        }
    }
}
