using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Event/Event Slide Down")]
    [AnimPreset("Event Slide Down", "Event", "Yukarıdan aşağı kayar.", Shape = PreviewShape.Panel)]
    public class EventSlideDown : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.45f, Ease.OutCubic);
            Configure(new Vector3(1f, 1f, 1f), 0f, new Vector3(0f, 36.5f, 0f), 0f, true);
        }
    }
}
