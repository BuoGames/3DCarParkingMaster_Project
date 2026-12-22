using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Loop/Idle Spin")]
    [AnimPreset("Idle Spin", "Loop", "Sürekli döner.", Shape = PreviewShape.Icon)]
    public class IdleSpin : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(2f, Ease.Linear);
            SetLoop(LoopType.Restart);
            Configure(new Vector3(1f, 1f, 1f), 1f, new Vector3(0f, 0f, 0f), -360f);
        }
    }
}
