using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Text/Text Pop")]
    [AnimPreset("Text Pop", "Text", "Yazı zıplayarak çıkar.", Shape = PreviewShape.Text)]
    public class TextPop : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.35f, Ease.OutBack);
            Configure(new Vector3(0f, 0f, 1f), 1f, new Vector3(0f, 0f, 0f), 0f);
        }
    }
}
