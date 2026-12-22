using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Popup/Popup Spin")]
    [AnimPreset("Popup Spin", "Popup", "Dönerek büyür.", Shape = PreviewShape.Panel)]
    public class PopupSpin : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.5f, Ease.OutBack);
            Configure(new Vector3(0.2f, 0.2f, 1f), 0f, new Vector3(0f, 0f, 0f), 180f);
        }
    }
}
