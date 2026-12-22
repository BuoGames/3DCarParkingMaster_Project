using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Elastic/Elastic Pop")]
    [AnimPreset("Elastic Pop", "Elastic", "Elastik büyür.", Shape = PreviewShape.Panel)]
    public class ElasticPop : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.8f, Ease.OutElastic);
            Configure(new Vector3(0.3f, 0.3f, 1f), 1f, new Vector3(0f, 0f, 0f), 0f);
        }
    }
}
