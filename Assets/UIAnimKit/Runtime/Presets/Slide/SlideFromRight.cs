using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Slide/Slide From Right")]
    [AnimPreset("Slide From Right", "Slide", "Ekranın sağından girer.", Shape = PreviewShape.Panel)]
    public class SlideFromRight : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.45f, Ease.OutCubic);
            Configure(new Vector3(1f, 1f, 1f), 1f, new Vector3(64.8f, 0f, 0f), 0f, true);
        }
    }
}
