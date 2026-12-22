using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Rotate/Swing In")]
    [AnimPreset("Swing In", "Rotate", "Sallanarak yerine oturur.", Shape = PreviewShape.Panel)]
    public class SwingIn : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.7f, Ease.OutElastic);
            Configure(new Vector3(1f, 1f, 1f), 0f, new Vector3(0f, 0f, 0f), 25f);
        }
    }
}
