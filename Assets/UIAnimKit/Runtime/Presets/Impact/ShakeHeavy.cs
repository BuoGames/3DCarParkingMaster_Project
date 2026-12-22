using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Impact/Shake Heavy")]
    [AnimPreset("Shake Heavy", "Impact", "Güçlü ekran sarsıntısı.", Shape = PreviewShape.Panel)]
    public class ShakeHeavy : ImpactAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.5f, Ease.Linear);
            Configure(new Vector3(0f, 0f, 0f), new Vector3(60f, 60f, 0f), 0f, 0f, 8f, 1f, false);
        }
    }
}
