using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Fade/Fade Quick")]
    [AnimPreset("Fade Quick", "Fade", "Çok hızlı belirir.", Shape = PreviewShape.Panel)]
    public class FadeQuick : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.15f, Ease.Linear);
            Configure(new Vector3(1f, 1f, 1f), 0f, new Vector3(0f, 0f, 0f), 0f);
        }
    }
}
