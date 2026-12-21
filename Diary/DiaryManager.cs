using System;
using System.Collections.Generic;
using MemoryCrumbs.Progress;
using MemoryCrumbs.UI;
using UnityEngine;

namespace MemoryCrumbs.Diary
{
    /// <summary>
    /// Keeps track of which diary pages are unlocked. Pages unlock when their milestone is reached.
    /// Put this in the scene (e.g. on "GameSystems") and add all pages IN ORDER.
    /// </summary>
    public class DiaryManager : MonoBehaviour
    {
        [SerializeField] private List<DiaryPage> pages = new List<DiaryPage>();
        [SerializeField] private string diaryFoundMilestone = "diary_found";
        [SerializeField] private string newPageMessage = "A new page appeared in grandma's diary.";

        private readonly List<DiaryPage> unlocked = new List<DiaryPage>();
        private ProgressManager progress;

        /// <summary>Raised when the diary is found, a page unlocks, or pages are read.</summary>
        public event Action Changed;

        public bool HasDiary { get; private set; }
        public bool HasUnread { get; private set; }
        public IReadOnlyList<DiaryPage> UnlockedPages => unlocked;

        private void Start()
        {
            progress = ProgressManager.Instance;

            if (progress == null)
            {
                Debug.LogWarning("DiaryManager needs a ProgressManager in the scene.", this);
                return;
            }

            HasDiary = progress.HasReached(diaryFoundMilestone);
            RebuildUnlocked();
            progress.MilestoneReached += HandleMilestoneReached;
            Changed?.Invoke();
        }

        private void OnDestroy()
        {
            if (progress != null)
            {
                progress.MilestoneReached -= HandleMilestoneReached;
            }
        }

        public void MarkRead()
        {
            if (!HasUnread) return;

            HasUnread = false;
            Changed?.Invoke();
        }

        private void HandleMilestoneReached(string milestoneId)
        {
            bool changed = false;

            if (milestoneId == diaryFoundMilestone)
            {
                HasDiary = true;
                HasUnread = true;
                changed = true;
            }

            if (UnlocksAnyPage(milestoneId))
            {
                RebuildUnlocked();
                HasUnread = true;
                changed = true;

                if (HasDiary)
                {
                    GameMessages.Show(newPageMessage);
                }
            }

            if (changed)
            {
                Changed?.Invoke();
            }
        }

        private bool UnlocksAnyPage(string milestoneId)
        {
            foreach (DiaryPage page in pages)
            {
                if (page != null && page.UnlockMilestone == milestoneId)
                {
                    return true;
                }
            }

            return false;
        }

        // Keeps the pages in the order of the list, no matter in which order they unlocked.
        private void RebuildUnlocked()
        {
            unlocked.Clear();

            foreach (DiaryPage page in pages)
            {
                if (page == null) continue;

                if (string.IsNullOrEmpty(page.UnlockMilestone) || progress.HasReached(page.UnlockMilestone))
                {
                    unlocked.Add(page);
                }
            }
        }
    }
}