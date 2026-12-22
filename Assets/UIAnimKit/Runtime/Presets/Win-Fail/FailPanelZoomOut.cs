using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Win/Fail/Fail Panel Zoom Out")]
    [AnimPreset("Fail Panel Zoom Out", "Win/Fail", "Büyük gelip yerine oturur.", Shape = PreviewShape.Panel)]
    public class FailPanelZoomOut : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.4f, Ease.OutCubic);
            Configure(new Vector3(1.35f, 1.35f, 1f), 0f, new Vector3(0f, 0f, 0f), 0f);
        }
    }
}
