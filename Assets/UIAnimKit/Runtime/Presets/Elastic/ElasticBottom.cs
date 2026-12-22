using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Elastic/Elastic Bottom")]
    [AnimPreset("Elastic Bottom", "Elastic", "Alttan elastik çıkar.", Shape = PreviewShape.Panel)]
    public class ElasticBottom : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.85f, Ease.OutElastic);
            Configure(new Vector3(1f, 1f, 1f), 1f, new Vector3(0f, -26f, 0f), 0f, true);
        }
    }
}
