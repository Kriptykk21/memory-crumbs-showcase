using MemoryCrumbs.UI;
using UnityEngine;

namespace MemoryCrumbs.Items
{
    /// <summary>
    /// Throws an item from the inventory back into the world, on the floor (or table) in front of the player.
    /// Re-uses the original object if it still exists, otherwise spawns ItemData.WorldPrefab.
    /// Put this on the Player.
    /// </summary>
    public class ItemDropper : MonoBehaviour
    {
        [Header("References (auto-filled if empty)")]
        [SerializeField] private Inventory inventory;
        [SerializeField] private Camera playerCamera;

        [Header("Placement")]
        [SerializeField] private float dropDistance = 0.8f;
        [SerializeField] private float wallPadding = 0.3f;
        [SerializeField] private LayerMask surfaceLayers = ~0;

        [Header("Messages")]
        [SerializeField] private string cannotDropMessage = "You'd better keep this.";

        private void Awake()
        {
            if (inventory == null) inventory = GetComponent<Inventory>();
            if (playerCamera == null) playerCamera = Camera.main;
        }

        public bool DropSelected()
        {
            return inventory.SelectedIndex >= 0 && DropFromSlot(inventory.SelectedIndex);
        }

        public bool DropFromSlot(int slot)
        {
            ItemData item = inventory.GetItem(slot);
            if (item == null) return false;

            if (!item.CanBeDropped)
            {
                GameMessages.Show(cannotDropMessage);
                return false;
            }

            InspectableItem worldItem = FindHiddenInstance(item);

            if (worldItem == null && item.WorldPrefab != null)
            {
                worldItem = Instantiate(item.WorldPrefab);
            }

            if (worldItem == null)
            {
                GameMessages.Show(cannotDropMessage);
                Debug.LogWarning($"'{item.DisplayName}' has no object in the scene and no World Prefab, so it can't be dropped.");
                return false;
            }

            inventory.RemoveAt(slot);
            GetDropPose(out Vector3 position, out Quaternion rotation);
            worldItem.PlaceInWorld(position, rotation);
            return true;
        }

        // The object the player picked up earlier is only hidden, so we bring that exact one back.
        private static InspectableItem FindHiddenInstance(ItemData item)
        {
            InspectableItem[] all = FindObjectsByType<InspectableItem>(FindObjectsInactive.Include);

            foreach (InspectableItem candidate in all)
            {
                if (candidate.Data == item && !candidate.gameObject.activeSelf)
                {
                    return candidate;
                }
            }

            return null;
        }

        private void GetDropPose(out Vector3 position, out Quaternion rotation)
        {
            Vector3 forward = Vector3.ProjectOnPlane(playerCamera.transform.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.001f) forward = transform.forward;
            forward.Normalize();

            // Don't drop through a wall: stop a bit before anything in front of us.
            float distance = dropDistance;
            if (Physics.Raycast(transform.position, forward, out RaycastHit wallHit, dropDistance + wallPadding,
                    surfaceLayers, QueryTriggerInteraction.Ignore))
            {
                distance = Mathf.Max(0.2f, wallHit.distance - wallPadding);
            }

            // Find the surface below that point (floor or table).
            Vector3 above = transform.position + forward * distance + Vector3.up;
            if (Physics.Raycast(above, Vector3.down, out RaycastHit groundHit, 5f, surfaceLayers, QueryTriggerInteraction.Ignore))
            {
                position = groundHit.point;
            }
            else
            {
                position = transform.position + forward * distance;
            }

            rotation = Quaternion.LookRotation(forward, Vector3.up);
        }
    }
}