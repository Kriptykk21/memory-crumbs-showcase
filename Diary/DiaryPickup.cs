using MemoryCrumbs.Interaction;
using MemoryCrumbs.Progress;
using MemoryCrumbs.UI;
using UnityEngine;

namespace MemoryCrumbs.Diary
{
    /// <summary>
    /// Grandma's diary lying in the world. Taking it lets the player read it with J.
    /// </summary>
    public class DiaryPickup : MonoBehaviour, IInteractable
    {
        [SerializeField] private string milestoneId = "diary_found";
        [SerializeField] private string prompt = "Take grandma's diary";
        [SerializeField, TextArea] private string foundMessage = "You found grandma's diary. Press J to read it.";

        public string InteractionPrompt => prompt;
        public bool CanInteract => true;

        public void Interact(PlayerInteractor interactor)
        {
            if (ProgressManager.Instance == null)
            {
                Debug.LogWarning("No ProgressManager in the scene.", this);
                return;
            }

            ProgressManager.Instance.Reach(milestoneId);
            GameMessages.Show(foundMessage);
            gameObject.SetActive(false);
        }

        public void OnFocusGained() { }

        public void OnFocusLost() { }
    }
}