using MemoryCrumbs.Items;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MemoryCrumbs.UI
{
    /// <summary>
    /// One inventory slot. Used by both the hotbar and the big inventory panel.
    /// In the panel it supports drag & drop and hover (the panel handles the logic).
    /// </summary>
    public class InventorySlotUI : MonoBehaviour,
        IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler,
        IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Image background;
        [SerializeField] private Image icon;
        [Tooltip("Shown when the item has no icon yet.")]
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text keyText;

        [Header("Colors")]
        [SerializeField] private Color normalColor = new Color(0f, 0f, 0f, 0.5f);
        [SerializeField] private Color selectedColor = new Color(0.72f, 0.54f, 0.33f, 0.9f);

        private InventoryPanelUI owner;

        public int SlotIndex { get; private set; }

        /// <summary>
        /// owner = the big inventory panel (null for hotbar-only slots, which can't be dragged).
        /// keyNumber = number shown in the corner (0 = none, used for bag slots).
        /// </summary>
        public void Setup(int slotIndex, InventoryPanelUI panelOwner, int keyNumber)
        {
            SlotIndex = slotIndex;
            owner = panelOwner;

            if (keyText != null)
            {
                keyText.gameObject.SetActive(keyNumber > 0);
                keyText.text = keyNumber.ToString();
            }
        }

        public void SetItem(ItemData item)
        {
            bool hasItem = item != null;
            bool hasIcon = hasItem && item.Icon != null;

            icon.enabled = hasIcon;
            if (hasIcon)
            {
                icon.sprite = item.Icon;
            }

            if (nameText != null)
            {
                nameText.text = hasItem && !hasIcon ? item.DisplayName : "";
            }
        }

        public void SetSelected(bool selected)
        {
            background.color = selected ? selectedColor : normalColor;
        }

        public void OnBeginDrag(PointerEventData eventData) { if (owner != null) owner.HandleBeginDrag(this, eventData); }

        public void OnDrag(PointerEventData eventData) { if (owner != null) owner.HandleDrag(eventData); }

        public void OnEndDrag(PointerEventData eventData) { if (owner != null) owner.HandleEndDrag(eventData); }

        public void OnDrop(PointerEventData eventData) { if (owner != null) owner.HandleDropOnSlot(this); }

        public void OnPointerEnter(PointerEventData eventData) { if (owner != null) owner.HandleHover(this); }

        public void OnPointerExit(PointerEventData eventData) { if (owner != null) owner.HandleHover(null); }
    }
}