using MemoryCrumbs.Items;
using TMPro;
using UnityEngine;

namespace MemoryCrumbs.UI
{
    /// <summary>
    /// Shows the item name, description and controls while examining an item.
    /// Put this on the Canvas (NOT on the panel itself).
    /// </summary>
    public class InspectUI : MonoBehaviour
    {
        [SerializeField] private ItemInspector inspector;
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private TMP_Text controlsText;

        [Tooltip("Hidden while examining, e.g. the crosshair and the inventory bar.")]
        [SerializeField] private GameObject[] hideWhileInspecting;

        private void OnEnable()
        {
            if (inspector != null)
            {
                inspector.InspectStarted += HandleInspectStarted;
                inspector.InspectEnded += HandleInspectEnded;
            }

            HandleInspectEnded();
        }

        private void OnDisable()
        {
            if (inspector != null)
            {
                inspector.InspectStarted -= HandleInspectStarted;
                inspector.InspectEnded -= HandleInspectEnded;
            }
        }

        private void HandleInspectStarted(InspectableItem item)
        {
            panel.SetActive(true);
            SetOthersVisible(false);

            nameText.text = item.Data.DisplayName;
            descriptionText.text = item.Data.Description;
            controlsText.text = BuildControls(item);
        }

        private void HandleInspectEnded()
        {
            panel.SetActive(false);
            SetOthersVisible(true);
        }

        private void SetOthersVisible(bool visible)
        {
            if (hideWhileInspecting == null) return;

            foreach (GameObject go in hideWhileInspecting)
            {
                if (go != null) go.SetActive(visible);
            }
        }

        // One control per line, key in bold: much easier to read than one long sentence.
        private string BuildControls(InspectableItem item)
        {
            string controls = "";

            if (item.Data.CanBeKept)
            {
                controls += inspector.CanKeepCurrent
                    ? "<b>E</b>   Keep\n"
                    : "<color=#E8A0A0>Inventory full</color>\n";
            }

            controls += "<b>Q / Esc</b>   Put back\n";
            controls += "<b>Mouse</b>   Rotate\n";
            controls += "<b>Scroll</b>   Zoom";

            return controls;
        }
    }
}