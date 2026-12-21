using MemoryCrumbs.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MemoryCrumbs.Items
{
    /// <summary>
    /// Hotbar controls:
    /// 1–8 select a slot (press again to deselect), Scroll cycles through items,
    /// C combines the selected item with another (then press its number; C or Right Mouse cancels),
    /// G throws the selected item away, R reads the selected item (letters, notes).
    /// Disabled while examining an item. Put this on the Player.
    /// </summary>
    public class InventoryInput : MonoBehaviour
    {
        private static readonly Key[] SlotKeys =
        {
            Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5,
            Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9
        };

        [Header("References (auto-filled if empty)")]
        [SerializeField] private Inventory inventory;
        [SerializeField] private ItemInspector inspector;
        [SerializeField] private ItemCombiner combiner;
        [SerializeField] private ItemDropper dropper;

        private InputAction scrollAction;
        private InputAction combineAction;
        private InputAction cancelAction;
        private InputAction dropAction;
        private InputAction readAction;
        private NoteUI noteUI;

        private void Awake()
        {
            if (inventory == null) inventory = GetComponent<Inventory>();
            if (inspector == null) inspector = GetComponent<ItemInspector>();
            if (combiner == null) combiner = GetComponent<ItemCombiner>();
            if (dropper == null) dropper = GetComponent<ItemDropper>();

            scrollAction = new InputAction("InventoryScroll", InputActionType.Value, "<Mouse>/scroll");
            combineAction = new InputAction("InventoryCombine", InputActionType.Button, "<Keyboard>/c");
            cancelAction = new InputAction("InventoryCancel", InputActionType.Button, "<Mouse>/rightButton");
            dropAction = new InputAction("InventoryDrop", InputActionType.Button, "<Keyboard>/g");
            readAction = new InputAction("InventoryRead", InputActionType.Button, "<Keyboard>/r");
        }

        private void OnEnable()
        {
            scrollAction.Enable();
            combineAction.Enable();
            cancelAction.Enable();
            dropAction.Enable();
            readAction.Enable();
        }

        private void OnDisable()
        {
            scrollAction.Disable();
            combineAction.Disable();
            cancelAction.Disable();
            dropAction.Disable();
            readAction.Disable();

            if (combiner != null) combiner.CancelCombine();
        }

        private void OnDestroy()
        {
            scrollAction.Dispose();
            combineAction.Dispose();
            cancelAction.Dispose();
            dropAction.Dispose();
            readAction.Dispose();
        }

        private void Update()
        {
            if (inspector != null && inspector.IsInspecting)
            {
                if (combiner != null) combiner.CancelCombine();
                return;
            }

            if (combiner != null && combiner.IsCombining)
            {
                HandleCombineMode();
                return;
            }

            if (combiner != null && combineAction.WasPressedThisFrame())
            {
                combiner.BeginCombine();
                return;
            }

            if (dropper != null && dropAction.WasPressedThisFrame())
            {
                dropper.DropSelected();
                return;
            }

            if (readAction.WasPressedThisFrame())
            {
                TryReadSelected();
                return;
            }

            HandleNumberKeys();
            HandleScroll();
        }

        private void TryReadSelected()
        {
            ItemData selected = inventory.SelectedItem;
            if (selected == null || !selected.IsReadable) return;

            if (noteUI == null) noteUI = FindAnyObjectByType<NoteUI>();
            if (noteUI != null) noteUI.Show(selected.ReadableText, selected.ReadableSignature);
        }

        private void HandleCombineMode()
        {
            if (combineAction.WasPressedThisFrame() || cancelAction.WasPressedThisFrame())
            {
                combiner.CancelCombine();
                return;
            }

            int pressed = GetPressedSlot();
            if (pressed < 0 || inventory.GetItem(pressed) == null) return;

            if (pressed == combiner.FirstIndex)
            {
                combiner.CancelCombine();
            }
            else
            {
                combiner.CombineWith(pressed);
            }
        }

        private void HandleNumberKeys()
        {
            int pressed = GetPressedSlot();

            if (pressed >= 0 && inventory.GetItem(pressed) != null)
            {
                inventory.ToggleSelect(pressed);
            }
        }

        // Jumps to the next / previous hotbar slot that has an item.
        private void HandleScroll()
        {
            float scroll = scrollAction.ReadValue<Vector2>().y;
            if (Mathf.Approximately(scroll, 0f)) return;

            int size = inventory.HotbarSize;
            int direction = scroll < 0f ? 1 : -1; // scroll down = next slot
            int start = inventory.SelectedIndex >= 0
                ? inventory.SelectedIndex
                : (direction > 0 ? -1 : size);

            for (int step = 1; step <= size; step++)
            {
                int slot = ((start + direction * step) % size + size) % size;

                if (inventory.GetItem(slot) != null)
                {
                    inventory.Select(slot);
                    return;
                }
            }
        }

        /// <summary>Returns the hotbar slot of the number key pressed this frame, or -1.</summary>
        private int GetPressedSlot()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return -1;

            int count = Mathf.Min(SlotKeys.Length, inventory.HotbarSize);

            for (int i = 0; i < count; i++)
            {
                if (keyboard[SlotKeys[i]].wasPressedThisFrame)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}