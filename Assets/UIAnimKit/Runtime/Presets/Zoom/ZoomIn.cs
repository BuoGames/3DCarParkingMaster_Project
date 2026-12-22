using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Zoom/Zoom In")]
    [AnimPreset("Zoom In", "Zoom", "Küçükten yaklaşır.", Shape = PreviewShape.Panel)]
    public class ZoomIn : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.35f, Ease.OutCubic);
            Configure(new Vector3(0.3f, 0.3f, 1f), 0f, new Vector3(0f, 0f, 0f), 0f);
        }
    }
}
