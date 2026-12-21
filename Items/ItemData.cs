using UnityEngine;

namespace MemoryCrumbs.Items
{
    /// <summary>
    /// Data for one item (teacup, key, letter...). Create via
    /// right-click in the Project window → Create → Memory Crumbs → Item.
    /// </summary>
    [CreateAssetMenu(fileName = "NewItem", menuName = "Memory Crumbs/Item")]
    public class ItemData : ScriptableObject
    {
        [Header("Info")]
        [Tooltip("Unique id used by puzzles and saving. Leave empty to use the asset name.")]
        [SerializeField] private string id;
        [SerializeField] private string displayName = "New Item";
        [SerializeField, TextArea(2, 5)] private string description;
        [SerializeField] private Sprite icon;

        [Header("Rules")]
        [Tooltip("False = can only be examined and put back (e.g. heavy or fixed objects).")]
        [SerializeField] private bool canBeKept = true;
        [Tooltip("False = can't be thrown away (e.g. important story items).")]
        [SerializeField] private bool canBeDropped = true;

        [Header("World")]
        [Tooltip("Prefab spawned when this item is dropped and no copy of it exists in the scene " +
                 "(needed for items that only come from combining, like the Clean Key).")]
        [SerializeField] private InspectableItem worldPrefab;

        [Header("Readable (optional)")]
        [Tooltip("Letters and notes: text shown on the note screen. Select the item and press R to read it.")]
        [SerializeField, TextArea(6, 20)] private string readableText;
        [SerializeField] private string readableSignature;

        [Header("Inspect")]
        [Tooltip("How far in front of the camera the item floats while examined.")]
        [SerializeField] private float inspectDistance = 0.6f;
        [Tooltip("Starting rotation (relative to the camera) when the item is picked up.")]
        [SerializeField] private Vector3 inspectRotation;

        public string Id => string.IsNullOrEmpty(id) ? name : id;
        public string DisplayName => displayName;
        public string Description => description;
        public Sprite Icon => icon;
        public bool CanBeKept => canBeKept;
        public bool CanBeDropped => canBeDropped;
        public InspectableItem WorldPrefab => worldPrefab;
        public string ReadableText => readableText;
        public string ReadableSignature => readableSignature;
        public bool IsReadable => !string.IsNullOrEmpty(readableText);
        public float InspectDistance => inspectDistance;
        public Vector3 InspectRotation => inspectRotation;
    }
}