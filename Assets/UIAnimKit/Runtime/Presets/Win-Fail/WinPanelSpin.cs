using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Win/Fail/Win Panel Spin In")]
    [AnimPreset("Win Panel Spin In", "Win/Fail", "Dönerek büyür.", Shape = PreviewShape.Panel)]
    public class WinPanelSpin : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.6f, Ease.OutBack);
            Configure(new Vector3(0f, 0f, 1f), 0f, new Vector3(0f, 0f, 0f), -180f);
        }
    }
}
