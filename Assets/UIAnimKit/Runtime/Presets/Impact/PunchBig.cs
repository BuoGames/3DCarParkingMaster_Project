using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Impact/Punch Big")]
    [AnimPreset("Punch Big", "Impact", "Güçlü punch.", Shape = PreviewShape.Button)]
    public class PunchBig : ImpactAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.35f, Ease.Linear);
            Configure(new Vector3(0.4f, 0.4f, 0f), new Vector3(0f, 0f, 0f), 0f, 0f, 0.5f, 0f, false);
        }
    }
}
