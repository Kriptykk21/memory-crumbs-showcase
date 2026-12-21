using System.Collections.Generic;
using MemoryCrumbs.Interaction;
using MemoryCrumbs.Items;
using MemoryCrumbs.Player;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MemoryCrumbs.UI
{
    /// <summary>
    /// The big inventory, opened with I (I or Esc closes it). Shows the hotbar row and the bag.
    /// Drag items between slots to move or swap them.
    /// Drag an item outside the window to throw it away.
    /// Put this on the Canvas.
    /// </summary>
    public class InventoryPanelUI : MonoBehaviour
    {
        [Header("References (Player)")]
        [SerializeField] private Inventory inventory;
        [SerializeField] private ItemDropper dropper;
        [SerializeField] private PlayerController playerController;
        [SerializeField] private PlayerInteractor playerInteractor;
        [SerializeField] private ItemInspector inspector;
        [SerializeField] private InventoryInput inventoryInput;

        [Header("References (optional)")]
        [Tooltip("Blocks opening the diary while the inventory is open.")]
        [SerializeField] private DiaryUI diaryUI;

        [Header("UI")]
        [SerializeField] private GameObject panel;
        [SerializeField] private InventorySlotUI slotPrefab;
        [SerializeField] private Transform hotbarContainer;
        [SerializeField] private Transform bagContainer;
        [SerializeField] private TMP_Text itemNameText;
        [SerializeField] private TMP_Text itemDescriptionText;

        [Header("Drag ghost (follows the mouse while dragging)")]
        [SerializeField] private RectTransform dragGhost;
        [SerializeField] private Image dragGhostIcon;
        [SerializeField] private TMP_Text dragGhostName;

        [Tooltip("Hidden while the inventory is open, e.g. crosshair, hotbar, selected name.")]
        [SerializeField] private GameObject[] hideWhileOpen;

        private readonly List<InventorySlotUI> slots = new List<InventorySlotUI>();
        private InputAction toggleAction;
        private InputAction closeAction;
        private int dragFromSlot = -1;
        private bool isOpen;

        public bool IsOpen => isOpen;

        private void Awake()
        {
            toggleAction = new InputAction("InventoryToggle", InputActionType.Button, "<Keyboard>/i");
            closeAction = new InputAction("InventoryClose", InputActionType.Button, "<Keyboard>/escape");

            for (int i = 0; i < inventory.Capacity; i++)
            {
                bool isHotbar = inventory.IsHotbarSlot(i);
                InventorySlotUI slot = Instantiate(slotPrefab, isHotbar ? hotbarContainer : bagContainer);
                slot.Setup(i, this, isHotbar ? i + 1 : 0);
                slots.Add(slot);
            }
        }

        private void OnEnable()
        {
            toggleAction.Enable();
            closeAction.Enable();
        }

        private void OnDisable()
        {
            toggleAction.Disable();
            closeAction.Disable();
        }

        private void Start()
        {
            panel.SetActive(false);
            dragGhost.gameObject.SetActive(false);
            inventory.Changed += Refresh;
            inventory.SelectionChanged += HandleSelectionChanged;
            Refresh();
        }

        private void OnDestroy()
        {
            if (inventory != null)
            {
                inventory.Changed -= Refresh;
                inventory.SelectionChanged -= HandleSelectionChanged;
            }

            toggleAction.Dispose();
            closeAction.Dispose();
        }

        private void Update()
        {
            if (isOpen && closeAction.WasPressedThisFrame())
            {
                Close();
                return;
            }

            if (!toggleAction.WasPressedThisFrame()) return;

            if (isOpen) Close();
            else TryOpen();
        }

        private void TryOpen()
        {
            if (inspector != null && inspector.IsInspecting) return;
            if (diaryUI != null && diaryUI.IsOpen) return;

            isOpen = true;
            panel.SetActive(true);
            SetOthersVisible(false);
            HandleHover(null);

            playerController.SetInputEnabled(false); // frees the cursor for drag & drop
            playerInteractor.SetInteractionEnabled(false);
            if (inventoryInput != null) inventoryInput.enabled = false;
            if (diaryUI != null) diaryUI.enabled = false;

            Refresh();
        }

        private void Close()
        {
            isOpen = false;
            CancelDrag();
            panel.SetActive(false);
            SetOthersVisible(true);

            playerController.SetInputEnabled(true);
            playerInteractor.SetInteractionEnabled(true);
            if (inventoryInput != null) inventoryInput.enabled = true;
            if (diaryUI != null) diaryUI.enabled = true;
        }

        private void HandleSelectionChanged(int index) => Refresh();

        private void Refresh()
        {
            for (int i = 0; i < slots.Count; i++)
            {
                slots[i].SetItem(inventory.GetItem(i));
                slots[i].SetSelected(i == inventory.SelectedIndex);
            }
        }

        // ---------- Called by InventorySlotUI ----------

        public void HandleBeginDrag(InventorySlotUI slot, PointerEventData eventData)
        {
            ItemData item = inventory.GetItem(slot.SlotIndex);
            if (item == null) return;

            dragFromSlot = slot.SlotIndex;

            bool hasIcon = item.Icon != null;
            dragGhostIcon.enabled = hasIcon;
            if (hasIcon) dragGhostIcon.sprite = item.Icon;
            dragGhostName.text = hasIcon ? "" : item.DisplayName;

            dragGhost.gameObject.SetActive(true);
            dragGhost.position = eventData.position;
        }

        public void HandleDrag(PointerEventData eventData)
        {
            if (dragFromSlot < 0) return;
            dragGhost.position = eventData.position;
        }

        public void HandleDropOnSlot(InventorySlotUI target)
        {
            if (dragFromSlot < 0) return;

            inventory.Move(dragFromSlot, target.SlotIndex);
            dragFromSlot = -1; // handled, so EndDrag won't drop it into the world
            HandleHover(target);
        }

        public void HandleEndDrag(PointerEventData eventData)
        {
            dragGhost.gameObject.SetActive(false);

            if (dragFromSlot < 0) return;

            // Released over nothing (outside the window) = throw it away.
            if (eventData.pointerCurrentRaycast.gameObject == null && dropper != null)
            {
                dropper.DropFromSlot(dragFromSlot);
            }

            dragFromSlot = -1;
        }

        public void HandleHover(InventorySlotUI slot)
        {
            ItemData item = slot != null ? inventory.GetItem(slot.SlotIndex) : null;

            if (itemNameText != null) itemNameText.text = item != null ? item.DisplayName : "";

            if (itemDescriptionText != null)
            {
                itemDescriptionText.text = item != null
                    ? item.Description
                    : "Drag items to move them. Drag an item outside to throw it away.";
            }
        }

        // ------------------------------------------------

        private void CancelDrag()
        {
            dragFromSlot = -1;
            dragGhost.gameObject.SetActive(false);
        }

        private void SetOthersVisible(bool visible)
        {
            if (hideWhileOpen == null) return;

            foreach (GameObject go in hideWhileOpen)
            {
                if (go != null) go.SetActive(visible);
            }
        }
    }
}