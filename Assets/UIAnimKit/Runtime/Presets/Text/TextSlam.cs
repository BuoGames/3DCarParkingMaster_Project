using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Text/Text Slam")]
    [AnimPreset("Text Slam", "Text", "Büyükten küçüğe çarpar.", Shape = PreviewShape.Text)]
    public class TextSlam : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.35f, Ease.OutCubic);
            Configure(new Vector3(2f, 2f, 1f), 0f, new Vector3(0f, 0f, 0f), 0f);
        }
    }
}
