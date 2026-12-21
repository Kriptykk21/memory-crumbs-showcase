using System.Collections;
using MemoryCrumbs.Interaction;
using MemoryCrumbs.Items;
using MemoryCrumbs.Progress;
using MemoryCrumbs.UI;
using UnityEngine;

namespace MemoryCrumbs.World
{
    /// <summary>
    /// A letter in an envelope. First E: the flap opens, the letter slides out, then it opens for reading.
    /// After that, E opens it for reading again straight away.
    /// While reading: E keeps it (goes to the inventory, read it again with R), Esc puts it back.
    /// Put this on the envelope object (it needs a collider). Needs a NoteUI on the Canvas.
    /// </summary>
    public class ReadableLetter : MonoBehaviour, IInteractable
    {
        [Header("Text")]
        [SerializeField] private string objectName = "letter";
        [SerializeField, TextArea(10, 30)]
        private string letterText =
            "My dearest,\n\n" +
            "If you are reading this, the front door has stuck behind you again. " +
            "I always meant to have it fixed. Don't worry, there is a spare key in this house.\n\n" +
            "But you know me. I never could hand you anything without a little riddle first. " +
            "Everything you need to find it is here, among the things I kept.\n\n" +
            "Start with my diary, it's right under this letter. " +
            "Take your time. The house isn't going anywhere, and neither are the memories in it.";
        [SerializeField] private string signature = "With all my love,\nGrandma";

        [Header("Keeping (optional)")]
        [Tooltip("Item added to the inventory when the player keeps the letter. Its Readable Text is used " +
                 "instead of the text above, so the letter reads the same everywhere.")]
        [SerializeField] private ItemData item;

        [Header("Opening animation (optional)")]
        [Tooltip("The envelope's Flap (with a Lid Opener on it).")]
        [SerializeField] private LidOpener flap;
        [Tooltip("The envelope's Sheet. It slides out toward the flap's hinge.")]
        [SerializeField] private Transform sheet;
        [SerializeField] private float slideDistance = 0.07f;
        [SerializeField] private float slideDuration = 0.5f;
        [Tooltip("Pause before the letter opens on screen, so the player sees the animation.")]
        [SerializeField] private float readDelay = 0.8f;

        [Header("Progress (optional)")]
        [SerializeField] private string readMilestone = "letter_read";

        private bool opened;
        private bool busy;
        private NoteUI noteUI;

        public string InteractionPrompt => opened ? $"Read {objectName}" : $"Open {objectName}";
        public bool CanInteract => !busy;

        public void Interact(PlayerInteractor interactor)
        {
            if (noteUI == null) noteUI = FindAnyObjectByType<NoteUI>();

            if (noteUI == null)
            {
                Debug.LogWarning("No NoteUI found on the Canvas.", this);
                return;
            }

            if (!opened) StartCoroutine(OpenThenRead());
            else Read();
        }

        public void OnFocusGained() { }

        public void OnFocusLost() { }

        private IEnumerator OpenThenRead()
        {
            busy = true;
            opened = true;

            if (flap != null) flap.Open();
            if (sheet != null) StartCoroutine(SlideSheet());

            yield return new WaitForSeconds(readDelay);

            busy = false;
            Read();
        }

        private IEnumerator SlideSheet()
        {
            // Slide toward the flap's hinge (the open top edge of the envelope).
            Vector3 target = flap != null ? flap.transform.position : sheet.position + transform.forward;
            Vector3 direction = (target - sheet.position).normalized;

            Vector3 start = sheet.position;
            Vector3 end = start + direction * slideDistance;
            float elapsed = 0f;

            yield return new WaitForSeconds(0.25f); // let the flap lift first

            while (elapsed < slideDuration)
            {
                elapsed += Time.deltaTime;
                sheet.position = Vector3.Lerp(start, end, Mathf.SmoothStep(0f, 1f, elapsed / slideDuration));
                yield return null;
            }

            sheet.position = end;
        }

        private string Text => item != null && item.IsReadable ? item.ReadableText : letterText;
        private string Signature => item != null && item.IsReadable ? item.ReadableSignature : signature;

        private void Read()
        {
            noteUI.Show(Text, Signature, item != null ? Keep : null);

            if (!string.IsNullOrEmpty(readMilestone) && ProgressManager.Instance != null)
            {
                ProgressManager.Instance.Reach(readMilestone);
            }
        }

        private void Keep()
        {
            Inventory inventory = FindAnyObjectByType<Inventory>();

            if (inventory == null || !inventory.Add(item))
            {
                GameMessages.Show("Your hands are full.");
                return;
            }

            GameMessages.Show($"{item.DisplayName} kept. Select it and press R to read it again.");
            gameObject.SetActive(false);
        }
    }
}