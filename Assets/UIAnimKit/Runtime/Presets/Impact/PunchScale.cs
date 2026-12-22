using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Impact/Punch Scale")]
    [AnimPreset("Punch Scale", "Impact", "Kısa bir büyüyüp küçülme.", Shape = PreviewShape.Button)]
    public class PunchScale : ImpactAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.3f, Ease.Linear);
            Configure(new Vector3(0.2f, 0.2f, 0f), new Vector3(0f, 0f, 0f), 0f, 0f, 0.5f, 0f, false);
        }
    }
}
