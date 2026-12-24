using UnityEngine;
using UnityEngine.InputSystem;
using LostPassenger.Core;

namespace LostPassenger.Roguelike
{
    /// <summary>
    /// Snappy top-down 3D movement + procedural slapstick gait for Peter Rubclub in the roguelike arena.
    /// Zero direct device reads: uses InputSystem_Actions Player/Move and Player/Sprint.
    /// </summary>
    public class ArenaPlayer : MonoBehaviour
    {
        public InputActionAsset inputActions;
        public float baseSpeed = 7.4f;
        public float sprintMult = 1.28f;
        public float turnSpeed = 16f;

        [Header("Procedural Rig Parts")]
        public Transform visualRoot;
        public Transform torsoPivot;
        public Transform leftArm;
        public Transform rightArm;
        public Transform leftLeg;
        public Transform rightLeg;
        public Transform backpack;

        [Header("Live Input (writable by touch UI & tests)")]
        public Vector2 moveInput;
        public bool sprintInput;

        private InputAction moveAction;
        private InputAction sprintAction;
        private float gaitPhase;
        private float blendedSpeed;
        private float squashTimer;
        private float invulnFlash;
        private Vector3 baseTorsoPos;
        private Vector3 basePackPos;
        private Vector3 baseVisualScale = Vector3.one;

        private void Awake()
        {
            if (torsoPivot != null) baseTorsoPos = torsoPivot.localPosition;
            if (backpack != null) basePackPos = backpack.localPosition;
            if (visualRoot != null) baseVisualScale = visualRoot.localScale;
            BindActions();
        }

        private void BindActions()
        {
            if (inputActions == null) return;
            var map = inputActions.FindActionMap("Player", false);
            if (map == null) return;
            moveAction = map.FindAction("Move", false);
            sprintAction = map.FindAction("Sprint", false);
        }

        private void OnEnable()
        {
            BindActions();
            if (moveAction != null)
            {
                moveAction.performed += OnMovePerformed;
                moveAction.canceled += OnMoveCanceled;
                moveAction.Enable();
            }
            if (sprintAction != null)
            {
                sprintAction.performed += OnSprintPerformed;
                sprintAction.canceled += OnSprintCanceled;
                sprintAction.Enable();
            }
        }

        private void OnDisable()
        {
            if (moveAction != null)
            {
                moveAction.performed -= OnMovePerformed;
                moveAction.canceled -= OnMoveCanceled;
            }
            if (sprintAction != null)
            {
                sprintAction.performed -= OnSprintPerformed;
                sprintAction.canceled -= OnSprintCanceled;
            }
        }

        private void OnMovePerformed(InputAction.CallbackContext ctx) => moveInput = Vector2.ClampMagnitude(ctx.ReadValue<Vector2>(), 1f);
        private void OnMoveCanceled(InputAction.CallbackContext ctx) => moveInput = Vector2.zero;
        private void OnSprintPerformed(InputAction.CallbackContext ctx) => sprintInput = true;
        private void OnSprintCanceled(InputAction.CallbackContext ctx) => sprintInput = false;

        public void SetMoveInput(Vector2 value) => moveInput = Vector2.ClampMagnitude(value, 1f);
        public void TriggerHitSquash() { squashTimer = 0.22f; invulnFlash = 0.3f; }

        private void Update()
        {
            var dir = ArenaDirector.Instance;
            float dt = Time.deltaTime;

            if (dir == null || dir.State != ArenaState.Running)
            {
                // Gentle idle breathing even on Title/LevelUp
                blendedSpeed = Mathf.MoveTowards(blendedSpeed, 0f, Time.unscaledDeltaTime * 5f);
                AnimateRig(Time.unscaledDeltaTime, 0f);
                return;
            }

            Vector3 move = new Vector3(moveInput.x, 0f, moveInput.y);
            float mag = Mathf.Clamp01(move.magnitude);
            if (mag > 0.04f)
            {
                move.Normalize();
                float spd = baseSpeed * dir.SpeedMultiplier * (sprintInput ? sprintMult : 1f);
                Vector3 next = transform.position + move * (spd * dt);
                next.x = Mathf.Clamp(next.x, -dir.arenaHalfWidth + 1.2f, dir.arenaHalfWidth - 1.2f);
                next.z = Mathf.Clamp(next.z, -dir.arenaHalfLength + 1.2f, dir.arenaHalfLength - 1.2f);
                next.y = 0.02f;
                transform.position = next;

                Quaternion look = Quaternion.LookRotation(move, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, look, Mathf.Clamp01(turnSpeed * dt));
            }

            blendedSpeed = Mathf.MoveTowards(blendedSpeed, mag, dt * 6f);
            AnimateRig(dt, mag);
        }

        private void AnimateRig(float dt, float targetSpeed)
        {
            if (blendedSpeed > 0.02f)
                gaitPhase += dt * 15f * Mathf.Max(0.5f, blendedSpeed);

            float idleBob = Mathf.Sin(Time.unscaledTime * 3.2f) * 0.03f * (1f - blendedSpeed);
            float runBob = Mathf.Abs(Mathf.Sin(gaitPhase)) * 0.08f * blendedSpeed;

            if (torsoPivot != null)
            {
                torsoPivot.localPosition = baseTorsoPos + new Vector3(0f, idleBob + runBob, 0f);
                torsoPivot.localRotation = Quaternion.Euler(11f * blendedSpeed, 0f, Mathf.Sin(gaitPhase * 0.5f) * 6f * blendedSpeed);
            }

            float swing = Mathf.Sin(gaitPhase) * 44f * blendedSpeed;
            if (leftLeg != null) leftLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);
            if (rightLeg != null) rightLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);
            if (leftArm != null) leftArm.localRotation = Quaternion.Euler(-swing * 0.85f, 0f, 10f);
            if (rightArm != null) rightArm.localRotation = Quaternion.Euler(swing * 0.85f, 0f, -10f);
            if (backpack != null) backpack.localPosition = basePackPos + new Vector3(0f, Mathf.Sin(gaitPhase - 0.8f) * 0.045f * blendedSpeed, 0f);

            if (visualRoot != null)
            {
                if (squashTimer > 0f)
                {
                    squashTimer -= dt;
                    float s = Mathf.Clamp01(squashTimer / 0.22f) * 0.25f;
                    visualRoot.localScale = new Vector3(baseVisualScale.x * (1f + s), baseVisualScale.y * (1f - s), baseVisualScale.z * (1f + s));
                }
                else
                {
                    visualRoot.localScale = Vector3.Lerp(visualRoot.localScale, baseVisualScale, Mathf.Clamp01(dt * 12f));
                }

                if (invulnFlash > 0f)
                {
                    invulnFlash -= dt;
                }
            }
        }
    }
}
