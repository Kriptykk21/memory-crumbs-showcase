using System;
using UnityEngine;

namespace MemoryCrumbs.Items
{
    /// <summary>
    /// Slot-based inventory: a hotbar (always visible, selectable with 1–8)
    /// plus a bag (only visible in the big inventory, opened with I).
    /// Slots 0 .. HotbarSize-1 are the hotbar, the rest is the bag.
    /// Put this on the Player.
    /// </summary>
    public class Inventory : MonoBehaviour
    {
        [SerializeField] private int hotbarSize = 8;
        [SerializeField] private int bagSize = 16;

        [NonSerialized] private ItemData[] slots; // runtime only, never saved by Unity
        private int selectedIndex = -1;

        /// <summary>Raised whenever items are added, removed or moved.</summary>
        public event Action Changed;

        /// <summary>Raised when the selected hotbar slot changes. -1 means nothing selected.</summary>
        public event Action<int> SelectionChanged;

        public int HotbarSize => hotbarSize;
        public int BagSize => bagSize;
        public int Capacity => hotbarSize + bagSize;
        public int SelectedIndex => selectedIndex;
        public ItemData SelectedItem => selectedIndex >= 0 ? Slots[selectedIndex] : null;
        public bool IsFull => FindEmptySlot(0, Capacity) < 0;

        public int Count
        {
            get
            {
                int count = 0;
                foreach (ItemData item in Slots)
                {
                    if (item != null) count++;
                }
                return count;
            }
        }

        // Created on first use, so other scripts can safely read it in their Awake/OnEnable.
        // Also rebuilt if Unity left an empty array behind (e.g. after a script reload).
        private ItemData[] Slots
        {
            get
            {
                if (slots == null || slots.Length != Capacity)
                {
                    ItemData[] resized = new ItemData[Capacity];
                    if (slots != null)
                    {
                        Array.Copy(slots, resized, Mathf.Min(slots.Length, resized.Length));
                    }
                    slots = resized;
                }

                return slots;
            }
        }

        public ItemData GetItem(int slot) => IsValid(slot) ? Slots[slot] : null;

        public bool IsHotbarSlot(int slot) => slot >= 0 && slot < hotbarSize;

        /// <summary>Adds to the first free hotbar slot, otherwise the bag. Returns the slot, or -1 if full.</summary>
        public int AddItem(ItemData item)
        {
            if (item == null) return -1;

            int slot = FindEmptySlot(0, hotbarSize);
            if (slot < 0) slot = FindEmptySlot(hotbarSize, Capacity);
            if (slot < 0) return -1;

            Slots[slot] = item;
            Changed?.Invoke();
            return slot;
        }

        public bool Add(ItemData item) => AddItem(item) >= 0;

        /// <summary>Puts an item into a specific slot, only if that slot is empty.</summary>
        public bool TryAddAt(int slot, ItemData item)
        {
            if (!IsValid(slot) || item == null || Slots[slot] != null) return false;

            Slots[slot] = item;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Removes one copy of the item (the selected one if it matches).</summary>
        public bool Remove(ItemData item)
        {
            if (item == null) return false;

            int slot = SelectedItem == item ? selectedIndex : IndexOf(item);
            return RemoveAt(slot) != null;
        }

        /// <summary>Empties a slot and returns what was in it.</summary>
        public ItemData RemoveAt(int slot)
        {
            if (!IsValid(slot) || Slots[slot] == null) return null;

            ItemData item = Slots[slot];
            Slots[slot] = null;
            Changed?.Invoke();

            if (slot == selectedIndex)
            {
                SetSelected(-1);
            }

            return item;
        }

        /// <summary>Moves an item to another slot. If that slot is taken, the two items swap.</summary>
        public void Move(int from, int to)
        {
            if (!IsValid(from) || !IsValid(to) || from == to) return;

            (Slots[from], Slots[to]) = (Slots[to], Slots[from]);

            // Keep the selection on the same item if it stayed in the hotbar.
            int selection = selectedIndex;
            if (selection == from) selection = to;
            else if (selection == to) selection = from;

            if (!IsHotbarSlot(selection) || Slots[selection] == null)
            {
                selection = -1;
            }

            Changed?.Invoke();
            SetSelected(selection);
        }

        public bool Contains(ItemData item) => IndexOf(item) >= 0;

        public int IndexOf(ItemData item)
        {
            if (item == null) return -1;

            for (int i = 0; i < Slots.Length; i++)
            {
                if (Slots[i] == item) return i;
            }

            return -1;
        }

        /// <summary>Selects a hotbar slot. Empty slots or bag slots clear the selection.</summary>
        public void Select(int slot)
        {
            if (!IsHotbarSlot(slot) || Slots[slot] == null)
            {
                slot = -1;
            }

            SetSelected(slot);
        }

        public void ToggleSelect(int slot) => Select(slot == selectedIndex ? -1 : slot);

        public void ClearSelection() => Select(-1);

        private void SetSelected(int slot)
        {
            if (slot == selectedIndex) return;

            selectedIndex = slot;
            SelectionChanged?.Invoke(selectedIndex);
        }

        private int FindEmptySlot(int start, int end)
        {
            for (int i = start; i < end; i++)
            {
                if (Slots[i] == null) return i;
            }

            return -1;
        }

        private bool IsValid(int slot) => slot >= 0 && slot < Capacity;
    }
}