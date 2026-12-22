using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Impact/Heartbeat")]
    [AnimPreset("Heartbeat", "Impact", "Kalp atışı: iki vuruş.", Shape = PreviewShape.Icon)]
    public class Heartbeat : ImpactAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.6f, Ease.Linear);
            Configure(new Vector3(0.18f, 0.18f, 0f), new Vector3(0f, 0f, 0f), 0f, 0f, 2f, 0f, true);
        }
    }
}
