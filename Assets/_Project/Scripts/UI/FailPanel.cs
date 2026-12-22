using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

namespace AracPark
{
    /// <summary>
    /// Fail (bölüm başarısız) paneli mantığı. Paneli sen (UIAnimKit ile) kurarsın; bu component'i
    /// panelin köküne ekleyip referansları ve buton onClick'lerini Inspector'dan bağlarsın.
    ///   • "Level X Failed" yazısı + sebep (SÜRE DOLDU! / ÇARPTIN!)
    ///   • Restart / Main Menu / Watch Ad (başarısız level'ı tamamlar)
    /// Panel GameManager.Fail() ile aktif olunca OnEnable'da kendini doldurur.
    /// GameManager'ın "Fail Panel" alanına BU paneli ata ki açılabilsin.
    /// </summary>
    public class FailPanel : MonoBehaviour
    {
        [Header("Yazılar")]
        [Tooltip("Başlık. {0} level numarasıyla değişir.")]
        public string levelTextFormat = "LEVEL {0} FAILED";
        public TMP_Text levelFailedText;
        [Tooltip("Sebep yazısı (opsiyonel).")]
        public TMP_Text reasonText;
        [Tooltip("Çarpınca gösterilecek sebep.")]
        public string crashText = "ÇARPTIN!";
        [Tooltip("Süre dolunca gösterilecek sebep.")]
        public string timeUpText = "SÜRE DOLDU!";
        [Tooltip("Yakıt tamamen bitince gösterilecek sebep.")]
        public string outOfFuelText = "OUT OF FUEL";

        [Header("Watch Ad (devam)")]
        [Tooltip("Başarısız level'ı ödüllü reklamla tamamlayan buton.")]
        public GameObject watchAdButton;

        private void OnEnable()
        {
            int levelNum = GameSession.Instance != null
                ? GameSession.Instance.CurrentLevelNumber
                : Mathf.Max(1, PlayerPrefs.GetInt("level", 1));

            if (levelFailedText) levelFailedText.text = string.Format(levelTextFormat, levelNum);

            if (reasonText)
            {
                var r = GameManager.Instance != null ? GameManager.Instance.LastFailReason : FailReason.Unknown;
                reasonText.text = r == FailReason.Crash ? crashText
                                : r == FailReason.TimeUp ? timeUpText
                                : r == FailReason.OutOfFuel ? outOfFuelText
                                : "";
            }

            // Devam hakkı bu bölümde zaten kullanıldıysa Watch Ad'i gizle
            bool used = GameManager.Instance != null && GameManager.Instance.RewardPassUsed;
            if (watchAdButton) watchAdButton.SetActive(!used);
        }

        // ---- Butonlara bağla (Inspector > OnClick) ----

        /// <summary>Restart: bu bölümü baştan oyna.</summary>
        public void OnRestart()
        {
            if (GameManager.Instance != null) GameManager.Instance.Restart();
        }

        /// <summary>Main Menu: ana menüye dön.</summary>
        public void OnMainMenu()
        {
            Time.timeScale = 1f;
            if (Application.CanStreamedLevelBeLoaded("MainMenu")) SceneManager.LoadScene("MainMenu");
        }

        /// <summary>
        /// Watch Ad: reklam tamamlanınca bu level'ı tamamlar.
        /// </summary>
        public void OnWatchAd()
        {
            var ads = AdMobMediationManager.Instance;
            if (ads == null || GameManager.Instance == null) return;
            if (!ads.ShowRewarded(() => GameManager.Instance.PassFailedLevelWithReward(), "skip_level")) Debug.LogWarning("FailPanel: rewarded ad is not ready yet.");
        }

    }
}
