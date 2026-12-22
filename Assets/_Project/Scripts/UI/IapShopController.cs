using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.UI;

namespace AracPark
{
    /// <summary>Connects the designer-authored ShopPanel UI to Unity IAP.</summary>
    public sealed class IapShopController : MonoBehaviour
    {
        public enum Category { Gold, Gems, NoAds }

        [Serializable]
        public sealed class Offer
        {
            public string productId;
            public Category category;
            [Min(0)] public int amount;
            public string title;
            [Tooltip("Optional parent object for the whole manually placed card. Used when switching tabs.")]
            public GameObject cardRoot;
            [Tooltip("TMP label in this manually placed card.")]
            public TMP_Text titleText;
            [Tooltip("BUY button in this manually placed card.")]
            public Button buyButton;
            [Tooltip("Optional TMP label for the localized store price. If empty, a TMP child of BUY Button is used.")]
            public TMP_Text priceText;
        }

        [Header("Products")]
        [SerializeField] private Offer[] offers =
        {
            new Offer { productId = "gold_500", category = Category.Gold, amount = 500, title = "500 Gold" },
            new Offer { productId = "gold_1500", category = Category.Gold, amount = 1500, title = "1,500 Gold" },
            new Offer { productId = "gold_2500", category = Category.Gold, amount = 2500, title = "2,500 Gold" },
            new Offer { productId = "gold_5000", category = Category.Gold, amount = 5000, title = "5,000 Gold" },
            new Offer { productId = "gems_100", category = Category.Gems, amount = 100, title = "100 Gems" },
            new Offer { productId = "gems_250", category = Category.Gems, amount = 250, title = "250 Gems" },
            new Offer { productId = "gems_750", category = Category.Gems, amount = 750, title = "750 Gems" },
            new Offer { productId = "gems_2000", category = Category.Gems, amount = 2000, title = "2,000 Gems" },
            new Offer { productId = "no_ads", category = Category.NoAds, amount = 0, title = "No Ads" }
        };

        [Header("Scene UI references")]
        [SerializeField] private Button goldTabButton;
        [SerializeField] private Button gemsTabButton;
        [SerializeField] private Button noAdsTabButton;
        [Header("Category scroll roots")]
        [SerializeField] private GameObject goldScrollRoot;
        [SerializeField] private GameObject gemsScrollRoot;
        [SerializeField] private GameObject noAdsScrollRoot;
        [SerializeField] private TMP_Text statusText;

        private StoreController store;
        private bool connecting;
        private bool productsFetched;
        private Category currentCategory;
        private readonly Dictionary<string, Product> products = new Dictionary<string, Product>();

        private void Awake()
        {
            if (goldTabButton != null) goldTabButton.onClick.AddListener(ShowGold);
            if (gemsTabButton != null) gemsTabButton.onClick.AddListener(ShowGems);
            if (noAdsTabButton != null) noAdsTabButton.onClick.AddListener(ShowNoAds);

            BindOfferControls();
            ShowCategory(Category.Gold);
        }

        private void OnDestroy()
        {
            if (goldTabButton != null) goldTabButton.onClick.RemoveListener(ShowGold);
            if (gemsTabButton != null) gemsTabButton.onClick.RemoveListener(ShowGems);
            if (noAdsTabButton != null) noAdsTabButton.onClick.RemoveListener(ShowNoAds);
        }

        private void OnEnable() => ConnectStore();
        public void ClosePanels() => gameObject.SetActive(false);
        public void ShowGold() => ShowCategory(Category.Gold);
        public void ShowGems() => ShowCategory(Category.Gems);
        public void ShowNoAds() => ShowCategory(Category.NoAds);

        private async void ConnectStore()
        {
            if (connecting || store != null) return;
            connecting = true;
            SetStatus("Connecting to store...");
            try
            {
                store = UnityIAPServices.StoreController();
                store.OnProductsFetched += OnProductsFetched;
                store.OnProductsFetchFailed += OnProductsFetchFailed;
                store.OnPurchasePending += OnPurchasePending;
                store.OnPurchaseFailed += OnPurchaseFailed;
                store.OnStoreDisconnected += OnStoreDisconnected;
                await store.Connect();
                var definitions = offers.Where(o => o != null && !string.IsNullOrWhiteSpace(o.productId))
                    .Select(o => new ProductDefinition(o.productId, o.category == Category.NoAds ? ProductType.NonConsumable : ProductType.Consumable))
                    .ToList();
                store.FetchProducts(definitions);
            }
            catch (Exception e)
            {
                SetStatus("Store unavailable. Please try again later.");
                Debug.LogWarning("IAP shop connection failed: " + e.Message);
            }
            finally { connecting = false; }
        }

        private void OnProductsFetched(List<Product> fetched)
        {
            products.Clear();
            foreach (var product in fetched) if (product != null) products[product.definition.id] = product;
            productsFetched = true;
            foreach (var offer in offers)
                if (offer != null && offer.category == Category.NoAds && products.TryGetValue(offer.productId, out var owned) && owned.hasReceipt)
                    NoAdsEntitlement.Enable();
            RefreshOfferLabels();
            SetStatus(NoAdsEntitlement.Enabled ? "No Ads is already active." : string.Empty);
            store.FetchPurchases();
        }

        private void OnProductsFetchFailed(ProductFetchFailed failure)
        {
            SetStatus("Could not load store prices.");
            Debug.LogWarning("IAP product fetch failed: " + failure.FailureReason);
        }

        private void OnStoreDisconnected(StoreConnectionFailureDescription reason)
        {
            SetStatus("Store disconnected. Please try again.");
            Debug.LogWarning("IAP store disconnected: " + reason.message);
        }

        private void OnPurchasePending(PendingOrder order)
        {
            foreach (var item in order.CartOrdered.Items())
            {
                var offer = offers.FirstOrDefault(o => o != null && o.productId == item.Product.definition.id);
                if (offer == null) continue;
                if (offer.category == Category.Gold) GoldBank.Add(offer.amount);
                else if (offer.category == Category.Gems) GemBank.Add(offer.amount);
                else NoAdsEntitlement.Enable();
            }
            store.ConfirmPurchase(order);
            RefreshOfferLabels();
            SetStatus("Purchase complete.");
            var menu = FindObjectOfType<MainMenuController>();
            if (menu != null) menu.Refresh();
            var garage = FindObjectOfType<GarageController>();
            if (garage != null) garage.RefreshCurrency();
            if (GameHud.Instance != null) GameHud.Instance.RefreshCurrencies();
        }

        private void OnPurchaseFailed(FailedOrder order)
        {
            SetStatus("Purchase was not completed.");
            Debug.LogWarning("IAP purchase failed: " + order.FailureReason + " " + order.Details);
        }

        private void ShowCategory(Category category)
        {
            currentCategory = category;
            if (goldScrollRoot != null) goldScrollRoot.SetActive(category == Category.Gold);
            if (gemsScrollRoot != null) gemsScrollRoot.SetActive(category == Category.Gems);
            if (noAdsScrollRoot != null) noAdsScrollRoot.SetActive(category == Category.NoAds);

            foreach (var offer in offers)
            {
                if (offer == null) continue;
                bool visible = offer.category == category;
                if (offer.cardRoot != null) offer.cardRoot.SetActive(visible);
                else
                {
                    if (offer.titleText != null) offer.titleText.gameObject.SetActive(visible);
                    if (offer.buyButton != null) offer.buyButton.gameObject.SetActive(visible);
                    if (offer.priceText != null) offer.priceText.gameObject.SetActive(visible);
                }
                if (offer.titleText != null) offer.titleText.text = offer.title;
                if (offer.buyButton != null)
                {
                    offer.buyButton.onClick.RemoveAllListeners();
                    offer.buyButton.onClick.AddListener(() => Purchase(offer.productId));
                    offer.buyButton.interactable = !(offer.category == Category.NoAds && NoAdsEntitlement.Enabled);
                }
                var priceLabel = offer.priceText != null ? offer.priceText : offer.buyButton != null ? offer.buyButton.GetComponentInChildren<TMP_Text>(true) : null;
                if (priceLabel != null) priceLabel.text = offer.category == Category.NoAds && NoAdsEntitlement.Enabled ? "OWNED" : GetPrice(offer);
            }
        }

        private void BindOfferControls()
        {
            foreach (var offer in offers)
            {
                if (offer == null || offer.buyButton == null) continue;
                offer.buyButton.onClick.RemoveAllListeners();
                var productId = offer.productId;
                offer.buyButton.onClick.AddListener(() => Purchase(productId));
            }
        }

        private void RefreshOfferLabels() => ShowCategory(currentCategory);

        private string GetPrice(Offer offer)
        {
            if (!productsFetched) return "Loading...";
            return products.TryGetValue(offer.productId, out var product) ? product.metadata.localizedPriceString : "Unavailable";
        }

        private void Purchase(string productId)
        {
            if (store == null || !productsFetched || !products.ContainsKey(productId))
            {
                SetStatus("Store product is not available.");
                return;
            }
            var offer = offers.FirstOrDefault(o => o != null && o.productId == productId);
            if (offer != null && offer.category == Category.NoAds && NoAdsEntitlement.Enabled)
            {
                SetStatus("No Ads is already active.");
                return;
            }
            SetStatus("Opening store...");
            store.PurchaseProduct(productId);
        }

        private void SetStatus(string value) { if (statusText != null) statusText.text = value; }
    }

    public static class NoAdsEntitlement
    {
        private const string Key = "iap_no_ads_owned";
        public static bool Enabled => PlayerPrefs.GetInt(Key, 0) == 1;
        public static void Enable() { PlayerPrefs.SetInt(Key, 1); PlayerPrefs.Save(); }
    }
}
