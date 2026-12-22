using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Win/Fail/Fail Panel Tilt In")]
    [AnimPreset("Fail Panel Tilt In", "Win/Fail", "Eğik gelip düzelir.", Shape = PreviewShape.Panel)]
    public class FailPanelTiltIn : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.55f, Ease.OutBack);
            Configure(new Vector3(0.8f, 0.8f, 1f), 0f, new Vector3(0f, -150f, 0f), -12f);
        }
    }
}
