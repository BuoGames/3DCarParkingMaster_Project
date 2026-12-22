using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Slide/Slide Soft Down")]
    [AnimPreset("Slide Soft Down", "Slide", "Hafifçe yukarıdan iner.", Shape = PreviewShape.Panel)]
    public class SlideSoftDown : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.35f, Ease.OutCubic);
            Configure(new Vector3(1f, 1f, 1f), 0f, new Vector3(0f, 120f, 0f), 0f);
        }
    }
}
