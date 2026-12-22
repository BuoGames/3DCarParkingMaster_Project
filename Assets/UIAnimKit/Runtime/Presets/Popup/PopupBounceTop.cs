using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Popup/Popup Bounce Top")]
    [AnimPreset("Popup Bounce Top", "Popup", "Yukarıdan düşüp zıplar.", Shape = PreviewShape.Panel)]
    public class PopupBounceTop : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.6f, Ease.OutBounce);
            Configure(new Vector3(1f, 1f, 1f), 1f, new Vector3(0f, 26f, 0f), 0f, true);
        }
    }
}
