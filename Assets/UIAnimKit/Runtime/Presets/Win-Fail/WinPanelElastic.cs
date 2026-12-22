using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Win/Fail/Win Panel Elastic")]
    [AnimPreset("Win Panel Elastic", "Win/Fail", "Elastik yaylanarak açılır.", Shape = PreviewShape.Panel)]
    public class WinPanelElastic : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.8f, Ease.OutElastic);
            Configure(new Vector3(0.4f, 0.4f, 1f), 1f, new Vector3(0f, 0f, 0f), 0f);
        }
    }
}
