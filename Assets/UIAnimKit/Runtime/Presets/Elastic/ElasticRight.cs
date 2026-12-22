using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Elastic/Elastic Right")]
    [AnimPreset("Elastic Right", "Elastic", "Sağdan elastik girer.", Shape = PreviewShape.Panel)]
    public class ElasticRight : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.85f, Ease.OutElastic);
            Configure(new Vector3(1f, 1f, 1f), 1f, new Vector3(46.3f, 0f, 0f), 0f, true);
        }
    }
}
