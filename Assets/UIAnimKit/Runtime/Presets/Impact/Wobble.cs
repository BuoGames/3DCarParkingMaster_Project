using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Impact/Wobble")]
    [AnimPreset("Wobble", "Impact", "Hızlı yalpalama.", Shape = PreviewShape.Icon)]
    public class Wobble : ImpactAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.6f, Ease.Linear);
            Configure(new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), 10f, 0f, 4f, 2f, false);
        }
    }
}
