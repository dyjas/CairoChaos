using System;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using UnityEngine;
using LostPassenger.Core;

namespace LostPassenger.Live
{
    [Serializable]
    public class LostPassengerProgress
    {
        public int bestScore;
        public int runsPlayed;
        public int wins;
        public float fastestBoardSeconds = 999f;
    }

    /// <summary>
    /// Live floor wired onto the existing PlayerAuthentication, LiveOps, and PlayerSave helpers.
    /// Every live call checks the Remote Config liveops_enabled kill switch first and re-fetches on seams.
    /// Works offline gracefully: never blocks gameplay if services fail.
    /// </summary>
    public class LostPassengerLive : MonoBehaviour
    {
        public static LostPassengerLive Instance { get; private set; }

        public bool LiveOpsEnabled { get; private set; } = true;
        public bool IdentityReady { get; private set; }
        public LostPassengerProgress Progress { get; private set; } = new LostPassengerProgress();
        public string RankLabel { get; private set; } = "Rank: local";

        private bool loaded;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private async void Start()
        {
            if (GameLoop.Instance != null)
            {
                GameLoop.Instance.StateChanged += OnStateChanged;
            }
            await RefreshLiveStateAsync();
        }

        private void OnDestroy()
        {
            if (GameLoop.Instance != null)
            {
                GameLoop.Instance.StateChanged -= OnStateChanged;
            }
            if (Instance == this) Instance = null;
        }

        public async Task RefreshLiveStateAsync()
        {
            IdentityReady = await PlayerAuthentication.SignedIn &&
                            UnityServices.State == ServicesInitializationState.Initialized &&
                            AuthenticationService.Instance.IsSignedIn &&
                            !string.IsNullOrEmpty(AuthenticationService.Instance.PlayerId);

            if (!IdentityReady)
            {
                LiveOpsEnabled = false;
                return;
            }

            LiveOpsEnabled = await LiveOps.IsEnabledAsync();
            if (LiveOpsEnabled && !loaded)
            {
                loaded = true;
                Progress = await PlayerSave.LoadAsync(new LostPassengerProgress()) ?? new LostPassengerProgress();
            }
        }

        private async void OnStateChanged(RunState state)
        {
            if (state == RunState.Won || state == RunState.Lost)
            {
                await RecordRunEndAsync(state == RunState.Won);
            }
        }

        private async Task RecordRunEndAsync(bool won)
        {
            var loop = GameLoop.Instance;
            int score = loop != null ? loop.ComputeScore() : 0;
            float elapsed = loop != null ? loop.ElapsedRunTime : 0f;

            Progress.runsPlayed++;
            if (won)
            {
                Progress.wins++;
                if (score > Progress.bestScore) Progress.bestScore = score;
                if (elapsed > 0f && elapsed < Progress.fastestBoardSeconds) Progress.fastestBoardSeconds = elapsed;
            }

            // Re-fetch kill switch at natural seam (end of run) before saving
            await RefreshLiveStateAsync();
            if (IdentityReady && LiveOpsEnabled)
            {
                await PlayerSave.SaveAsync(Progress);
            }
        }

        private void OnApplicationQuit()
        {
            if (IdentityReady && LiveOpsEnabled)
            {
                _ = PlayerSave.SaveAsync(Progress);
            }
        }
    }
}
