using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Event/Event Zoom Pop")]
    [AnimPreset("Event Zoom Pop", "Event", "Zıplayarak büyür.", Shape = PreviewShape.Panel)]
    public class EventZoomPop : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.4f, Ease.OutBack);
            Configure(new Vector3(0.5f, 0.5f, 1f), 0f, new Vector3(0f, 0f, 0f), 0f);
        }
    }
}
