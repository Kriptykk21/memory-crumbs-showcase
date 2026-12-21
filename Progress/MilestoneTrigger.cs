using UnityEngine;

namespace MemoryCrumbs.Progress
{
    /// <summary>
    /// Reports a milestone from a UnityEvent, e.g. ItemReceiver → On Item Used → MilestoneTrigger.Reach.
    /// </summary>
    public class MilestoneTrigger : MonoBehaviour
    {
        [SerializeField] private string milestoneId;

        public void Reach()
        {
            if (ProgressManager.Instance == null)
            {
                Debug.LogWarning("No ProgressManager in the scene.", this);
                return;
            }

            ProgressManager.Instance.Reach(milestoneId);
        }
    }
}