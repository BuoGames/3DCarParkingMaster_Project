using UnityEngine;
using UnityEngine.EventSystems;

namespace AracPark
{
    public sealed class ShopPanelOpenButton : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private GameObject shopPanel;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (shopPanel != null)
                shopPanel.SetActive(true);
        }
    }
}
