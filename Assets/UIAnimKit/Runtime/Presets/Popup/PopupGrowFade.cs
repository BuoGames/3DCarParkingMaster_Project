using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Popup/Popup Grow Fade")]
    [AnimPreset("Popup Grow Fade", "Popup", "Hafif büyüyerek belirir.", Shape = PreviewShape.Panel)]
    public class PopupGrowFade : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.25f, Ease.OutSine);
            Configure(new Vector3(0.8f, 0.8f, 1f), 0f, new Vector3(0f, 0f, 0f), 0f);
        }
    }
}
