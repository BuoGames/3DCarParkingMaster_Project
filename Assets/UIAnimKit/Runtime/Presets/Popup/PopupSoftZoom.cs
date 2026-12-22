using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Popup/Popup Soft Zoom")]
    [AnimPreset("Popup Soft Zoom", "Popup", "Hafif büyüyerek belirir.", Shape = PreviewShape.Panel)]
    public class PopupSoftZoom : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.25f, Ease.OutCubic);
            Configure(new Vector3(0.9f, 0.9f, 1f), 0f, new Vector3(0f, 0f, 0f), 0f);
        }
    }
}
