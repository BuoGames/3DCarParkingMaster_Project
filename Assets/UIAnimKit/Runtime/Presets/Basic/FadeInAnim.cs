using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Basic/Fade In")]
    [AnimPreset("Fade In", "Basic", "Yumuşakça belirir.", Shape = PreviewShape.Panel)]
    public class FadeInAnim : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.3f, Ease.OutSine);
            Configure(new Vector3(1f, 1f, 1f), 0f, new Vector3(0f, 0f, 0f), 0f);
        }
    }
}
