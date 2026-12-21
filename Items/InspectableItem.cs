using MemoryCrumbs.Interaction;
using UnityEngine;

namespace MemoryCrumbs.Items
{
    /// <summary>
    /// An item in the world the player can pick up and examine.
    /// After examining, the player keeps it or puts it back. Kept items can be dropped again.
    /// </summary>
    public class InspectableItem : MonoBehaviour, IInteractable
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [SerializeField] private ItemData itemData;

        [Header("Highlight")]
        [SerializeField] private Color highlightTint = new Color(1f, 0.85f, 0.6f);
        [SerializeField, Range(0f, 1f)] private float highlightStrength = 0.35f;

        private Renderer[] renderers;
        private Color[][] originalColors;
        private Collider[] colliders;
        private Rigidbody body;
        private bool wasKinematic;
        private bool physicsDisabled;
        private bool isInspected;

        public ItemData Data => itemData;
        public Vector3 HomePosition { get; private set; }
        public Quaternion HomeRotation { get; private set; }

        public string InteractionPrompt => itemData != null ? $"Examine {itemData.DisplayName}" : "Examine";
        public bool CanInteract => itemData != null && !isInspected;

        private void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>();
            colliders = GetComponentsInChildren<Collider>();
            body = GetComponent<Rigidbody>();
            CacheOriginalColors();
        }

        public void Interact(PlayerInteractor interactor)
        {
            ItemInspector inspector = interactor.GetComponent<ItemInspector>();

            if (inspector == null)
            {
                Debug.LogWarning("No ItemInspector found on the Player.", this);
                return;
            }

            inspector.BeginInspect(this);
        }

        public void OnFocusGained() => SetHighlight(true);

        public void OnFocusLost() => SetHighlight(false);

        /// <summary>Called by ItemInspector when the item is taken into the hand.</summary>
        public void PrepareForInspect()
        {
            isInspected = true;
            HomePosition = transform.position;
            HomeRotation = transform.rotation;
            SetHighlight(false);
            SetPhysicsActive(false);
        }

        /// <summary>Called by ItemInspector after the item was put back.</summary>
        public void RestoreHome()
        {
            transform.SetPositionAndRotation(HomePosition, HomeRotation);
            SetPhysicsActive(true);
            isInspected = false;
        }

        /// <summary>Called by ItemInspector when the player keeps the item.</summary>
        public void Keep()
        {
            isInspected = false;
            gameObject.SetActive(false); // hidden, not destroyed, so it can be dropped again later
        }

        /// <summary>
        /// Called by ItemDropper: puts the item back into the world, resting on the surface at 'position'.
        /// </summary>
        public void PlaceInWorld(Vector3 position, Quaternion rotation)
        {
            transform.SetPositionAndRotation(position, rotation);
            gameObject.SetActive(true);
            SetPhysicsActive(true);
            isInspected = false;

            // Lift the item so its bottom sits on the surface instead of sinking into it.
            if (TryGetBounds(out Bounds bounds))
            {
                float lift = position.y - bounds.min.y;
                if (lift > 0f)
                {
                    transform.position += Vector3.up * (lift + 0.005f);
                }
            }
        }

        private bool TryGetBounds(out Bounds bounds)
        {
            bounds = default;
            if (renderers == null) return false;

            bool found = false;
            foreach (Renderer r in renderers)
            {
                if (r == null || !r.enabled) continue; // skip hidden leftovers like the old gray cube

                if (!found) { bounds = r.bounds; found = true; }
                else bounds.Encapsulate(r.bounds);
            }

            return found;
        }

        private void SetPhysicsActive(bool active)
        {
            if (active && !physicsDisabled) return;
            if (!active && physicsDisabled) return;

            physicsDisabled = !active;

            foreach (Collider col in colliders)
            {
                col.enabled = active;
            }

            if (body == null) return;

            if (active)
            {
                body.isKinematic = wasKinematic;
            }
            else
            {
                wasKinematic = body.isKinematic;
                body.isKinematic = true;
            }
        }

        private void CacheOriginalColors()
        {
            originalColors = new Color[renderers.Length][];

            for (int r = 0; r < renderers.Length; r++)
            {
                Material[] mats = renderers[r].materials;
                originalColors[r] = new Color[mats.Length];

                for (int m = 0; m < mats.Length; m++)
                {
                    originalColors[r][m] = TryGetColor(mats[m], out Color c) ? c : Color.white;
                }
            }
        }

        private void SetHighlight(bool on)
        {
            if (renderers == null) return;

            for (int r = 0; r < renderers.Length; r++)
            {
                Material[] mats = renderers[r].materials;

                for (int m = 0; m < mats.Length; m++)
                {
                    Color original = originalColors[r][m];
                    Color target = on ? Color.Lerp(original, highlightTint, highlightStrength) : original;
                    TrySetColor(mats[m], target);
                }
            }
        }

        private static bool TryGetColor(Material mat, out Color color)
        {
            if (mat.HasProperty(BaseColorId)) { color = mat.GetColor(BaseColorId); return true; }
            if (mat.HasProperty(ColorId)) { color = mat.GetColor(ColorId); return true; }
            color = Color.white;
            return false;
        }

        private static void TrySetColor(Material mat, Color color)
        {
            if (mat.HasProperty(BaseColorId)) mat.SetColor(BaseColorId, color);
            else if (mat.HasProperty(ColorId)) mat.SetColor(ColorId, color);
        }
    }
}