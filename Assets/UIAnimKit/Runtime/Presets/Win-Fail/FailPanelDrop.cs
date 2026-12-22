using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Win/Fail/Fail Panel Drop")]
    [AnimPreset("Fail Panel Drop", "Win/Fail", "Yukarıdan düşüp zıplar.", Shape = PreviewShape.Panel)]
    public class FailPanelDrop : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.7f, Ease.OutBounce);
            Configure(new Vector3(1f, 1f, 1f), 1f, new Vector3(0.0f, 26.0f, 0f), 0f, true);
        }
    }
}
