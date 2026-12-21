using System.Collections;
using UnityEngine;

namespace MemoryCrumbs.World
{
    /// <summary>
    /// Gently rocks or sways an object a few times, then settles back (rocking chair, hanging plant, pendulum).
    /// Call Rock() from a UnityEvent, e.g. Simple Interactable → On Interact.
    /// Tip: for a rocking chair, put this on the chair's model so it rocks around its base.
    /// </summary>
    public class RockingMotion : MonoBehaviour
    {
        [Tooltip("Local axis to rock around. For a chair facing -Z this is X (1, 0, 0).")]
        [SerializeField] private Vector3 axis = Vector3.right;
        [SerializeField] private float startAngle = 8f;
        [SerializeField] private float swingsPerSecond = 0.8f;
        [Tooltip("How quickly it calms down. Higher = stops sooner.")]
        [SerializeField] private float damping = 0.9f;
        [SerializeField] private float duration = 4f;

        private Quaternion restRotation;
        private Coroutine routine;

        private void Awake()
        {
            restRotation = transform.localRotation;
        }

        public void Rock()
        {
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(RockRoutine());
        }

        private IEnumerator RockRoutine()
        {
            float t = 0f;

            while (t < duration)
            {
                t += Time.deltaTime;
                float angle = startAngle * Mathf.Exp(-damping * t) * Mathf.Sin(t * swingsPerSecond * Mathf.PI * 2f);
                transform.localRotation = restRotation * Quaternion.AngleAxis(angle, axis);
                yield return null;
            }

            transform.localRotation = restRotation;
            routine = null;
        }
    }
}