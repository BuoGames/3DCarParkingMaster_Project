using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Impact/Shake X")]
    [AnimPreset("Shake X", "Impact", "Yatay sarsıntı.", Shape = PreviewShape.Panel)]
    public class ShakeX : ImpactAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.4f, Ease.Linear);
            Configure(new Vector3(0f, 0f, 0f), new Vector3(30f, 0f, 0f), 0f, 0f, 6f, 1f, false);
        }
    }
}
