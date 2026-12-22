using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AracPark
{
    /// <summary>
    /// Garage strip'inde kullanıcı tarafından hazırlanmış kart prefabını bağlar.
    /// Görsel düzen ve Transform değerleri prefabda kalır; araç/fiyat içeriği katalogdan gelir.
    /// </summary>
    public sealed class GarageCarCard : MonoBehaviour
    {
        [Header("Card content")]
        [SerializeField] private Image carImage;
        [SerializeField] private TMP_Text carNameText;
        [SerializeField] private Button selectButton;

        [Header("Purchase buttons")]
        [SerializeField] private Button goldPurchaseButton;
        [SerializeField] private TMP_Text goldPriceText;
        [SerializeField] private Button gemPurchaseButton;
        [SerializeField] private TMP_Text gemPriceText;

        [Header("State visuals")]
        [SerializeField] private GameObject selectedIndicator;
        [SerializeField] private GameObject lockedOverlay;
        [SerializeField] private Image previewOutline;

        private int _index;

        public void Bind(CarCatalog.Entry entry, int index, Action<int> onSelect, Action<int> onBuyGold, Action<int> onBuyGems)
        {
            _index = index;
            if (entry == null) return;

            if (carImage != null)
            {
                carImage.sprite = entry.icon;
                carImage.color = entry.icon != null ? Color.white : new Color(1f, 1f, 1f, 0f);
                carImage.preserveAspect = true;
            }
            if (carNameText != null) carNameText.text = entry.displayName;
            if (goldPriceText != null) goldPriceText.text = entry.goldPrice.ToString("N0");
            if (gemPriceText != null) gemPriceText.text = entry.gemPrice.ToString("N0");

            BindButton(selectButton, onSelect);
            BindButton(goldPurchaseButton, onBuyGold, entry.goldPrice > 0);
            BindButton(gemPurchaseButton, onBuyGems, entry.gemPrice > 0);

            if (previewOutline != null) previewOutline.raycastTarget = false;
            if (lockedOverlay != null)
                foreach (var graphic in lockedOverlay.GetComponentsInChildren<Graphic>(true))
                    graphic.raycastTarget = false;
        }

        public void SetState(bool unlocked, bool isPreview, bool isEquipped)
        {
            if (goldPurchaseButton != null) goldPurchaseButton.gameObject.SetActive(!unlocked);
            if (gemPurchaseButton != null) gemPurchaseButton.gameObject.SetActive(!unlocked);
            if (lockedOverlay != null) lockedOverlay.SetActive(!unlocked);
            if (selectedIndicator != null) selectedIndicator.SetActive(isEquipped);
            if (previewOutline != null) previewOutline.enabled = isPreview;
        }

        private void BindButton(Button button, Action<int> callback, bool interactable = true)
        {
            if (button == null) return;
            button.onClick.RemoveAllListeners();
            button.interactable = interactable;
            if (callback != null) button.onClick.AddListener(() => callback(_index));
        }
    }
}
