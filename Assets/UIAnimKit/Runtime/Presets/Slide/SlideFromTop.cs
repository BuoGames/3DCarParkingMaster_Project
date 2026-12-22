using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Slide/Slide From Top")]
    [AnimPreset("Slide From Top", "Slide", "Ekranın üstünden girer.", Shape = PreviewShape.Panel)]
    public class SlideFromTop : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.45f, Ease.OutCubic);
            Configure(new Vector3(1f, 1f, 1f), 1f, new Vector3(0f, 46.9f, 0f), 0f, true);
        }
    }
}
