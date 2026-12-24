using System;
using Unity.Insights.Events;
using Unity.Services.Core;
using UnityEngine;
using LostPassenger.Core;

namespace LostPassenger.Telemetry
{
    /// <summary>
    /// Single-bus subscriber wiring Chapter 1 gameplay transitions to Unity Insights Events.
    /// Configured once at startup after UnityServices initializes; strictly pairs contexts LIFO.
    /// Every ID matches Assets/Resources/Telemetry/telemetry_registry.ugtr.
    /// </summary>
    public class TelemetrySubscriber : MonoBehaviour
    {
        private static bool configured;
        private static bool sessionOpen;

        private bool playOpen;
        private bool attemptOpen;
        private string currentScreen;
        private bool pauseOverlayOpen;
        private GameLoop boundLoop;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void ResetStaticFlags()
        {
            configured = false;
            sessionOpen = false;
        }

        private async void Awake()
        {
            if (FindObjectsByType<TelemetrySubscriber>().Length > 1)
            {
                Destroy(gameObject);
                return;
            }
            DontDestroyOnLoad(gameObject);
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;

            try
            {
                if (UnityServices.State != ServicesInitializationState.Initialized)
                {
                    await UnityServices.InitializeAsync();
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Telemetry] Services init skipped: {e.Message}");
            }

            if (!configured)
            {
                configured = true;
                Events.Configure()
                    .Add(Collectors.GameTelemetry())
                    .Add(Collectors.Log())
                    .Apply();
            }

            if (!sessionOpen)
            {
                Events.EnterSession();
                sessionOpen = true;
            }

            AttachToLoop();
        }

        private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            AttachToLoop();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void EnsureInstance()
        {
            if (FindAnyObjectByType<TelemetrySubscriber>() == null)
            {
                var go = new GameObject("TelemetrySubscriber");
                go.AddComponent<TelemetrySubscriber>();
            }
        }

        private void AttachToLoop()
        {
            boundLoop = GameLoop.Instance;
            if (boundLoop == null) return;
            boundLoop.StateChanged -= OnStateChanged;
            boundLoop.StateChanged += OnStateChanged;
            OnStateChanged(boundLoop.State);
        }

        private void OnDestroy()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
            if (boundLoop != null)
            {
                boundLoop.StateChanged -= OnStateChanged;
            }
            CloseAllOpenContexts(Outcome.Quit);
            if (sessionOpen)
            {
                Events.ExitSession(Outcome.Completed);
                sessionOpen = false;
            }
        }

        private void OnStateChanged(RunState state)
        {
            if (!configured) return;

            switch (state)
            {
                case RunState.Ready:
                    CloseAllOpenContexts(Outcome.Quit);
                    EnterBaseScreen("scr_title");
                    break;

                case RunState.Running:
                    if (pauseOverlayOpen)
                    {
                        Events.ExitScreen(Outcome.Completed);
                        pauseOverlayOpen = false;
                    }
                    else if (!playOpen)
                    {
                        ExitBaseScreen();
                        Events.EnterPlay("mode_chapter");
                        playOpen = true;
                        Events.EnterAttempt("node_ch1_frankfurt", difficulty: "normal");
                        attemptOpen = true;
                        EnterBaseScreen("scr_hud");
                    }
                    break;

                case RunState.Paused:
                    if (!pauseOverlayOpen)
                    {
                        Events.EnterScreen("scr_pause", overlay: true);
                        pauseOverlayOpen = true;
                    }
                    break;

                case RunState.Won:
                    EndAttempt(Outcome.Completed, "scr_win");
                    break;

                case RunState.Lost:
                    EndAttempt(Outcome.Failed, "scr_lose");
                    break;
            }
        }

        private void EndAttempt(Outcome outcome, string endScreenId)
        {
            if (pauseOverlayOpen)
            {
                Events.ExitScreen(Outcome.Completed);
                pauseOverlayOpen = false;
            }
            ExitBaseScreen();
            if (attemptOpen)
            {
                long score = boundLoop != null ? boundLoop.ComputeScore() : 0;
                Events.ExitAttempt(
                    outcome,
                    objectivesDone: outcome == Outcome.Completed ? 1 : 0,
                    objectivesTotal: 1,
                    score: score);
                attemptOpen = false;
            }
            if (playOpen)
            {
                Events.ExitPlay(outcome);
                playOpen = false;
            }
            EnterBaseScreen(endScreenId);
        }

        private void EnterBaseScreen(string screenId)
        {
            if (currentScreen == screenId) return;
            ExitBaseScreen();
            Events.EnterScreen(screenId);
            currentScreen = screenId;
        }

        private void ExitBaseScreen()
        {
            if (!string.IsNullOrEmpty(currentScreen))
            {
                Events.ExitScreen(Outcome.Completed);
                currentScreen = null;
            }
        }

        private void CloseAllOpenContexts(Outcome outcome)
        {
            if (!configured) return;
            if (pauseOverlayOpen)
            {
                Events.ExitScreen(outcome);
                pauseOverlayOpen = false;
            }
            ExitBaseScreen();
            if (attemptOpen)
            {
                Events.ExitAttempt(outcome);
                attemptOpen = false;
            }
            if (playOpen)
            {
                Events.ExitPlay(outcome);
                playOpen = false;
            }
        }
    }
}
