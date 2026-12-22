using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Win/Fail/Win Panel Zoom Rotate")]
    [AnimPreset("Win Panel Zoom Rotate", "Win/Fail", "Dönerek yaklaşır.", Shape = PreviewShape.Panel)]
    public class WinPanelZoomRotate : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.6f, Ease.OutBack);
            Configure(new Vector3(0.2f, 0.2f, 1f), 0f, new Vector3(0f, 0f, 0f), 20f);
        }
    }
}
