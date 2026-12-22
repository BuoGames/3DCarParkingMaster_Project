using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Reward/Reward Pop")]
    [AnimPreset("Reward Pop", "Reward", "Dönerek zıplar.", Shape = PreviewShape.Icon)]
    public class RewardPop : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.5f, Ease.OutBack);
            Configure(new Vector3(0f, 0f, 1f), 1f, new Vector3(0f, 0f, 0f), -90f);
        }
    }
}
