using TMPro;
using UnityEngine;

namespace MemoryCrumbs.Puzzles
{
    /// <summary>
    /// One number wheel (0–9) of a code lock. Turns smoothly when stepped.
    /// Needs a collider so it can be clicked.
    /// </summary>
    public class CodeDial : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [Header("Value")]
        [SerializeField, Range(0, 9)] private int startValue;

        [Header("Turning")]
        [Tooltip("Local axis the dial spins around. For a Cylinder this is Y (0, 1, 0).")]
        [SerializeField] private Vector3 rotationAxis = Vector3.up;
        [SerializeField] private float degreesPerStep = 36f;
        [SerializeField] private float turnSpeed = 12f;

        [Header("Visuals")]
        [Tooltip("Optional text showing the current number (until the dial has a real texture).")]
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
            Value = startValue;
            currentAngle = targetAngle = Value * degreesPerStep;
            ApplyRotation();

            rend = GetComponent<Renderer>();
            if (rend != null && rend.material.HasProperty(BaseColorId))
            {
                normalColor = rend.material.GetColor(BaseColorId);
            }

            UpdateLabel();
        }

        private void Update()
        {
            if (Mathf.Approximately(currentAngle, targetAngle)) return;

            currentAngle = Mathf.Lerp(currentAngle, targetAngle, 1f - Mathf.Exp(-turnSpeed * Time.deltaTime));
            if (Mathf.Abs(targetAngle - currentAngle) < 0.05f) currentAngle = targetAngle;

            ApplyRotation();
        }

        /// <summary>+1 = next number, -1 = previous number.</summary>
        public void Step(int direction)
        {
            direction = direction >= 0 ? 1 : -1;
            Value = (Value + direction + 10) % 10;
            targetAngle += direction * degreesPerStep;
            UpdateLabel();
        }

        public void SetHighlighted(bool highlighted)
        {
            if (rend == null || !rend.material.HasProperty(BaseColorId)) return;

            rend.material.SetColor(BaseColorId, highlighted ? highlightColor : normalColor);
        }

        private void ApplyRotation()
        {
            transform.localRotation = baseRotation * Quaternion.AngleAxis(currentAngle, rotationAxis);
        }

        private void UpdateLabel()
        {
            if (label != null) label.text = Value.ToString();
        }
    }
}