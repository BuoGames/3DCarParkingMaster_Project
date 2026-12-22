using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Text/Text Flip")]
    [AnimPreset("Text Flip", "Text", "Yatayda açılır.", Shape = PreviewShape.Text)]
    public class TextFlipX : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.35f, Ease.OutBack);
            Configure(new Vector3(0f, 1f, 1f), 1f, new Vector3(0f, 0f, 0f), 0f);
        }
    }
}
