using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Zoom/Zoom Rotate In")]
    [AnimPreset("Zoom Rotate In", "Zoom", "Dönerek yaklaşır.", Shape = PreviewShape.Panel)]
    public class ZoomRotateIn : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.6f, Ease.OutBack);
            Configure(new Vector3(0f, 0f, 1f), 1f, new Vector3(0f, 0f, 0f), -180f);
        }
    }
}
