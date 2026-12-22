using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Popup/Popup Pop")]
    [AnimPreset("Popup Pop", "Popup", "Klasik pop-in.", Shape = PreviewShape.Panel)]
    public class PopupPop : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.3f, Ease.OutBack);
            Configure(new Vector3(0.6f, 0.6f, 1f), 0f, new Vector3(0f, 0f, 0f), 0f);
        }
    }
}
