using MemoryCrumbs.Diary;
using MemoryCrumbs.Interaction;
using MemoryCrumbs.Items;
using MemoryCrumbs.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MemoryCrumbs.UI
{
    /// <summary>
    /// Opens grandma's diary with J or Tab (Esc also closes it). A / D (or arrow keys, or the buttons) turn pages.
    /// Opens on the newest page. Put this on the Canvas.
    /// </summary>
    public class DiaryUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private DiaryManager diary;
        [SerializeField] private PlayerController playerController;
        [SerializeField] private PlayerInteractor playerInteractor;
        [SerializeField] private ItemInspector inspector;

        [Header("UI")]
        [SerializeField] private GameObject diaryPanel;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private Image pictureImage;
        [SerializeField] private TMP_Text pageNumberText;

        [Tooltip("Small 'New page' hint shown while there are unread pages.")]
        [SerializeField] private GameObject newPageIndicator;

        [Tooltip("Hidden while the diary is open, e.g. crosshair and inventory bar.")]
        [SerializeField] private GameObject[] hideWhileOpen;

        private InputAction toggleAction;
        private InputAction closeAction;
        private InputAction nextAction;
        private InputAction previousAction;

        private int pageIndex;
        private bool isOpen;

        public bool IsOpen => isOpen;

        private void Awake()
        {
            toggleAction = new InputAction("DiaryToggle", InputActionType.Button, "<Keyboard>/j");
            toggleAction.AddBinding("<Keyboard>/tab");

            closeAction = new InputAction("DiaryClose", InputActionType.Button, "<Keyboard>/escape");

            nextAction = new InputAction("DiaryNext", InputActionType.Button, "<Keyboard>/d");
            nextAction.AddBinding("<Keyboard>/rightArrow");

            previousAction = new InputAction("DiaryPrevious", InputActionType.Button, "<Keyboard>/a");
            previousAction.AddBinding("<Keyboard>/leftArrow");
        }

        private void OnEnable()
        {
            toggleAction.Enable();
            closeAction.Enable();
            nextAction.Enable();
            previousAction.Enable();
        }

        private void OnDisable()
        {
            toggleAction.Disable();
            closeAction.Disable();
            nextAction.Disable();
            previousAction.Disable();
        }

        private void Start()
        {
            diaryPanel.SetActive(false);
            diary.Changed += UpdateIndicator;
            UpdateIndicator();
        }

        private void OnDestroy()
        {
            if (diary != null) diary.Changed -= UpdateIndicator;

            toggleAction.Dispose();
            closeAction.Dispose();
            nextAction.Dispose();
            previousAction.Dispose();
        }

        private void Update()
        {
            if (toggleAction.WasPressedThisFrame())
            {
                if (isOpen) Close();
                else TryOpen();
                return;
            }

            if (!isOpen) return;

            if (closeAction.WasPressedThisFrame())
            {
                Close();
                return;
            }

            if (nextAction.WasPressedThisFrame()) NextPage();
            else if (previousAction.WasPressedThisFrame()) PreviousPage();
        }

        public void NextPage() => ShowPage(pageIndex + 1);

        public void PreviousPage() => ShowPage(pageIndex - 1);

        private void TryOpen()
        {
            if (!diary.HasDiary) return;
            if (inspector != null && inspector.IsInspecting) return;

            isOpen = true;
            diaryPanel.SetActive(true);
            SetOthersVisible(false);

            playerController.SetInputEnabled(false); // also frees the cursor for the page buttons
            playerInteractor.SetInteractionEnabled(false);

            ShowPage(diary.UnlockedPages.Count - 1); // open on the newest page
            diary.MarkRead();
            UpdateIndicator();
        }

        private void Close()
        {
            isOpen = false;
            diaryPanel.SetActive(false);
            SetOthersVisible(true);

            playerController.SetInputEnabled(true);
            playerInteractor.SetInteractionEnabled(true);
            UpdateIndicator();
        }

        private void ShowPage(int index)
        {
            int count = diary.UnlockedPages.Count;

            if (count == 0)
            {
                titleText.text = "";
                bodyText.text = "The pages are empty... for now.";
                pictureImage.enabled = false;
                pageNumberText.text = "";
                return;
            }

            pageIndex = Mathf.Clamp(index, 0, count - 1);
            DiaryPage page = diary.UnlockedPages[pageIndex];

            titleText.text = page.Title;
            bodyText.text = page.Text;

            pictureImage.enabled = page.Picture != null;
            if (page.Picture != null)
            {
                pictureImage.sprite = page.Picture;
            }

            pageNumberText.text = $"{pageIndex + 1} / {count}";
        }

        private void UpdateIndicator()
        {
            if (newPageIndicator != null)
            {
                newPageIndicator.SetActive(diary.HasDiary && diary.HasUnread && !isOpen);
            }
        }

        private void SetOthersVisible(bool visible)
        {
            if (hideWhileOpen == null) return;

            foreach (GameObject go in hideWhileOpen)
            {
                if (go != null) go.SetActive(visible);
            }
        }
    }
}