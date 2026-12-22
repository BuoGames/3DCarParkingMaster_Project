using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Win/Fail/Fail Panel Flip")]
    [AnimPreset("Fail Panel Flip", "Win/Fail", "Yatayda açılır.", Shape = PreviewShape.Panel)]
    public class FailPanelFlipX : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.45f, Ease.OutBack);
            Configure(new Vector3(0f, 1f, 1f), 1f, new Vector3(0f, 0f, 0f), 0f);
        }
    }
}
