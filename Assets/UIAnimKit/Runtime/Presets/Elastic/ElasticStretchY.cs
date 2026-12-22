using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Elastic/Elastic Stretch Y")]
    [AnimPreset("Elastic Stretch Y", "Elastic", "Dikeyde elastik açılır.", Shape = PreviewShape.Panel)]
    public class ElasticStretchY : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.7f, Ease.OutElastic);
            Configure(new Vector3(1f, 0f, 1f), 1f, new Vector3(0f, 0f, 0f), 0f);
        }
    }
}
