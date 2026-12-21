using UnityEngine;

namespace MemoryCrumbs.Puzzles
{
    /// <summary>
    /// A small "crack the egg" animation: the shell splits in two, the yolk drops into the bowl,
    /// then everything disappears. Put it on the root of the EggCrack prefab.
    /// The Crafting Station spawns it above the bowl (Effect Point).
    /// </summary>
    public class EggCrack : MonoBehaviour
    {
        [SerializeField] private Transform shellTop;
        [SerializeField] private Transform shellBottom;
        [SerializeField] private Transform yolk;

        [SerializeField] private float openTime = 0.35f;
        [SerializeField] private float openAngle = 70f;
        [SerializeField] private float pullApart = 0.025f;
        [SerializeField] private float yolkDrop = 0.15f;
        [SerializeField] private float lifetime = 1.1f;
        [SerializeField] private AudioClip crackSound;

        private Vector3 topPos, bottomPos, yolkPos;
        private Quaternion topRot, bottomRot;
        private float t;

        private void Awake()
        {
            if (shellTop == null) shellTop = transform.Find("ShellTop");
            if (shellBottom == null) shellBottom = transform.Find("ShellBottom");
            if (yolk == null) yolk = transform.Find("Yolk");

            if (shellTop != null) { topPos = shellTop.localPosition; topRot = shellTop.localRotation; }
            if (shellBottom != null) { bottomPos = shellBottom.localPosition; bottomRot = shellBottom.localRotation; }
            if (yolk != null) yolkPos = yolk.localPosition;
        }

        private void Start()
        {
            if (crackSound != null) AudioSource.PlayClipAtPoint(crackSound, transform.position);
        }

        private void Update()
        {
            t += Time.deltaTime;
            float open = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / openTime));

            // the two halves tip away from each other like hands pulling an egg open
            if (shellTop != null)
            {
                shellTop.localPosition = topPos + new Vector3(-pullApart, pullApart * 0.5f, 0f) * open;
                shellTop.localRotation = topRot * Quaternion.Euler(0f, 0f, openAngle * open);
            }
            if (shellBottom != null)
            {
                shellBottom.localPosition = bottomPos + new Vector3(pullApart, -pullApart * 0.3f, 0f) * open;
                shellBottom.localRotation = bottomRot * Quaternion.Euler(0f, 0f, -openAngle * 0.6f * open);
            }

            // the yolk falls (a little faster every frame) once the shell is open
            if (yolk != null)
            {
                float fall = Mathf.Clamp01((t - openTime * 0.6f) / 0.35f);
                yolk.localPosition = yolkPos + Vector3.down * yolkDrop * fall * fall;
                if (fall >= 1f) yolk.gameObject.SetActive(false);
            }

            // shrink away at the end
            float fade = Mathf.Clamp01((lifetime - t) / 0.25f);
            if (shellTop != null) shellTop.localScale = Vector3.one * fade;
            if (shellBottom != null) shellBottom.localScale = Vector3.one * fade;

            if (t >= lifetime) Destroy(gameObject);
        }
    }
}