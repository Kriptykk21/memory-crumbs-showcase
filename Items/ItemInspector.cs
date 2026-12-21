using System;
using System.Collections;
using MemoryCrumbs.Interaction;
using MemoryCrumbs.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MemoryCrumbs.Items
{
    /// <summary>
    /// Brings an item in front of the camera to examine it.
    /// Mouse = rotate, Scroll = zoom, E = keep, Q / Esc / Right Mouse = put back.
    /// Put this on the Player.
    /// </summary>
    public class ItemInspector : MonoBehaviour
    {
        [Header("References (auto-filled if empty)")]
        [SerializeField] private Camera playerCamera;
        [SerializeField] private PlayerController playerController;
        [SerializeField] private PlayerInteractor playerInteractor;
        [SerializeField] private Inventory inventory;

        [Header("Holding")]
        [SerializeField] private float moveSmoothing = 12f;
        [SerializeField] private float rotateSpeed = 0.3f;
        [SerializeField] private float zoomStep = 0.05f;
        [Tooltip("Closest zoom for small items. Big items automatically stay further away.")]
        [SerializeField] private float minDistance = 0.25f;
        [SerializeField] private float maxDistance = 1.0f;
        [SerializeField] private float returnDuration = 0.25f;

        /// <summary>Raised when an item is taken into the hand.</summary>
        public event Action<InspectableItem> InspectStarted;

        /// <summary>Raised when the item is kept or put back.</summary>
        public event Action InspectEnded;

        public bool IsInspecting => current != null;
        public InspectableItem Current => current;
        public bool CanKeepCurrent => current != null && current.Data.CanBeKept && !inventory.IsFull;

        private InputAction rotateAction;
        private InputAction zoomAction;
        private InputAction keepAction;
        private InputAction putBackAction;

        private InspectableItem current;
        private Quaternion targetRotation;
        private float holdDistance;
        private float currentMinDistance;
        private float currentMaxDistance;
        private int startFrame;

        private void Awake()
        {
            if (playerCamera == null) playerCamera = Camera.main;
            if (playerController == null) playerController = GetComponent<PlayerController>();
            if (playerInteractor == null) playerInteractor = GetComponent<PlayerInteractor>();
            if (inventory == null) inventory = GetComponent<Inventory>();

            rotateAction = new InputAction("InspectRotate", InputActionType.Value, "<Mouse>/delta");
            zoomAction = new InputAction("InspectZoom", InputActionType.Value, "<Mouse>/scroll");
            keepAction = new InputAction("InspectKeep", InputActionType.Button, "<Keyboard>/e");
            putBackAction = new InputAction("InspectPutBack", InputActionType.Button, "<Keyboard>/q");
            putBackAction.AddBinding("<Mouse>/rightButton");
            putBackAction.AddBinding("<Keyboard>/escape");
        }

        private void OnEnable()
        {
            rotateAction.Enable();
            zoomAction.Enable();
            keepAction.Enable();
            putBackAction.Enable();
        }

        private void OnDisable()
        {
            rotateAction.Disable();
            zoomAction.Disable();
            keepAction.Disable();
            putBackAction.Disable();
        }

        private void OnDestroy()
        {
            rotateAction.Dispose();
            zoomAction.Dispose();
            keepAction.Dispose();
            putBackAction.Dispose();
        }

        public void BeginInspect(InspectableItem item)
        {
            if (IsInspecting || item == null || item.Data == null) return;

            current = item;
            startFrame = Time.frameCount; // ignore the same E press that started the inspect
            // Bigger items can't come as close, so they never clip into the camera.
            float radius = GetBoundingRadius(item);
            currentMinDistance = Mathf.Max(minDistance, radius + playerCamera.nearClipPlane + 0.05f);
            currentMaxDistance = Mathf.Max(maxDistance, currentMinDistance + 0.3f);
            holdDistance = Mathf.Clamp(item.Data.InspectDistance, currentMinDistance, currentMaxDistance);
            targetRotation = playerCamera.transform.rotation * Quaternion.Euler(item.Data.InspectRotation);

            item.PrepareForInspect();

            playerController.SetInputEnabled(false);
            playerInteractor.SetInteractionEnabled(false);

            // Keep the mouse captured so moving it rotates the item.
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            InspectStarted?.Invoke(item);
        }

        private void Update()
        {
            if (current == null) return;

            HandleRotation();
            HandleZoom();
            MoveTowardsHoldPoint();

            if (Time.frameCount == startFrame) return;

            if (keepAction.WasPressedThisFrame() && CanKeepCurrent)
            {
                Keep();
            }
            else if (putBackAction.WasPressedThisFrame())
            {
                PutBack();
            }
        }

        private void HandleRotation()
        {
            Vector2 delta = rotateAction.ReadValue<Vector2>() * rotateSpeed;
            Transform cam = playerCamera.transform;

            targetRotation = Quaternion.AngleAxis(-delta.x, cam.up)
                           * Quaternion.AngleAxis(delta.y, cam.right)
                           * targetRotation;
        }

        private void HandleZoom()
        {
            float scroll = zoomAction.ReadValue<Vector2>().y;
            if (Mathf.Approximately(scroll, 0f)) return;

            holdDistance = Mathf.Clamp(holdDistance - Mathf.Sign(scroll) * zoomStep, currentMinDistance, currentMaxDistance);
        }

        /// <summary>
        /// Radius of a sphere around the item's pivot that contains the whole item,
        /// no matter how it is rotated.
        /// </summary>
        private static float GetBoundingRadius(InspectableItem item)
        {
            // Only visible renderers count: a hidden leftover (e.g. the old gray cube) must not make the item "huge".
            bool found = false;
            Bounds bounds = default;

            foreach (Renderer r in item.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled) continue;

                if (!found) { bounds = r.bounds; found = true; }
                else bounds.Encapsulate(r.bounds);
            }

            if (!found) return 0.1f;

            float pivotOffset = Vector3.Distance(item.transform.position, bounds.center);
            return pivotOffset + bounds.extents.magnitude;
        }

        private void MoveTowardsHoldPoint()
        {
            Transform cam = playerCamera.transform;
            Vector3 targetPosition = cam.position + cam.forward * holdDistance;
            float t = 1f - Mathf.Exp(-moveSmoothing * Time.deltaTime);

            Transform item = current.transform;
            item.position = Vector3.Lerp(item.position, targetPosition, t);
            item.rotation = Quaternion.Slerp(item.rotation, targetRotation, t);
        }

        private void Keep()
        {
            InspectableItem item = current;
            inventory.Add(item.Data);
            item.Keep();
            EndInspect();
        }

        private void PutBack()
        {
            InspectableItem item = current;
            EndInspect();
            StartCoroutine(ReturnRoutine(item));
        }

        private void EndInspect()
        {
            current = null;
            playerController.SetInputEnabled(true);
            StartCoroutine(EnableInteractionNextFrame());
            InspectEnded?.Invoke();
        }

        // Waiting one frame stops the same E press from instantly picking up something else.
        private IEnumerator EnableInteractionNextFrame()
        {
            yield return null;
            playerInteractor.SetInteractionEnabled(true);
        }

        private IEnumerator ReturnRoutine(InspectableItem item)
        {
            Transform t = item.transform;
            Vector3 startPosition = t.position;
            Quaternion startRotation = t.rotation;
            float elapsed = 0f;

            while (elapsed < returnDuration)
            {
                elapsed += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, elapsed / returnDuration);
                t.SetPositionAndRotation(
                    Vector3.Lerp(startPosition, item.HomePosition, k),
                    Quaternion.Slerp(startRotation, item.HomeRotation, k));
                yield return null;
            }

            item.RestoreHome();
        }
    }
}