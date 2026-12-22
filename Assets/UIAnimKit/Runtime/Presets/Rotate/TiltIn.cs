using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Rotate/Tilt In")]
    [AnimPreset("Tilt In", "Rotate", "Eğik gelip düzelir.", Shape = PreviewShape.Panel)]
    public class TiltIn : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.45f, Ease.OutBack);
            Configure(new Vector3(1f, 1f, 1f), 0f, new Vector3(0f, -80f, 0f), 15f);
        }
    }
}
