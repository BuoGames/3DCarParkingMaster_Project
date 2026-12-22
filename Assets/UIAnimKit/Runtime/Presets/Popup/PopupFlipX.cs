using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Popup/Popup Flip")]
    [AnimPreset("Popup Flip", "Popup", "Yatayda açılır.", Shape = PreviewShape.Panel)]
    public class PopupFlipX : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.35f, Ease.OutBack);
            Configure(new Vector3(0f, 1f, 1f), 1f, new Vector3(0f, 0f, 0f), 0f);
        }
    }
}
