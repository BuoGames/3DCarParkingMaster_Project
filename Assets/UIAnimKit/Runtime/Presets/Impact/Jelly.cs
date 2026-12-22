using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Impact/Jelly")]
    [AnimPreset("Jelly", "Impact", "Jöle gibi esner.", Shape = PreviewShape.Button)]
    public class Jelly : ImpactAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.6f, Ease.Linear);
            Configure(new Vector3(0.3f, -0.3f, 0f), new Vector3(0f, 0f, 0f), 0f, 0f, 3f, 2f, false);
        }
    }
}
