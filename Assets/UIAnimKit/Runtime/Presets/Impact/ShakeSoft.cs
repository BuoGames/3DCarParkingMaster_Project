using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Impact/Shake Soft")]
    [AnimPreset("Shake Soft", "Impact", "Hafif titreme.", Shape = PreviewShape.Panel)]
    public class ShakeSoft : ImpactAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.35f, Ease.Linear);
            Configure(new Vector3(0f, 0f, 0f), new Vector3(12f, 12f, 0f), 0f, 0f, 5f, 1.2f, false);
        }
    }
}
