using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Reward/Reward Float Up")]
    [AnimPreset("Reward Float Up", "Reward", "Yukarı süzülerek belirir.", Shape = PreviewShape.Icon)]
    public class RewardFloatUp : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.6f, Ease.OutCubic);
            Configure(new Vector3(1f, 1f, 1f), 0f, new Vector3(0f, -120f, 0f), 0f);
        }
    }
}
