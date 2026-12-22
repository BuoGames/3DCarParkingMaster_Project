using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Event/Event Roll In")]
    [AnimPreset("Event Roll In", "Event", "Dönerek soldan yuvarlanır.", Shape = PreviewShape.Panel)]
    public class EventRollIn : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.6f, Ease.OutCubic);
            Configure(new Vector3(1f, 1f, 1f), 0f, new Vector3(-64.8f, 0f, 0f), -180f, true);
        }
    }
}
