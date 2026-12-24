using System.Collections;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.UI;
using LostPassenger.Core;
using LostPassenger.Player;
using LostPassenger.Audio;

namespace LostPassenger.Feel
{
    /// <summary>
    /// Central juice layer: Cinemachine Impulse shake, hit-stop, palette particle bursts,
    /// fullscreen flash overlay, floating world popups, and Peter squash/pop reactions.
    /// </summary>
    public class FeelDirector : MonoBehaviour
    {
        public static FeelDirector Instance { get; private set; }

        [Header("References")]
        public CinemachineImpulseSource impulseSource;
        public PeterMotion peterMotion;
        public Image flashOverlay;
        public ParticleSystem burstParticles;
        public RectTransform popupContainer;

        [Header("Tunables (editable live!)")]
        public float bumpShakeForce = 0.55f;
        public float slipShakeForce = 0.35f;
        public float hitStopSeconds = 0.055f;

        private Coroutine hitStopRoutine;
        private Coroutine flashRoutine;
        public int ActivePopupCount { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            var loop = GameLoop.Instance;
            if (loop != null)
            {
                loop.SuitcaseBumped += OnSuitcaseBumped;
                loop.WetFloorSlipped += OnWetFloorSlipped;
                loop.BathroomUsed += OnBathroomUsed;
                loop.UrgentBladderEntered += OnUrgentBladder;
                loop.FeedbackPopupRequested += SpawnPopup;
                loop.StateChanged += OnStateChanged;
            }
        }

        private void OnDestroy()
        {
            var loop = GameLoop.Instance;
            if (loop != null)
            {
                loop.SuitcaseBumped -= OnSuitcaseBumped;
                loop.WetFloorSlipped -= OnWetFloorSlipped;
                loop.BathroomUsed -= OnBathroomUsed;
                loop.UrgentBladderEntered -= OnUrgentBladder;
                loop.FeedbackPopupRequested -= SpawnPopup;
                loop.StateChanged -= OnStateChanged;
            }
            if (Instance == this) Instance = null;
        }

        private void OnSuitcaseBumped()
        {
            ProceduralAudio.Instance?.PlayBump();
            peterMotion?.TriggerSquash(0.28f, 0.22f);
            Shake(bumpShakeForce);
            TriggerFlash(Palette.HazardOrange, 0.38f, 0.16f);
            TriggerHitStop();
            EmitBurst(peterMotion != null ? peterMotion.transform.position + Vector3.up : Vector3.zero, Palette.HazardOrange, 14);
        }

        private void OnWetFloorSlipped()
        {
            ProceduralAudio.Instance?.PlaySlip();
            peterMotion?.TriggerSquash(0.2f, 0.2f);
            Shake(slipShakeForce);
            EmitBurst(peterMotion != null ? peterMotion.transform.position + Vector3.up * 0.4f : Vector3.zero, Palette.GlassTint, 12);
        }

        private void OnBathroomUsed()
        {
            ProceduralAudio.Instance?.PlayFlush();
            peterMotion?.TriggerSquash(0.16f, 0.18f);
            TriggerFlash(Palette.PropTealLight, 0.32f, 0.22f);
            EmitBurst(peterMotion != null ? peterMotion.transform.position + Vector3.up : Vector3.zero, Palette.PropTealLight, 18);
        }

        private void OnUrgentBladder()
        {
            ProceduralAudio.Instance?.PlayUrgent();
            TriggerFlash(Palette.AccentGold, 0.22f, 0.18f);
            if (peterMotion != null)
                SpawnPopup("URGENT! FIND WC OR HURRY!", peterMotion.transform.position + Vector3.up * 2.5f);
        }

        private void OnStateChanged(RunState state)
        {
            ProceduralAudio.Instance?.ApplyVolumes();
            if (state == RunState.Running)
            {
                ProceduralAudio.Instance?.PlayStart();
            }
            else if (state == RunState.Won)
            {
                ProceduralAudio.Instance?.PlayWin();
                TriggerFlash(Palette.AccentGold, 0.55f, 0.25f);
                if (peterMotion != null)
                    EmitBurst(peterMotion.transform.position + Vector3.up * 1.4f, Palette.AccentGold, 40);
            }
            else if (state == RunState.Lost)
            {
                ProceduralAudio.Instance?.PlayLose();
                TriggerFlash(Palette.HazardRed, 0.5f, 0.28f);
            }
        }

        public void Shake(float force)
        {
            if (impulseSource != null)
            {
                impulseSource.GenerateImpulse(Vector3.down * force + Random.insideUnitSphere * (force * 0.35f));
            }
        }

        public void TriggerHitStop()
        {
            if (hitStopRoutine != null) StopCoroutine(hitStopRoutine);
            hitStopRoutine = StartCoroutine(HitStopRoutine());
        }

        private IEnumerator HitStopRoutine()
        {
            Time.timeScale = 0.08f;
            yield return new WaitForSecondsRealtime(hitStopSeconds);
            if (GameLoop.Instance != null && GameLoop.Instance.State == RunState.Running)
                Time.timeScale = 1f;
            hitStopRoutine = null;
        }

        public void TriggerFlash(Color color, float startAlpha, float duration)
        {
            if (flashOverlay == null) return;
            if (flashRoutine != null) StopCoroutine(flashRoutine);
            flashRoutine = StartCoroutine(Ease.Tween(duration, t =>
            {
                float a = Mathf.Lerp(startAlpha, 0f, t);
                flashOverlay.color = Palette.WithAlpha(color, a);
            }, Ease.OutCubic, unscaled: true));
        }

        public void EmitBurst(Vector3 worldPos, Color tint, int count)
        {
            if (burstParticles == null) return;
            burstParticles.transform.position = worldPos;
            var main = burstParticles.main;
            main.startColor = tint;
            burstParticles.Emit(count);
        }

        public void SpawnPopup(string message, Vector3 worldPos)
        {
            if (popupContainer == null) return;
            StartCoroutine(PopupRoutine(message, worldPos));
        }

        private IEnumerator PopupRoutine(string message, Vector3 worldPos)
        {
            ActivePopupCount++;
            var go = new GameObject("PopupText", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(popupContainer, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(400f, 58f);
            var pill = go.GetComponent<Image>();
            pill.color = Palette.WithAlpha(Palette.ShadowDark, 0.90f);
            pill.raycastTarget = false;

            var txtGO = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGO.transform.SetParent(go.transform, false);
            var txtRT = txtGO.GetComponent<RectTransform>();
            txtRT.anchorMin = Vector2.zero;
            txtRT.anchorMax = Vector2.one;
            txtRT.offsetMin = Vector2.zero;
            txtRT.offsetMax = Vector2.zero;

            var tmp = txtGO.GetComponent<TextMeshProUGUI>();
            tmp.text = message;
            tmp.fontSize = 28f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Palette.AccentGold;
            tmp.raycastTarget = false;

            var cam = Camera.main;
            float elapsed = 0f;
            const float life = 0.95f;
            while (elapsed < life)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / life);
                Vector3 currentWorld = worldPos + Vector3.up * (u * 1.1f);
                if (cam != null)
                {
                    Vector3 screen = cam.WorldToScreenPoint(currentWorld);
                    if (RectTransformUtility.ScreenPointToLocalPointInRectangle(popupContainer, screen, cam, out Vector2 localPt))
                    {
                        rt.anchoredPosition = localPt;
                    }
                }
                float scale = u < 0.22f ? Ease.OutBack(u / 0.22f) : 1f;
                rt.localScale = Vector3.one * scale;
                float fade = 1f - u * u;
                pill.color = Palette.WithAlpha(Palette.ShadowDark, 0.90f * fade);
                tmp.color = Palette.WithAlpha(Palette.AccentGold, fade);
                yield return null;
            }

            Destroy(go);
            ActivePopupCount = Mathf.Max(0, ActivePopupCount - 1);
        }
    }
}
