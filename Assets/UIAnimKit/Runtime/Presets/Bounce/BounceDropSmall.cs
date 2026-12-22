using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Bounce/Bounce Drop Small")]
    [AnimPreset("Bounce Drop Small", "Bounce", "Küçük bir mesafeden düşer.", Shape = PreviewShape.Panel)]
    public class BounceDropSmall : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.5f, Ease.OutBounce);
            Configure(new Vector3(1f, 1f, 1f), 1f, new Vector3(0f, 10.4f, 0f), 0f, true);
        }
    }
}
