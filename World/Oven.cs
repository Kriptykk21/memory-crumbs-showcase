using System.Collections;
using MemoryCrumbs.Interaction;
using MemoryCrumbs.Items;
using MemoryCrumbs.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MemoryCrumbs.Puzzles
{
    /// <summary>
    /// Grandma's oven with a real timer:
    /// 1) Open the door (OvenDoor), select the unbaked pie, E puts it inside. Close the door.
    /// 2) E on the control panel: the camera moves to the knobs.
    ///    A / D choose knob, W / S or click turns it, Space starts the oven.
    /// 3) Right settings: the light comes on and the timer needle counts down. Ding! The pie is done.
    /// 4) Open the door and take the pie.
    /// Put it on the oven's root, with a Box Collider around the control panel.
    /// </summary>
    public class Oven : PuzzleBase, IInteractable, IFocusable
    {
        private enum State { Empty, Loaded, Baking, Done }

        [Header("Oven")]
        [SerializeField] private string objectName = "oven";
        [SerializeField] private OvenDoor door;
        [SerializeField] private ItemData unbakedItem;
        [SerializeField] private OvenKnob temperatureKnob;
        [SerializeField] private OvenKnob timerKnob;
        [SerializeField] private int targetTemperature = 180;
        [SerializeField] private int targetMinutes = 45;
        [SerializeField] private Transform focusPoint;

        [Header("Timer needle")]
        [SerializeField] private Transform timerNeedle;
        [Tooltip("Local axis the needle turns around. Try (0, 0, -1) if it turns the wrong way.")]
        [SerializeField] private Vector3 needleAxis = Vector3.forward;
        [Tooltip("Needle turn per minute. 3.5 = 90 minutes is almost a full circle.")]
        [SerializeField] private float degreesPerMinute = 3.5f;

        [Header("Inside the oven")]
        [Tooltip("The raw pie inside the oven (hidden at the start). Just a visual, no scripts.")]
        [SerializeField] private GameObject unbakedVisual;
        [Tooltip("The baked pie inside the oven (hidden at the start). An Inspectable Item, so it can be taken.")]
        [SerializeField] private GameObject bakedResult;

        [Header("Baking")]
        [Tooltip("Real seconds the timer takes to run down.")]
        [SerializeField] private float bakeSeconds = 8f;
        [SerializeField] private Light ovenLight;
        [SerializeField] private AudioSource bakingSound;
        [SerializeField] private AudioClip dingSound;

        [Header("Messages")]
        [SerializeField] private string emptyMessage = "The oven is cold and empty.";
        [SerializeField] private string doorOpenMessage = "Close the oven door first.";
        [SerializeField] private string tooHotMessage = "Too hot... it would burn. What did the recipe say?";
        [SerializeField] private string tooColdMessage = "Not hot enough. What did the recipe say?";
        [SerializeField] private string tooLongMessage = "That's far too long. It would turn to charcoal.";
        [SerializeField] private string tooShortMessage = "That won't be enough time.";
        [SerializeField, TextArea] private string bakingMessage = "Tick... tick... The kitchen fills with the smell of apples and cinnamon.";
        [SerializeField] private string doneMessage = "Ding! The pie is ready.";

        private State state = State.Empty;
        private Inventory inventory;
        private PuzzleFocus focus;
        private OvenKnob[] knobs;
        private Quaternion needleBase;
        private float needleMinutes;
        private int selected;
        private bool active;

        private InputAction previousAction, nextAction, upAction, downAction, clickUpAction, clickDownAction, startAction;

        public bool IsBaking => state == State.Baking;
        public bool CanLoadSelected => state == State.Empty && unbakedItem != null && inventory != null && inventory.SelectedItem == unbakedItem;
        public string LoadPrompt => unbakedItem != null ? $"Put {unbakedItem.DisplayName} in" : "Put it in";

        public string InteractionPrompt => state == State.Baking ? "Baking..." : $"Set the {objectName}";
        public bool CanInteract => state != State.Done;

        public Transform FocusPoint => focusPoint;
        public string FocusHint =>
            "<b>A / D</b>  Choose knob      <b>W / S</b> or <b>Click</b>  Turn      <b>Space</b>  Start      <b>Q / Esc</b>  Leave";

        private void Awake()
        {
            inventory = FindAnyObjectByType<Inventory>();
            knobs = new[] { temperatureKnob, timerKnob };

            if (ovenLight != null) ovenLight.enabled = false;
            if (unbakedVisual != null) unbakedVisual.SetActive(false);
            if (bakedResult != null) bakedResult.SetActive(false);
            if (timerNeedle != null) needleBase = timerNeedle.localRotation;

            previousAction = MakeAction("OvenPrev", "<Keyboard>/a", "<Keyboard>/leftArrow");
            nextAction = MakeAction("OvenNext", "<Keyboard>/d", "<Keyboard>/rightArrow");
            upAction = MakeAction("OvenUp", "<Keyboard>/w", "<Keyboard>/upArrow");
            downAction = MakeAction("OvenDown", "<Keyboard>/s", "<Keyboard>/downArrow");
            clickUpAction = MakeAction("OvenClickUp", "<Mouse>/leftButton", null);
            clickDownAction = MakeAction("OvenClickDown", "<Mouse>/rightButton", null);
            startAction = MakeAction("OvenStart", "<Keyboard>/space", "<Keyboard>/enter");
        }

        private static InputAction MakeAction(string name, string binding, string extra)
        {
            var action = new InputAction(name, InputActionType.Button, binding);
            if (extra != null) action.AddBinding(extra);
            return action;
        }

        private InputAction[] AllActions => new[] { previousAction, nextAction, upAction, downAction, clickUpAction, clickDownAction, startAction };

        private void OnEnable() { foreach (InputAction a in AllActions) a.Enable(); }

        private void OnDisable() { foreach (InputAction a in AllActions) a.Disable(); }

        private void OnDestroy() { foreach (InputAction a in AllActions) a.Dispose(); }

        // ---------- Loading (called by OvenDoor) ----------

        public bool TryLoadSelected()
        {
            if (!CanLoadSelected) return false;

            inventory.Remove(unbakedItem);
            if (unbakedVisual != null) unbakedVisual.SetActive(true);
            state = State.Loaded;
            GameMessages.Show("In it goes. Now close the door and set the oven.");
            return true;
        }

        // ---------- IInteractable (control panel) ----------

        public void Interact(PlayerInteractor interactor)
        {
            if (state == State.Baking) { GameMessages.Show(bakingMessage); return; }

            PuzzleFocus puzzleFocus = interactor.GetComponent<PuzzleFocus>();
            if (puzzleFocus != null) puzzleFocus.Enter(this);
        }

        public void OnFocusGained() { }

        public void OnFocusLost() { }

        // ---------- IFocusable ----------

        public void OnFocusEnter(PuzzleFocus puzzleFocus)
        {
            focus = puzzleFocus;
            active = true;
            Select(selected);
            ShowSettings();
        }

        public void OnFocusExit()
        {
            active = false;
            foreach (OvenKnob knob in knobs) if (knob != null) knob.SetHighlighted(false);
        }

        // ---------- Knobs ----------

        private void Update()
        {
            UpdateNeedle();

            if (!active || state == State.Baking) return;

            if (previousAction.WasPressedThisFrame()) Select(selected - 1);
            else if (nextAction.WasPressedThisFrame()) Select(selected + 1);
            else if (upAction.WasPressedThisFrame()) Turn(selected, 1);
            else if (downAction.WasPressedThisFrame()) Turn(selected, -1);
            else if (clickUpAction.WasPressedThisFrame()) TryClick(1);
            else if (clickDownAction.WasPressedThisFrame()) TryClick(-1);
            else if (startAction.WasPressedThisFrame()) TryStart();
        }

        private void TryClick(int direction)
        {
            if (Mouse.current == null || focus == null) return;

            Ray ray = focus.Camera.ScreenPointToRay(Mouse.current.position.ReadValue());
            if (!Physics.Raycast(ray, out RaycastHit hit, 3f, ~0, QueryTriggerInteraction.Ignore)) return;

            int index = System.Array.IndexOf(knobs, hit.collider.GetComponentInParent<OvenKnob>());
            if (index < 0) return;

            Select(index);
            Turn(index, direction);
        }

        private void Select(int index)
        {
            selected = Mathf.Clamp(index, 0, knobs.Length - 1);
            for (int i = 0; i < knobs.Length; i++) knobs[i].SetHighlighted(i == selected);
        }

        private void Turn(int index, int direction)
        {
            knobs[index].Step(direction);
            ShowSettings();
        }

        private void ShowSettings()
        {
            GameMessages.Show($"Temperature: {temperatureKnob.Value}°C      Timer: {timerKnob.Value} min");
        }

        private void UpdateNeedle()
        {
            if (timerNeedle == null) return;

            if (state != State.Baking) needleMinutes = state == State.Done ? 0f : timerKnob.Value;
            timerNeedle.localRotation = needleBase * Quaternion.AngleAxis(needleMinutes * degreesPerMinute, needleAxis);
        }

        // ---------- Baking ----------

        private void TryStart()
        {
            if (state == State.Done) return;
            if (state == State.Empty) { GameMessages.Show(emptyMessage); return; }
            if (door != null && door.IsOpen) { GameMessages.Show(doorOpenMessage); return; }

            int temp = temperatureKnob.Value, minutes = timerKnob.Value;
            if (temp > targetTemperature) { GameMessages.Show(tooHotMessage); return; }
            if (temp < targetTemperature) { GameMessages.Show(tooColdMessage); return; }
            if (minutes > targetMinutes) { GameMessages.Show(tooLongMessage); return; }
            if (minutes < targetMinutes) { GameMessages.Show(tooShortMessage); return; }

            StartCoroutine(Bake());
        }

        private IEnumerator Bake()
        {
            state = State.Baking;
            active = false;
            foreach (OvenKnob knob in knobs) knob.SetHighlighted(false);

            yield return new WaitForSeconds(0.4f);
            if (focus != null && focus.IsFocused) focus.Exit();

            GameMessages.Show(bakingMessage);
            if (ovenLight != null) ovenLight.enabled = true;
            if (bakingSound != null) bakingSound.Play();

            float start = timerKnob.Value;
            for (float t = 0f; t < bakeSeconds; t += Time.deltaTime)
            {
                needleMinutes = Mathf.Lerp(start, 0f, t / bakeSeconds);
                yield return null;
            }
            needleMinutes = 0f;

            if (ovenLight != null) ovenLight.enabled = false;
            if (bakingSound != null) bakingSound.Stop();
            if (dingSound != null) AudioSource.PlayClipAtPoint(dingSound, transform.position);

            if (unbakedVisual != null) unbakedVisual.SetActive(false);
            if (bakedResult != null) bakedResult.SetActive(true);

            state = State.Done;
            GameMessages.Show(doneMessage);
            Solve(); // On Solved event, milestone / diary page
        }
    }
}