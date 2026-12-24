using UnityEngine;
using UnityEngine.InputSystem;
using LostPassenger.Core;

namespace LostPassenger.Roguelike
{
    /// <summary>
    /// Snappy top-down 3D movement + Spacebar Dash/Dodge Roll + procedural slapstick gait.
    /// Zero direct device reads: uses InputSystem_Actions Player/Move, Player/Sprint, Player/Jump.
    /// </summary>
    public class ArenaPlayer : MonoBehaviour
    {
        public InputActionAsset inputActions;
        public float baseSpeed = 7.6f;
        public float sprintMult = 1.25f;
        public float turnSpeed = 16f;
        public float dashSpeed = 24f;
        public float dashDuration = 0.2f;
        public float baseDashCooldown = 1.45f;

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

        public bool IsDashing => dashTimer > 0f;
        public float DashCooldownRemaining => Mathf.Max(0f, dashCooldownTimer);

        private InputAction moveAction;
        private InputAction sprintAction;
        private InputAction jumpAction;

        private Vector3 lastMoveDir = Vector3.forward;
        private Vector3 dashDir;
        private Vector3 boostVel;
        private float dashTimer;
        private float dashCooldownTimer;
        private float gaitPhase;
        private float blendedSpeed;
        private float squashTimer;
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
            jumpAction = map.FindAction("Jump", false);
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
            if (jumpAction != null)
            {
                jumpAction.performed += OnDashPerformed;
                jumpAction.Enable();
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
            if (jumpAction != null)
            {
                jumpAction.performed -= OnDashPerformed;
            }
        }

        private void OnMovePerformed(InputAction.CallbackContext ctx) => moveInput = Vector2.ClampMagnitude(ctx.ReadValue<Vector2>(), 1f);
        private void OnMoveCanceled(InputAction.CallbackContext ctx) => moveInput = Vector2.zero;
        private void OnSprintPerformed(InputAction.CallbackContext ctx) => sprintInput = true;
        private void OnSprintCanceled(InputAction.CallbackContext ctx) => sprintInput = false;
        private void OnDashPerformed(InputAction.CallbackContext ctx) => TriggerDash();

        public void SetMoveInput(Vector2 value) => moveInput = Vector2.ClampMagnitude(value, 1f);
        public void TriggerHitSquash() { squashTimer = 0.22f; }

        public void ApplyBoost(Vector3 dir, float strength)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) dir = transform.forward;
            boostVel = dir.normalized * strength;
            squashTimer = 0.2f;
        }

        public void TriggerDash()
        {
            var dir = ArenaDirector.Instance;
            if (dir == null || dir.State != ArenaState.Running) return;
            if (dashTimer > 0f || dashCooldownTimer > 0f) return;

            Vector3 desired = new Vector3(moveInput.x, 0f, moveInput.y);
            dashDir = desired.sqrMagnitude > 0.05f ? desired.normalized : lastMoveDir;
            dashTimer = dashDuration + dir.SandalsDashBonus * 0.04f;
            dashCooldownTimer = Mathf.Max(0.55f, baseDashCooldown / dir.FireRateMultiplier);
            squashTimer = 0.16f;
            dir.OnPeterDash(transform.position, dashDir);
        }

        private void Update()
        {
            var dir = ArenaDirector.Instance;
            float dt = Time.deltaTime;

            if (dir == null || dir.State != ArenaState.Running)
            {
                blendedSpeed = Mathf.MoveTowards(blendedSpeed, 0f, Time.unscaledDeltaTime * 5f);
                AnimateRig(Time.unscaledDeltaTime);
                return;
            }

            if (dashCooldownTimer > 0f) dashCooldownTimer -= dt;

            Vector3 vel = Vector3.zero;
            float mag = 0f;

            if (dashTimer > 0f)
            {
                dashTimer -= dt;
                vel = dashDir * (dashSpeed + dir.SandalsDashBonus * 4f);
                mag = 1f;
                transform.rotation = Quaternion.LookRotation(dashDir, Vector3.up);
            }
            else
            {
                Vector3 move = new Vector3(moveInput.x, 0f, moveInput.y);
                mag = Mathf.Clamp01(move.magnitude);
                if (mag > 0.04f)
                {
                    move.Normalize();
                    lastMoveDir = move;
                    float spd = baseSpeed * dir.SpeedMultiplier * (sprintInput ? sprintMult : 1f);
                    vel = move * spd;
                    Quaternion look = Quaternion.LookRotation(move, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, look, Mathf.Clamp01(turnSpeed * dt));
                }
            }

            boostVel = Vector3.Lerp(boostVel, Vector3.zero, Mathf.Clamp01(4.2f * dt));
            Vector3 next = transform.position + (vel + boostVel) * dt;
            next.x = Mathf.Clamp(next.x, -dir.arenaHalfWidth + 1.4f, dir.arenaHalfWidth - 1.4f);
            next.z = Mathf.Clamp(next.z, -dir.arenaHalfLength + 1.4f, dir.arenaHalfLength - 1.4f);
            next.y = dir.SampleGroundY(next) + 0.02f;
            transform.position = next;

            blendedSpeed = Mathf.MoveTowards(blendedSpeed, mag, dt * 7f);
            AnimateRig(dt);
        }

        private void AnimateRig(float dt)
        {
            if (blendedSpeed > 0.02f)
                gaitPhase += dt * 16f * Mathf.Max(0.5f, blendedSpeed);

            float idleBob = Mathf.Sin(Time.unscaledTime * 3.2f) * 0.03f * (1f - blendedSpeed);
            float runBob = Mathf.Abs(Mathf.Sin(gaitPhase)) * 0.085f * blendedSpeed;

            if (torsoPivot != null)
            {
                torsoPivot.localPosition = baseTorsoPos + new Vector3(0f, idleBob + runBob, 0f);
                float pitch = dashTimer > 0f ? 28f : 11f * blendedSpeed;
                torsoPivot.localRotation = Quaternion.Euler(pitch, 0f, Mathf.Sin(gaitPhase * 0.5f) * 6.5f * blendedSpeed);
            }

            float swing = Mathf.Sin(gaitPhase) * 46f * blendedSpeed;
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
                    float s = Mathf.Clamp01(squashTimer / 0.22f) * 0.26f;
                    visualRoot.localScale = new Vector3(baseVisualScale.x * (1f + s), baseVisualScale.y * (1f - s), baseVisualScale.z * (1f + s));
                }
                else
                {
                    visualRoot.localScale = Vector3.Lerp(visualRoot.localScale, baseVisualScale, Mathf.Clamp01(dt * 12f));
                }
            }
        }
    }
}
