using System;
using System.Collections;
using System.Collections.Generic;
using MemoryCrumbs.Interaction;
using MemoryCrumbs.Items;
using MemoryCrumbs.Progress;
using MemoryCrumbs.UI;
using UnityEngine;
using UnityEngine.Events;

namespace MemoryCrumbs.Puzzles
{
    /// <summary>
    /// A place where items go in and something new comes out. One script for every cooking step:
    ///   Bowl:    flour, sugar, butter, 2 eggs, 2 apples, cinnamon  →  Bowl of Ingredients
    ///   Mixer:   Bowl of Ingredients  →  (turn it on, it spins)  →  Pie Dough
    ///   Pie tin: Pie Dough  →  Unbaked Pie
    /// Select an item in the hotbar, look at the station, press E.
    /// Put it on the object that has the collider.
    /// </summary>
    public class CraftingStation : MonoBehaviour, IInteractable
    {
        [Serializable]
        public class Ingredient
        {
            public ItemData item;
            [Min(1)] public int amount = 1;
            [Tooltip("Word used in the prompt, e.g. \"Add\" or \"Crack\".")]
            public string verb = "Add";
            [Tooltip("Optional effect spawned when it goes in (e.g. the cracking egg).")]
            public GameObject addEffect;
        }

        private enum State { Collecting, ReadyToStart, Working, ReadyToTake, Done }

        [Header("Station")]
        [SerializeField] private string objectName = "bowl";
        [SerializeField] private Ingredient[] ingredients;
        [Tooltip("On = everything must go in the order of the list above.")]
        [SerializeField] private bool requireOrder;

        [Header("Visuals")]
        [Tooltip("Turned on as soon as the first item goes in (e.g. the bowl standing in the mixer).")]
        [SerializeField] private GameObject[] showWhenStarted;
        [Tooltip("Optional. Rises and grows as ingredients go in (e.g. the dough in the bowl).")]
        [SerializeField] private Transform fillVisual;
        [SerializeField] private float fillStartDrop = 0.06f;
        [SerializeField, Range(0.1f, 1f)] private float fillStartScale = 0.7f;
        [Tooltip("Where add effects appear. Empty = this object.")]
        [SerializeField] private Transform effectPoint;

        [Header("Working (optional, e.g. the mixer)")]
        [Tooltip("On = when everything is in, the player has to press E again to start it.")]
        [SerializeField] private bool needsStarting;
        [SerializeField] private string startPrompt = "Turn on the mixer";
        [SerializeField] private float workSeconds = 0f;
        [Tooltip("Part that spins while working (e.g. the beater).")]
        [SerializeField] private Transform spinPart;
        [SerializeField] private Vector3 spinAxis = Vector3.up;
        [SerializeField] private float spinSpeed = 720f;
        [SerializeField] private AudioSource workSound;
        [SerializeField] private string workingMessage = "Whirrr...";

        [Header("Result")]
        [Tooltip("What the player takes at the end. Empty = nothing to take.")]
        [SerializeField] private ItemData result;
        [Tooltip("Hidden when the result is taken (e.g. the bowl itself).")]
        [SerializeField] private GameObject[] hideWhenTaken;
        [SerializeField, TextArea] private string readyMessage = "";
        [SerializeField] private string doneMilestone = "";

        [Header("Messages")]
        [SerializeField] private string emptyHandsMessage = "The recipe on the fridge says what goes in.";
        [SerializeField] private string wrongItemMessage = "That doesn't belong in here.";
        [SerializeField] private string enoughMessage = "There's enough of that already.";
        [Tooltip("{0} = what should come next.")]
        [SerializeField] private string wrongOrderMessage = "Hmm... the {0} should go in first.";
        [Tooltip("{0} = item, {1} = how many are in, {2} = how many in total.")]
        [SerializeField] private string addedMessage = "{0} in. ({1}/{2})";
        [SerializeField] private string handsFullMessage = "Your hands are full.";

        [Header("Events")]
        [SerializeField] private UnityEvent onEverythingIn;
        [SerializeField] private UnityEvent onTaken;

        private readonly Dictionary<ItemData, int> added = new Dictionary<ItemData, int>();
        private State state = State.Collecting;
        private Inventory inventory;
        private int totalNeeded;
        private int totalAdded;
        private Vector3 fillBasePos, fillBaseScale;

        // ---------- IInteractable ----------

        public string InteractionPrompt
        {
            get
            {
                switch (state)
                {
                    case State.Collecting:
                        Ingredient ing = Find(inventory != null ? inventory.SelectedItem : null);
                        return ing != null && Count(ing.item) < ing.amount ? $"{ing.verb} {ing.item.DisplayName}" : $"Use {objectName}";
                    case State.ReadyToStart: return startPrompt;
                    case State.Working: return $"{Capitalize(objectName)} is working...";
                    case State.ReadyToTake: return result != null ? $"Take {result.DisplayName}" : objectName;
                    default: return objectName;
                }
            }
        }

        public bool CanInteract => state != State.Done;

        private void Awake()
        {
            inventory = FindAnyObjectByType<Inventory>();
            foreach (Ingredient ing in ingredients) totalNeeded += ing.amount;
            foreach (GameObject go in showWhenStarted) if (go != null) go.SetActive(false);

            if (fillVisual != null)
            {
                fillBasePos = fillVisual.localPosition;
                fillBaseScale = fillVisual.localScale;
                fillVisual.gameObject.SetActive(false);
            }
        }

        public void Interact(PlayerInteractor interactor)
        {
            switch (state)
            {
                case State.Collecting: TryAdd(); break;
                case State.ReadyToStart: StartCoroutine(Work()); break;
                case State.Working: GameMessages.Show(workingMessage); break;
                case State.ReadyToTake: Take(); break;
            }
        }

        public void OnFocusGained() { }

        public void OnFocusLost() { }

        // ---------- Adding ----------

        private void TryAdd()
        {
            ItemData selected = inventory.SelectedItem;
            if (selected == null) { GameMessages.Show(emptyHandsMessage); return; }

            Ingredient ing = Find(selected);
            if (ing == null) { GameMessages.Show(wrongItemMessage); return; }
            if (Count(selected) >= ing.amount) { GameMessages.Show(enoughMessage); return; }

            if (requireOrder)
            {
                Ingredient next = NextNeeded();
                if (next != null && next != ing)
                {
                    GameMessages.Show(string.Format(wrongOrderMessage, next.item.DisplayName.ToLower()));
                    return;
                }
            }

            inventory.Remove(selected);
            added[selected] = Count(selected) + 1;
            totalAdded++;

            if (totalAdded == 1) foreach (GameObject go in showWhenStarted) if (go != null) go.SetActive(true);
            UpdateFill();

            if (ing.addEffect != null)
            {
                Transform at = effectPoint != null ? effectPoint : transform;
                Instantiate(ing.addEffect, at.position, at.rotation);
            }

            if (totalAdded < totalNeeded)
            {
                if (totalNeeded > 1) GameMessages.Show(string.Format(addedMessage, selected.DisplayName, totalAdded, totalNeeded));
                return;
            }

            onEverythingIn?.Invoke();

            if (needsStarting) state = State.ReadyToStart;
            else if (workSeconds > 0f) StartCoroutine(Work());
            else Finish();
        }

        private void UpdateFill()
        {
            if (fillVisual == null) return;

            float p = totalNeeded > 0 ? (float)totalAdded / totalNeeded : 1f;
            fillVisual.gameObject.SetActive(totalAdded > 0);
            fillVisual.localPosition = fillBasePos - Vector3.up * fillStartDrop * (1f - p);
            fillVisual.localScale = fillBaseScale * Mathf.Lerp(fillStartScale, 1f, p);
        }

        // ---------- Working ----------

        private IEnumerator Work()
        {
            state = State.Working;
            GameMessages.Show(workingMessage);
            if (workSound != null) workSound.Play();

            for (float t = 0f; t < workSeconds; t += Time.deltaTime)
            {
                if (spinPart != null)
                {
                    // speeds up at the start, slows down at the end
                    float ease = Mathf.Clamp01(Mathf.Min(t, workSeconds - t) / 0.6f);
                    spinPart.Rotate(spinAxis, spinSpeed * ease * Time.deltaTime, Space.Self);
                }
                yield return null;
            }

            if (workSound != null) workSound.Stop();
            Finish();
        }

        private void Finish()
        {
            if (!string.IsNullOrEmpty(readyMessage)) GameMessages.Show(readyMessage);

            if (!string.IsNullOrEmpty(doneMilestone) && ProgressManager.Instance != null)
            {
                ProgressManager.Instance.Reach(doneMilestone);
            }

            state = result != null ? State.ReadyToTake : State.Done;
        }

        // ---------- Taking ----------

        private void Take()
        {
            if (!inventory.Add(result)) { GameMessages.Show(handsFullMessage); return; }

            foreach (GameObject go in hideWhenTaken) if (go != null) go.SetActive(false);
            state = State.Done;
            onTaken?.Invoke();
        }

        // ---------- Helpers ----------

        private Ingredient Find(ItemData item)
        {
            if (item == null) return null;
            foreach (Ingredient ing in ingredients) if (ing.item == item) return ing;
            return null;
        }

        private Ingredient NextNeeded()
        {
            foreach (Ingredient ing in ingredients) if (Count(ing.item) < ing.amount) return ing;
            return null;
        }

        private int Count(ItemData item) => item != null && added.TryGetValue(item, out int n) ? n : 0;

        private static string Capitalize(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);
    }
}