using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Rotate/Rotate In CCW")]
    [AnimPreset("Rotate In CCW", "Rotate", "Saat yönünün tersine dönerek belirir.", Shape = PreviewShape.Panel)]
    public class RotateInCCW : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.45f, Ease.OutCubic);
            Configure(new Vector3(1f, 1f, 1f), 0f, new Vector3(0f, 0f, 0f), 90f);
        }
    }
}
