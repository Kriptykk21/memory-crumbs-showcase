using System.Collections;
using UnityEngine;

namespace MemoryCrumbs.Puzzles
{
    /// <summary>
    /// Smoothly opens a lid, door or drawer. Call Open() from a UnityEvent (e.g. a puzzle's On Solved).
    /// Tip: for lids and doors, put this on an empty "Hinge" parent placed at the hinge edge.
    /// </summary>
    public class SimpleOpener : MonoBehaviour
    {
        [Tooltip("Rotation added when open, e.g. (-100, 0, 0) for a lid.")]
        [SerializeField] private Vector3 openRotation = new Vector3(-100f, 0f, 0f);
        [Tooltip("Movement added when open, e.g. (0, 0, 0.3) for a drawer.")]
        [SerializeField] private Vector3 openOffset;
        [SerializeField] private float duration = 0.8f;
        [SerializeField] private AudioSource openSound;

        public bool IsOpen { get; private set; }

        public void Open()
        {
            if (IsOpen) return;

            IsOpen = true;
            if (openSound != null) openSound.Play();
            StartCoroutine(Animate());
        }

        private IEnumerator Animate()
        {
            Vector3 startPosition = transform.localPosition;
            Quaternion startRotation = transform.localRotation;
            Vector3 endPosition = startPosition + openOffset;
            Quaternion endRotation = startRotation * Quaternion.Euler(openRotation);
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                transform.localPosition = Vector3.Lerp(startPosition, endPosition, t);
                transform.localRotation = Quaternion.Slerp(startRotation, endRotation, t);
                yield return null;
            }

            transform.localPosition = endPosition;
            transform.localRotation = endRotation;
        }
    }
}