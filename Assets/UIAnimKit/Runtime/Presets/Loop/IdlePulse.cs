using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Loop/Idle Pulse")]
    [AnimPreset("Idle Pulse", "Loop", "Nabız gibi büyüyüp küçülür.", Shape = PreviewShape.Button)]
    public class IdlePulse : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.6f, Ease.InOutSine);
            SetLoop(LoopType.PingPong);
            Configure(new Vector3(1.12f, 1.12f, 1f), 1f, new Vector3(0f, 0f, 0f), 0f);
        }
    }
}
