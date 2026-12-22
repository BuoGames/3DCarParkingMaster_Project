using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Win/Fail/Win Panel Slide Up")]
    [AnimPreset("Win Panel Slide Up", "Win/Fail", "Alttan yukarı süzülür.", Shape = PreviewShape.Panel)]
    public class WinPanelSlideUp : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.5f, Ease.OutCubic);
            Configure(new Vector3(1f, 1f, 1f), 0f, new Vector3(0.0f, -26.0f, 0f), 0f, true);
        }
    }
}
