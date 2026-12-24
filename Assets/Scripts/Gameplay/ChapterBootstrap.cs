using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using LostPassenger.Core;
using LostPassenger.Player;

namespace LostPassenger.Gameplay
{
    /// <summary>
    /// Connects Title/Gameplay Cinemachine cameras and UI Input System actions
    /// (Submit to start/restart, Cancel to pause/resume) with zero direct device reads.
    /// </summary>
    public class ChapterBootstrap : MonoBehaviour
    {
        public GameLoop gameLoop;
        public PeterController peterController;
        public InputActionAsset inputActions;
        public CinemachineCamera titleCamera;
        public CinemachineCamera gameplayCamera;
        public Transform titleOrbitPivot;

        private InputAction submitAction;
        private InputAction cancelAction;

        private void Awake()
        {
            if (gameLoop == null) gameLoop = GameLoop.Instance;
            BindActions();
        }

        private void BindActions()
        {
            if (inputActions == null) return;
            var uiMap = inputActions.FindActionMap("UI", false);
            if (uiMap == null) return;
            submitAction = uiMap.FindAction("Submit", false);
            cancelAction = uiMap.FindAction("Cancel", false);
        }

        private void OnEnable()
        {
            BindActions();
            if (submitAction != null)
            {
                submitAction.performed += OnSubmitPerformed;
                submitAction.Enable();
            }
            if (cancelAction != null)
            {
                cancelAction.performed += OnCancelPerformed;
                cancelAction.Enable();
            }
        }

        private void OnDisable()
        {
            if (submitAction != null) submitAction.performed -= OnSubmitPerformed;
            if (cancelAction != null) cancelAction.performed -= OnCancelPerformed;
        }

        private void Start()
        {
            if (gameLoop != null)
            {
                gameLoop.StateChanged += OnStateChanged;
                OnStateChanged(gameLoop.State);
            }
        }

        private void OnDestroy()
        {
            if (gameLoop != null)
            {
                gameLoop.StateChanged -= OnStateChanged;
            }
        }

        private void OnSubmitPerformed(InputAction.CallbackContext ctx)
        {
            if (gameLoop == null) return;
            if (gameLoop.State == RunState.Ready) gameLoop.StartRun();
            else if (gameLoop.State == RunState.Won || gameLoop.State == RunState.Lost) gameLoop.Restart();
        }

        private void OnCancelPerformed(InputAction.CallbackContext ctx)
        {
            if (gameLoop == null) return;
            if (gameLoop.State == RunState.Running || gameLoop.State == RunState.Paused)
            {
                gameLoop.TogglePause();
            }
        }

        private void OnStateChanged(RunState state)
        {
            bool isTitle = state == RunState.Ready;
            if (titleCamera != null) titleCamera.Priority = isTitle ? 20 : 5;
            if (gameplayCamera != null) gameplayCamera.Priority = isTitle ? 5 : 20;
        }

        private void Update()
        {
            if (gameLoop != null && gameLoop.State == RunState.Ready && titleOrbitPivot != null)
            {
                // Gentle 5 deg/sec backdrop sway on Title screen
                float yaw = Mathf.Sin(Time.unscaledTime * 0.28f) * 16f;
                titleOrbitPivot.localRotation = Quaternion.Euler(0f, yaw, 0f);
            }
        }
    }
}
