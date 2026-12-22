using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Impact/Flicker")]
    [AnimPreset("Flicker", "Impact", "Hızlı titreyerek yanıp söner.", Shape = PreviewShape.Text)]
    public class Flicker : ImpactAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.5f, Ease.Linear);
            Configure(new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), 0f, 0.6f, 6f, 0.5f, false);
        }
    }
}
