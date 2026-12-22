using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Button/Button Spin")]
    [AnimPreset("Button Spin", "Button", "Dönerek belirir.", Shape = PreviewShape.Button)]
    public class ButtonSpin : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.5f, Ease.OutBack);
            Configure(new Vector3(0f, 0f, 1f), 1f, new Vector3(0f, 0f, 0f), 360f);
        }
    }
}
