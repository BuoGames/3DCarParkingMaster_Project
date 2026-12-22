using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Impact/Hop")]
    [AnimPreset("Hop", "Impact", "Sönümlü sıçrama.", Shape = PreviewShape.Icon)]
    public class Hop : ImpactAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.6f, Ease.Linear);
            Configure(new Vector3(0f, 0f, 0f), new Vector3(0f, 40f, 0f), 0f, 0f, 3f, 2f, true);
        }
    }
}
