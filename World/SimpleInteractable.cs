using MemoryCrumbs.Interaction;
using MemoryCrumbs.UI;
using UnityEngine;
using UnityEngine.Events;

namespace MemoryCrumbs.World
{
    /// <summary>
    /// Makes any object in the house react to E, so the world doesn't feel dead:
    /// a short line of text (a little memory of grandma), a sound, lights on/off, or any UnityEvent.
    /// Put it on the object that has the collider (for the pack's furniture: the prefab's root).
    /// </summary>
    public class SimpleInteractable : MonoBehaviour, IInteractable
    {
        public enum LineOrder { InOrder, Random }

        [Header("Prompt")]
        [Tooltip("e.g. \"Look at\", \"Sit in\", \"Turn on\", \"Listen to\".")]
        [SerializeField] private string verb = "Look at";
        [SerializeField] private string objectName = "clock";

        [Header("Text (optional)")]
        [Tooltip("Shown one at a time as a message. In order: the last line repeats once all were shown.")]
        [SerializeField, TextArea(1, 3)] private string[] lines;
        [SerializeField] private LineOrder order = LineOrder.InOrder;

        [Header("Sound (optional)")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip[] clips;
        [Tooltip("Pressing E again while the sound plays stops it (good for the radio or a music box).")]
        [SerializeField] private bool secondPressStopsSound;

        [Header("Lights (optional)")]
        [SerializeField] private bool toggleLights;
        [Tooltip("Empty = every Light inside this object (the pack's lamps already have one).")]
        [SerializeField] private Light[] lights;
        [SerializeField] private string onVerb = "Turn off";
        [SerializeField] private string offVerb = "Turn on";

        [Header("Anything else")]
        [SerializeField] private UnityEvent onInteract;

        private int lineIndex;
        private bool lightsOn = true;

        public string InteractionPrompt
        {
            get
            {
                if (toggleLights) return $"{(lightsOn ? onVerb : offVerb)} {objectName}";
                return $"{verb} {objectName}";
            }
        }

        public bool CanInteract => true;

        private void Awake()
        {
            if (toggleLights && (lights == null || lights.Length == 0))
            {
                lights = GetComponentsInChildren<Light>(true);
            }

            if (toggleLights && lights.Length > 0)
            {
                lightsOn = lights[0].enabled;
            }
        }

        public void Interact(PlayerInteractor interactor)
        {
            ShowLine();
            PlaySound();
            ToggleLights();
            onInteract?.Invoke();
        }

        public void OnFocusGained() { }

        public void OnFocusLost() { }

        private void ShowLine()
        {
            if (lines == null || lines.Length == 0) return;

            string line;
            if (order == LineOrder.Random)
            {
                line = lines[Random.Range(0, lines.Length)];
            }
            else
            {
                line = lines[Mathf.Min(lineIndex, lines.Length - 1)];
                lineIndex++;
            }

            GameMessages.Show(line);
        }

        private void PlaySound()
        {
            if (audioSource == null) return;

            if (secondPressStopsSound && audioSource.isPlaying)
            {
                audioSource.Stop();
                return;
            }

            if (clips != null && clips.Length > 0)
            {
                audioSource.clip = clips[Random.Range(0, clips.Length)];
            }

            if (audioSource.clip != null) audioSource.Play();
        }

        private void ToggleLights()
        {
            if (!toggleLights || lights == null) return;

            lightsOn = !lightsOn;
            foreach (Light l in lights)
            {
                if (l != null) l.enabled = lightsOn;
            }
        }
    }
}