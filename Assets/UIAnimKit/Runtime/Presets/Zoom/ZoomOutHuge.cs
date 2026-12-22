using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Zoom/Zoom Out Huge")]
    [AnimPreset("Zoom Out Huge", "Zoom", "Çok büyükten yerine oturur.", Shape = PreviewShape.Panel)]
    public class ZoomOutHuge : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.5f, Ease.OutCubic);
            Configure(new Vector3(3f, 3f, 1f), 0f, new Vector3(0f, 0f, 0f), 0f);
        }
    }
}
