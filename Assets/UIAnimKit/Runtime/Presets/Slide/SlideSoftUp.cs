using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Slide/Slide Soft Up")]
    [AnimPreset("Slide Soft Up", "Slide", "Hafifçe aşağıdan yükselir.", Shape = PreviewShape.Panel)]
    public class SlideSoftUp : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.35f, Ease.OutCubic);
            Configure(new Vector3(1f, 1f, 1f), 0f, new Vector3(0f, -120f, 0f), 0f);
        }
    }
}
