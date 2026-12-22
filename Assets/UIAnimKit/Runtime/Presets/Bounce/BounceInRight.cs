using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Bounce/Bounce In Right")]
    [AnimPreset("Bounce In Right", "Bounce", "Sağdan girip zıplar.", Shape = PreviewShape.Panel)]
    public class BounceInRight : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.65f, Ease.OutBounce);
            Configure(new Vector3(1f, 1f, 1f), 1f, new Vector3(46.3f, 0f, 0f), 0f, true);
        }
    }
}
