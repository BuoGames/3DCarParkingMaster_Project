using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Text/Text Elastic")]
    [AnimPreset("Text Elastic", "Text", "Elastik büyür.", Shape = PreviewShape.Text)]
    public class TextElastic : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.7f, Ease.OutElastic);
            Configure(new Vector3(0f, 0f, 1f), 1f, new Vector3(0f, 0f, 0f), 0f);
        }
    }
}
