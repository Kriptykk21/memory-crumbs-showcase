using MemoryCrumbs.Interaction;
using MemoryCrumbs.Items;
using MemoryCrumbs.Progress;
using MemoryCrumbs.UI;
using UnityEngine;

namespace MemoryCrumbs.World
{
    /// <summary>
    /// A door the player can open and close with E. Swings around a vertical hinge.
    /// Works in world space, so it doesn't matter how the model was imported or rotated.
    /// Can be locked: opened with a key item, a milestone, or Unlock() from a UnityEvent.
    ///
    /// Split doors (CI_Shell_Door_*_Split): put this on the "Leaf" child. Its pivot is already
    /// on the hinge, so leave Hinge Offset at (0, 0, 0).
    /// Old one-piece doors: put it on the door and use Hinge Offset (±0.45, 0, 0).
    /// The leaf needs a collider (a Box Collider fits well).
    /// </summary>
    public class Openable : MonoBehaviour, IInteractable
    {
        [Header("Naming")]
        [SerializeField] private string objectName = "door";

        [Header("Swing")]
        [Tooltip("Hinge position relative to this object's pivot. Split doors: (0, 0, 0).")]
        [SerializeField] private Vector3 hingeOffset = Vector3.zero;
        [SerializeField] private float openAngle = 100f;
        [SerializeField] private float duration = 0.6f;
        [Tooltip("Swing away from the player, like a real door you push open.")]
        [SerializeField] private bool openAwayFromPlayer = true;
        [Tooltip("Only used when Open Away From Player is off: flips the swing direction.")]
        [SerializeField] private bool reverseDirection;
        [SerializeField] private bool startOpen;

        [Header("Lock")]
        [SerializeField] private bool locked;
        [Tooltip("Optional: item that unlocks it when selected in the hotbar.")]
        [SerializeField] private ItemData key;
        [SerializeField] private bool consumeKey;
        [Tooltip("Optional: unlocks automatically when this milestone is reached.")]
        [SerializeField] private string unlockMilestone;
        [SerializeField, TextArea] private string lockedMessage = "It's locked.";
        [SerializeField] private string unlockedMessage = "Click. It's unlocked.";

        [Header("Sound (optional)")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip openClip;
        [SerializeField] private AudioClip closeClip;
        [SerializeField] private AudioClip lockedClip;

        private Vector3 closedPosition;   // world space
        private Quaternion closedRotation; // world space
        private Vector3 hinge;            // world space
        private Vector3 doorNormal;       // horizontal, perpendicular to the closed door
        private float currentAngle;
        private float targetAngle;
        private float direction = 1f;
        private Inventory inventory;
        private ProgressManager progress;

        public bool IsOpen { get; private set; }
        public bool IsLocked => locked;

        public string InteractionPrompt
        {
            get
            {
                if (locked)
                {
                    ItemData selected = inventory != null ? inventory.SelectedItem : null;
                    return key != null && selected == key ? $"Unlock {objectName}" : $"Try the {objectName}";
                }

                return IsOpen ? $"Close {objectName}" : $"Open {objectName}";
            }
        }

        public bool CanInteract => true;

        private void Awake()
        {
            closedPosition = transform.position;
            closedRotation = transform.rotation;
            hinge = transform.TransformPoint(hingeOffset);
            doorNormal = CalculateDoorNormal();
            inventory = FindAnyObjectByType<Inventory>();

            if (startOpen)
            {
                IsOpen = true;
                direction = reverseDirection ? -1f : 1f;
                currentAngle = targetAngle = openAngle;
                ApplyAngle();
            }
        }

        private void Start()
        {
            progress = ProgressManager.Instance;
            if (progress == null || string.IsNullOrEmpty(unlockMilestone)) return;

            if (progress.HasReached(unlockMilestone))
            {
                locked = false;
            }
            else
            {
                progress.MilestoneReached += HandleMilestone;
            }
        }

        private void OnDestroy()
        {
            if (progress != null) progress.MilestoneReached -= HandleMilestone;
        }

        private void Update()
        {
            if (Mathf.Approximately(currentAngle, targetAngle)) return;

            float speed = openAngle / Mathf.Max(0.01f, duration);
            currentAngle = Mathf.MoveTowards(currentAngle, targetAngle, speed * Time.deltaTime);
            ApplyAngle();
        }

        // ---------- IInteractable ----------

        public void Interact(PlayerInteractor interactor)
        {
            if (locked)
            {
                TryUnlockWithKey();
                return;
            }

            if (IsOpen) Close();
            else Open(interactor.transform.position);
        }

        public void OnFocusGained() { }

        public void OnFocusLost() { }

        // ---------- Public API (also usable from UnityEvents) ----------

        public void Unlock() => locked = false;

        public void Lock()
        {
            locked = true;
            if (IsOpen) Close();
        }

        public void Open() => Open(Camera.main != null ? Camera.main.transform.position : hinge + doorNormal);

        public void Close()
        {
            if (!IsOpen) return;

            IsOpen = false;
            targetAngle = 0f;
            Play(closeClip);
        }

        // ---------- Internals ----------

        private void Open(Vector3 fromPosition)
        {
            if (IsOpen || locked) return;

            // Pick the swing direction only while fully closed, so it never flips mid-swing.
            if (Mathf.Approximately(currentAngle, 0f))
            {
                if (openAwayFromPlayer)
                {
                    float side = Vector3.Dot(fromPosition - hinge, doorNormal);
                    direction = side > 0f ? -1f : 1f;
                }
                else
                {
                    direction = reverseDirection ? -1f : 1f;
                }
            }

            IsOpen = true;
            targetAngle = openAngle;
            Play(openClip);
        }

        // A positive swing moves the door toward +doorNormal, so we swing to the side the player isn't on.
        private Vector3 CalculateDoorNormal()
        {
            Vector3 center = closedPosition;
            Renderer[] renderers = GetComponentsInChildren<Renderer>();
            if (renderers.Length > 0)
            {
                Bounds bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
                center = bounds.center;
            }

            Vector3 width = Vector3.ProjectOnPlane(center - hinge, Vector3.up);
            if (width.sqrMagnitude < 0.0001f) width = transform.right;

            return Vector3.Cross(Vector3.up, width.normalized);
        }

        private void TryUnlockWithKey()
        {
            ItemData selected = inventory != null ? inventory.SelectedItem : null;

            if (key != null && selected == key)
            {
                if (consumeKey) inventory.Remove(key);
                locked = false;
                GameMessages.Show(unlockedMessage);
                return;
            }

            Play(lockedClip);
            GameMessages.Show(lockedMessage);
        }

        private void HandleMilestone(string milestoneId)
        {
            if (milestoneId != unlockMilestone) return;

            locked = false;
            progress.MilestoneReached -= HandleMilestone;
        }

        // Rotates the door around its hinge, starting from the closed pose (all in world space).
        private void ApplyAngle()
        {
            Quaternion swing = Quaternion.AngleAxis(currentAngle * direction, Vector3.up);
            transform.SetPositionAndRotation(
                hinge + swing * (closedPosition - hinge),
                swing * closedRotation);
        }

        private void Play(AudioClip clip)
        {
            if (audioSource != null && clip != null) audioSource.PlayOneShot(clip);
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 h = Application.isPlaying ? hinge : transform.TransformPoint(hingeOffset);
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(h, h + Vector3.up * 2.1f);
        }
    }
}