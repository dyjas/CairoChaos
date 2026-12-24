using UnityEngine;
using UnityEngine.InputSystem;
using LostPassenger.Core;

namespace LostPassenger.Player
{
    /// <summary>
    /// Peter Rubclub's Input-System-driven slapstick movement controller.
    /// Zero direct device reads: binds to InputSystem_Actions Move/Sprint/Interact actions.
    /// Keeps a kinematic Rigidbody + trigger SphereCollider on the root so triggers always fire.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PeterController : MonoBehaviour
    {
        [Header("Input Actions")]
        public InputActionAsset inputActions;

        [Header("Tuning")]
        public float gravity = -24f;
        public float slipSpinSpeed = 420f;
        public float bumpRecoveryRate = 11f;
        public float maxVelocityX = 9.5f;

        [Header("Live Input (writable by touch UI & automated tests)")]
        public Vector2 moveInput;
        public bool sprintInput;

        public Vector3 CurrentVelocity { get; private set; }
        public float NormalizedSpeed { get; private set; }
        public bool IsMoving => CurrentVelocity.sqrMagnitude > 0.08f;
        public bool IsSlipping => slipTimer > 0f;
        public bool IsBumped => bumpInvulnTimer > 0f;
        public bool IsInBathroom { get; private set; }
        public int TriggerEnterCount { get; private set; }

        private CharacterController controller;
        private InputAction moveAction;
        private InputAction sprintAction;
        private InputAction interactAction;

        private Vector3 knockVelocity;
        private Vector3 slipSlideDirection;
        private float verticalVelocity;
        private float slipTimer;
        private float bumpInvulnTimer;
        private float reliefTimer;
        private Vector3 startPosition;
        private Quaternion startRotation;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            startPosition = transform.position;
            startRotation = transform.rotation;
            BindActions();
        }

        private void BindActions()
        {
            if (inputActions == null) return;
            var map = inputActions.FindActionMap("Player", false);
            if (map == null) return;
            moveAction = map.FindAction("Move", false);
            sprintAction = map.FindAction("Sprint", false);
            interactAction = map.FindAction("Interact", false);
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
            if (interactAction != null)
            {
                interactAction.Enable();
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

        private void OnMovePerformed(InputAction.CallbackContext ctx)
        {
            moveInput = Vector2.ClampMagnitude(ctx.ReadValue<Vector2>(), 1f);
        }

        private void OnMoveCanceled(InputAction.CallbackContext ctx)
        {
            moveInput = Vector2.zero;
        }

        private void OnSprintPerformed(InputAction.CallbackContext ctx)
        {
            sprintInput = true;
        }

        private void OnSprintCanceled(InputAction.CallbackContext ctx)
        {
            sprintInput = false;
        }

        public void SetMoveInput(Vector2 value)
        {
            moveInput = Vector2.ClampMagnitude(value, 1f);
        }

        public void SetSprintInput(bool value)
        {
            sprintInput = value;
        }

        public void ResetToStart()
        {
            controller.enabled = false;
            transform.position = startPosition;
            transform.rotation = startRotation;
            controller.enabled = true;
            moveInput = Vector2.zero;
            sprintInput = false;
            CurrentVelocity = Vector3.zero;
            knockVelocity = Vector3.zero;
            slipTimer = 0f;
            bumpInvulnTimer = 0f;
            reliefTimer = 0f;
            IsInBathroom = false;
        }

        private void Update()
        {
            var loop = GameLoop.Instance;
            if (loop == null || loop.State != RunState.Running)
            {
                CurrentVelocity = Vector3.zero;
                NormalizedSpeed = 0f;
                return;
            }

            float dt = Time.deltaTime;
            if (bumpInvulnTimer > 0f) bumpInvulnTimer -= dt;

            // Relief lock briefly pauses Peter inside the bathroom stall
            if (reliefTimer > 0f)
            {
                reliefTimer -= dt;
                loop.SetRelieving(true);
                CurrentVelocity = Vector3.zero;
                NormalizedSpeed = 0f;
                if (reliefTimer <= 0f)
                {
                    loop.SetRelieving(false);
                    loop.RegisterBathroomRelieved(transform.position);
                }
                return;
            }

            var cfg = loop.config;
            float baseWalk = cfg != null ? cfg.walkSpeed : 6.2f;
            float baseSprint = cfg != null ? cfg.sprintSpeed : 9.0f;
            float waddleMult = cfg != null ? cfg.waddleSpeedMultiplier : 0.58f;
            float turnSpeed = cfg != null ? cfg.turnSpeed : 14f;

            float speed = sprintInput ? baseSprint : baseWalk;
            if (loop.IsUrgentBladder) speed *= waddleMult;

            if (sprintInput && moveInput.sqrMagnitude > 0.05f && !IsInBathroom)
            {
                float mult = cfg != null ? cfg.bladderSprintMultiplier : 1.45f;
                float extraRate = cfg != null ? cfg.bladderFillPerSecond * (mult - 1f) : 1.1f;
                loop.AddBladder(extraRate * dt, silent: true);
            }

            Vector3 desired = new Vector3(moveInput.x, 0f, moveInput.y);
            if (desired.sqrMagnitude > 1f) desired.Normalize();

            Vector3 horizVel = desired * speed;

            if (slipTimer > 0f)
            {
                slipTimer -= dt;
                loop.SetSlipping(slipTimer > 0f);
                horizVel = Vector3.Lerp(slipSlideDirection * (baseWalk * 1.15f), desired * (baseWalk * 0.4f), 0.35f);
                transform.Rotate(0f, slipSpinSpeed * dt, 0f);
            }
            else if (desired.sqrMagnitude > 0.04f)
            {
                Quaternion targetRot = Quaternion.LookRotation(desired, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Mathf.Clamp01(turnSpeed * dt));
            }

            knockVelocity = Vector3.Lerp(knockVelocity, Vector3.zero, Mathf.Clamp01(bumpRecoveryRate * dt));
            Vector3 finalHoriz = horizVel + knockVelocity;

            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            else verticalVelocity += gravity * dt;

            Vector3 step = new Vector3(finalHoriz.x, verticalVelocity, finalHoriz.z) * dt;
            controller.Move(step);

            CurrentVelocity = new Vector3(finalHoriz.x, 0f, finalHoriz.z);
            NormalizedSpeed = Mathf.Clamp01(CurrentVelocity.magnitude / Mathf.Max(1f, baseSprint));
        }

        public void ApplyBump(Vector3 sourcePosition, float force = 12f)
        {
            if (bumpInvulnTimer > 0f) return;
            bumpInvulnTimer = 0.85f;
            Vector3 push = transform.position - sourcePosition;
            push.y = 0f;
            if (push.sqrMagnitude < 0.001f) push = -transform.forward;
            push.Normalize();
            knockVelocity = push * force;
            verticalVelocity = 5.5f;
            GameLoop.Instance?.RegisterSuitcaseBump(transform.position);
        }

        public void ApplyWetSlip()
        {
            if (slipTimer > 0f || bumpInvulnTimer > 0f) return;
            var cfg = GameLoop.Instance != null ? GameLoop.Instance.config : null;
            slipTimer = cfg != null ? cfg.wetFloorSlipSeconds : 1.1f;
            slipSlideDirection = CurrentVelocity.sqrMagnitude > 0.1f ? CurrentVelocity.normalized : transform.forward;
            GameLoop.Instance?.SetSlipping(true);
            GameLoop.Instance?.RegisterWetFloorSlip(transform.position);
        }

        public void BeginBathroomRelief()
        {
            if (reliefTimer > 0f || IsInBathroom) return;
            var loop = GameLoop.Instance;
            if (loop == null || loop.State != RunState.Running) return;
            if (loop.Bladder < 15f) return;
            IsInBathroom = true;
            reliefTimer = loop.config != null ? loop.config.bathroomReliefDuration : 1.6f;
            loop.SetRelieving(true);
            loop.RequestPopup("HOLD ON... PEEING!", transform.position + Vector3.up * 2.2f);
        }

        public void ClearBathroomFlag()
        {
            IsInBathroom = false;
        }

        private void OnTriggerEnter(Collider other)
        {
            TriggerEnterCount++;
        }
    }
}
