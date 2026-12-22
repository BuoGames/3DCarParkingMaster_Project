using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

namespace AracPark
{
    /// <summary>
    /// Game sahnesi üst HUD'u: hız (mph), süre (geri sayım), level no, Gold/Gem,
    /// Pause ve Settings. Değerleri canlı günceller; süre 0'a inince GameManager.Fail().
    /// Referanslar GameHudSetup tarafından otomatik bağlanır. Gold/Gem ikon sprite'larını
    /// Inspector'dan sen atarsın (CoinIcon / GemIcon Image'leri).
    /// </summary>
    public class GameHud : MonoBehaviour
    {
        [Header("Göstergeler")]
        public TMP_Text speedText;
        public TMP_Text timerText;
        public TMP_Text levelText;
        public TMP_Text coinText;
        public TMP_Text gemText;
        [Header("Fuel UI (assign in Inspector)")]
        [Tooltip("Optional numeric fuel countdown TMP.")]
        public TMP_Text fuelText;
        [Tooltip("Assign the TMP that should show LOW FUEL / OUT OF FUEL warnings.")]
        public TMP_Text fuelWarningText;
        [Tooltip("Assign the warning icon Image shown beside the fuel warning.")]
        public Image fuelWarningIcon;
        [Tooltip("Optional scene-authored button for a rewarded fuel refill.")]
        public Button fuelAdButton;
        public TMP_Text fuelAdButtonText;

        [Header("İkonlar (sprite'ları sen ata)")]
        public Image coinIcon;
        public Image gemIcon;

        [Header("Paneller")]
        public GameObject pausePanel;
        public GameObject settingsPanel;

        [Header("Hız göstergesi (görsel — fiziği etkilemez)")]
        [Tooltip("Araç fiziksel maksimumdayken gösterilecek hız. Araç aynı hızda gider, sadece rakam değişir.")]
        public float displayMaxSpeed = 90f;
        [Tooltip("Hız birimi etiketi (km/h, mph...).")]
        public string speedUnit = "km/h";

        public static GameHud Instance { get; private set; }

        private float _timeLeft;
        private bool _hasTime;
        private bool _timerInit;
        private bool _firedFail;

        private void Awake() { Instance = this; }
        private void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>Revive: kalan süreye ekle ve sayacı yeniden başlat.</summary>
        public void AddTime(float seconds)
        {
            if (seconds <= 0f || !_hasTime) return;
            _timeLeft += seconds;
            _firedFail = false;
            if (timerText) { timerText.gameObject.SetActive(true); timerText.text = FormatTime(_timeLeft); }
        }

        public void ResetForNewRun()
        {
            _timerInit = false;
            _hasTime = false;
            _timeLeft = 0f;
            _firedFail = false;
            if (timerText) timerText.gameObject.SetActive(false);
        }

        private void Start()
        {
            if (pausePanel) pausePanel.SetActive(false);
            if (settingsPanel)
            {
                settingsPanel.SetActive(false);
                if (settingsPanel.GetComponent<SettingsAudioController>() == null)
                    settingsPanel.AddComponent<SettingsAudioController>();
            }
            // Bu paneller açıkken oyun durur (nereden açılırsa açılsın)
            PauseWhileOpen.Attach(pausePanel);
            PauseWhileOpen.Attach(settingsPanel);
            var shop = FindFirstObjectByType<IapShopController>(FindObjectsInactive.Include);
            if (shop != null) PauseWhileOpen.Attach(shop.gameObject);

            if (timerText) timerText.gameObject.SetActive(false); // init olunca açılır
            if (levelText) levelText.text = "Level " + PlayerPrefs.GetInt("level", 1);
            RefreshCurrencies();
        }

        public void SetFuelStatus(bool enabledForLevel, float secondsLeft, float warningSeconds, bool refueling, float refuelSeconds, bool justFilled)
        {
            if (fuelText) fuelText.gameObject.SetActive(enabledForLevel);
            bool showWarning = enabledForLevel && (secondsLeft <= 0f || secondsLeft <= warningSeconds || refueling || justFilled);
            if (fuelWarningText) fuelWarningText.gameObject.SetActive(showWarning);
            if (fuelWarningIcon) fuelWarningIcon.gameObject.SetActive(showWarning);
            if (fuelAdButton)
            {
                bool showRefill = enabledForLevel && secondsLeft <= warningSeconds;
                fuelAdButton.gameObject.SetActive(showRefill);
                // Keep the control clickable while an ad is loading; Unity Button dims disabled controls.
                fuelAdButton.interactable = showRefill;
            }
            if (fuelAdButtonText && enabledForLevel)
            {
                bool adReady = AdMobMediationManager.Instance != null && AdMobMediationManager.Instance.RewardedReady;
                fuelAdButtonText.text = !adReady ? "AD LOADING..." : secondsLeft <= 0f ? "WATCH AD — REFUEL" : "WATCH AD — FUEL UP";
            }
            if (!enabledForLevel) return;
            if (fuelText) fuelText.text = "FUEL  " + FormatTime(secondsLeft);
            if (fuelWarningText)
            {
                if (refueling) fuelWarningText.text = "REFUELING  " + Mathf.CeilToInt(refuelSeconds) + "s";
                else if (justFilled) fuelWarningText.text = "FUEL FULL";
                else if (secondsLeft <= 0f) fuelWarningText.text = "OUT OF FUEL — DRIVE TO STATION";
                else fuelWarningText.text = "LOW FUEL";
                fuelWarningText.color = secondsLeft <= 0f && !justFilled ? new Color(1f, 0.35f, 0.25f) : new Color(1f, 0.78f, 0.2f);
            }
        }

        public void OnWatchAdForFuel()
        {
            var session = GameSession.Instance;
            var fuel = session != null ? session.GetComponent<FuelSystem>() : null;
            var ads = AdMobMediationManager.Instance;
            if (fuel == null || ads == null) return;
            if (!ads.ShowRewarded(fuel.FillForRewardedAd, "refuel")) Debug.LogWarning("GameHud: rewarded fuel ad is not ready yet.");
        }

        private void Update()
        {
            // GameSession/GameBootstrap Start sırası garanti değil -> gecikmeli init
            if (!_timerInit && GameSession.Instance != null)
            {
                _timerInit = true;
                _hasTime = GameSession.Instance.HasTimeLimit;
                _timeLeft = _hasTime ? GameSession.Instance.TimeLimit : 0f;
                if (timerText) timerText.gameObject.SetActive(_hasTime);
                if (levelText) levelText.text = "Level " + GameSession.Instance.CurrentLevelNumber;
            }

            // Hız
            if (speedText)
            {
                var ct = CameraTarget.Active;
                var car = ct != null ? ct.GetComponent<CarController>() : null;
                float ratio = (car != null && car.MaxSpeedKmh > 0.01f) ? Mathf.Abs(car.SpeedKmh) / car.MaxSpeedKmh : 0f;
                float shown = Mathf.Clamp01(ratio) * displayMaxSpeed;
                speedText.text = Mathf.RoundToInt(shown) + " " + speedUnit;
            }

            // Süre (geri sayım) — sadece oynarken ve süre limiti varsa
            bool playing = GameManager.Instance == null || GameManager.Instance.State == GameState.Playing;
            if (_hasTime && playing)
            {
                _timeLeft -= Time.deltaTime;   // paused iken timeScale=0 -> deltaTime=0, durur
                if (_timeLeft <= 0f)
                {
                    _timeLeft = 0f;
                    if (!_firedFail && GameManager.Instance != null)
                    {
                        _firedFail = true;
                        GameManager.Instance.Fail(FailReason.TimeUp);
                    }
                }
                if (timerText) timerText.text = FormatTime(_timeLeft);
            }
        }

        public void RefreshCurrencies()
        {
            if (coinText) coinText.text = GoldBank.Gold.ToString("N0");
            if (gemText) gemText.text = GemBank.Gems.ToString();
        }

        private static string FormatTime(float t)
        {
            int s = Mathf.CeilToInt(Mathf.Max(0f, t));
            return (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
        }

        // ---- Pause / Settings (butonlara bağlanır) ----
        public void OnPause()
        {
            if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing) return;
            Time.timeScale = 0f;
            if (pausePanel) pausePanel.SetActive(true);
        }

        public void OnResume()
        {
            if (settingsPanel) settingsPanel.SetActive(false);
            if (pausePanel) pausePanel.SetActive(false);
            Time.timeScale = 1f;
        }

        public void OnRestart()
        {
            if (settingsPanel) settingsPanel.SetActive(false);
            if (pausePanel) pausePanel.SetActive(false);
            Time.timeScale = 1f;
            if (GameManager.Instance != null) GameManager.Instance.Restart();
        }

        public void OnMainMenu()
        {
            Time.timeScale = 1f;
            if (Application.CanStreamedLevelBeLoaded("MainMenu")) SceneManager.LoadScene("MainMenu");
        }

        public void OnSettings()   { if (settingsPanel) settingsPanel.SetActive(true); }
        public void OnSettingsClose() { if (settingsPanel) settingsPanel.SetActive(false); }
    }
}
