using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Slide/Slide From Bottom")]
    [AnimPreset("Slide From Bottom", "Slide", "Ekranın altından girer.", Shape = PreviewShape.Panel)]
    public class SlideFromBottom : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.45f, Ease.OutCubic);
            Configure(new Vector3(1f, 1f, 1f), 1f, new Vector3(0f, -46.9f, 0f), 0f, true);
        }
    }
}
