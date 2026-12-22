using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Elastic/Elastic Stretch X")]
    [AnimPreset("Elastic Stretch X", "Elastic", "Yatayda elastik açılır.", Shape = PreviewShape.Panel)]
    public class ElasticStretchX : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.7f, Ease.OutElastic);
            Configure(new Vector3(0f, 1f, 1f), 1f, new Vector3(0f, 0f, 0f), 0f);
        }
    }
}
