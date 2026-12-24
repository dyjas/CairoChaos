using UnityEngine;
using UnityEngine.InputSystem;

namespace LostPassenger.Roguelike
{
    /// <summary>
    /// Full 3D Megabonk Hero Camera + Classic Overhead toggle:
    /// - Hold Right-Click + drag (or Q/R keys) to orbit 360° & tilt around Peter!
    /// - Scroll wheel / trackpad to zoom in & out!
    /// - Tap E anytime to toggle between Hero Cam and Classic Overhead!
    /// Pure InputSystem actions (no Hold bug, no legacy Input calls).
    /// </summary>
    public class ArenaCameraRig : MonoBehaviour
    {
        public Transform target;
        public InputActionAsset inputActions;
        public bool useHeroCam = true;

        [Header("Offsets & Limits")]
        public float heroDistance = 11.5f;
        public float heroPitch = 28f;
        public float overheadDistance = 19.5f;
        public float overheadPitch = 50f;
        public Vector3 titleOffset = new Vector3(-5.8f, 7.6f, -12.5f);
        public float smoothSpeed = 8f;

        [Header("Orbit & Zoom Controls")]
        public float mouseSensitivity = 0.28f;
        public float keyOrbitSpeed = 115f;
        public float zoomSensitivity = 0.008f;
        public float minZoom = 0.55f;
        public float maxZoom = 1.85f;
        public float minPitch = 12f;
        public float maxPitch = 72f;

        public float Yaw => yaw;

        private Camera cam;
        private InputAction toggleCamAction;
        private InputAction rightClickAction;
        private InputAction lookAction;
        private InputAction scrollAction;
        private InputAction orbitLeftAction;
        private InputAction orbitRightAction;

        private float yaw;
        private float pitch = 28f;
        private float userZoom = 1f;
        private bool isRightDragging;
        private float shakeAmp;
        private float dynamicZoom = 1f;
        private float baseFov = 58f;
        private float fovPunch;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            if (cam != null) baseFov = cam.fieldOfView;
            pitch = useHeroCam ? heroPitch : overheadPitch;

            // Dedicated tap action for E (avoids the Hold interaction on default Player/Interact!)
            toggleCamAction = new InputAction("ToggleCam", InputActionType.Button, "<Keyboard>/e");
            toggleCamAction.performed += OnToggleCam;

            rightClickAction = new InputAction("OrbitHold", InputActionType.Button, "<Mouse>/rightButton");
            rightClickAction.performed += _ => isRightDragging = true;
            rightClickAction.canceled += _ => isRightDragging = false;

            lookAction = new InputAction("OrbitDelta", InputActionType.Value, "<Pointer>/delta");
            scrollAction = new InputAction("ZoomScroll", InputActionType.Value, "<Mouse>/scroll");
            orbitLeftAction = new InputAction("OrbitLeft", InputActionType.Button, "<Keyboard>/q");
            orbitRightAction = new InputAction("OrbitRight", InputActionType.Button, "<Keyboard>/r");
        }

        private void OnEnable()
        {
            toggleCamAction?.Enable();
            rightClickAction?.Enable();
            lookAction?.Enable();
            scrollAction?.Enable();
            orbitLeftAction?.Enable();
            orbitRightAction?.Enable();
        }

        private void OnDisable()
        {
            toggleCamAction?.Disable();
            rightClickAction?.Disable();
            lookAction?.Disable();
            scrollAction?.Disable();
            orbitLeftAction?.Disable();
            orbitRightAction?.Disable();
            isRightDragging = false;
        }

        private void OnDestroy()
        {
            toggleCamAction?.Dispose();
            rightClickAction?.Dispose();
            lookAction?.Dispose();
            scrollAction?.Dispose();
            orbitLeftAction?.Dispose();
            orbitRightAction?.Dispose();
        }

        private void OnToggleCam(InputAction.CallbackContext ctx) => ToggleCameraMode();

        public void ToggleCameraMode()
        {
            useHeroCam = !useHeroCam;
            pitch = useHeroCam ? heroPitch : overheadPitch;
            userZoom = 1f;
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

        public void AddOrbit(float deltaYaw, float deltaPitch = 0f)
        {
            yaw += deltaYaw;
            pitch = Mathf.Clamp(pitch + deltaPitch, minPitch, maxPitch);
        }

        private void LateUpdate()
        {
            if (target == null) return;
            var dir = ArenaDirector.Instance;
            bool isTitle = dir == null || dir.State == ArenaState.Ready;

            if (isTitle)
            {
                float tYaw = Mathf.Sin(Time.unscaledTime * 0.25f) * 20f;
                Vector3 rotOffset = Quaternion.Euler(0f, tYaw, 0f) * titleOffset;
                Vector3 desired = target.position + rotOffset;
                transform.position = Vector3.Lerp(transform.position, desired, Mathf.Clamp01(Time.unscaledDeltaTime * 3.5f));
                transform.LookAt(target.position + new Vector3(0f, 1.5f, 3.0f));
                if (cam != null) cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, baseFov, Time.unscaledDeltaTime * 4f);
                return;
            }

            // Read live orbit & zoom only while playing
            if (dir.State == ArenaState.Running)
            {
                if (isRightDragging && lookAction != null)
                {
                    Vector2 delta = lookAction.ReadValue<Vector2>();
                    yaw += delta.x * mouseSensitivity;
                    pitch = Mathf.Clamp(pitch - delta.y * mouseSensitivity, minPitch, maxPitch);
                }

                float keyDir = 0f;
                if (orbitLeftAction != null && orbitLeftAction.IsPressed()) keyDir -= 1f;
                if (orbitRightAction != null && orbitRightAction.IsPressed()) keyDir += 1f;
                if (Mathf.Abs(keyDir) > 0.01f)
                    yaw += keyDir * keyOrbitSpeed * Time.unscaledDeltaTime;

                if (scrollAction != null)
                {
                    float scrollY = scrollAction.ReadValue<Vector2>().y;
                    if (Mathf.Abs(scrollY) > 0.01f)
                        userZoom = Mathf.Clamp(userZoom - scrollY * zoomSensitivity, minZoom, maxZoom);
                }
            }

            float boostFactor = 1f;
            if (dir.peter != null)
            {
                if (dir.peter.IsDashing) boostFactor = 1.15f;
                else if (dir.peter.HeightAboveGround > 1.5f) boostFactor = 1.16f;
            }
            if (dir.ActiveBoss != null) boostFactor = Mathf.Max(boostFactor, 1.12f);

            dynamicZoom = Mathf.Lerp(dynamicZoom, boostFactor, Mathf.Clamp01(Time.unscaledDeltaTime * 3.8f));
            float baseDist = useHeroCam ? heroDistance : overheadDistance;
            float dist = baseDist * userZoom * dynamicZoom;

            Quaternion orbitRot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 pivot = target.position + Vector3.up * (useHeroCam ? 1.55f : 1.0f);
            Vector3 desiredPos = pivot + orbitRot * new Vector3(0f, 0f, -dist);

            // Keep camera cleanly above the ground
            float minGround = dir.SampleGroundY(desiredPos) + 0.85f;
            if (desiredPos.y < minGround) desiredPos.y = minGround;

            Vector3 pos = Vector3.Lerp(transform.position, desiredPos, Mathf.Clamp01(Time.unscaledDeltaTime * smoothSpeed));
            if (shakeAmp > 0.001f)
            {
                pos += Random.insideUnitSphere * shakeAmp;
                shakeAmp = Mathf.MoveTowards(shakeAmp, 0f, Time.unscaledDeltaTime * 3.6f);
            }
            transform.position = pos;
            transform.LookAt(pivot);

            if (cam != null)
            {
                fovPunch = Mathf.MoveTowards(fovPunch, 0f, Time.unscaledDeltaTime * 22f);
                float targetFov = (useHeroCam ? baseFov + 4f : baseFov) + (dir.peter != null && dir.peter.IsDashing ? 8f : 0f) + fovPunch;
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, Time.unscaledDeltaTime * 8f);
            }
        }
    }
}
