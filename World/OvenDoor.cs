using MemoryCrumbs.Interaction;
using MemoryCrumbs.UI;
using UnityEngine;

namespace MemoryCrumbs.Puzzles
{
    /// <summary>
    /// The oven's drop-down door (hinge at the bottom). E opens / closes it.
    /// When it's open and the unbaked pie is selected, E puts the pie inside.
    /// Put it on Door_Top (its pivot is the hinge) together with a Box Collider.
    /// </summary>
    public class OvenDoor : MonoBehaviour, IInteractable
    {
        [SerializeField] private Oven oven;
        [Tooltip("How far it opens. If the door swings INTO the oven, change the sign (e.g. -85 → 85).")]
        [SerializeField] private float openAngle = -85f;
        [Tooltip("Local axis of the hinge. (1, 0, 0) = along the bottom edge.")]
        [SerializeField] private Vector3 hingeAxis = Vector3.right;
        [SerializeField] private float speed = 5f;
        [SerializeField] private AudioSource openSound;

        public bool IsOpen { get; private set; }

        private Quaternion closedRotation;
        private float angle;

        public string InteractionPrompt
        {
            get
            {
                if (oven != null && IsOpen && oven.CanLoadSelected) return oven.LoadPrompt;
                return IsOpen ? "Close oven door" : "Open oven door";
            }
        }

        public bool CanInteract => true;

        private void Awake()
        {
            closedRotation = transform.localRotation;
            if (oven == null) oven = GetComponentInParent<Oven>();
        }

        private void Update()
        {
            float target = IsOpen ? openAngle : 0f;
            if (Mathf.Approximately(angle, target)) return;

            angle = Mathf.Lerp(angle, target, 1f - Mathf.Exp(-speed * Time.deltaTime));
            if (Mathf.Abs(target - angle) < 0.05f) angle = target;
            transform.localRotation = closedRotation * Quaternion.AngleAxis(angle, hingeAxis);
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (oven != null && oven.IsBaking)
            {
                GameMessages.Show("Not yet! The timer is still ticking.");
                return;
            }

            if (oven != null && IsOpen && oven.TryLoadSelected()) return;

            IsOpen = !IsOpen;
            if (openSound != null) openSound.Play();
        }

        public void OnFocusGained() { }

        public void OnFocusLost() { }
    }
}