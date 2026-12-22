using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Slide/Slide Soft Right")]
    [AnimPreset("Slide Soft Right", "Slide", "Hafifçe sağdan kayar.", Shape = PreviewShape.Panel)]
    public class SlideSoftRight : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.35f, Ease.OutCubic);
            Configure(new Vector3(1f, 1f, 1f), 0f, new Vector3(120f, 0f, 0f), 0f);
        }
    }
}
