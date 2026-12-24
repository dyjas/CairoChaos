using UnityEngine;
using UnityEngine.InputSystem;
using LostPassenger.Core;

namespace LostPassenger.Roguelike
{
    /// <summary>
    /// Megabonk-style 3D arcade movement:
    /// Run (WASD), Jump + Double Jump (Space, generous coyote time),
    /// Ground Slam "BONK!" (C or Left-Click midair), Dash / Air-Dash (Left Shift).
    /// Pure InputSystem_Actions — zero direct device reads.
    /// </summary>
    public class ArenaPlayer : MonoBehaviour
    {
        public InputActionAsset inputActions;
        public float baseSpeed = 7.9f;
        public float sprintMult = 1.15f;
        public float turnSpeed = 16f;
        public float dashSpeed = 25f;
        public float dashDuration = 0.19f;
        public float baseDashCooldown = 1.25f;

        [Header("Jump & Ground Slam")]
        public float jumpVelocity = 12.6f;
        public float doubleJumpVelocity = 11.4f;
        public float gravity = 31f;
        public float slamVelocity = -34f;
        public float coyoteTime = 0.16f;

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
        public bool IsGrounded => heightAboveGround <= 0.03f && verticalVel <= 0f;
        public bool IsSlamming => isSlamming;
        public float HeightAboveGround => heightAboveGround;
        public float DashCooldownRemaining => Mathf.Max(0f, dashCooldownTimer);

        private InputAction moveAction;
        private InputAction sprintAction;
        private InputAction jumpAction;
        private InputAction crouchAction;
        private InputAction attackAction;

        private Vector3 lastMoveDir = Vector3.forward;
        private Vector3 dashDir;
        private Vector3 boostVel;
        private float dashTimer;
        private float dashCooldownTimer;
        private float heightAboveGround;
        private float verticalVel;
        private float coyoteTimer;
        private int airJumpsLeft = 1;
        private bool isSlamming;
        private float maxAirHeight;
        private float gaitPhase;
        private float blendedSpeed;
        private float squashTimer;
        private float stretchTimer;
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
            crouchAction = map.FindAction("Crouch", false);
            attackAction = map.FindAction("Attack", false);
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
                sprintAction.Enable();
            }
            if (jumpAction != null)
            {
                jumpAction.performed += OnJumpPerformed;
                jumpAction.Enable();
            }
            if (crouchAction != null)
            {
                crouchAction.performed += OnSlamPerformed;
                crouchAction.Enable();
            }
            if (attackAction != null)
            {
                attackAction.performed += OnSlamPerformed;
                attackAction.Enable();
            }
        }

        private void OnDisable()
        {
            if (moveAction != null)
            {
                moveAction.performed -= OnMovePerformed;
                moveAction.canceled -= OnMoveCanceled;
            }
            if (sprintAction != null) sprintAction.performed -= OnSprintPerformed;
            if (jumpAction != null) jumpAction.performed -= OnJumpPerformed;
            if (crouchAction != null) crouchAction.performed -= OnSlamPerformed;
            if (attackAction != null) attackAction.performed -= OnSlamPerformed;
        }

        private void OnMovePerformed(InputAction.CallbackContext ctx) => moveInput = Vector2.ClampMagnitude(ctx.ReadValue<Vector2>(), 1f);
        private void OnMoveCanceled(InputAction.CallbackContext ctx) => moveInput = Vector2.zero;
        private void OnSprintPerformed(InputAction.CallbackContext ctx) => TriggerDash();
        private void OnJumpPerformed(InputAction.CallbackContext ctx) => TriggerJump();
        private void OnSlamPerformed(InputAction.CallbackContext ctx) => TriggerGroundSlam();

        public void SetMoveInput(Vector2 value) => moveInput = Vector2.ClampMagnitude(value, 1f);
        public void TriggerHitSquash() { squashTimer = 0.22f; }

        public void ApplyBoost(Vector3 dir, float strength)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) dir = transform.forward;
            boostVel = dir.normalized * strength;
            squashTimer = 0.2f;
        }

        public void ApplyBounce(float heightVel, Vector3 horizBoost)
        {
            isSlamming = false;
            verticalVel = heightVel;
            heightAboveGround = Mathf.Max(heightAboveGround, 0.12f);
            airJumpsLeft = 1;
            maxAirHeight = Mathf.Max(maxAirHeight, 3.2f);
            horizBoost.y = 0f;
            boostVel += horizBoost;
            stretchTimer = 0.26f;
        }

        public void TriggerJump()
        {
            var dir = ArenaDirector.Instance;
            if (dir == null || dir.State != ArenaState.Running) return;

            if (coyoteTimer > 0f)
            {
                isSlamming = false;
                coyoteTimer = 0f;
                verticalVel = jumpVelocity;
                heightAboveGround = Mathf.Max(heightAboveGround, 0.05f);
                airJumpsLeft = 1;
                stretchTimer = 0.18f;
                dir.OnPeterJump(transform.position, false);
            }
            else if (airJumpsLeft > 0)
            {
                isSlamming = false;
                airJumpsLeft--;
                verticalVel = doubleJumpVelocity;
                stretchTimer = 0.2f;
                dir.OnPeterJump(transform.position, true);
            }
        }

        public void TriggerGroundSlam()
        {
            var dir = ArenaDirector.Instance;
            if (dir == null || dir.State != ArenaState.Running) return;
            if (heightAboveGround < 0.65f || isSlamming) return;

            isSlamming = true;
            dashTimer = 0f;
            verticalVel = slamVelocity;
            stretchTimer = 0.18f;
        }

        public void TriggerDash()
        {
            var dir = ArenaDirector.Instance;
            if (dir == null || dir.State != ArenaState.Running) return;
            if (dashTimer > 0f || dashCooldownTimer > 0f) return;

            Vector3 rawMove = new Vector3(moveInput.x, 0f, moveInput.y);
            Vector3 desired = (dir.cameraRig != null)
                ? Quaternion.Euler(0f, dir.cameraRig.Yaw, 0f) * rawMove
                : rawMove;
            dashDir = desired.sqrMagnitude > 0.05f ? desired.normalized : lastMoveDir;
            dashTimer = dashDuration + dir.SandalsDashBonus * 0.04f;
            dashCooldownTimer = Mathf.Max(0.55f, baseDashCooldown / dir.FireRateMultiplier);
            isSlamming = false;
            if (heightAboveGround > 0.1f && verticalVel < 1.5f) verticalVel = 1.5f;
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
            else if (!isSlamming)
            {
                Vector3 raw = new Vector3(moveInput.x, 0f, moveInput.y);
                Vector3 move = (dir.cameraRig != null)
                    ? Quaternion.Euler(0f, dir.cameraRig.Yaw, 0f) * raw
                    : raw;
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

            // Vertical arc + Coyote time + Ground Slam impact!
            bool wasAirborne = heightAboveGround > 0.03f;
            if (wasAirborne || verticalVel > 0f)
            {
                coyoteTimer = Mathf.Max(0f, coyoteTimer - dt);
                if (!isSlamming) verticalVel -= gravity * dt;
                heightAboveGround += verticalVel * dt;
                if (heightAboveGround > maxAirHeight) maxAirHeight = heightAboveGround;

                if (heightAboveGround <= 0f)
                {
                    bool didSlam = isSlamming;
                    float peak = maxAirHeight;
                    heightAboveGround = 0f;
                    verticalVel = 0f;
                    isSlamming = false;
                    airJumpsLeft = 1;
                    coyoteTimer = coyoteTime;
                    maxAirHeight = 0f;
                    squashTimer = didSlam ? 0.28f : 0.16f;
                    if (didSlam)
                        dir.OnGroundSlam(transform.position, Mathf.Clamp(peak, 1.5f, 8f));
                }
            }
            else
            {
                coyoteTimer = coyoteTime;
                airJumpsLeft = 1;
            }

            boostVel = Vector3.Lerp(boostVel, Vector3.zero, Mathf.Clamp01((heightAboveGround > 0.1f ? 1.8f : 4.2f) * dt));
            Vector3 next = transform.position + (vel + boostVel) * dt;
            next.x = Mathf.Clamp(next.x, -dir.arenaHalfWidth + 1.4f, dir.arenaHalfWidth - 1.4f);
            next.z = Mathf.Clamp(next.z, -dir.arenaHalfLength + 1.4f, dir.arenaHalfLength - 1.4f);
            next.y = dir.SampleGroundY(next) + 0.02f + heightAboveGround;
            transform.position = next;

            blendedSpeed = Mathf.MoveTowards(blendedSpeed, mag, dt * 7f);
            AnimateRig(dt);
        }

        private void AnimateRig(float dt)
        {
            if (blendedSpeed > 0.02f && heightAboveGround < 0.1f)
                gaitPhase += dt * 16f * Mathf.Max(0.5f, blendedSpeed);

            float idleBob = Mathf.Sin(Time.unscaledTime * 3.2f) * 0.03f * (1f - blendedSpeed);
            float runBob = Mathf.Abs(Mathf.Sin(gaitPhase)) * 0.085f * blendedSpeed;

            if (torsoPivot != null)
            {
                torsoPivot.localPosition = baseTorsoPos + new Vector3(0f, heightAboveGround < 0.1f ? idleBob + runBob : 0f, 0f);
                float pitch = isSlamming ? 42f : (dashTimer > 0f ? 28f : (heightAboveGround > 0.15f ? -12f : 11f * blendedSpeed));
                torsoPivot.localRotation = Quaternion.Euler(pitch, 0f, Mathf.Sin(gaitPhase * 0.5f) * 6.5f * blendedSpeed);
            }

            float airSpread = heightAboveGround > 0.15f ? 32f : 0f;
            float swing = Mathf.Sin(gaitPhase) * 46f * blendedSpeed;
            if (leftLeg != null) leftLeg.localRotation = Quaternion.Euler(heightAboveGround > 0.15f ? -26f : swing, 0f, 0f);
            if (rightLeg != null) rightLeg.localRotation = Quaternion.Euler(heightAboveGround > 0.15f ? 22f : -swing, 0f, 0f);
            if (leftArm != null) leftArm.localRotation = Quaternion.Euler(-swing * 0.85f, 0f, 10f + airSpread);
            if (rightArm != null) rightArm.localRotation = Quaternion.Euler(swing * 0.85f, 0f, -10f - airSpread);
            if (backpack != null) backpack.localPosition = basePackPos + new Vector3(0f, Mathf.Sin(gaitPhase - 0.8f) * 0.045f * blendedSpeed, 0f);

            if (visualRoot != null)
            {
                if (squashTimer > 0f)
                {
                    squashTimer -= dt;
                    float s = Mathf.Clamp01(squashTimer / 0.24f) * 0.30f;
                    visualRoot.localScale = new Vector3(baseVisualScale.x * (1f + s), baseVisualScale.y * (1f - s * 0.9f), baseVisualScale.z * (1f + s));
                }
                else if (stretchTimer > 0f)
                {
                    stretchTimer -= dt;
                    float s = Mathf.Clamp01(stretchTimer / 0.2f) * 0.22f;
                    visualRoot.localScale = new Vector3(baseVisualScale.x * (1f - s * 0.65f), baseVisualScale.y * (1f + s), baseVisualScale.z * (1f - s * 0.65f));
                }
                else
                {
                    visualRoot.localScale = Vector3.Lerp(visualRoot.localScale, baseVisualScale, Mathf.Clamp01(dt * 12f));
                }
            }
        }
    }
}
