using System.Collections;
using MemoryCrumbs.Interaction;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MemoryCrumbs.Puzzles
{
    /// <summary>
    /// A number lock. Press E to look at it closely, then:
    /// A / D choose a dial, W / S turn it, or click a dial (left = up, right = down). Q leaves.
    /// Solves itself as soon as the dials show the right code.
    /// </summary>
    public class CodeLockPuzzle : PuzzleBase, IInteractable, IFocusable
    {
        [Header("Code Lock")]
        [Tooltip("Digits only, one per dial, e.g. \"1406\".")]
        [SerializeField] private string code = "1406";
        [Tooltip("The dials from left to right.")]
        [SerializeField] private CodeDial[] dials;
        [Tooltip("Empty child object placed where the camera should look from.")]
        [SerializeField] private Transform focusPoint;
        [SerializeField] private string prompt = "Try the lock";
        [SerializeField] private float leaveDelayAfterSolve = 1.2f;
        [SerializeField] private float clickRange = 3f;

        private InputAction previousDialAction;
        private InputAction nextDialAction;
        private InputAction turnUpAction;
        private InputAction turnDownAction;
        private InputAction clickUpAction;
        private InputAction clickDownAction;

        private PuzzleFocus focus;
        private int selected;
        private bool active;

        // IInteractable
        public string InteractionPrompt => prompt;
        public bool CanInteract => !IsSolved;

        // IFocusable
        public Transform FocusPoint => focusPoint;
        public string FocusHint =>
            "<b>A / D</b>  Choose dial      <b>W / S</b>  Turn      <b>Click</b>  Turn dial      <b>Q / Esc</b>  Leave";

        private void Awake()
        {
            previousDialAction = new InputAction("LockPrevious", InputActionType.Button, "<Keyboard>/a");
            previousDialAction.AddBinding("<Keyboard>/leftArrow");
            nextDialAction = new InputAction("LockNext", InputActionType.Button, "<Keyboard>/d");
            nextDialAction.AddBinding("<Keyboard>/rightArrow");
            turnUpAction = new InputAction("LockUp", InputActionType.Button, "<Keyboard>/w");
            turnUpAction.AddBinding("<Keyboard>/upArrow");
            turnDownAction = new InputAction("LockDown", InputActionType.Button, "<Keyboard>/s");
            turnDownAction.AddBinding("<Keyboard>/downArrow");
            clickUpAction = new InputAction("LockClickUp", InputActionType.Button, "<Mouse>/leftButton");
            clickDownAction = new InputAction("LockClickDown", InputActionType.Button, "<Mouse>/rightButton");

            if (dials == null || dials.Length != code.Length)
            {
                Debug.LogWarning($"{name}: the code has {code.Length} digits but there are {dials?.Length ?? 0} dials.", this);
            }
        }

        private void OnEnable()
        {
            previousDialAction.Enable();
            nextDialAction.Enable();
            turnUpAction.Enable();
            turnDownAction.Enable();
            clickUpAction.Enable();
            clickDownAction.Enable();
        }

        private void OnDisable()
        {
            previousDialAction.Disable();
            nextDialAction.Disable();
            turnUpAction.Disable();
            turnDownAction.Disable();
            clickUpAction.Disable();
            clickDownAction.Disable();
        }

        private void OnDestroy()
        {
            previousDialAction.Dispose();
            nextDialAction.Dispose();
            turnUpAction.Dispose();
            turnDownAction.Dispose();
            clickUpAction.Dispose();
            clickDownAction.Dispose();
        }

        // ---------- IInteractable ----------

        public void Interact(PlayerInteractor interactor)
        {
            PuzzleFocus puzzleFocus = interactor.GetComponent<PuzzleFocus>();

            if (puzzleFocus == null)
            {
                Debug.LogWarning("No PuzzleFocus found on the Player.", this);
                return;
            }

            puzzleFocus.Enter(this);
        }

        public void OnFocusGained() { }

        public void OnFocusLost() { }

        // ---------- IFocusable ----------

        public void OnFocusEnter(PuzzleFocus puzzleFocus)
        {
            focus = puzzleFocus;
            active = true;
            Select(selected);
        }

        public void OnFocusExit()
        {
            active = false;
            SetAllHighlighted(false);
        }

        // ---------- Input ----------

        private void Update()
        {
            if (!active || IsSolved || dials.Length == 0) return;

            if (previousDialAction.WasPressedThisFrame()) Select(selected - 1);
            else if (nextDialAction.WasPressedThisFrame()) Select(selected + 1);
            else if (turnUpAction.WasPressedThisFrame()) Turn(selected, 1);
            else if (turnDownAction.WasPressedThisFrame()) Turn(selected, -1);
            else if (clickUpAction.WasPressedThisFrame()) TryClickDial(1);
            else if (clickDownAction.WasPressedThisFrame()) TryClickDial(-1);
        }

        private void TryClickDial(int direction)
        {
            if (Mouse.current == null) return;

            Ray ray = focus.Camera.ScreenPointToRay(Mouse.current.position.ReadValue());
            if (!Physics.Raycast(ray, out RaycastHit hit, clickRange, ~0, QueryTriggerInteraction.Ignore)) return;

            CodeDial clicked = hit.collider.GetComponentInParent<CodeDial>();
            int index = System.Array.IndexOf(dials, clicked);
            if (index < 0) return;

            Select(index);
            Turn(index, direction);
        }

        private void Select(int index)
        {
            selected = Mathf.Clamp(index, 0, dials.Length - 1);

            for (int i = 0; i < dials.Length; i++)
            {
                dials[i].SetHighlighted(i == selected);
            }
        }

        private void Turn(int index, int direction)
        {
            dials[index].Step(direction);
            CheckCode();
        }

        private void CheckCode()
        {
            if (dials.Length != code.Length) return;

            for (int i = 0; i < dials.Length; i++)
            {
                if (dials[i].Value != code[i] - '0') return;
            }

            Solve();
        }

        // ---------- Solved ----------

        protected override void OnSolved()
        {
            active = false;
            SetAllHighlighted(false);
            StartCoroutine(LeaveAfterDelay());
        }

        private IEnumerator LeaveAfterDelay()
        {
            yield return new WaitForSeconds(leaveDelayAfterSolve);

            if (focus != null && focus.IsFocused)
            {
                focus.Exit();
            }
        }

        private void SetAllHighlighted(bool highlighted)
        {
            foreach (CodeDial dial in dials)
            {
                if (dial != null) dial.SetHighlighted(highlighted);
            }
        }
    }
}