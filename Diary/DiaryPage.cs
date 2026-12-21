using UnityEngine;

namespace MemoryCrumbs.Diary
{
    /// <summary>
    /// One page of grandma's diary.
    /// Create via right-click → Create → Memory Crumbs → Diary Page.
    /// </summary>
    [CreateAssetMenu(fileName = "DiaryPage", menuName = "Memory Crumbs/Diary Page")]
    public class DiaryPage : ScriptableObject
    {
        [SerializeField] private string title;
        [SerializeField, TextArea(6, 20)] private string text;
        [Tooltip("Optional drawing or photo glued into the page.")]
        [SerializeField] private Sprite picture;

        [Tooltip("Milestone that unlocks this page, e.g. \"box_opened\". Empty = readable from the start.")]
        [SerializeField] private string unlockMilestone;

        public string Title => title;
        public string Text => text;
        public Sprite Picture => picture;
        public string UnlockMilestone => unlockMilestone;
    }
}