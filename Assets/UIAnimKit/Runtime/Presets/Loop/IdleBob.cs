using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Loop/Idle Bob")]
    [AnimPreset("Idle Bob", "Loop", "Hafifçe aşağı yukarı gider.", Shape = PreviewShape.Icon)]
    public class IdleBob : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(1.2f, Ease.InOutSine);
            SetLoop(LoopType.PingPong);
            Configure(new Vector3(1f, 1f, 1f), 1f, new Vector3(0f, 8f, 0f), 0f);
        }
    }
}
