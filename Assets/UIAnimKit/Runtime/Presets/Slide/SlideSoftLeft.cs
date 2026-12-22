using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Slide/Slide Soft Left")]
    [AnimPreset("Slide Soft Left", "Slide", "Hafifçe soldan kayar.", Shape = PreviewShape.Panel)]
    public class SlideSoftLeft : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.35f, Ease.OutCubic);
            Configure(new Vector3(1f, 1f, 1f), 0f, new Vector3(-120f, 0f, 0f), 0f);
        }
    }
}
