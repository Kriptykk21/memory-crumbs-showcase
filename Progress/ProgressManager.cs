using System;
using System.Collections.Generic;
using UnityEngine;

namespace MemoryCrumbs.Progress
{
    /// <summary>
    /// Remembers which milestones the player has reached ("diary_found", "box_opened", "music_box_solved"...).
    /// Puzzles report milestones here; the diary (and later the save system) listens.
    /// Put ONE of these in the scene (e.g. on a "GameSystems" object).
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class ProgressManager : MonoBehaviour
    {
        public static ProgressManager Instance { get; private set; }

        private readonly HashSet<string> reached = new HashSet<string>();

        /// <summary>Raised the first time a milestone is reached.</summary>
        public event Action<string> MilestoneReached;

        public IReadOnlyCollection<string> Reached => reached;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("There is more than one ProgressManager in the scene.", this);
                Destroy(this);
                return;
            }

            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>Returns true if this is the first time the milestone is reached.</summary>
        public bool Reach(string milestoneId)
        {
            if (string.IsNullOrWhiteSpace(milestoneId) || !reached.Add(milestoneId))
            {
                return false;
            }

            Debug.Log($"[Progress] Milestone reached: {milestoneId}");
            MilestoneReached?.Invoke(milestoneId);
            return true;
        }

        public bool HasReached(string milestoneId) => reached.Contains(milestoneId);
    }
}