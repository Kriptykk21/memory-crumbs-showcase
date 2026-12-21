using System;
using MemoryCrumbs.Interaction;
using MemoryCrumbs.UI;
using UnityEngine;
using UnityEngine.Events;

namespace MemoryCrumbs.Items
{
    /// <summary>
    /// Something you use an item on: a locked box, a keyhole, a sewing machine...
    /// Select the right item in the inventory, look at this object and press E.
    /// </summary>
    public class ItemReceiver : MonoBehaviour, IInteractable
    {
        [Header("Setup")]
        [SerializeField] private string objectName = "Locked Box";
        [SerializeField] private ItemData requiredItem;
        [Tooltip("Remove the item from the inventory when used.")]
        [SerializeField] private bool consumeItem = true;

        [Header("Messages")]
        [SerializeField, TextArea] private string noItemMessage = "It's locked. Maybe something could open it.";
        [SerializeField] private string wrongItemMessage = "That doesn't fit here.";
        [SerializeField] private string successMessage = "It opened!";

        [Header("Result")]
        [Tooltip("What happens when the right item is used (open a lid, play a sound...).")]
        [SerializeField] private UnityEvent onItemUsed;

        [Header("References (auto-filled if empty)")]
        [SerializeField] private Inventory inventory;

        private bool isDone;

        /// <summary>For code (e.g. the puzzle system) that wants to react.</summary>
        public event Action<ItemData> ItemUsed;

        public bool IsDone => isDone;

        public string InteractionPrompt
        {
            get
            {
                ItemData selected = inventory != null ? inventory.SelectedItem : null;
                return selected != null ? $"Use {selected.DisplayName}" : $"Check {objectName}";
            }
        }

        public bool CanInteract => !isDone;

        private void Awake()
        {
            if (inventory == null)
            {
                inventory = FindAnyObjectByType<Inventory>();
            }
        }

        public void Interact(PlayerInteractor interactor)
        {
            ItemData selected = inventory.SelectedItem;

            if (selected == null)
            {
                GameMessages.Show(noItemMessage);
                return;
            }

            if (selected != requiredItem)
            {
                GameMessages.Show(wrongItemMessage);
                return;
            }

            if (consumeItem)
            {
                inventory.Remove(selected);
            }

            isDone = true;
            GameMessages.Show(successMessage);
            onItemUsed?.Invoke();
            ItemUsed?.Invoke(selected);
        }

        public void OnFocusGained() { }

        public void OnFocusLost() { }
    }
}