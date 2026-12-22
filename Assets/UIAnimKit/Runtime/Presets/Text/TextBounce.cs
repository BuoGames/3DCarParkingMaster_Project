using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Text/Text Bounce")]
    [AnimPreset("Text Bounce", "Text", "Düşüp zıplar.", Shape = PreviewShape.Text)]
    public class TextBounce : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.6f, Ease.OutBounce);
            Configure(new Vector3(1f, 1f, 1f), 1f, new Vector3(0f, 13f, 0f), 0f, true);
        }
    }
}
