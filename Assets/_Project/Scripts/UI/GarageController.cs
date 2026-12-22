using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

namespace AracPark
{
    /// <summary>
    /// Garaj: ortadaki araç önizlemesini gezer, seçer ve satın alır.
    /// Alt şerit kullanıcı kart prefabını çoğaltır, içeriği CarCatalog'tan bağlar.
    /// </summary>
    public class GarageController : MonoBehaviour
    {
        public CarShowcase showcase;
        public TMP_Text coinText;
        public TMP_Text gemText;
        public TMP_Text carNameText;
        public TMP_Text actionLabel;
        public Image actionButtonBg;
        public RectTransform stripContent;
        [Header("Settings panel")]
        [SerializeField] private GameObject settingsPanel;
        public string mainMenuScene = "MainMenu";
        [Tooltip("Şerit için hazırladığın kart prefabı. Icon, fiyat TMP'leri ve buton referanslarını GarageCarCard üzerinde bağla.")]
        [SerializeField] private GarageCarCard cardPrefab;

        static readonly Color CGreen = new Color(0.34f, 0.78f, 0.22f);
        static readonly Color CBlue  = new Color(0.18f, 0.45f, 0.86f);
        static readonly Color CGray  = new Color(0.35f, 0.4f, 0.47f);

        CarCatalog _cat;
        int _view;

        readonly List<GarageCarCard> _cards = new List<GarageCarCard>();

        void Start()
        {
            if (settingsPanel != null)
            {
                settingsPanel.SetActive(false);
                if (settingsPanel.GetComponent<SettingsAudioController>() == null)
                    settingsPanel.AddComponent<SettingsAudioController>();
            }

            _cat = Resources.Load<CarCatalog>("CarCatalog");
            if (_cat == null || _cat.Count == 0) { Debug.LogWarning("Garage: CarCatalog boş."); return; }
            BuildStrip();
            RefreshCurrency();
            ViewCar(Mathf.Clamp(GarageProgress.Selected, 0, _cat.Count - 1));
        }

        public void RefreshCurrency()
        {
            if (coinText) coinText.text = GoldBank.Gold.ToString("N0");
            if (gemText) gemText.text = GemBank.Gems.ToString();
        }

        // ---------- gezinme ----------
        public void OnPrev() => ViewCar(_view - 1);
        public void OnNext() => ViewCar(_view + 1);
        public void OnBack()
        {
            if (Application.CanStreamedLevelBeLoaded(mainMenuScene)) SceneManager.LoadScene(mainMenuScene);
        }

        public void OnSettings()
        {
            if (settingsPanel != null) settingsPanel.SetActive(true);
        }

        public void OnSettingsClose()
        {
            if (settingsPanel != null) settingsPanel.SetActive(false);
        }

        void ViewCar(int i)
        {
            if (_cat.Count == 0) return;
            _view = (i % _cat.Count + _cat.Count) % _cat.Count; // sarmalı
            var e = _cat.Get(_view);
            if (showcase) showcase.SetCar(e.prefab);
            if (carNameText) carNameText.text = e.displayName;
            UpdateAction();
            UpdateStrip();
        }

        void UpdateAction()
        {
            var e = _cat.Get(_view);
            bool unlocked = GarageProgress.IsUnlocked(_cat, _view);
            bool selected = GarageProgress.Selected == _view;
            if (actionLabel == null) return;
            if (selected) { actionLabel.text = "SELECTED"; if (actionButtonBg) actionButtonBg.color = CGray; }
            else if (unlocked) { actionLabel.text = "SELECT"; if (actionButtonBg) actionButtonBg.color = CGreen; }
            else { actionLabel.text = e.goldPrice.ToString("N0"); if (actionButtonBg) actionButtonBg.color = CBlue; }
        }

        public void OnAction()
        {
            bool unlocked = GarageProgress.IsUnlocked(_cat, _view);
            if (GarageProgress.Selected == _view) return;
            if (unlocked) Select(_view);
            else TryBuy(_view, false);
        }

        void Select(int i)
        {
            if (GameAudio.Instance != null) GameAudio.Instance.PlaySelect();
            GarageProgress.Selected = i;
            UpdateAction();
            UpdateStrip();
        }

        void TryBuy(int i, bool useGems)
        {
            var e = _cat.Get(i);
            if (e == null || GarageProgress.IsUnlocked(_cat, i)) return;
            int price = useGems ? e.gemPrice : e.goldPrice;
            if (price <= 0)
            {
                Debug.Log(useGems ? "Garage: no Gem price is set for this vehicle." : "Garage: no Gold price is set for this vehicle.");
                return;
            }
            bool purchased = useGems ? GemBank.Spend(price) : GoldBank.Spend(price);
            if (!purchased)
            {
                Debug.Log(useGems ? "Garage: not enough Gems." : "Garage: not enough Gold.");
                return;
            }
            GarageProgress.Unlock(e);
            RefreshCurrency();
            if (_view != i) ViewCar(i);
            Select(i);
        }

        // ---------- alt şerit ----------
        void BuildStrip()
        {
            if (stripContent == null) return;
            for (int i = stripContent.childCount - 1; i >= 0; i--) Destroy(stripContent.GetChild(i).gameObject);
            _cards.Clear();

            if (cardPrefab == null)
            {
                Debug.LogError("Garage: assign a GarageCarCard prefab to GarageController.");
                return;
            }

            for (int i = 0; i < _cat.Count; i++)
            {
                int idx = i;
                var e = _cat.Get(i);
                var card = Instantiate(cardPrefab, stripContent, false);
                card.name = "Card_" + e.id;
                card.Bind(e, idx, ViewCar, i => TryBuy(i, false), i => TryBuy(i, true));
                _cards.Add(card);
            }
            UpdateStrip();
        }

        void UpdateStrip()
        {
            for (int index = 0; index < _cards.Count; index++)
            {
                var card = _cards[index];
                if (card == null) continue;
                bool unlocked = GarageProgress.IsUnlocked(_cat, index);
                bool equipped = GarageProgress.Selected == index;
                card.SetState(unlocked, index == _view, equipped);
            }
        }
    }
}
