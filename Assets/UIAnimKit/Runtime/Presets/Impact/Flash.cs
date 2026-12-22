using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Impact/Flash")]
    [AnimPreset("Flash", "Impact", "Tek hızlı parlama.", Shape = PreviewShape.Text)]
    public class Flash : ImpactAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.25f, Ease.Linear);
            Configure(new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), 0f, 0.8f, 1f, 0f, false);
        }
    }
}
