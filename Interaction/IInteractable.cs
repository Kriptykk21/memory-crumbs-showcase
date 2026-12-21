namespace MemoryCrumbs.Interaction
{
    /// <summary>
    /// Anything the player can look at and interact with (items, drawers, locks, notes...).
    /// </summary>
    public interface IInteractable
    {
        /// <summary>Text shown on screen while looking at this object, e.g. "Pick up".</summary>
        string InteractionPrompt { get; }

        /// <summary>False hides the prompt and blocks interaction (e.g. a solved puzzle).</summary>
        bool CanInteract { get; }

        /// <summary>Called when the player presses the interact key while looking at this object.</summary>
        void Interact(PlayerInteractor interactor);

        /// <summary>Called when the player starts looking at this object (use for highlighting).</summary>
        void OnFocusGained();

        /// <summary>Called when the player stops looking at this object.</summary>
        void OnFocusLost();
    }
}