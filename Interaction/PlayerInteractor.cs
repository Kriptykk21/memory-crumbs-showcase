using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MemoryCrumbs.Interaction
{
    /// <summary>
    /// Casts a ray from the camera to find the IInteractable the player is looking at.
    /// Press E to interact. Raises FocusChanged so the UI can show a prompt.
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Camera playerCamera;

        [Header("Settings")]
        [SerializeField] private float interactRange = 2.5f;
        [SerializeField] private LayerMask interactableLayers = ~0;
        [Tooltip("If the exact center ray misses, a thin 'sticky' sphere this big is tried, " +
                 "so small items (keys, letters) are easier to aim at. 0 = off.")]
        [SerializeField] private float aimAssistRadius = 0.06f;

        [Header("Debug")]
        [Tooltip("Shows in the top-left corner what the crosshair is hitting. Handy when something can't be picked up.")]
        [SerializeField] private bool showDebug;

        /// <summary>Raised when the prompt text changes. Null means "nothing to show".</summary>
        public event Action<string> FocusChanged;

        public IInteractable CurrentTarget => currentTarget;

        private InputAction interactAction;
        private IInteractable currentTarget;
        private string lastPrompt;
        private string debugText = "";
        private bool interactionEnabled = true;

        private void Awake()
        {
            if (playerCamera == null)
            {
                playerCamera = Camera.main;
            }

            interactAction = new InputAction("Interact", InputActionType.Button, "<Keyboard>/e");
        }

        private void OnEnable()
        {
            interactAction.Enable();
        }

        private void OnDisable()
        {
            interactAction.Disable();
            SetTarget(null);
        }

        private void OnDestroy()
        {
            interactAction.Dispose();
        }

        private void Update()
        {
            if (!interactionEnabled)
            {
                SetTarget(null);
                return;
            }

            SetTarget(FindTarget());

            if (currentTarget != null && interactAction.WasPressedThisFrame())
            {
                currentTarget.Interact(this);
            }
        }

        private IInteractable FindTarget()
        {
            Transform cam = playerCamera.transform;
            Ray ray = new Ray(cam.position, cam.forward);

            // 1. Exact aim: whatever is right under the crosshair.
            if (Physics.Raycast(ray, out RaycastHit hit, interactRange, interactableLayers, QueryTriggerInteraction.Ignore))
            {
                IInteractable direct = hit.collider.GetComponentInParent<IInteractable>();
                if (showDebug) debugText = DescribeHit(hit, direct);
                if (direct != null && direct.CanInteract) return direct;

                // Looking at a wall or furniture: only assist up to that surface, never through it.
                return AimAssist(ray, hit.distance + 0.05f);
            }

            // 2. Nothing under the crosshair: try the thin sphere.
            if (showDebug) debugText = $"Hit: nothing within {interactRange} m";
            return AimAssist(ray, interactRange);
        }

        // A thin sphere along the view ray, for small objects that are easy to just miss.
        private IInteractable AimAssist(Ray ray, float maxDistance)
        {
            if (aimAssistRadius <= 0f) return null;

            if (!Physics.SphereCast(ray, aimAssistRadius, out RaycastHit hit, maxDistance, interactableLayers, QueryTriggerInteraction.Ignore))
            {
                return null;
            }

            IInteractable found = hit.collider.GetComponentInParent<IInteractable>();
            return found != null && found.CanInteract ? found : null;
        }

        private void SetTarget(IInteractable newTarget)
        {
            // If the old target was destroyed (e.g. picked up), forget it without calling it.
            if (!IsAlive(currentTarget))
            {
                currentTarget = null;
            }

            if (newTarget != currentTarget)
            {
                currentTarget?.OnFocusLost();
                currentTarget = newTarget;
                currentTarget?.OnFocusGained();
            }

            string prompt = currentTarget?.InteractionPrompt;
            if (prompt != lastPrompt)
            {
                lastPrompt = prompt;
                FocusChanged?.Invoke(prompt);
            }
        }

        /// <summary>Turn interaction on/off (e.g. while inspecting an item).</summary>
        public void SetInteractionEnabled(bool enabled)
        {
            interactionEnabled = enabled;
        }

        // Unity overrides == for destroyed objects, but interfaces use plain C# null checks.
        private static bool IsAlive(IInteractable target)
        {
            if (target is UnityEngine.Object unityObject)
            {
                return unityObject != null;
            }

            return target != null;
        }

        private static string DescribeHit(RaycastHit hit, IInteractable interactable)
        {
            string text = $"Hit: {hit.collider.name} ({hit.collider.GetType().Name}), {hit.distance:0.00} m";
            if (interactable == null) return text + "\nNo interactable script on it or its parents.";

            string owner = interactable is Component c ? c.name : "?";
            return text + $"\nInteractable: {interactable.GetType().Name} on '{owner}', can interact: {interactable.CanInteract}";
        }

        private void OnGUI()
        {
            if (!showDebug) return;

            var style = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = 16 };
            GUI.Box(new Rect(10, 10, 620, 54), debugText, style);
        }

        private void OnDrawGizmosSelected()
        {
            Camera cam = playerCamera != null ? playerCamera : Camera.main;
            if (cam == null) return;

            Gizmos.color = Color.yellow;
            Gizmos.DrawRay(cam.transform.position, cam.transform.forward * interactRange);
        }
    }
}