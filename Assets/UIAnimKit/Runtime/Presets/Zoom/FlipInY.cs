using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Zoom/Flip In Y")]
    [AnimPreset("Flip In Y", "Zoom", "Dikeyde açılır.", Shape = PreviewShape.Panel)]
    public class FlipInY : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.4f, Ease.OutBack);
            Configure(new Vector3(1f, 0f, 1f), 1f, new Vector3(0f, 0f, 0f), 0f);
        }
    }
}
