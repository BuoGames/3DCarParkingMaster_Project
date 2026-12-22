using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Loop/Idle Zoom Breath")]
    [AnimPreset("Idle Zoom Breath", "Loop", "Belirgin nefes efekti.", Shape = PreviewShape.Button)]
    public class IdleZoomBreath : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(1.4f, Ease.InOutSine);
            SetLoop(LoopType.PingPong);
            Configure(new Vector3(1.12f, 1.12f, 1f), 1f, new Vector3(0f, 0f, 0f), 0f);
        }
    }
}
