using TMPro;
using UnityEngine;

namespace MemoryCrumbs.Puzzles
{
    /// <summary>
    /// A clicky oven knob with fixed steps, e.g. temperature 100–250 °C in 10° steps, or time 5–90 minutes.
    /// Turns smoothly and can show its value on a label. Needs a collider so it can be clicked.
    /// </summary>
    public class OvenKnob : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [Header("Values")]
        [SerializeField] private int minValue = 100;
        [SerializeField] private int maxValue = 250;
        [SerializeField] private int step = 10;
        [SerializeField] private int startValue = 100;
        [Tooltip("Shown after the number, e.g. \"°C\" or \" min\".")]
        [SerializeField] private string unit = "°C";

        [Header("Turning")]
        [Tooltip("Local axis the knob turns around. Try (0, 0, 1) if it spins the wrong way.")]
        [SerializeField] private Vector3 rotationAxis = Vector3.forward;
        [SerializeField] private float degreesPerStep = 15f;
        [SerializeField] private float turnSpeed = 12f;

        [Header("Visuals")]
        [SerializeField] private TMP_Text label;
        [SerializeField] private Color highlightColor = new Color(1f, 0.85f, 0.6f);

        public int Value { get; private set; }

        private Quaternion baseRotation;
        private float currentAngle;
        private float targetAngle;
        private Renderer rend;
        private Color normalColor;

        private void Awake()
        {
            baseRotation = transform.localRotation;
            Value = Mathf.Clamp(startValue, minValue, maxValue);
            currentAngle = targetAngle = StepsFromMin() * degreesPerStep;
            Apply();

            rend = GetComponentInChildren<Renderer>();
            if (rend != null && rend.material.HasProperty(BaseColorId)) normalColor = rend.material.GetColor(BaseColorId);

            UpdateLabel();
        }

        private void Update()
        {
            if (Mathf.Approximately(currentAngle, targetAngle)) return;

            currentAngle = Mathf.Lerp(currentAngle, targetAngle, 1f - Mathf.Exp(-turnSpeed * Time.deltaTime));
            if (Mathf.Abs(targetAngle - currentAngle) < 0.05f) currentAngle = targetAngle;
            Apply();
        }

        /// <summary>+1 = one step up, -1 = one step down. Stops at the ends, like a real knob.</summary>
        public void Step(int direction)
        {
            int next = Mathf.Clamp(Value + (direction >= 0 ? step : -step), minValue, maxValue);
            if (next == Value) return;

            Value = next;
            targetAngle = StepsFromMin() * degreesPerStep;
            UpdateLabel();
        }

        public void SetHighlighted(bool on)
        {
            if (rend == null || !rend.material.HasProperty(BaseColorId)) return;
            rend.material.SetColor(BaseColorId, on ? highlightColor : normalColor);
        }

        private int StepsFromMin() => (Value - minValue) / Mathf.Max(1, step);

        private void Apply() => transform.localRotation = baseRotation * Quaternion.AngleAxis(currentAngle, rotationAxis);

        private void UpdateLabel()
        {
            if (label != null) label.text = $"{Value}{unit}";
        }
    }
}