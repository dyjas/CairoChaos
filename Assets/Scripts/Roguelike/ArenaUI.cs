using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using LostPassenger.Audio;
using LostPassenger.Core;

namespace LostPassenger.Roguelike
{
    /// <summary>
    /// Full palette-styled ScreenSpace-Camera UI for the Megabonk-style roguelike arena:
    /// Title, live HUD (HP, XP/LVL, Timer, Kills, Legend Score, Boss HP, Relics),
    /// 3-card Level-Up picker, Pause/Settings, and Legend End Screen.
    /// </summary>
    public class ArenaUI : MonoBehaviour
    {
        public ArenaDirector director;
        public SafeAreaFitter safeAreaFitter;

        [Header("Panels")]
        public GameObject titlePanel;
        public GameObject hudPanel;
        public GameObject levelUpPanel;
        public GameObject pausePanel;
        public GameObject settingsPanel;
        public GameObject endedPanel;
        public RectTransform popupContainer;

        [Header("Title & Meta-Shop")]
        public Button playButton;
        public Button openShopButton;
        public Button closeShopButton;
        public GameObject shopPanel;
        public TextMeshProUGUI bankText;
        public Button[] shopBuyButtons = new Button[5];
        public TextMeshProUGUI[] shopButtonLabels = new TextMeshProUGUI[5];
        public Button[] skinButtons = new Button[3];
        public TextMeshProUGUI[] skinButtonLabels = new TextMeshProUGUI[3];
        public SkinPreviewTurntable skinTurntable;
        public TextMeshProUGUI previewSkinNameText;
        public TextMeshProUGUI previewSkinDescText;
        public Button previewActionButton;
        public TextMeshProUGUI previewActionLabel;
        public TextMeshProUGUI promptText;

        [Header("HUD")]
        public Image hpFill;
        public TextMeshProUGUI hpText;
        public Image xpFill;
        public TextMeshProUGUI levelText;
        public TextMeshProUGUI timerText;
        public TextMeshProUGUI killsText;
        public TextMeshProUGUI scoreText;
        public TextMeshProUGUI comboText;
        public TextMeshProUGUI dashText;
        public TextMeshProUGUI relicsText;
        public Image paranoiaOverlay;
        public GameObject bossBarRoot;
        public Image bossHpFill;
        public Button pauseButton;

        [Header("Level Up Cards (3)")]
        public Button[] cardButtons = new Button[3];
        public Image[] cardAccentBars = new Image[3];
        public TextMeshProUGUI[] cardTags = new TextMeshProUGUI[3];
        public TextMeshProUGUI[] cardTitles = new TextMeshProUGUI[3];
        public TextMeshProUGUI[] cardDescs = new TextMeshProUGUI[3];

        [Header("Pause & Settings")]
        public Button resumeButton;
        public Button openSettingsButton;
        public Button pauseRestartButton;
        public Slider musicSlider;
        public Slider sfxSlider;
        public Button closeSettingsButton;

        [Header("Ended")]
        public TextMeshProUGUI endHeadlineText;
        public TextMeshProUGUI endRankText;
        public TextMeshProUGUI endStatsText;
        public Button restartButton;

        private float displayedXp;
        private float displayedHp = 1f;
        private PeterSkinId previewedSkin = PeterSkinId.PyramidDrip;

        private void Start()
        {
            if (director == null) director = ArenaDirector.Instance;
            WireButtons();
            if (director != null)
            {
                director.StateChanged += OnStateChanged;
                director.LevelUpChoicesReady += OnLevelUpChoices;
                director.PopupRequested += SpawnPopup;
                director.DamageNumberRequested += SpawnDamageNumber;
                OnStateChanged(director.State);
            }
        }

        private void OnDestroy()
        {
            if (director != null)
            {
                director.StateChanged -= OnStateChanged;
                director.LevelUpChoicesReady -= OnLevelUpChoices;
                director.PopupRequested -= SpawnPopup;
                director.DamageNumberRequested -= SpawnDamageNumber;
            }
        }

        private void WireButtons()
        {
            if (playButton != null) playButton.onClick.AddListener(() => director?.StartRun());
            if (openShopButton != null) openShopButton.onClick.AddListener(() => ShowShop(true));
            if (closeShopButton != null) closeShopButton.onClick.AddListener(() => ShowShop(false));
            MetaUpgradeId[] ids = { MetaUpgradeId.Damage, MetaUpgradeId.MaxHp, MetaUpgradeId.Magnet, MetaUpgradeId.Speed, MetaUpgradeId.StartBag };
            for (int i = 0; i < shopBuyButtons.Length && i < ids.Length; i++)
            {
                var captured = ids[i];
                if (shopBuyButtons[i] != null)
                    shopBuyButtons[i].onClick.AddListener(() =>
                    {
                        if (MetaShop.TryBuy(captured)) ProceduralAudio.Instance?.PlayStart();
                        RefreshShop();
                    });
            }
            PeterSkinId[] skins = { PeterSkinId.PyramidDrip, PeterSkinId.KeffiyehLegend, PeterSkinId.CairoTank };
            for (int i = 0; i < skinButtons.Length && i < skins.Length; i++)
            {
                var capturedSkin = skins[i];
                if (skinButtons[i] != null)
                    skinButtons[i].onClick.AddListener(() =>
                    {
                        previewedSkin = capturedSkin;
                        if (skinTurntable != null)
                        {
                            skinTurntable.ShowSkin(previewedSkin);
                            skinTurntable.ResetAngle();
                        }
                        RefreshShop();
                    });
            }
            if (previewActionButton != null)
                previewActionButton.onClick.AddListener(() =>
                {
                    if (MetaShop.TryBuyOrEquipSkin(previewedSkin)) ProceduralAudio.Instance?.PlayStart();
                    RefreshShop();
                });
            previewedSkin = MetaShop.EquippedSkin;
            RefreshShop();
            if (pauseButton != null) pauseButton.onClick.AddListener(() => director?.TogglePause());
            if (resumeButton != null) resumeButton.onClick.AddListener(() => director?.TogglePause());
            if (openSettingsButton != null) openSettingsButton.onClick.AddListener(() => ShowSettings(true));
            if (closeSettingsButton != null) closeSettingsButton.onClick.AddListener(() => ShowSettings(false));
            if (pauseRestartButton != null) pauseRestartButton.onClick.AddListener(() => director?.Restart());
            if (restartButton != null) restartButton.onClick.AddListener(() => director?.Restart());

            for (int i = 0; i < cardButtons.Length; i++)
            {
                int captured = i;
                if (cardButtons[i] != null)
                    cardButtons[i].onClick.AddListener(() => director?.PickUpgrade(captured));
            }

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
        }

        private void ShowShop(bool open)
        {
            if (open)
            {
                previewedSkin = MetaShop.EquippedSkin;
                if (skinTurntable != null)
                {
                    skinTurntable.ShowSkin(previewedSkin);
                    skinTurntable.ResetAngle();
                }
            }
            if (shopPanel != null) shopPanel.SetActive(open);
            RefreshShop();
        }

        private void RefreshShop()
        {
            if (bankText != null) bankText.text = $"2 ZILLA BANK: {MetaShop.Bank}";
            MetaUpgradeId[] ids = { MetaUpgradeId.Damage, MetaUpgradeId.MaxHp, MetaUpgradeId.Magnet, MetaUpgradeId.Speed, MetaUpgradeId.StartBag };
            string[] names = { "+14% DMG", "+20 MAX HP", "+22% MAGNET", "+8% SPEED", "START BAG" };
            for (int i = 0; i < shopButtonLabels.Length && i < ids.Length; i++)
            {
                if (shopButtonLabels[i] == null) continue;
                int lvl = MetaShop.GetLevel(ids[i]);
                int max = MetaShop.GetMaxLevel(ids[i]);
                shopButtonLabels[i].text = lvl >= max
                    ? $"{names[i]} (MAX)"
                    : $"{names[i]}  L{lvl + 1}  [{MetaShop.GetCost(ids[i])}Z]";
            }
            PeterSkinId[] skins = { PeterSkinId.PyramidDrip, PeterSkinId.KeffiyehLegend, PeterSkinId.CairoTank };
            for (int i = 0; i < skinButtonLabels.Length && i < skins.Length; i++)
            {
                if (skinButtonLabels[i] == null) continue;
                var s = skins[i];
                string n = MetaShop.GetSkinName(s);
                string tag = s == MetaShop.EquippedSkin ? " *" : (MetaShop.IsSkinUnlocked(s) ? "" : $" {MetaShop.GetSkinCost(s)}Z");
                skinButtonLabels[i].text = $"{n}{tag}";
                if (skinButtons[i] != null)
                {
                    var img = skinButtons[i].GetComponent<Image>();
                    if (img != null) img.color = s == previewedSkin ? Palette.AccentGold : Palette.WallPanel;
                }
                skinButtonLabels[i].color = s == previewedSkin ? Palette.ShadowDark : Palette.LightText;
            }
            if (skinTurntable != null) skinTurntable.ShowSkin(previewedSkin);
            if (previewSkinNameText != null)
                previewSkinNameText.text = MetaShop.GetSkinName(previewedSkin);
            if (previewSkinDescText != null)
                previewSkinDescText.text = MetaShop.GetSkinDesc(previewedSkin);
            if (previewActionLabel != null)
            {
                bool isEq = MetaShop.EquippedSkin == previewedSkin;
                bool isOwn = MetaShop.IsSkinUnlocked(previewedSkin);
                int cost = MetaShop.GetSkinCost(previewedSkin);
                previewActionLabel.text = isEq ? "EQUIPPED" : (isOwn ? "EQUIP OUTFIT" : $"BUY FOR {cost}Z");
                if (previewActionButton != null)
                {
                    var aImg = previewActionButton.GetComponent<Image>();
                    if (aImg != null)
                        aImg.color = isEq ? Palette.WallPanel : (isOwn || MetaShop.Bank >= cost ? Palette.PropTeal : Palette.HazardRed);
                }
            }
        }

        private void ShowSettings(bool open)
        {
            if (settingsPanel != null) settingsPanel.SetActive(open);
            if (pausePanel != null) pausePanel.SetActive(!open && director != null && director.State == ArenaState.Paused);
        }

        private void OnStateChanged(ArenaState state)
        {
            if (titlePanel != null) titlePanel.SetActive(state == ArenaState.Ready);
            if (shopPanel != null) shopPanel.SetActive(false);
            if (state == ArenaState.Ready) RefreshShop();
            if (hudPanel != null) hudPanel.SetActive(state == ArenaState.Running || state == ArenaState.LevelUp);
            if (levelUpPanel != null) levelUpPanel.SetActive(state == ArenaState.LevelUp);
            if (pausePanel != null) pausePanel.SetActive(state == ArenaState.Paused);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (endedPanel != null) endedPanel.SetActive(state == ArenaState.Won || state == ArenaState.Lost);

            if (state == ArenaState.Won || state == ArenaState.Lost)
            {
                bool won = state == ArenaState.Won;
                if (endHeadlineText != null)
                {
                    endHeadlineText.text = won ? "SURVIVED CAIRO!" : "STRANDED IN CAIRO";
                    endHeadlineText.color = won ? Palette.AccentGold : Palette.HazardRed;
                }
                if (endRankText != null) endRankText.text = director.ComputeRank();
                if (endStatsText != null)
                {
                    endStatsText.text =
                        $"Level: {director.Level}   |   Kills: {director.Kills}   |   Time: {director.RunTime:0}s\n" +
                        $"Legend Score: {director.LegendScore}   |   Best: {director.BestLegendScore}   |   Bank: {MetaShop.Bank}Z";
                }
            }
        }

        private void OnLevelUpChoices(List<UpgradeDefinition> choices)
        {
            for (int i = 0; i < 3; i++)
            {
                if (cardButtons[i] == null) continue;
                bool active = i < choices.Count;
                cardButtons[i].gameObject.SetActive(active);
                if (!active) continue;
                var c = choices[i];
                int curLvl = director.GetLevel(c.id);
                if (cardTags[i] != null)
                {
                    cardTags[i].text = c.isCursed ? "CURSED!" : $"{c.tag}  LVL {curLvl + 1}";
                    cardTags[i].color = c.isCursed ? Palette.HazardRed : Palette.PropTealLight;
                }
                if (cardAccentBars[i] != null)
                    cardAccentBars[i].color = c.isCursed ? Palette.HazardRed : Palette.AccentGold;
                if (cardTitles[i] != null) cardTitles[i].text = c.title;
                if (cardDescs[i] != null) cardDescs[i].text = c.description;
            }
        }

        private void Update()
        {
            if (director == null) return;

            if (director.State == ArenaState.Ready && promptText != null)
            {
                float a = Mathf.Lerp(0.5f, 1f, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.8f));
                promptText.color = Palette.WithAlpha(Palette.LightText, a);
            }

            if (director.State == ArenaState.Running || director.State == ArenaState.LevelUp)
            {
                displayedHp = Mathf.MoveTowards(displayedHp, director.Hp / Mathf.Max(1f, director.MaxHp), Time.unscaledDeltaTime * 3f);
                displayedXp = Mathf.MoveTowards(displayedXp, director.XpNormalized, Time.unscaledDeltaTime * 4f);
                if (hpFill != null) hpFill.fillAmount = displayedHp;
                if (hpText != null) hpText.text = $"HP {Mathf.CeilToInt(director.Hp)}/{Mathf.CeilToInt(director.MaxHp)}";
                if (xpFill != null) xpFill.fillAmount = displayedXp;
                if (levelText != null) levelText.text = $"LVL {director.Level}";
                if (timerText != null)
                {
                    float t = director.TimeLeft;
                    timerText.text = $"{Mathf.FloorToInt(t / 60f):00}:{Mathf.FloorToInt(t % 60f):00}";
                }
                if (killsText != null) killsText.text = $"KILLS {director.Kills}";
                if (scoreText != null) scoreText.text = $"LEGEND {director.LegendScore}";
                if (comboText != null)
                {
                    bool showCombo = director.KillCombo >= 5;
                    comboText.gameObject.SetActive(showCombo);
                    if (showCombo)
                    {
                        comboText.text = $"x{director.KillCombo} COMBO!";
                        float pop = 1f + Mathf.Sin(Time.unscaledTime * 14f) * 0.06f;
                        comboText.rectTransform.localScale = Vector3.one * pop;
                    }
                }
                if (dashText != null && director.peter != null)
                {
                    float cd = director.peter.DashCooldownRemaining;
                    string dashState = cd <= 0.01f ? "SHIFT: DASH" : $"DASH {cd:0.0}s";
                    dashText.text = director.peter.IsGrounded
                        ? $"SPACE: JUMP  •  {dashState}  •  Q/R/RMB: ORBIT  •  E: CAM"
                        : $"C/CLICK: SLAM BONK!  •  {dashState}";
                    dashText.color = director.peter.IsGrounded
                        ? (cd <= 0.01f ? Palette.PropTealLight : Palette.MutedText)
                        : Palette.AccentGold;
                }
                if (paranoiaOverlay != null)
                {
                    float targetA = director.ParanoiaStacks > 0
                        ? (0.08f + director.ParanoiaStacks * 0.05f) * (0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 6f))
                        : 0f;
                    paranoiaOverlay.color = Palette.WithAlpha(Palette.HazardRed, targetA);
                }

                if (relicsText != null)
                {
                    int shrinesLeft = 0;
                    for (int i = 0; i < ShrineBeacon.Active.Count; i++)
                        if (ShrineBeacon.Active[i] != null && !ShrineBeacon.Active[i].IsClaimed) shrinesLeft++;
                    string r = $"DMG x{director.DamageMultiplier:0.0}  CRIT {Mathf.RoundToInt(director.CritChance * 100f)}%  SHRINES:{shrinesLeft}";
                    if (director.ParanoiaStacks > 0) r += $"  PARANOIA:{director.ParanoiaStacks}";
                    relicsText.text = r;
                }

                if (bossBarRoot != null)
                {
                    bool showBoss = director.ActiveBoss != null && !director.ActiveBoss.IsDead;
                    bossBarRoot.SetActive(showBoss);
                    if (showBoss && bossHpFill != null)
                        bossHpFill.fillAmount = Mathf.Clamp01(director.ActiveBoss.CurrentHp / Mathf.Max(1f, director.ActiveBoss.maxHp));
                }
            }
        }

        private void SpawnDamageNumber(Vector3 worldPos, string text, Color color, float scale)
        {
            if (popupContainer == null) return;
            StartCoroutine(DamageNumCo(worldPos, text, color, scale));
        }

        private IEnumerator DamageNumCo(Vector3 worldPos, string text, Color color, float scale)
        {
            var go = new GameObject("DmgNum", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(popupContainer, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(140f, 44f);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = 26f * scale;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.raycastTarget = false;

            var cam = Camera.main;
            Vector3 drift = new Vector3(Random.Range(-0.8f, 0.8f), 1.4f, 0f);
            float e = 0f;
            while (e < 0.55f)
            {
                e += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(e / 0.55f);
                if (cam != null)
                {
                    Vector3 s = cam.WorldToScreenPoint(worldPos + drift * Ease.OutCubic(u));
                    if (RectTransformUtility.ScreenPointToLocalPointInRectangle(popupContainer, s, cam, out Vector2 lp))
                        rt.anchoredPosition = lp;
                }
                rt.localScale = Vector3.one * (u < 0.2f ? Ease.OutBack(u / 0.2f) : 1f);
                tmp.color = Palette.WithAlpha(color, 1f - u * u);
                yield return null;
            }
            Destroy(go);
        }

        private void SpawnPopup(string msg, Vector3 worldPos, Color color)
        {
            if (popupContainer == null) return;
            StartCoroutine(PopupCo(msg, worldPos, color));
        }

        private IEnumerator PopupCo(string msg, Vector3 worldPos, Color color)
        {
            var go = new GameObject("ArenaPopup", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(popupContainer, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(430f, 56f);
            var pill = go.GetComponent<Image>();
            pill.color = Palette.WithAlpha(Palette.ShadowDark, 0.90f);
            pill.raycastTarget = false;

            var txtGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGO.transform.SetParent(go.transform, false);
            var trt = txtGO.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            var tmp = txtGO.GetComponent<TextMeshProUGUI>();
            tmp.text = msg;
            tmp.fontSize = 24f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.raycastTarget = false;

            var cam = Camera.main;
            float e = 0f;
            while (e < 1.35f)
            {
                e += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(e / 1.35f);
                if (cam != null)
                {
                    Vector3 s = cam.WorldToScreenPoint(worldPos + Vector3.up * (u * 1.4f));
                    if (RectTransformUtility.ScreenPointToLocalPointInRectangle(popupContainer, s, cam, out Vector2 lp))
                        rt.anchoredPosition = lp;
                }
                rt.localScale = Vector3.one * (u < 0.2f ? Ease.OutBack(u / 0.2f) : 1f);
                float a = 1f - u * u;
                pill.color = Palette.WithAlpha(Palette.ShadowDark, 0.9f * a);
                tmp.color = Palette.WithAlpha(color, a);
                yield return null;
            }
            Destroy(go);
        }
    }
}
