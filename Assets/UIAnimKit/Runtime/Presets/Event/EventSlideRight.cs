using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Event/Event Slide Right")]
    [AnimPreset("Event Slide Right", "Event", "Sağdan hızla girer.", Shape = PreviewShape.Panel)]
    public class EventSlideRight : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.45f, Ease.OutCubic);
            Configure(new Vector3(1f, 1f, 1f), 0f, new Vector3(64.8f, 0.0f, 0f), 0f, true);
        }
    }
}
