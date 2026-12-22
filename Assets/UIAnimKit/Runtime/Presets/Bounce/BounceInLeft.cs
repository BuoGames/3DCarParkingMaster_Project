using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Bounce/Bounce In Left")]
    [AnimPreset("Bounce In Left", "Bounce", "Soldan girip zıplar.", Shape = PreviewShape.Panel)]
    public class BounceInLeft : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.65f, Ease.OutBounce);
            Configure(new Vector3(1f, 1f, 1f), 1f, new Vector3(-46.3f, 0f, 0f), 0f, true);
        }
    }
}
