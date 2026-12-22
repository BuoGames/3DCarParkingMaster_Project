using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Rotate/Rotate In CW")]
    [AnimPreset("Rotate In CW", "Rotate", "Saat yönünde dönerek belirir.", Shape = PreviewShape.Panel)]
    public class RotateInCW : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.45f, Ease.OutCubic);
            Configure(new Vector3(1f, 1f, 1f), 0f, new Vector3(0f, 0f, 0f), -90f);
        }
    }
}
