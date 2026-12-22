using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Win/Fail/Fail Panel Slide Down")]
    [AnimPreset("Fail Panel Slide Down", "Win/Fail", "Yukarıdan yumuşakça iner.", Shape = PreviewShape.Panel)]
    public class FailPanelSlideDown : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.5f, Ease.OutCubic);
            Configure(new Vector3(1f, 1f, 1f), 0f, new Vector3(0f, 26f, 0f), 0f, true);
        }
    }
}
