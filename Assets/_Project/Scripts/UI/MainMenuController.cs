using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

namespace AracPark
{
    /// <summary>
    /// Ana menü mantığı: coin/gem/level/XP gösterimi ve buton aksiyonları.
    /// Referanslar MainMenuSetup tarafından otomatik bağlanır.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Header("Metinler")]
        public TMP_Text coinText;
        public TMP_Text gemText;
        public TMP_Text levelBadgeText;
        public TMP_Text playLevelText;
        public TMP_Text nameText;
        public Image xpBar;

        [Header("Main menu panels (edit their contents in the scene)")]
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject dailyRewardsPanel;
        [SerializeField] private GameObject missionsPanel;
        [SerializeField] private GameObject eventsPanel;
        [SerializeField] private GameObject shopPanel;
        [SerializeField] private GameObject luckySpinPanel;
        [SerializeField] private GameObject leaderboardPanel;
        [SerializeField] private GameObject trophiesPanel;
        [SerializeField] private GameObject carsPanel;
        [SerializeField] private GameObject starsPanel;
        [SerializeField] private GameObject[] menuPanels;

        [Header("Oyun")]
        [Tooltip("PLAY'e basınca yüklenecek sahne (Build Settings'te olmalı).")]
        public string gameSceneName = "Game";

        private void OnEnable()
        {
            // Start UMP before the player enters a level so consent and the
            // Settings privacy entry point are ready from the main menu.
            AdMobMediationManager.EnsureInstance();
            if (settingsPanel != null && settingsPanel.GetComponent<SettingsAudioController>() == null)
                settingsPanel.AddComponent<SettingsAudioController>();
            if (shopPanel != null && shopPanel.GetComponent<IapShopController>() == null)
                shopPanel.AddComponent<IapShopController>();
            Refresh();
        }

        public void Refresh()
        {
            if (coinText) coinText.text = GoldBank.Gold.ToString("N0");
            if (gemText) gemText.text = GemBank.Gems.ToString();
            int lvl = Mathf.Max(1, PlayerPrefs.GetInt("level", 1));
            if (levelBadgeText) levelBadgeText.text = lvl.ToString();
            if (playLevelText) playLevelText.text = "Level " + lvl;
            if (nameText) nameText.text = PlayerPrefs.GetString("playerName", "Player");
            if (xpBar) xpBar.fillAmount = Mathf.Clamp01(PlayerPrefs.GetFloat("xp", 0.45f));
        }

        public void OnPlay()
        {
            if (string.IsNullOrEmpty(gameSceneName)) { Debug.LogWarning("MainMenu: gameSceneName boş."); return; }
            if (Application.CanStreamedLevelBeLoaded(gameSceneName)) SceneManager.LoadScene(gameSceneName);
            else Debug.LogWarning("MainMenu: '" + gameSceneName + "' sahnesi Build Settings'te yok.");
        }

        public void OnShop() => OpenPanel(shopPanel);
        public void OnGarage() { if (Application.CanStreamedLevelBeLoaded("Garage")) SceneManager.LoadScene("Garage"); else Soon("Garage"); }
        public void OnSettings() => OpenPanel(settingsPanel);
        public void OnDailyReward()
        {
            if (dailyRewardsPanel != null && dailyRewardsPanel.GetComponent<DailyRewardController>() == null)
                dailyRewardsPanel.AddComponent<DailyRewardController>();
            OpenPanel(dailyRewardsPanel);
        }
        public void OnMissions() => OpenPanel(missionsPanel);
        public void OnEvents() => OpenPanel(eventsPanel);
        public void OnLuckySpin() => OpenPanel(luckySpinPanel);
        public void OnLeaderboard() => OpenPanel(leaderboardPanel);
        public void OnTrophies() => OpenPanel(trophiesPanel);
        public void OnCars() => OpenPanel(carsPanel);
        public void OnStars() => OpenPanel(starsPanel);
        public void OnAddCoins() => OpenPanel(shopPanel);
        public void OnAddGems() => OpenPanel(shopPanel);

        public void ClosePanels()
        {
            if (menuPanels == null) return;
            foreach (var panel in menuPanels)
                if (panel != null) panel.SetActive(false);
        }

        private void OpenPanel(GameObject target)
        {
            if (target == null)
            {
                Debug.LogWarning("MainMenu: panel is not assigned. Run Araç Park > Main Menu Panellerini Kur.");
                return;
            }

            ClosePanels();
            target.SetActive(true);
        }

        private static void Soon(string what) => Debug.Log("MainMenu: " + what + " (yakında)");
    }
}
