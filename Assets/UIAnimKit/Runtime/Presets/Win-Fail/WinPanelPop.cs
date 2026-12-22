using UnityEngine;

namespace UIAnimKit
{
    [AddComponentMenu("UIAnimKit/Win/Fail/Win Panel Pop")]
    [AnimPreset("Win Panel Pop", "Win/Fail", "Zafer paneli büyüyerek zıplar.", Shape = PreviewShape.Panel)]
    public class WinPanelPop : MotionAnim
    {
        protected override void Reset()
        {
            SetDefaults(0.5f, Ease.OutBack);
            Configure(new Vector3(0.3f, 0.3f, 1f), 0f, new Vector3(0f, 0f, 0f), 0f);
        }
    }
}
