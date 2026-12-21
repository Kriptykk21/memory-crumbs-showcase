using System.Collections;
using MemoryCrumbs.Interaction;
using MemoryCrumbs.Player;
using MemoryCrumbs.UI;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace MemoryCrumbs.World
{
    /// <summary>
    /// Lets the player sit down on a chair, sofa or bench. You can still look around while sitting.
    /// E, Esc or Space stands up again.
    /// Put it on the seat object (it needs a collider) and add an empty child "EyePoint"
    /// where the player's eyes should be when sitting (about 1.1 m above the floor, over the seat),
    /// with its blue arrow pointing the way the player should face.
    /// </summary>
    public class Seat : MonoBehaviour, IInteractable
    {
        [SerializeField] private string objectName = "chair";
        [SerializeField] private string verb = "Sit in";
        [Tooltip("Where the player's eyes go when sitting. Its blue arrow (forward) = the direction to face.")]
        [SerializeField] private Transform eyePoint;
        [SerializeField] private float moveDuration = 0.5f;
        [SerializeField] private string standHint = "Press E to stand up.";

        [Header("Looking around while sitting")]
        [Tooltip("How far the head can turn left and right, in degrees.")]
        [SerializeField] private float maxHeadTurn = 70f;
        [SerializeField] private float minLookUpDown = -55f;
        [SerializeField] private float maxLookUpDown = 60f;

        [Tooltip("Optional, e.g. RockingMotion → Rock for the rocking chair.")]
        [SerializeField] private UnityEvent onSit;
        [SerializeField] private UnityEvent onStand;

        private PlayerController player;
        private PlayerBody body;
        private PlayerInteractor interactor;
        private CharacterController controller;
        private Camera cam;
        private InputAction standAction;

        private Vector3 standPosition;
        private Quaternion standRotation;
        private bool seated;
        private bool moving;
        private int seatedFrame;

        public string InteractionPrompt => $"{verb} {objectName}";
        public bool CanInteract => !seated && !moving;

        private void Awake()
        {
            standAction = new InputAction("Stand", InputActionType.Button, "<Keyboard>/e");
            standAction.AddBinding("<Keyboard>/escape");
            standAction.AddBinding("<Keyboard>/space");
        }

        private void OnEnable() => standAction.Enable();

        private void OnDisable() => standAction.Disable();

        private void OnDestroy() => standAction.Dispose();

        public void Interact(PlayerInteractor playerInteractor)
        {
            if (eyePoint == null)
            {
                Debug.LogWarning($"{name}: Seat needs an Eye Point.", this);
                return;
            }

            interactor = playerInteractor;
            player = playerInteractor.GetComponent<PlayerController>();
            controller = playerInteractor.GetComponent<CharacterController>();
            body = playerInteractor.GetComponentInChildren<PlayerBody>();
            cam = Camera.main;

            StartCoroutine(SitDown());
        }

        public void OnFocusGained() { }

        public void OnFocusLost() { }

        private void Update()
        {
            if (seated && !moving && Time.frameCount != seatedFrame && standAction.WasPressedThisFrame())
            {
                StartCoroutine(StandUp());
            }
        }

        private IEnumerator SitDown()
        {
            moving = true;
            Transform root = player.transform;

            standPosition = root.position;
            standRotation = root.rotation;

            player.SetMovementEnabled(false);
            controller.enabled = false;           // don't collide with the chair while sitting
            interactor.SetInteractionEnabled(false);

            // Place the root so the camera ends up exactly at the eye point, facing the seat's direction.
            Vector3 eyeOffset = cam.transform.position - root.position;
            Vector3 targetPosition = eyePoint.position - new Vector3(0f, eyeOffset.y, 0f);
            Quaternion targetRotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(eyePoint.forward, Vector3.up), Vector3.up);

            yield return MoveRoot(root, targetPosition, targetRotation);

            // The seat's own pivot is on the floor (true for the pack's furniture).
            if (body != null) body.SitAt(eyePoint.position, eyePoint.forward, transform.position.y);

            player.LimitLook(maxHeadTurn, minLookUpDown, maxLookUpDown);

            seated = true;
            seatedFrame = Time.frameCount;
            moving = false;
            GameMessages.Show(standHint);
            onSit?.Invoke();
        }

        private IEnumerator StandUp()
        {
            moving = true;
            seated = false;
            Transform root = player.transform;

            if (body != null) body.Stand();
            player.ClearLookLimit();

            yield return MoveRoot(root, standPosition, root.rotation);

            controller.enabled = true;
            player.SetMovementEnabled(true);
            moving = false;
            onStand?.Invoke();

            yield return null; // so the same E press doesn't sit down again right away
            interactor.SetInteractionEnabled(true);
        }

        private IEnumerator MoveRoot(Transform root, Vector3 targetPosition, Quaternion targetRotation)
        {
            Vector3 startPosition = root.position;
            Quaternion startRotation = root.rotation;
            float elapsed = 0f;

            while (elapsed < moveDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / moveDuration);
                root.SetPositionAndRotation(
                    Vector3.Lerp(startPosition, targetPosition, t),
                    Quaternion.Slerp(startRotation, targetRotation, t));
                yield return null;
            }

            root.SetPositionAndRotation(targetPosition, targetRotation);
        }

        private void OnDrawGizmosSelected()
        {
            if (eyePoint == null) return;
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(eyePoint.position, 0.08f);
            Gizmos.DrawRay(eyePoint.position, eyePoint.forward * 0.4f);
        }
    }
}