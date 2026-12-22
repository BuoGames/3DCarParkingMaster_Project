using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Event/Event Elastic Left")]
    [AnimPreset("Event Elastic Left", "Event", "Soldan elastik girer.", Shape = PreviewShape.Panel)]
    public class EventElasticLeft : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.85f, Ease.OutElastic);
            Configure(new Vector3(1f, 1f, 1f), 1f, new Vector3(-64.8f, 0f, 0f), 0f, true);
        }
    }
}
