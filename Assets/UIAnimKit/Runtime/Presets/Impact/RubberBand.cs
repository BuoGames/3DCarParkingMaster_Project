using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Impact/Rubber Band")]
    [AnimPreset("Rubber Band", "Impact", "Lastik gibi gerilip toparlanır.", Shape = PreviewShape.Button)]
    public class RubberBand : ImpactAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.7f, Ease.Linear);
            Configure(new Vector3(0.35f, -0.2f, 0f), new Vector3(0f, 0f, 0f), 0f, 0f, 2.5f, 2.5f, false);
        }
    }
}
