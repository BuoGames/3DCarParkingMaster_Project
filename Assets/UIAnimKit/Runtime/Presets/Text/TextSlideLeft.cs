using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Text/Text Slide Left")]
    [AnimPreset("Text Slide Left", "Text", "Soldan kayar.", Shape = PreviewShape.Text)]
    public class TextSlideLeft : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.4f, Ease.OutCubic);
            Configure(new Vector3(1f, 1f, 1f), 0f, new Vector3(-27.8f, 0f, 0f), 0f, true);
        }
    }
}
