using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Loop/Idle Breathe")]
    [AnimPreset("Idle Breathe", "Loop", "Nefes alır gibi büyüyüp küçülür.", Shape = PreviewShape.Icon)]
    public class IdleBreathe : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.9f, Ease.InOutSine);
            SetLoop(LoopType.PingPong);
            Configure(new Vector3(1.05f, 1.05f, 1f), 1f, new Vector3(0f, 0f, 0f), 0f);
        }
    }
}
