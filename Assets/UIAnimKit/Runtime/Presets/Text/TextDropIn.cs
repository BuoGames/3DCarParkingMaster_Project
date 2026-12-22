using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Text/Text Drop In")]
    [AnimPreset("Text Drop In", "Text", "Yukarıdan oturur.", Shape = PreviewShape.Text)]
    public class TextDropIn : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.4f, Ease.OutBack);
            Configure(new Vector3(1f, 1f, 1f), 0f, new Vector3(0f, 60f, 0f), 0f);
        }
    }
}
