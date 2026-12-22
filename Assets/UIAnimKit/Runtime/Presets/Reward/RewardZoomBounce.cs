using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Reward/Reward Zoom Bounce")]
    [AnimPreset("Reward Zoom Bounce", "Reward", "Zıplayarak büyür.", Shape = PreviewShape.Icon)]
    public class RewardZoomBounce : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.6f, Ease.OutBounce);
            Configure(new Vector3(0f, 0f, 1f), 1f, new Vector3(0f, 0f, 0f), 0f);
        }
    }
}
