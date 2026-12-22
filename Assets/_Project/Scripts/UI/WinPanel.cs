using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace AracPark
{
    /// <summary>
    /// Win (bölüm tamamlandı) paneli mantığı. Paneli sen (UIAnimKit ile) kurarsın; bu component'i
    /// panelin köküne ekleyip referansları ve buton onClick'lerini Inspector'dan bağlarsın.
    ///   • "Level X Complete" yazısı
    ///   • Kazanılan Gold
    ///   • Park SÜRESİNE göre 1-3 yıldız (en iyi skor PlayerPrefs'e kaydedilir)
    ///   • Watch Ad (Gold'u 2 katına çıkarır) / Continue (sonraki level) / Restart (yeniden)
    /// Panel, GameManager.Win() ile aktif olunca OnEnable'da kendini doldurur.
    /// GameManager'ın "Win Panel" alanına BU paneli ata ki açılabilsin.
    /// </summary>
    public class WinPanel : MonoBehaviour
    {
        [Header("Yazılar")]
        [Tooltip("Başlık. {0} level numarasıyla değişir.")]
        public string levelTextFormat = "LEVEL {0} COMPLETE!";
        public TMP_Text levelCompleteText;
        [Tooltip("Kazanılan gold yazısı (örn. +50).")]
        public TMP_Text goldText;
        public TMP_Text starsText;

        [Header("Yıldızlar")]
        [Tooltip("Soldan sağa 3 yıldız Image'i (panelindeki yıldızları buraya ata).")]
        public Image[] starImages = new Image[3];
        [Tooltip("Dolu yıldız sprite'ı (opsiyonel). Boş bırakılırsa renk tint'i kullanılır.")]
        public Sprite filledStar;
        [Tooltip("Boş yıldız sprite'ı (opsiyonel).")]
        public Sprite emptyStar;
        [Tooltip("Sprite atanmadıysa: kazanılan yıldız rengi.")]
        public Color filledTint = new Color(1f, 0.82f, 0.25f, 1f);
        [Tooltip("Sprite atanmadıysa: boş yıldız rengi.")]
        public Color emptyTint = new Color(1f, 1f, 1f, 0.22f);

        [Header("Watch Ad")]
        [Tooltip("Reklam izleyince gizlenecek buton objesi (tekrar tıklanmasın diye).")]
        public GameObject watchAdButton;

        private int _baseReward;   // bu bölümde kazanılan temel gold
        private bool _adClaimed;

        private void OnEnable()
        {
            // Level no: tamamlanan bölüm (GameManager.Win zaten "level"i artırdığı için
            // PlayerPrefs değil GameSession'dan okunur).
            int levelNum = GameSession.Instance != null
                ? GameSession.Instance.CurrentLevelNumber
                : Mathf.Max(1, PlayerPrefs.GetInt("level", 1));

            if (levelCompleteText) levelCompleteText.text = string.Format(levelTextFormat, levelNum);

            // Gold (Win() içinde zaten banka'ya eklendi; burada gösteriyoruz)
            _baseReward = GameManager.Instance != null ? GameManager.Instance.GoldReward : 0;
            if (goldText) goldText.text = "+" + _baseReward;

            // Yıldızlar — level'daki süre ve çarpışma hedeflerine göre.
            int stars = GameManager.Instance != null ? GameManager.Instance.StarsEarned : 1;
            ShowStars(stars);
            int medals = GameManager.Instance != null ? GameManager.Instance.MedalsEarned : 0;
            if (starsText) starsText.text = new string('★', stars) + new string('☆', 3 - stars) + "   •   +" + medals + " Madalya";
            else if (goldText) goldText.text = "+" + _baseReward + " Gold   •   +" + medals + " Madalya";
            SaveBestStars(levelNum, stars);

            // Watch Ad'i sıfırla
            _adClaimed = false;
            if (watchAdButton) watchAdButton.SetActive(true);
        }

        private void ShowStars(int stars)
        {
            if (starImages == null) return;
            for (int i = 0; i < starImages.Length; i++)
            {
                var img = starImages[i];
                if (img == null) continue;
                bool earned = i < stars;
                if (filledStar != null && emptyStar != null)
                {
                    img.sprite = earned ? filledStar : emptyStar;
                    img.color = Color.white;
                }
                else
                {
                    img.color = earned ? filledTint : emptyTint;
                }
            }
        }

        private static void SaveBestStars(int levelNum, int stars)
        {
            string key = "stars_level_" + levelNum;
            int best = PlayerPrefs.GetInt(key, 0);
            if (stars > best) { PlayerPrefs.SetInt(key, stars); PlayerPrefs.Save(); }
        }

        // ---- Butonlara bağla (Inspector > OnClick) ----

        /// <summary>Continue: sonraki bölüme geç.</summary>
        public void OnContinue()
        {
            if (GameManager.Instance != null) GameManager.Instance.NextLevel();
        }

        /// <summary>Restart: bu bölümü baştan oyna.</summary>
        public void OnRestart()
        {
            if (GameManager.Instance != null) GameManager.Instance.Restart();
        }

        /// <summary>
        /// Watch Ad: Gold'u 2 katına çıkarır. Şimdilik ödülü direkt verir (test);
        /// gerçek ödüllü reklam bağlanınca, ödülü reklam TAMAMLANINCA vermek için
        /// GrantDoubleGold()'u reklamın "onRewarded" callback'inden çağır.
        /// </summary>
        public void OnWatchAd()
        {
            var ads = AdMobMediationManager.Instance;
            if (ads == null) return;
            if (!ads.ShowRewarded(GrantDoubleGold, "double_gold")) Debug.LogWarning("WinPanel: rewarded ad is not ready yet.");
        }

        /// <summary>İkinci kez gold ekler (toplam 2x) ve butonu gizler.</summary>
        public void GrantDoubleGold()
        {
            if (_adClaimed) return;
            _adClaimed = true;
            GoldBank.Add(_baseReward);                     // ikinci kez = toplam 2x
            if (goldText) goldText.text = "+" + (_baseReward * 2);
            if (watchAdButton) watchAdButton.SetActive(false);
            if (GameHud.Instance != null) GameHud.Instance.RefreshCurrencies();
        }
    }
}
