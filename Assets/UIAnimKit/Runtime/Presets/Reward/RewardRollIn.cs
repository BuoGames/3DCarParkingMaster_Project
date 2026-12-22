using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Reward/Reward Roll In")]
    [AnimPreset("Reward Roll In", "Reward", "Soldan yuvarlanarak gelir.", Shape = PreviewShape.Icon)]
    public class RewardRollIn : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.7f, Ease.OutCubic);
            Configure(new Vector3(1f, 1f, 1f), 1f, new Vector3(-46.3f, 0f, 0f), -360f, true);
        }
    }
}
