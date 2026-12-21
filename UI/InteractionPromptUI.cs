using MemoryCrumbs.Interaction;
using TMPro;
using UnityEngine;

namespace MemoryCrumbs.UI
{
    /// <summary>
    /// Shows "[E] Pick up" style text while the player looks at an interactable.
    /// Put this on the Canvas, with the text as a child object.
    /// </summary>
    public class InteractionPromptUI : MonoBehaviour
    {
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private TMP_Text promptText;
        [SerializeField] private string keyLabel = "E";

        private void OnEnable()
        {
            if (interactor != null)
            {
                interactor.FocusChanged += HandleFocusChanged;
            }

            HandleFocusChanged(null);
        }

        private void OnDisable()
        {
            if (interactor != null)
            {
                interactor.FocusChanged -= HandleFocusChanged;
            }
        }

        private void HandleFocusChanged(string prompt)
        {
            bool show = !string.IsNullOrEmpty(prompt);
            promptText.enabled = show;

            if (show)
            {
                promptText.text = $"[{keyLabel}] {prompt}";
            }
        }
    }
}