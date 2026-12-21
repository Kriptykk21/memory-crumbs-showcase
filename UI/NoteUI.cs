using System;
using System.Collections;
using MemoryCrumbs.Interaction;
using MemoryCrumbs.Items;
using MemoryCrumbs.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MemoryCrumbs.UI
{
    /// <summary>
    /// Shows a letter or note on screen, on a paper panel.
    /// With a Keep option: E keeps it, Esc / right click closes. Without: E, Esc or right click closes.
    /// Put this on the Canvas.
    /// </summary>
    public class NoteUI : MonoBehaviour
    {
        [Header("References (Player)")]
        [SerializeField] private PlayerController playerController;
        [SerializeField] private PlayerInteractor playerInteractor;
        [SerializeField] private InventoryInput inventoryInput;

        [Header("Other UI to disable while reading (optional)")]
        [SerializeField] private InventoryPanelUI inventoryPanel;
        [SerializeField] private DiaryUI diaryUI;

        [Header("UI")]
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private TMP_Text signatureText;
        [Tooltip("Optional small text with the controls, e.g. \"E  Keep     Esc  Close\".")]
        [SerializeField] private TMP_Text controlsText;
        [Tooltip("Hidden while reading, e.g. crosshair, hotbar, selected name.")]
        [SerializeField] private GameObject[] hideWhileOpen;

        private InputAction closeAction;
        private InputAction keepAction;
        private int openedFrame;
        private Action onKeep;

        public bool IsOpen { get; private set; }

        private void Awake()
        {
            closeAction = new InputAction("NoteClose", InputActionType.Button, "<Keyboard>/escape");
            closeAction.AddBinding("<Mouse>/rightButton");
            keepAction = new InputAction("NoteKeep", InputActionType.Button, "<Keyboard>/e");
        }

        private void OnEnable()
        {
            closeAction.Enable();
            keepAction.Enable();
        }

        private void OnDisable()
        {
            closeAction.Disable();
            keepAction.Disable();
        }

        private void OnDestroy()
        {
            closeAction.Dispose();
            keepAction.Dispose();
        }

        private void Start()
        {
            panel.SetActive(false);
        }

        private void Update()
        {
            // Ignore the same E press that opened the note.
            if (!IsOpen || Time.frameCount == openedFrame) return;

            if (closeAction.WasPressedThisFrame())
            {
                Close();
            }
            else if (keepAction.WasPressedThisFrame())
            {
                Action keep = onKeep;
                Close();
                keep?.Invoke(); // with no Keep option, E simply closes
            }
        }

        /// <summary>Show a note. Pass onKeep to offer "E Keep" (e.g. take the letter into the inventory).</summary>
        public void Show(string text, string signature, Action keepCallback = null)
        {
            if (IsOpen) return;

            IsOpen = true;
            openedFrame = Time.frameCount;
            onKeep = keepCallback;

            if (controlsText != null)
            {
                controlsText.text = onKeep != null
                    ? "<b>E</b>  Keep        <b>Esc</b>  Put back"
                    : "<b>E</b> / <b>Esc</b>  Close";
            }

            bodyText.text = text;
            if (signatureText != null) signatureText.text = signature;

            panel.SetActive(true);
            SetOthers(false);

            playerController.SetInputEnabled(false);
            playerInteractor.SetInteractionEnabled(false);
        }

        public void Close()
        {
            if (!IsOpen) return;

            IsOpen = false;
            onKeep = null;
            panel.SetActive(false);
            SetOthers(true);

            playerController.SetInputEnabled(true);
            StartCoroutine(EnableInteractionNextFrame());
        }

        // Waiting one frame stops the closing E press from instantly opening the letter again.
        private IEnumerator EnableInteractionNextFrame()
        {
            yield return null;
            playerInteractor.SetInteractionEnabled(true);
        }

        private void SetOthers(bool enabled)
        {
            if (inventoryInput != null) inventoryInput.enabled = enabled;
            if (inventoryPanel != null) inventoryPanel.enabled = enabled;
            if (diaryUI != null) diaryUI.enabled = enabled;

            if (hideWhileOpen == null) return;

            foreach (GameObject go in hideWhileOpen)
            {
                if (go != null) go.SetActive(enabled);
            }
        }
    }
}