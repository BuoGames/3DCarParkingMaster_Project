using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Popup/Popup Slide Down Soft")]
    [AnimPreset("Popup Slide Down Soft", "Popup", "Hafifçe yukarıdan iner.", Shape = PreviewShape.Panel)]
    public class PopupSlideDownSoft : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.3f, Ease.OutCubic);
            Configure(new Vector3(1f, 1f, 1f), 0f, new Vector3(0f, 120f, 0f), 0f);
        }
    }
}
