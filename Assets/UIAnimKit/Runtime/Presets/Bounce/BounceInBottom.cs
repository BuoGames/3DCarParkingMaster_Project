using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Bounce/Bounce In Bottom")]
    [AnimPreset("Bounce In Bottom", "Bounce", "Alttan çıkıp zıplar.", Shape = PreviewShape.Panel)]
    public class BounceInBottom : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.65f, Ease.OutBounce);
            Configure(new Vector3(1f, 1f, 1f), 1f, new Vector3(0f, -26f, 0f), 0f, true);
        }
    }
}
