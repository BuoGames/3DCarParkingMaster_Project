using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Popup/Popup Elastic")]
    [AnimPreset("Popup Elastic", "Popup", "Elastik yaylanma.", Shape = PreviewShape.Panel)]
    public class PopupElastic : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.7f, Ease.OutElastic);
            Configure(new Vector3(0f, 0f, 1f), 1f, new Vector3(0f, 0f, 0f), 0f);
        }
    }
}
