using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MemoryCrumbs.Player
{
    /// <summary>
    /// Drives a character model on the player (e.g. the pack's CI_Parent):
    /// walks when you walk, crouches when you crouch (pose made in code, so the shadow crouches too),
    /// and sits down properly on seats.
    /// Sitting borrows CI_Grandparent's "Sit" animation (both characters share the same humanoid rig).
    /// Put this on the character model, as a child of the Player.
    /// </summary>
    public class PlayerBody : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private Animator animator;
        [SerializeField] private string speedParameter = "Speed";
        [SerializeField] private float smoothing = 10f;
        [SerializeField] private bool shadowOnly = true;
        [Tooltip("Shrinks the head to nothing so the camera can never see inside it. " +
                 "Note: the shadow then has no head either, so try moving the body back first.")]
        [SerializeField] private bool hideHead;

        [Header("Crouching (the pack has no crouch animation, so the pose is made in code)")]
        [Tooltip("How far the hips go down when fully crouched.")]
        [SerializeField] private float crouchHipDrop = 0.42f;
        [Tooltip("How far the upper body leans forward when fully crouched (degrees).")]
        [SerializeField] private float crouchLean = 25f;
        [Tooltip("Turn this on if the knees bend backwards.")]
        [SerializeField] private bool flipKnees;

        [Header("Sitting")]
        [Tooltip("The \"Sit\" clip from CI_Grandparent (expand CI_Grandparent.fbx in the Project window).")]
        [SerializeField] private AnimationClip sitClip;
        [Tooltip("CI_Parent's unused clip that gets swapped for the sit clip.")]
        [SerializeField] private string clipToReplace = "Sweep";
        [SerializeField] private string sitStateName = "Sweep";
        [SerializeField] private string locomotionStateName = "Locomotion";
        [Tooltip("If the character's Animator has a bool with this name (CI_Grandparent has \"Sit\"), it is switched on while sitting.")]
        [SerializeField] private string sitBoolParameter = "Sit";
        [Tooltip("How far behind the eyes the body sits, so the camera stays in front of the face.")]
        [SerializeField] private float sitBackOffset = 0.15f;

        private int speedHash;
        private int sitBoolHash;
        private bool hasSitBool;
        private float speed;
        private Transform head;
        private Renderer[] renderers;
        private bool hiddenForCrouch;
        private bool seated;
        private Transform hips, spine;
        private Transform[] upperLegs, lowerLegs, feet;
        private float thighLength, shinLength;
        private Vector3 standLocalPosition;
        private Quaternion standLocalRotation;

        private void Awake()
        {
            if (player == null) player = GetComponentInParent<PlayerController>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            speedHash = Animator.StringToHash(speedParameter);
            sitBoolHash = Animator.StringToHash(sitBoolParameter);
            hasSitBool = HasBoolParameter(sitBoolParameter);

            if (animator != null && animator.isHuman)
            {
                head = animator.GetBoneTransform(HumanBodyBones.Head);
                hips = animator.GetBoneTransform(HumanBodyBones.Hips);
                spine = animator.GetBoneTransform(HumanBodyBones.Spine);
                upperLegs = new[] { animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg), animator.GetBoneTransform(HumanBodyBones.RightUpperLeg) };
                lowerLegs = new[] { animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg), animator.GetBoneTransform(HumanBodyBones.RightLowerLeg) };
                feet = new[] { animator.GetBoneTransform(HumanBodyBones.LeftFoot), animator.GetBoneTransform(HumanBodyBones.RightFoot) };

                if (upperLegs[0] != null && lowerLegs[0] != null && feet[0] != null)
                {
                    thighLength = Vector3.Distance(upperLegs[0].position, lowerLegs[0].position);
                    shinLength = Vector3.Distance(lowerLegs[0].position, feet[0].position);
                }
            }

            renderers = GetComponentsInChildren<Renderer>();
            SetShadowOnly(shadowOnly);
            SetUpSitClip();
        }

        // Swap the unused "Sweep" animation for the "Sit" animation, without editing the Animator.
        private void SetUpSitClip()
        {
            if (sitClip == null || animator == null || animator.runtimeAnimatorController == null) return;

            var overrides = new AnimatorOverrideController(animator.runtimeAnimatorController);
            var clips = new List<KeyValuePair<AnimationClip, AnimationClip>>();
            overrides.GetOverrides(clips);

            for (int i = 0; i < clips.Count; i++)
            {
                if (clips[i].Key != null && clips[i].Key.name.Contains(clipToReplace))
                {
                    clips[i] = new KeyValuePair<AnimationClip, AnimationClip>(clips[i].Key, sitClip);
                }
            }

            overrides.ApplyOverrides(clips);
            animator.runtimeAnimatorController = overrides;
        }

        private void Update()
        {
            if (player == null || animator == null || seated) return;

            Vector3 v = player.Velocity;
            float target = new Vector2(v.x, v.z).magnitude;
            speed = Mathf.Lerp(speed, target, 1f - Mathf.Exp(-smoothing * Time.deltaTime));
            animator.SetFloat(speedHash, speed);

            // While crouching the body only casts its shadow (the camera would be inside the bent body).
            // Hidden until fully back up, so the camera never passes through the body (and its arms).
            bool hide = player.CrouchAmount > 0.01f;
            if (hide != hiddenForCrouch)
            {
                hiddenForCrouch = hide;
                SetShadowOnly(shadowOnly || hide);
            }
        }

        // After the animation has posed the body, so the animation can't undo it.
        private void LateUpdate()
        {
            if (!seated && player != null) ApplyCrouchPose(player.CrouchAmount);

            if (hideHead && head != null)
            {
                head.localScale = Vector3.one * 0.001f;
            }
        }

        // Bends the animated pose into a crouch: hips down, knees forward, shins back, feet flat, back leaning forward.
        private void ApplyCrouchPose(float amount)
        {
            if (amount <= 0.001f || hips == null || thighLength <= 0f || shinLength <= 0f) return;

            Vector3 right = transform.right;
            float drop = crouchHipDrop * amount;

            // How far the legs must fold so the feet stay on the floor when the hips are lower.
            float legLength = thighLength + shinLength;
            float reach = Mathf.Clamp(legLength - drop, legLength * 0.3f, legLength);
            float angle = Mathf.Acos(reach / legLength) * Mathf.Rad2Deg;   // thigh forward, shin back by the same angle
            float knee = flipKnees ? -1f : 1f;

            hips.position += Vector3.down * drop;

            for (int i = 0; i < 2; i++)
            {
                if (upperLegs[i] == null || lowerLegs[i] == null) continue;

                upperLegs[i].rotation = Quaternion.AngleAxis(-angle * knee, right) * upperLegs[i].rotation;
                lowerLegs[i].rotation = Quaternion.AngleAxis(2f * angle * knee, right) * lowerLegs[i].rotation;
                if (feet[i] != null) feet[i].rotation = Quaternion.AngleAxis(-angle * knee, right) * feet[i].rotation;
            }

            if (spine != null) spine.rotation = Quaternion.AngleAxis(crouchLean * amount, right) * spine.rotation;
        }

        /// <summary>Called by Seat: puts the body on the chair in a sitting pose.</summary>
        public void SitAt(Vector3 eyePosition, Vector3 facing, float floorY)
        {
            seated = true;
            standLocalPosition = transform.localPosition;
            standLocalRotation = transform.localRotation;

            Vector3 forward = Vector3.ProjectOnPlane(facing, Vector3.up).normalized;
            Vector3 position = new Vector3(eyePosition.x, floorY, eyePosition.z) - forward * sitBackOffset;
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(forward, Vector3.up));

            if (animator != null && (sitClip != null || hasSitBool))
            {
                animator.SetFloat(speedHash, 0f);
                if (hasSitBool) animator.SetBool(sitBoolHash, true);
                animator.CrossFadeInFixedTime(sitStateName, 0.25f);
                SetShadowOnly(shadowOnly);
            }
            else
            {
                SetShadowOnly(true); // no sit animation: just show the shadow
            }
        }

        /// <summary>Called by Seat when standing up again.</summary>
        public void Stand()
        {
            if (!seated) return;

            seated = false;
            transform.localPosition = standLocalPosition;
            transform.localRotation = standLocalRotation;

            if (animator != null)
            {
                if (hasSitBool) animator.SetBool(sitBoolHash, false);
                animator.CrossFadeInFixedTime(locomotionStateName, 0.2f);
            }
            SetShadowOnly(shadowOnly);
        }

        private bool HasBoolParameter(string parameterName)
        {
            if (animator == null || string.IsNullOrEmpty(parameterName)) return false;

            foreach (AnimatorControllerParameter p in animator.parameters)
            {
                if (p.type == AnimatorControllerParameterType.Bool && p.name == parameterName) return true;
            }

            return false;
        }

        private void SetShadowOnly(bool on)
        {
            foreach (Renderer r in renderers)
            {
                r.shadowCastingMode = on ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            }
        }
    }
}