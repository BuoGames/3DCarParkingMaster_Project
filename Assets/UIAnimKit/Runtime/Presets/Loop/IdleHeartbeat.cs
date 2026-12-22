using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Loop/Idle Heartbeat")]
    [AnimPreset("Idle Heartbeat", "Loop", "Sürekli kalp atışı.", Shape = PreviewShape.Icon)]
    public class IdleHeartbeat : ImpactAnim
    {
        protected override void Reset()
        {
            SetDefaults(1.1f, Ease.Linear);
            SetLoop(LoopType.Restart);
            Configure(new Vector3(0.18f, 0.18f, 0f), new Vector3(0f, 0f, 0f), 0f, 0f, 2f, 0f, true);
        }
    }
}
