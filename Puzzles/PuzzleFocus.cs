using System;
using System.Collections;
using MemoryCrumbs.Interaction;
using MemoryCrumbs.Items;
using MemoryCrumbs.Player;
using MemoryCrumbs.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MemoryCrumbs.Puzzles
{
    /// <summary>
    /// Smoothly moves the camera to a puzzle's focus point and back.
    /// While focused, the player can't walk and the mouse is free for clicking.
    /// Q or Esc leaves. Put this on the Player.
    /// </summary>
    public class PuzzleFocus : MonoBehaviour
    {
        [Header("References (auto-filled if empty)")]
        [SerializeField] private Camera playerCamera;
        [SerializeField] private PlayerController playerController;
        [SerializeField] private PlayerInteractor playerInteractor;
        [SerializeField] private InventoryInput inventoryInput;

        [Header("Other UI to disable while focused (optional)")]
        [SerializeField] private InventoryPanelUI inventoryPanel;
        [SerializeField] private DiaryUI diaryUI;

        [Header("UI")]
        [Tooltip("Text at the bottom of the screen that shows the puzzle's controls.")]
        [SerializeField] private TMP_Text hintText;
        [Tooltip("Hidden while focused, e.g. crosshair, hotbar, selected name.")]
        [SerializeField] private GameObject[] hideWhileFocused;

        [Header("Camera move")]
        [SerializeField] private float moveDuration = 0.6f;

        public event Action<IFocusable> FocusEntered;
        public event Action FocusExited;

        public bool IsFocused => current != null;
        public bool IsMoving { get; private set; }
        public IFocusable Current => current;
        public Camera Camera => playerCamera;

        private IFocusable current;
        private InputAction leaveAction;
        private Vector3 savedLocalPosition;
        private Quaternion savedLocalRotation;

        private void Awake()
        {
            if (playerCamera == null) playerCamera = Camera.main;
            if (playerController == null) playerController = GetComponent<PlayerController>();
            if (playerInteractor == null) playerInteractor = GetComponent<PlayerInteractor>();
            if (inventoryInput == null) inventoryInput = GetComponent<InventoryInput>();

            leaveAction = new InputAction("PuzzleLeave", InputActionType.Button, "<Keyboard>/q");
            leaveAction.AddBinding("<Keyboard>/escape");
        }

        private void OnEnable() => leaveAction.Enable();

        private void OnDisable() => leaveAction.Disable();

        private void OnDestroy() => leaveAction.Dispose();

        private void Start()
        {
            if (hintText != null) hintText.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (IsFocused && !IsMoving && leaveAction.WasPressedThisFrame())
            {
                Exit();
            }
        }

        public void Enter(IFocusable target)
        {
            if (IsFocused || IsMoving || target == null || target.FocusPoint == null) return;

            current = target;

            Transform cam = playerCamera.transform;
            savedLocalPosition = cam.localPosition;
            savedLocalRotation = cam.localRotation;

            playerController.SetInputEnabled(false); // also frees the cursor for clicking
            playerInteractor.SetInteractionEnabled(false);
            SetOtherSystemsEnabled(false);

            if (hintText != null)
            {
                hintText.text = target.FocusHint;
                hintText.gameObject.SetActive(true);
            }

            Transform point = target.FocusPoint;
            StartCoroutine(MoveCamera(point.position, point.rotation, () =>
            {
                target.OnFocusEnter(this);
                FocusEntered?.Invoke(target);
            }));
        }

        public void Exit()
        {
            if (!IsFocused || IsMoving) return;

            IFocusable leaving = current;
            current = null;
            leaving.OnFocusExit();

            if (hintText != null) hintText.gameObject.SetActive(false);

            Transform parent = playerCamera.transform.parent;
            Vector3 backPosition = parent != null ? parent.TransformPoint(savedLocalPosition) : savedLocalPosition;
            Quaternion backRotation = parent != null ? parent.rotation * savedLocalRotation : savedLocalRotation;

            StartCoroutine(MoveCamera(backPosition, backRotation, () =>
            {
                Transform cam = playerCamera.transform;
                cam.localPosition = savedLocalPosition;
                cam.localRotation = savedLocalRotation;

                playerController.SetInputEnabled(true);
                playerInteractor.SetInteractionEnabled(true);
                SetOtherSystemsEnabled(true);
                FocusExited?.Invoke();
            }));
        }

        private IEnumerator MoveCamera(Vector3 targetPosition, Quaternion targetRotation, Action onDone)
        {
            IsMoving = true;

            Transform cam = playerCamera.transform;
            Vector3 startPosition = cam.position;
            Quaternion startRotation = cam.rotation;
            float elapsed = 0f;

            while (elapsed < moveDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / moveDuration);
                cam.SetPositionAndRotation(
                    Vector3.Lerp(startPosition, targetPosition, t),
                    Quaternion.Slerp(startRotation, targetRotation, t));
                yield return null;
            }

            cam.SetPositionAndRotation(targetPosition, targetRotation);
            IsMoving = false;
            onDone?.Invoke();
        }

        private void SetOtherSystemsEnabled(bool enabled)
        {
            if (inventoryInput != null) inventoryInput.enabled = enabled;
            if (inventoryPanel != null) inventoryPanel.enabled = enabled;
            if (diaryUI != null) diaryUI.enabled = enabled;

            if (hideWhileFocused == null) return;

            foreach (GameObject go in hideWhileFocused)
            {
                if (go != null) go.SetActive(enabled);
            }
        }
    }
}