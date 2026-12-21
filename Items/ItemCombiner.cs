using System;
using System.Collections.Generic;
using MemoryCrumbs.UI;
using UnityEngine;

namespace MemoryCrumbs.Items
{
    /// <summary>
    /// Combines two inventory items using CombineRecipe assets.
    /// Flow: select a hotbar item → press C → press the number of the second item.
    /// Put this on the Player and add every recipe to the list.
    /// </summary>
    public class ItemCombiner : MonoBehaviour
    {
        [SerializeField] private Inventory inventory;
        [SerializeField] private List<CombineRecipe> recipes = new List<CombineRecipe>();

        [Header("Messages")]
        [SerializeField] private string noMatchMessage = "These don't go together.";
        [SerializeField] private string needSecondItemMessage = "You need another item to combine with.";
        [SerializeField] private string inventoryFullMessage = "Your hands are full.";

        /// <summary>Raised when combine mode starts (true) or ends (false).</summary>
        public event Action<bool> CombineModeChanged;

        /// <summary>Raised after a successful combination (useful for puzzles and the diary).</summary>
        public event Action<CombineRecipe> Combined;

        public bool IsCombining { get; private set; }
        public int FirstIndex { get; private set; } = -1;
        public ItemData FirstItem => IsCombining ? inventory.GetItem(FirstIndex) : null;

        private void Awake()
        {
            if (inventory == null) inventory = GetComponent<Inventory>();
        }

        private void OnEnable() => inventory.Changed += CancelCombine;

        private void OnDisable() => inventory.Changed -= CancelCombine;

        /// <summary>Start combine mode with the currently selected item.</summary>
        public void BeginCombine()
        {
            if (inventory.SelectedItem == null) return;

            if (inventory.Count < 2)
            {
                GameMessages.Show(needSecondItemMessage);
                return;
            }

            FirstIndex = inventory.SelectedIndex;
            SetMode(true);
        }

        public void CancelCombine()
        {
            if (!IsCombining) return;

            FirstIndex = -1;
            SetMode(false);
        }

        /// <summary>Combine the first item with the item in the given slot.</summary>
        public void CombineWith(int secondSlot)
        {
            if (!IsCombining) return;

            int firstSlot = FirstIndex;
            CancelCombine();

            if (secondSlot == firstSlot || inventory.GetItem(secondSlot) == null) return;

            TryCombineSlots(firstSlot, secondSlot);
        }

        public bool TryCombineSlots(int slotA, int slotB)
        {
            ItemData a = inventory.GetItem(slotA);
            ItemData b = inventory.GetItem(slotB);
            if (a == null || b == null) return false;

            CombineRecipe recipe = FindRecipe(a, b);

            if (recipe == null)
            {
                GameMessages.Show(noMatchMessage);
                return false;
            }

            // The recipe's "A" might be in either slot, so map the consume rules to the slots.
            bool slotAIsRecipeA = recipe.ItemA == a;
            bool consumeSlotA = slotAIsRecipeA ? recipe.ConsumeItemA : recipe.ConsumeItemB;
            bool consumeSlotB = slotAIsRecipeA ? recipe.ConsumeItemB : recipe.ConsumeItemA;

            if (recipe.Result != null && !consumeSlotA && !consumeSlotB && inventory.IsFull)
            {
                GameMessages.Show(inventoryFullMessage);
                return false;
            }

            if (consumeSlotA) inventory.RemoveAt(slotA);
            if (consumeSlotB) inventory.RemoveAt(slotB);

            if (recipe.Result != null)
            {
                // Put the result where the first item was, so it doesn't jump around.
                int resultSlot = consumeSlotA && inventory.TryAddAt(slotA, recipe.Result)
                    ? slotA
                    : inventory.AddItem(recipe.Result);

                inventory.Select(resultSlot);
            }

            string message = !string.IsNullOrEmpty(recipe.Message)
                ? recipe.Message
                : recipe.Result != null ? $"You made: {recipe.Result.DisplayName}" : "";

            GameMessages.Show(message);
            Combined?.Invoke(recipe);
            return true;
        }

        private CombineRecipe FindRecipe(ItemData a, ItemData b)
        {
            foreach (CombineRecipe recipe in recipes)
            {
                if (recipe != null && recipe.Matches(a, b))
                {
                    return recipe;
                }
            }

            return null;
        }

        private void SetMode(bool combining)
        {
            IsCombining = combining;
            CombineModeChanged?.Invoke(combining);
        }
    }
}