using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Popup/Popup Slide Up")]
    [AnimPreset("Popup Slide Up", "Popup", "Alttan kayarak gelir.", Shape = PreviewShape.Panel)]
    public class PopupSlideUp : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.3f, Ease.OutCubic);
            Configure(new Vector3(1f, 1f, 1f), 0f, new Vector3(0.0f, -13.0f, 0f), 0f, true);
        }
    }
}
