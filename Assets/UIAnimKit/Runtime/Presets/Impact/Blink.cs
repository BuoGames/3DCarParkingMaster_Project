using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Impact/Blink")]
    [AnimPreset("Blink", "Impact", "Üç kez yanıp söner.", Shape = PreviewShape.Text)]
    public class Blink : ImpactAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.6f, Ease.Linear);
            Configure(new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), 0f, 1f, 3f, 0f, false);
        }
    }
}
