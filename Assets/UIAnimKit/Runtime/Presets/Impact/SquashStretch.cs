using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Impact/Squash Stretch")]
    [AnimPreset("Squash Stretch", "Impact", "Basılıp uzar.", Shape = PreviewShape.Icon)]
    public class SquashStretch : ImpactAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.5f, Ease.Linear);
            Configure(new Vector3(-0.25f, 0.25f, 0f), new Vector3(0f, 0f, 0f), 0f, 0f, 2f, 1.5f, false);
        }
    }
}
