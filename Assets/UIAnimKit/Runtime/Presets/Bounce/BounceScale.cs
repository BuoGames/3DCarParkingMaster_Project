using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Bounce/Bounce Scale")]
    [AnimPreset("Bounce Scale", "Bounce", "Büyürken zıplar.", Shape = PreviewShape.Panel)]
    public class BounceScale : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.6f, Ease.OutBounce);
            Configure(new Vector3(0f, 0f, 1f), 1f, new Vector3(0f, 0f, 0f), 0f);
        }
    }
}
