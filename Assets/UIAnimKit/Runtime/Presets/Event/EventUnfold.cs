using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Event/Event Unfold")]
    [AnimPreset("Event Unfold", "Event", "Yatayda açılır.", Shape = PreviewShape.Panel)]
    public class EventUnfold : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.4f, Ease.OutBack);
            Configure(new Vector3(0f, 1f, 1f), 1f, new Vector3(0f, 0f, 0f), 0f);
        }
    }
}
