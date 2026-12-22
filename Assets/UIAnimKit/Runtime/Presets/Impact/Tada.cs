using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Impact/Tada")]
    [AnimPreset("Tada", "Impact", "Büyüyüp sallanır (ta-da!).", Shape = PreviewShape.Icon)]
    public class Tada : ImpactAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.8f, Ease.Linear);
            Configure(new Vector3(0.15f, 0.15f, 0f), new Vector3(0f, 0f, 0f), 6f, 0f, 3f, 1.5f, false);
        }
    }
}
