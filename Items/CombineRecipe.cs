using UnityEngine;

namespace MemoryCrumbs.Items
{
    /// <summary>
    /// Item A + Item B = Result. The order doesn't matter.
    /// Create via right-click → Create → Memory Crumbs → Combine Recipe.
    /// </summary>
    [CreateAssetMenu(fileName = "NewRecipe", menuName = "Memory Crumbs/Combine Recipe")]
    public class CombineRecipe : ScriptableObject
    {
        [Header("Ingredients")]
        [SerializeField] private ItemData itemA;
        [SerializeField] private ItemData itemB;

        [Header("Result")]
        [Tooltip("Can be empty if combining only triggers something (e.g. reading a hidden message).")]
        [SerializeField] private ItemData result;

        [Header("Rules")]
        [Tooltip("Remove item A from the inventory after combining.")]
        [SerializeField] private bool consumeItemA = true;
        [Tooltip("Remove item B from the inventory after combining (untick for tools like scissors).")]
        [SerializeField] private bool consumeItemB = true;

        [Header("Feedback")]
        [Tooltip("Message shown after combining. Leave empty for a default message.")]
        [SerializeField, TextArea] private string message;

        public ItemData ItemA => itemA;
        public ItemData ItemB => itemB;
        public ItemData Result => result;
        public bool ConsumeItemA => consumeItemA;
        public bool ConsumeItemB => consumeItemB;
        public string Message => message;

        public bool Matches(ItemData a, ItemData b)
        {
            return (a == itemA && b == itemB) || (a == itemB && b == itemA);
        }
    }
}