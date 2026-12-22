using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Zoom/Flip In X")]
    [AnimPreset("Flip In X", "Zoom", "Yatayda açılır.", Shape = PreviewShape.Panel)]
    public class FlipInX : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.4f, Ease.OutBack);
            Configure(new Vector3(0f, 1f, 1f), 1f, new Vector3(0f, 0f, 0f), 0f);
        }
    }
}
