using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Impact/Shake Y")]
    [AnimPreset("Shake Y", "Impact", "Dikey sarsıntı.", Shape = PreviewShape.Panel)]
    public class ShakeY : ImpactAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.4f, Ease.Linear);
            Configure(new Vector3(0f, 0f, 0f), new Vector3(0f, 30f, 0f), 0f, 0f, 6f, 1f, false);
        }
    }
}
