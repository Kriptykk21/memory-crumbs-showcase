using UnityEngine;
using UnityEngine.InputSystem;

namespace MemoryCrumbs.Player
{
    /// <summary>
    /// Calm first-person movement: WASD to walk, mouse to look,
    /// Shift to sprint, Ctrl to crouch (hold, or toggle in the Inspector).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("The camera (child of the player). Pitch (up/down) and crouch height are applied here.")]
        [SerializeField] private Transform cameraPivot;

        [Header("Movement")]
        [SerializeField] private float walkSpeed = 2.5f;
        [SerializeField] private float sprintSpeed = 4.2f;
        [SerializeField] private float crouchSpeed = 1.3f;
        [Tooltip("How fast the speed changes, so starting/stopping a sprint feels smooth.")]
        [SerializeField] private float acceleration = 10f;
        [SerializeField] private float gravity = -9.81f;

        [Header("Crouch")]
        [SerializeField] private float crouchHeight = 1.1f;
        [Tooltip("How much lower the camera goes when crouching.")]
        [SerializeField] private float crouchCameraDrop = 0.65f;
        [Tooltip("How fast you go down and up. Lower = slower, softer crouch.")]
        [SerializeField] private float crouchTransitionSpeed = 2.5f;
        [Tooltip("Off = hold Ctrl to crouch. On = press Ctrl once to crouch, again to stand.")]
        [SerializeField] private bool toggleCrouch;

        [Header("Look")]
        [SerializeField] private float mouseSensitivity = 0.1f;
        [SerializeField] private float minPitch = -80f;
        [SerializeField] private float maxPitch = 80f;

        [Header("Sprint feel")]
        [Tooltip("Extra field of view while sprinting, for a sense of speed. 0 = off.")]
        [SerializeField] private float sprintFovBoost = 6f;

        private CharacterController controller;
        private Camera cam;
        private InputAction moveAction;
        private InputAction lookAction;
        private InputAction sprintAction;
        private InputAction crouchAction;

        private float pitch;
        private float verticalVelocity;
        private float currentSpeed;
        private bool inputEnabled = true;
        private bool movementEnabled = true;

        private float standHeight;
        private Vector3 standCenter;
        private float standCameraY;
        private float baseFov;
        private float crouchAmount; // 0 = standing, 1 = fully crouched
        private bool wantsCrouch;

        // Limited "head only" looking, used while sitting.
        private bool lookLimited;
        private float yawOffset;
        private float limitedMaxYaw;
        private float limitedMinPitch;
        private float limitedMaxPitch;

        public bool InputEnabled => inputEnabled;
        public bool MovementEnabled => movementEnabled;
        public bool IsCrouching { get; private set; }

        /// <summary>0 = fully standing, 1 = fully crouched (also in between while moving down/up).</summary>
        public float CrouchAmount => crouchAmount;

        private float appliedCrouch = -1f;
        public bool IsSprinting { get; private set; }

        /// <summary>Current speed of the player, for animations (0 while sitting).</summary>
        public Vector3 Velocity => movementEnabled && controller.enabled ? controller.velocity : Vector3.zero;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();

            if (cameraPivot == null && Camera.main != null)
            {
                cameraPivot = Camera.main.transform;
            }

            cam = cameraPivot != null ? cameraPivot.GetComponent<Camera>() : null;
            baseFov = cam != null ? cam.fieldOfView : 60f;

            standHeight = controller.height;
            standCenter = controller.center;
            standCameraY = cameraPivot != null ? cameraPivot.localPosition.y : 0.6f;

            moveAction = new InputAction("Move", InputActionType.Value);
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");

            lookAction = new InputAction("Look", InputActionType.Value, "<Mouse>/delta");

            sprintAction = new InputAction("Sprint", InputActionType.Button, "<Keyboard>/leftShift");

            crouchAction = new InputAction("Crouch", InputActionType.Button, "<Keyboard>/leftCtrl");
        }

        private void OnEnable()
        {
            moveAction.Enable();
            lookAction.Enable();
            sprintAction.Enable();
            crouchAction.Enable();
        }

        private void OnDisable()
        {
            moveAction.Disable();
            lookAction.Disable();
            sprintAction.Disable();
            crouchAction.Disable();
        }

        private void OnDestroy()
        {
            moveAction.Dispose();
            lookAction.Dispose();
            sprintAction.Dispose();
            crouchAction.Dispose();
        }

        private void Start()
        {
            SetCursorLocked(true);
        }

        private void Update()
        {
            if (inputEnabled)
            {
                HandleLook();
            }

            // While sitting, the player is placed by the seat: no walking, crouching or gravity.
            if (movementEnabled && controller.enabled)
            {
                HandleCrouch();
                HandleMovement();
            }

            UpdateSprintFov();
        }

        private void HandleLook()
        {
            // Mouse delta is already "per frame", so no Time.deltaTime here.
            Vector2 look = lookAction.ReadValue<Vector2>() * mouseSensitivity;

            if (lookLimited)
            {
                // Sitting: only the head turns (the camera), the body stays facing forward.
                yawOffset = Mathf.Clamp(yawOffset + look.x, -limitedMaxYaw, limitedMaxYaw);
                pitch = Mathf.Clamp(pitch - look.y, limitedMinPitch, limitedMaxPitch);
                cameraPivot.localRotation = Quaternion.Euler(pitch, yawOffset, 0f);
                return;
            }

            transform.Rotate(Vector3.up, look.x);

            pitch = Mathf.Clamp(pitch - look.y, minPitch, maxPitch);
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        private void HandleCrouch()
        {
            if (inputEnabled)
            {
                if (toggleCrouch)
                {
                    if (crouchAction.WasPressedThisFrame()) wantsCrouch = !wantsCrouch;
                }
                else
                {
                    wantsCrouch = crouchAction.IsPressed();
                }
            }

            // Only stand up if there's room above the head (e.g. not under a table).
            bool crouch = wantsCrouch || (IsCrouching && !HasHeadroom());
            IsCrouching = crouch;

            float target = crouch ? 1f : 0f;
            crouchAmount = Mathf.MoveTowards(crouchAmount, target, crouchTransitionSpeed * Time.deltaTime);

            // Only touch the capsule and camera while crouching or standing up. Otherwise other systems
            // (like the puzzle camera) can move the camera without this code pulling it back every frame.
            float eased = Mathf.SmoothStep(0f, 1f, crouchAmount); // ease in and out, like a real body
            if (!Mathf.Approximately(eased, appliedCrouch))
            {
                appliedCrouch = eased;
                ApplyCrouch(eased);
            }
        }

        // Shrinks the capsule from the top, so the feet stay on the floor, and lowers the camera.
        private void ApplyCrouch(float amount)
        {
            float height = Mathf.Lerp(standHeight, crouchHeight, amount);
            float feetY = standCenter.y - standHeight / 2f;

            controller.height = height;
            controller.center = new Vector3(standCenter.x, feetY + height / 2f, standCenter.z);

            Vector3 camPos = cameraPivot.localPosition;
            camPos.y = standCameraY - crouchCameraDrop * amount;
            cameraPivot.localPosition = camPos;
        }

        private bool HasHeadroom()
        {
            float radius = controller.radius * 0.9f;
            Vector3 feet = transform.position + controller.center - Vector3.up * (controller.height / 2f);
            Vector3 bottom = feet + Vector3.up * (radius + 0.05f);
            Vector3 top = feet + Vector3.up * (standHeight - radius);

            return !OverlapsOtherThanSelf(bottom, top, radius);
        }

        private bool OverlapsOtherThanSelf(Vector3 bottom, Vector3 top, float radius)
        {
            foreach (Collider hit in Physics.OverlapCapsule(bottom, top, radius, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit != controller && !hit.transform.IsChildOf(transform)) return true;
            }

            return false;
        }

        private void HandleMovement()
        {
            Vector2 input = inputEnabled ? moveAction.ReadValue<Vector2>() : Vector2.zero;

            // Sprint only when walking forward and standing.
            IsSprinting = inputEnabled && sprintAction.IsPressed() && !IsCrouching && input.y > 0.1f;

            float targetSpeed = IsCrouching ? crouchSpeed : IsSprinting ? sprintSpeed : walkSpeed;
            if (input.sqrMagnitude < 0.01f) targetSpeed = 0f;
            currentSpeed = Mathf.Lerp(currentSpeed, targetSpeed, 1f - Mathf.Exp(-acceleration * Time.deltaTime));

            Vector3 move = transform.right * input.x + transform.forward * input.y;
            move = Vector3.ClampMagnitude(move, 1f) * currentSpeed;

            if (controller.isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f; // keeps the player snapped to the floor
            }

            verticalVelocity += gravity * Time.deltaTime;
            move.y = verticalVelocity;

            controller.Move(move * Time.deltaTime);
        }

        private void UpdateSprintFov()
        {
            if (cam == null || sprintFovBoost <= 0f) return;

            float target = IsSprinting && movementEnabled ? baseFov + sprintFovBoost : baseFov;
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, target, 1f - Mathf.Exp(-6f * Time.deltaTime));
        }

        /// <summary>
        /// Turn player control on/off (e.g. while inspecting an item or reading a note).
        /// Also unlocks the cursor when disabled.
        /// </summary>
        public void SetInputEnabled(bool enabled)
        {
            inputEnabled = enabled;
            if (!enabled) IsSprinting = false;
            SetCursorLocked(enabled);
        }

        /// <summary>
        /// Turn walking and gravity on/off, but keep looking around (used when sitting down).
        /// </summary>
        public void SetMovementEnabled(bool enabled)
        {
            movementEnabled = enabled;
            verticalVelocity = 0f;
            IsSprinting = false;
        }

        /// <summary>
        /// Head-only looking (e.g. while sitting): the view can turn left/right only by maxYaw degrees,
        /// and up/down within the given range. The body keeps facing the same way.
        /// </summary>
        public void LimitLook(float maxYaw, float minPitchLimit, float maxPitchLimit)
        {
            lookLimited = true;
            yawOffset = 0f;
            limitedMaxYaw = maxYaw;
            limitedMinPitch = minPitchLimit;
            limitedMaxPitch = maxPitchLimit;
            pitch = Mathf.Clamp(pitch, minPitchLimit, maxPitchLimit);
        }

        /// <summary>Back to normal looking. The body turns to where the head was looking.</summary>
        public void ClearLookLimit()
        {
            if (!lookLimited) return;

            lookLimited = false;
            transform.Rotate(Vector3.up, yawOffset);
            yawOffset = 0f;
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        private static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}