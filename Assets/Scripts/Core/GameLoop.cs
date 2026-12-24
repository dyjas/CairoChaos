using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LostPassenger.Core
{
    public enum RunState
    {
        Ready,
        Running,
        Paused,
        Won,
        Lost
    }

    /// <summary>
    /// Single owner of run state, boarding timer, bladder meter, and trip stats.
    /// Shell UI, Feel, Audio, LiveOps, and Telemetry subscribe to StateChanged.
    /// </summary>
    public class GameLoop : MonoBehaviour
    {
        public static GameLoop Instance { get; private set; }

        [Header("Config")]
        public ChapterConfig config;

        [Header("Live State (read-only at runtime)")]
        [SerializeField] private RunState state = RunState.Ready;
        [SerializeField] private float timeRemaining = 55f;
        [SerializeField] private float elapsedRunTime;
        [SerializeField] private float bladder = 22f;
        [SerializeField] private int suitcaseBumps;
        [SerializeField] private int wetSlips;
        [SerializeField] private int bathroomVisits;
        [SerializeField] private float gateDistanceRemaining = 45f;
        [SerializeField] private bool isRelieving;
        [SerializeField] private bool isSlipping;

        [Header("References")]
        public Transform peterTransform;
        public Transform gateTransform;

        public RunState State => state;
        public float TimeRemaining => timeRemaining;
        public float MaxTime => config != null ? config.boardingTimeSeconds : 55f;
        public float ElapsedRunTime => elapsedRunTime;
        public float Bladder => bladder;
        public float BladderNormalized => Mathf.Clamp01(bladder / 100f);
        public bool IsUrgentBladder => bladder >= (config != null ? config.bladderWaddleThreshold : 68f);
        public int SuitcaseBumps => suitcaseBumps;
        public int WetSlips => wetSlips;
        public int BathroomVisits => bathroomVisits;
        public float GateDistanceRemaining => gateDistanceRemaining;
        public bool IsRelieving => isRelieving;
        public bool IsSlipping => isSlipping;
        public bool WasWin => state == RunState.Won;

        public int ComputeScore()
        {
            if (state != RunState.Won) return 0;
            int timeBonus = Mathf.RoundToInt(timeRemaining * 100f);
            int cleanBonus = Mathf.Max(0, 500 - suitcaseBumps * 75 - wetSlips * 50);
            int dryBonus = Mathf.RoundToInt((100f - bladder) * 4f);
            return Mathf.Max(100, timeBonus + cleanBonus + dryBonus);
        }

        public event Action<RunState> StateChanged;
        public event Action<float> TimeUpdated;
        public event Action<float> BladderUpdated;
        public event Action<string, Vector3> FeedbackPopupRequested;
        public event Action SuitcaseBumped;
        public event Action WetFloorSlipped;
        public event Action BathroomUsed;

        private bool lastUrgentState;
        public event Action UrgentBladderEntered;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Time.timeScale = 1f;
            ResetCountersToConfig();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Time.timeScale = 1f;
        }

        private void ResetCountersToConfig()
        {
            float maxT = config != null ? config.boardingTimeSeconds : 55f;
            float startB = config != null ? config.startingBladder : 22f;
            timeRemaining = maxT;
            elapsedRunTime = 0f;
            bladder = startB;
            suitcaseBumps = 0;
            wetSlips = 0;
            bathroomVisits = 0;
            isRelieving = false;
            isSlipping = false;
            lastUrgentState = false;
            UpdateGateDistance();
        }

        private void Update()
        {
            if (state != RunState.Running) return;

            float dt = Time.deltaTime;
            elapsedRunTime += dt;
            timeRemaining = Mathf.Max(0f, timeRemaining - dt);
            TimeUpdated?.Invoke(timeRemaining);

            if (!isRelieving)
            {
                float fillRate = config != null ? config.bladderFillPerSecond : 2.6f;
                AddBladder(fillRate * dt, silent: true);
            }

            UpdateGateDistance();

            if (timeRemaining <= 0f)
            {
                Lose();
            }
        }

        private void UpdateGateDistance()
        {
            if (peterTransform != null && gateTransform != null)
            {
                float dz = gateTransform.position.z - peterTransform.position.z;
                gateDistanceRemaining = Mathf.Max(0f, dz);
            }
        }

        public void StartRun()
        {
            if (state == RunState.Running) return;
            if (state == RunState.Paused)
            {
                Resume();
                return;
            }
            ResetCountersToConfig();
            Time.timeScale = 1f;
            SetState(RunState.Running);
        }

        public void Pause()
        {
            if (state != RunState.Running) return;
            Time.timeScale = 0f;
            SetState(RunState.Paused);
        }

        public void Resume()
        {
            if (state != RunState.Paused) return;
            Time.timeScale = 1f;
            SetState(RunState.Running);
        }

        public void TogglePause()
        {
            if (state == RunState.Running) Pause();
            else if (state == RunState.Paused) Resume();
        }

        public void Win()
        {
            if (state != RunState.Running) return;
            Time.timeScale = 1f;
            SetState(RunState.Won);
        }

        public void Lose()
        {
            if (state != RunState.Running) return;
            Time.timeScale = 1f;
            SetState(RunState.Lost);
        }

        public void Restart()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void ReturnToTitle()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void SetTimeRemainingForTest(float seconds)
        {
            timeRemaining = Mathf.Max(0f, seconds);
            TimeUpdated?.Invoke(timeRemaining);
        }

        public void AddBladder(float amount, bool silent = false)
        {
            bladder = Mathf.Clamp(bladder + amount, 0f, 100f);
            bool urgent = IsUrgentBladder;
            if (urgent && !lastUrgentState)
            {
                UrgentBladderEntered?.Invoke();
            }
            lastUrgentState = urgent;
            if (!silent || amount != 0f)
            {
                BladderUpdated?.Invoke(bladder);
            }
        }

        public void SetRelieving(bool relieving)
        {
            isRelieving = relieving;
        }

        public void SetSlipping(bool slipping)
        {
            isSlipping = slipping;
        }

        public void RegisterSuitcaseBump(Vector3 worldPos)
        {
            if (state != RunState.Running) return;
            suitcaseBumps++;
            float spike = config != null ? config.suitcaseBladderSpike : 14f;
            float penalty = config != null ? config.suitcaseTimePenalty : 0f;
            AddBladder(spike);
            if (penalty > 0f)
            {
                timeRemaining = Mathf.Max(0f, timeRemaining - penalty);
                TimeUpdated?.Invoke(timeRemaining);
            }
            SuitcaseBumped?.Invoke();
            FeedbackPopupRequested?.Invoke("OOF! +" + Mathf.RoundToInt(spike) + "% PEE", worldPos + Vector3.up * 2.1f);
        }

        public void RegisterWetFloorSlip(Vector3 worldPos)
        {
            if (state != RunState.Running) return;
            wetSlips++;
            WetFloorSlipped?.Invoke();
            FeedbackPopupRequested?.Invoke("WHOA! SLIPPERY!", worldPos + Vector3.up * 2.0f);
        }

        public void RegisterBathroomRelieved(Vector3 worldPos)
        {
            if (state != RunState.Running) return;
            bathroomVisits++;
            float relief = config != null ? config.bathroomReliefAmount : 100f;
            AddBladder(-relief);
            BathroomUsed?.Invoke();
            FeedbackPopupRequested?.Invoke("AHHH! RELIEF!", worldPos + Vector3.up * 2.3f);
        }

        public void RequestPopup(string message, Vector3 worldPos)
        {
            FeedbackPopupRequested?.Invoke(message, worldPos);
        }

        private void SetState(RunState next)
        {
            state = next;
            StateChanged?.Invoke(next);
        }
    }
}
