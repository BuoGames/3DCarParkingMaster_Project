using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Loop/Idle Jelly")]
    [AnimPreset("Idle Jelly", "Loop", "Sürekli jöle esnemesi.", Shape = PreviewShape.Button)]
    public class IdleJelly : ImpactAnim
    {
        protected override void Reset()
        {
            SetDefaults(1.2f, Ease.Linear);
            SetLoop(LoopType.Restart);
            Configure(new Vector3(0.2f, -0.2f, 0f), new Vector3(0f, 0f, 0f), 0f, 0f, 3f, 2f, false);
        }
    }
}
