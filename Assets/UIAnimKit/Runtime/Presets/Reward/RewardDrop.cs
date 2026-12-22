using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Reward/Reward Drop")]
    [AnimPreset("Reward Drop", "Reward", "Düşüp zıplar.", Shape = PreviewShape.Icon)]
    public class RewardDrop : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.7f, Ease.OutBounce);
            Configure(new Vector3(1f, 1f, 1f), 1f, new Vector3(0.0f, 15.6f, 0f), 0f, true);
        }
    }
}
