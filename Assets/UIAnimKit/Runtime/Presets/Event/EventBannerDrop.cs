using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Event/Event Banner Drop")]
    [AnimPreset("Event Banner Drop", "Event", "Banner yukarıdan düşer.", Shape = PreviewShape.Panel)]
    public class EventBannerDrop : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.6f, Ease.OutBounce);
            Configure(new Vector3(1f, 1f, 1f), 1f, new Vector3(0.0f, 20.8f, 0f), 0f, true);
        }
    }
}
