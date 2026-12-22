using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Win/Fail/Win Panel Drop Bounce")]
    [AnimPreset("Win Panel Drop Bounce", "Win/Fail", "Yukarıdan düşüp zıplar.", Shape = PreviewShape.Panel)]
    public class WinPanelDropBounce : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.75f, Ease.OutBounce);
            Configure(new Vector3(1f, 1f, 1f), 1f, new Vector3(0f, 31.2f, 0f), 0f, true);
        }
    }
}
