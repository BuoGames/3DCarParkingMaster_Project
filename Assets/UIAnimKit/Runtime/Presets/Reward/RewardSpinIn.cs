using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Reward/Reward Spin In")]
    [AnimPreset("Reward Spin In", "Reward", "Tam tur dönerek gelir.", Shape = PreviewShape.Icon)]
    public class RewardSpinIn : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.6f, Ease.OutCubic);
            Configure(new Vector3(0f, 0f, 1f), 1f, new Vector3(0f, 0f, 0f), 360f);
        }
    }
}
