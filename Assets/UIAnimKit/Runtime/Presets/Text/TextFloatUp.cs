using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Text/Text Float Up")]
    [AnimPreset("Text Float Up", "Text", "Aşağıdan yukarı süzülür.", Shape = PreviewShape.Text)]
    public class TextFloatUp : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.45f, Ease.OutCubic);
            Configure(new Vector3(1f, 1f, 1f), 0f, new Vector3(0f, -40f, 0f), 0f);
        }
    }
}
