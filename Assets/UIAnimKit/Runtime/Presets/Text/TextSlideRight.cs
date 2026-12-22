using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Text/Text Slide Right")]
    [AnimPreset("Text Slide Right", "Text", "Sağdan kayar.", Shape = PreviewShape.Text)]
    public class TextSlideRight : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.4f, Ease.OutCubic);
            Configure(new Vector3(1f, 1f, 1f), 0f, new Vector3(27.8f, 0f, 0f), 0f, true);
        }
    }
}
