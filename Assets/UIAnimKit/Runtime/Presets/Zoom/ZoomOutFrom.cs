using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Zoom/Zoom Out From")]
    [AnimPreset("Zoom Out From", "Zoom", "Büyükten yerine oturur.", Shape = PreviewShape.Panel)]
    public class ZoomOutFrom : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.4f, Ease.OutCubic);
            Configure(new Vector3(1.8f, 1.8f, 1f), 0f, new Vector3(0f, 0f, 0f), 0f);
        }
    }
}
