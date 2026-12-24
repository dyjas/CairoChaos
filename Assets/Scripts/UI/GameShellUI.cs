using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using LostPassenger.Core;
using LostPassenger.Audio;
using LostPassenger.Live;
using LostPassenger.Player;

namespace LostPassenger.UI
{
    /// <summary>
    /// Full palette-styled game shell using uGUI + TextMeshPro (never OnGUI).
    /// Screens: Title (live terminal backdrop), HUD, Pause, Settings, Ended (Win boarding pass /
    /// Lose fake phone lock screen: "Peter Rubclub: which gate to go to?").
    /// </summary>
    public class GameShellUI : MonoBehaviour
    {
        [Header("Core References")]
        public GameLoop gameLoop;
        public PeterController peterController;
        public SafeAreaFitter safeAreaFitter;

        [Header("Screen Panels")]
        public GameObject titlePanel;
        public GameObject hudPanel;
        public GameObject pausePanel;
        public GameObject settingsPanel;
        public GameObject endedPanel;
        public GameObject winCard;
        public GameObject losePhoneCard;
        public GameObject touchControlsRoot;

        [Header("Fade Overlay (full-bleed outside SafeArea)")]
        public Image fadeOverlay;

        [Header("Title Elements")]
        public TextMeshProUGUI titleText;
        public TextMeshProUGUI subtitleText;
        public TextMeshProUGUI titlePromptText;
        public Button playButton;

        [Header("HUD Elements")]
        public TextMeshProUGUI goalText;
        public TextMeshProUGUI timerText;
        public TextMeshProUGUI distanceText;
        public Image bladderFillImage;
        public TextMeshProUGUI bladderLabel;
        public Button pauseButton;
        public Button sprintTouchButton;

        [Header("Pause & Settings Elements")]
        public Button resumeButton;
        public Button openSettingsButton;
        public Button pauseRestartButton;
        public Button pauseTitleButton;
        public Slider musicSlider;
        public Slider sfxSlider;
        public Button closeSettingsButton;

        [Header("Ended Elements")]
        public TextMeshProUGUI winHeadlineText;
        public TextMeshProUGUI winSubtextText;
        public TextMeshProUGUI winStatsText;
        public TextMeshProUGUI loseHeadlineText;
        public TextMeshProUGUI loseSenderText;
        public TextMeshProUGUI loseMessageText;
        public TextMeshProUGUI loseSubtextText;
        public TextMeshProUGUI loseStatsText;
        public Button restartButton;
        public Button endTitleButton;

        [Header("Phone Support")]
        public bool showTouchControls;

        private Coroutine fadeRoutine;
        private float displayedBladderFill;
        private float targetBladderFill;

        private void Awake()
        {
            showTouchControls = Application.isMobilePlatform;
        }

        private void Start()
        {
            if (gameLoop == null) gameLoop = GameLoop.Instance;
            ApplyConfigCopy();
            WireButtons();

            if (gameLoop != null)
            {
                gameLoop.StateChanged += OnStateChanged;
                targetBladderFill = gameLoop.BladderNormalized;
                displayedBladderFill = targetBladderFill;
                OnStateChanged(gameLoop.State);
            }

            if (fadeOverlay != null)
            {
                fadeOverlay.raycastTarget = false;
                fadeOverlay.color = Palette.WithAlpha(Palette.ShadowDark, 0f);
            }

            SetTouchControlsVisible(showTouchControls);
        }

        private void OnDestroy()
        {
            if (gameLoop != null)
            {
                gameLoop.StateChanged -= OnStateChanged;
            }
        }

        public void SetTouchControlsVisible(bool visible)
        {
            showTouchControls = visible;
            if (touchControlsRoot != null)
            {
                bool running = gameLoop != null && gameLoop.State == RunState.Running;
                touchControlsRoot.SetActive(visible && running);
            }
        }

        private void ApplyConfigCopy()
        {
            var cfg = gameLoop != null ? gameLoop.config : null;
            if (cfg == null) return;
            if (titleText != null) titleText.text = cfg.gameTitle;
            if (subtitleText != null) subtitleText.text = cfg.chapterSubtitle;
            if (titlePromptText != null) titlePromptText.text = cfg.titlePrompt;
            if (goalText != null) goalText.text = cfg.goalText;
            if (winHeadlineText != null) winHeadlineText.text = cfg.winHeadline;
            if (winSubtextText != null) winSubtextText.text = cfg.winSubtext;
            if (loseHeadlineText != null) loseHeadlineText.text = cfg.loseHeadline;
            if (loseSenderText != null) loseSenderText.text = cfg.losePhoneSender;
            if (loseMessageText != null) loseMessageText.text = "\"" + cfg.losePhoneMessage + "\"";
            if (loseSubtextText != null) loseSubtextText.text = cfg.loseSubtext;
        }

        private void WireButtons()
        {
            if (playButton != null) playButton.onClick.AddListener(() => { Click(); gameLoop?.StartRun(); });
            if (pauseButton != null) pauseButton.onClick.AddListener(() => { Click(); gameLoop?.TogglePause(); });
            if (resumeButton != null) resumeButton.onClick.AddListener(() => { Click(); gameLoop?.Resume(); });
            if (openSettingsButton != null) openSettingsButton.onClick.AddListener(() => { Click(); ShowSettings(true); });
            if (closeSettingsButton != null) closeSettingsButton.onClick.AddListener(() => { Click(); ShowSettings(false); });
            if (pauseRestartButton != null) pauseRestartButton.onClick.AddListener(() => { Click(); gameLoop?.Restart(); });
            if (pauseTitleButton != null) pauseTitleButton.onClick.AddListener(() => { Click(); gameLoop?.ReturnToTitle(); });
            if (restartButton != null) restartButton.onClick.AddListener(() => { Click(); gameLoop?.Restart(); });
            if (endTitleButton != null) endTitleButton.onClick.AddListener(() => { Click(); gameLoop?.ReturnToTitle(); });

            if (musicSlider != null)
            {
                musicSlider.SetValueWithoutNotify(ProceduralAudio.Instance != null ? ProceduralAudio.Instance.musicVolume : 0.55f);
                musicSlider.onValueChanged.AddListener(v => ProceduralAudio.Instance?.SetMusicVolume(v));
            }
            if (sfxSlider != null)
            {
                sfxSlider.SetValueWithoutNotify(ProceduralAudio.Instance != null ? ProceduralAudio.Instance.sfxVolume : 0.8f);
                sfxSlider.onValueChanged.AddListener(v => ProceduralAudio.Instance?.SetSfxVolume(v));
            }
            if (sprintTouchButton != null)
            {
                sprintTouchButton.onClick.AddListener(() =>
                {
                    if (peterController != null) peterController.SetSprintInput(!peterController.sprintInput);
                });
            }
        }

        private void Click() => ProceduralAudio.Instance?.PlayClick();

        private void ShowSettings(bool open)
        {
            if (settingsPanel != null) settingsPanel.SetActive(open);
            if (pausePanel != null) pausePanel.SetActive(!open && gameLoop != null && gameLoop.State == RunState.Paused);
        }

        private void OnStateChanged(RunState state)
        {
            if (titlePanel != null) titlePanel.SetActive(state == RunState.Ready);
            if (hudPanel != null) hudPanel.SetActive(state == RunState.Running);
            if (pausePanel != null) pausePanel.SetActive(state == RunState.Paused);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (endedPanel != null) endedPanel.SetActive(state == RunState.Won || state == RunState.Lost);
            if (winCard != null) winCard.SetActive(state == RunState.Won);
            if (losePhoneCard != null) losePhoneCard.SetActive(state == RunState.Lost);
            if (touchControlsRoot != null) touchControlsRoot.SetActive(showTouchControls && state == RunState.Running);

            if (state == RunState.Won || state == RunState.Lost)
            {
                PopulateStats(state == RunState.Won);
                PlayCrossFade(0.32f);
            }
            else if (state == RunState.Running)
            {
                PlayCrossFade(0.24f);
            }
        }

        private void PopulateStats(bool won)
        {
            if (gameLoop == null) return;
            var live = LostPassengerLive.Instance;
            int best = live != null ? live.Progress.bestScore : 0;
            string rank = live != null ? live.RankLabel : "Rank: local";
            int score = gameLoop.ComputeScore();
            string stats = $"Time: {gameLoop.ElapsedRunTime:0.0}s   |   Bumps: {gameLoop.SuitcaseBumps}   |   Slips: {gameLoop.WetSlips}   |   WC: {gameLoop.BathroomVisits}";
            if (won)
            {
                stats += $"\nScore: {score}   |   Best: {Mathf.Max(best, score)}   |   {rank}";
                if (winStatsText != null) winStatsText.text = stats;
            }
            else
            {
                stats += $"\nLeft to gate: {gameLoop.GateDistanceRemaining:0.0}m   |   Best: {best}";
                if (loseStatsText != null) loseStatsText.text = stats;
            }
        }

        private void PlayCrossFade(float duration)
        {
            if (fadeOverlay == null) return;
            if (fadeRoutine != null) StopCoroutine(fadeRoutine);
            fadeOverlay.raycastTarget = false;
            fadeRoutine = StartCoroutine(Ease.Tween(duration, t =>
            {
                float alpha = Mathf.Lerp(0.45f, 0f, t);
                fadeOverlay.color = Palette.WithAlpha(Palette.ShadowDark, alpha);
            }, Ease.OutCubic, unscaled: true));
        }

        private void Update()
        {
            if (gameLoop == null) return;

            if (gameLoop.State == RunState.Ready && titlePromptText != null)
            {
                float pulse = Mathf.Lerp(0.48f, 1f, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * (Mathf.PI * 2f / 1.6f)));
                titlePromptText.color = Palette.WithAlpha(Palette.LightText, pulse);
            }

            if (gameLoop.State == RunState.Running)
            {
                if (timerText != null)
                {
                    float t = gameLoop.TimeRemaining;
                    timerText.text = $"{Mathf.FloorToInt(t / 60f):00}:{Mathf.FloorToInt(t % 60f):00}";
                    timerText.color = t <= 12f ? Palette.HazardOrange : Palette.AccentGold;
                }

                if (distanceText != null)
                {
                    distanceText.text = $"{gameLoop.GateDistanceRemaining:0}m TO GATE";
                }

                targetBladderFill = gameLoop.BladderNormalized;
                displayedBladderFill = Mathf.MoveTowards(displayedBladderFill, targetBladderFill, Time.unscaledDeltaTime * 2.2f);
                if (bladderFillImage != null)
                {
                    bladderFillImage.fillAmount = displayedBladderFill;
                    bladderFillImage.color = gameLoop.IsUrgentBladder ? Palette.HazardRed : Palette.PropTealLight;
                }
                if (bladderLabel != null)
                {
                    bladderLabel.text = gameLoop.IsRelieving
                        ? "WC: RELIEF..."
                        : (gameLoop.IsUrgentBladder ? "BLADDER: URGENT WADDLE!" : "BLADDER");
                    bladderLabel.color = gameLoop.IsUrgentBladder ? Palette.HazardOrange : Palette.LightText;
                }
            }
        }
    }
}
