using System.Collections.Generic;
using MemoryCrumbs.Items;
using TMPro;
using UnityEngine;

namespace MemoryCrumbs.UI
{
    /// <summary>
    /// The always-visible hotbar at the bottom of the screen.
    /// Also shows the selected item's name and the controls above the bar.
    /// Put this on the Canvas.
    /// </summary>
    public class InventoryBarUI : MonoBehaviour
    {
        [SerializeField] private Inventory inventory;
        [SerializeField] private ItemCombiner combiner;
        [SerializeField] private InventorySlotUI slotPrefab;
        [SerializeField] private Transform slotContainer;

        [Tooltip("Optional: shows the selected item's name / combine hint above the bar.")]
        [SerializeField] private TMP_Text selectedNameText;

        private readonly List<InventorySlotUI> slots = new List<InventorySlotUI>();

        private void Awake()
        {
            if (combiner == null && inventory != null)
            {
                combiner = inventory.GetComponent<ItemCombiner>();
            }

            for (int i = 0; i < inventory.HotbarSize; i++)
            {
                InventorySlotUI slot = Instantiate(slotPrefab, slotContainer);
                slot.Setup(i, null, i + 1);
                slots.Add(slot);
            }
        }

        private void OnEnable()
        {
            inventory.Changed += Refresh;
            inventory.SelectionChanged += HandleSelectionChanged;
            if (combiner != null) combiner.CombineModeChanged += HandleCombineModeChanged;
            Refresh();
        }

        private void OnDisable()
        {
            inventory.Changed -= Refresh;
            inventory.SelectionChanged -= HandleSelectionChanged;
            if (combiner != null) combiner.CombineModeChanged -= HandleCombineModeChanged;
        }

        private void HandleSelectionChanged(int index) => Refresh();

        private void HandleCombineModeChanged(bool combining) => Refresh();

        private void Refresh()
        {
            for (int i = 0; i < slots.Count; i++)
            {
                slots[i].SetItem(inventory.GetItem(i));
                slots[i].SetSelected(i == inventory.SelectedIndex);
            }

            if (selectedNameText != null)
            {
                selectedNameText.text = BuildLabel();
            }
        }

        private string BuildLabel()
        {
            if (combiner != null && combiner.IsCombining)
            {
                return $"Combine <b>{combiner.FirstItem.DisplayName}</b> with...   (press its number,  <b>C</b> to cancel)";
            }

            ItemData selected = inventory.SelectedItem;
            if (selected == null) return "";

            string read = selected.IsReadable ? "      <b>R</b>  Read" : "";
            return $"{selected.DisplayName}{read}      <b>C</b>  Combine      <b>G</b>  Drop";
        }
    }
}