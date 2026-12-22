using UnityEngine;
using TMPro;

namespace AracPark
{
    /// <summary>Win paneli açılınca kazanılan ve toplam Gold'u yazar.</summary>
    public class WinPanelInfo : MonoBehaviour
    {
        [SerializeField] private TMP_Text goldText;

        private void OnEnable()
        {
            if (goldText == null) return;
            int reward = GameManager.Instance != null ? GameManager.Instance.GoldReward : 0;
            goldText.text = "+" + reward + "  Gold   (Toplam: " + GoldBank.Gold + ")";
        }

        public void SetText(TMP_Text t) => goldText = t;
    }
}
