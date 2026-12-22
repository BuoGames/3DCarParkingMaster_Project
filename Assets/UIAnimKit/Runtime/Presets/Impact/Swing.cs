using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Impact/Swing")]
    [AnimPreset("Swing", "Impact", "Sönümlü sallanma.", Shape = PreviewShape.Icon)]
    public class Swing : ImpactAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.8f, Ease.Linear);
            Configure(new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), 20f, 0f, 2f, 2f, false);
        }
    }
}
