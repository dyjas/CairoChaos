using UnityEngine;
using UnityEngine.InputSystem;

namespace LostPassenger.Roguelike
{
    /// <summary>
    /// Dual-mode camera:
    /// Default = Megabonk Hero Cam (low, dynamic, cinematic chase behind Peter with FOV kick!).
    /// Press E (Player/Interact) anytime to toggle Classic Overhead!
    /// </summary>
    public class ArenaCameraRig : MonoBehaviour
    {
        public Transform target;
        public InputActionAsset inputActions;
        public bool useHeroCam = true;

        public Vector3 heroOffset = new Vector3(0f, 5.8f, -10.2f);
        public Vector3 overheadOffset = new Vector3(0f, 14.5f, -12.5f);
        public Vector3 titleOffset = new Vector3(-5.8f, 7.6f, -12.5f);
        public float smoothSpeed = 6.8f;

        private Camera cam;
        private InputAction interactAction;
        private float shakeAmp;
        private float dynamicZoom = 1f;
        private float baseFov = 58f;
        private float fovPunch;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            if (cam != null) baseFov = cam.fieldOfView;
        }

        private void OnEnable()
        {
            if (inputActions != null)
            {
                var map = inputActions.FindActionMap("Player", false);
                interactAction = map?.FindAction("Interact", false);
                if (interactAction != null)
                {
                    interactAction.performed += OnToggleCam;
                    interactAction.Enable();
                }
            }
        }

        private void OnDisable()
        {
            if (interactAction != null)
                interactAction.performed -= OnToggleCam;
        }

        private void OnToggleCam(InputAction.CallbackContext ctx) => ToggleCameraMode();

        public void ToggleCameraMode()
        {
            useHeroCam = !useHeroCam;
            fovPunch = 6f;
            var dir = ArenaDirector.Instance;
            if (dir != null && dir.State == ArenaState.Running)
                dir.NotifyBanner(useHeroCam ? "HERO CAM (E)" : "OVERHEAD CAM (E)", LostPassenger.Core.Palette.PropTealLight);
        }

        public void AddShake(float amount)
        {
            shakeAmp = Mathf.Min(1.25f, shakeAmp + amount);
        }

        public void AddFovPunch(float amount)
        {
            fovPunch = Mathf.Min(14f, fovPunch + amount);
        }

        private void LateUpdate()
        {
            if (target == null) return;
            var dir = ArenaDirector.Instance;
            bool isTitle = dir == null || dir.State == ArenaState.Ready;

            Vector3 desired;
            if (isTitle)
            {
                float yaw = Mathf.Sin(Time.unscaledTime * 0.25f) * 20f;
                Vector3 rotOffset = Quaternion.Euler(0f, yaw, 0f) * titleOffset;
                desired = target.position + rotOffset;
                transform.position = Vector3.Lerp(transform.position, desired, Mathf.Clamp01(Time.unscaledDeltaTime * 3.5f));
                transform.LookAt(target.position + new Vector3(0f, 1.5f, 3.0f));
                if (cam != null) cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, baseFov, Time.unscaledDeltaTime * 4f);
            }
            else
            {
                Vector3 activeOffset = useHeroCam ? heroOffset : overheadOffset;
                float boostFactor = 1f;
                if (dir.peter != null)
                {
                    if (dir.peter.IsDashing) boostFactor = 1.16f;
                    else if (dir.peter.HeightAboveGround > 1.5f) boostFactor = 1.18f;
                }
                if (dir.ActiveBoss != null) boostFactor = Mathf.Max(boostFactor, 1.14f);

                dynamicZoom = Mathf.Lerp(dynamicZoom, boostFactor, Mathf.Clamp01(Time.unscaledDeltaTime * 3.8f));
                desired = target.position + activeOffset * dynamicZoom;
                Vector3 pos = Vector3.Lerp(transform.position, desired, Mathf.Clamp01(Time.unscaledDeltaTime * smoothSpeed));
                if (shakeAmp > 0.001f)
                {
                    pos += Random.insideUnitSphere * shakeAmp;
                    shakeAmp = Mathf.MoveTowards(shakeAmp, 0f, Time.unscaledDeltaTime * 3.6f);
                }
                transform.position = pos;
                Vector3 lookAt = useHeroCam ? target.position + new Vector3(0f, 1.65f, 2.2f) : target.position + Vector3.up * 0.9f;
                transform.LookAt(lookAt);

                if (cam != null)
                {
                    fovPunch = Mathf.MoveTowards(fovPunch, 0f, Time.unscaledDeltaTime * 22f);
                    float targetFov = (useHeroCam ? baseFov + 4f : baseFov) + (dir.peter != null && dir.peter.IsDashing ? 8f : 0f) + fovPunch;
                    cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, Time.unscaledDeltaTime * 8f);
                }
            }
        }
    }
}
