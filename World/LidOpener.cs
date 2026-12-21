using System.Collections;
using UnityEngine;

namespace MemoryCrumbs.World
{
    /// <summary>
    /// Swings a lid open around its hinge (e.g. the split blanket chest's "Lid").
    /// The lid's pivot must sit on the hinge. The hinge axis is taken from a reference object
    /// (usually the chest itself), so it works no matter how the model was imported.
    /// Call Open() from a UnityEvent, e.g. Code Lock Puzzle → On Solved.
    /// </summary>
    public class LidOpener : MonoBehaviour
    {
        [Tooltip("The chest the lid belongs to. Its local X axis (red arrow) is used as the hinge axis. Empty = parent.")]
        [SerializeField] private Transform axisReference;
        [Tooltip("Positive lifts the front of the lid up. Flip the sign if it swings the wrong way.")]
        [SerializeField] private float openAngle = 100f;
        [SerializeField] private float duration = 0.9f;
        [SerializeField] private AudioSource openSound;

        public bool IsOpen { get; private set; }

        private void Awake()
        {
            if (axisReference == null) axisReference = transform.parent;
        }

        public void Open()
        {
            if (IsOpen) return;

            IsOpen = true;
            if (openSound != null) openSound.Play();
            StartCoroutine(Animate());
        }

        private IEnumerator Animate()
        {
            Quaternion startRotation = transform.rotation;
            Vector3 axis = axisReference != null ? axisReference.right : Vector3.right;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                transform.rotation = Quaternion.AngleAxis(openAngle * t, axis) * startRotation;
                yield return null;
            }

            transform.rotation = Quaternion.AngleAxis(openAngle, axis) * startRotation;
        }
    }
}