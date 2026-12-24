using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using LostPassenger.Audio;
using LostPassenger.Core;

namespace LostPassenger.Roguelike
{
    public enum ArenaState
    {
        Ready,
        Running,
        LevelUp,
        Paused,
        Won,
        Lost
    }

    /// <summary>
    /// Core Megabonk / Isaac-style roguelike director for Lost Passenger:
    /// escalating waves of suitcases, $10 cig scammers, and paranoid eyeballs;
    /// magnetic Zilla XP coins; 1-of-3 level-up upgrade picker; $10 Cig Hustler Boss;
    /// and Legend Score calculation!
    /// </summary>
    public class ArenaDirector : MonoBehaviour
    {
        public static ArenaDirector Instance { get; private set; }

        [Header("Arena Bounds")]
        public float arenaHalfWidth = 22f;
        public float arenaHalfLength = 22f;
        public float runDurationSeconds = 110f;
        public float bossSpawnTime = 52f;

        [Header("References")]
        public Transform peterTransform;
        public ArenaPlayer peter;
        public ArenaCameraRig cameraRig;
        public OrbitingBagWeapon bagWeapon;
        public CigarAuraWeapon cigarWeapon;
        public PerfumePulseWeapon perfumeWeapon;
        public AutoThrowWeapon throwWeapon;
        public ParticleSystem burstParticles;

        [Header("Materials")]
        public Material xpCoinMaterial;
        public Material suitBlueMat;
        public Material suitPlumMat;
        public Material suitOrangeMat;
        public Material scammerCoatMat;
        public Material scammerHatMat;
        public Material skinMat;
        public Material eyeWhiteMat;
        public Material eyePupilMat;
        public Material bossMat;
        public Material goldMat;
        public Material shadowMat;
        public Material bottleMat;

        public Color BottleColor => Palette.PropTealLight;

        [Header("Live State")]
        [SerializeField] private ArenaState state = ArenaState.Ready;
        [SerializeField] private float runTime;
        [SerializeField] private float hp = 100f;
        [SerializeField] private float maxHp = 100f;
        [SerializeField] private int level = 1;
        [SerializeField] private int xp;
        [SerializeField] private int xpToNext = 5;
        [SerializeField] private int kills;
        [SerializeField] private int legendScore;
        [SerializeField] private int paranoiaStacks;
        [SerializeField] private int usdStacks;
        [SerializeField] private bool hasNoEsim;
        [SerializeField] private bool bossSpawned;
        [SerializeField] private bool bossDefeated;

        public ArenaState State => state;
        public float RunTime => runTime;
        public float TimeLeft => Mathf.Max(0f, runDurationSeconds - runTime);
        public float Hp => hp;
        public float MaxHp => maxHp;
        public int Level => level;
        public int Xp => xp;
        public int XpToNext => xpToNext;
        public float XpNormalized => xpToNext > 0 ? Mathf.Clamp01((float)xp / xpToNext) : 0f;
        public int Kills => kills;
        public int LegendScore => legendScore;
        public int ParanoiaStacks => paranoiaStacks;
        public bool BossSpawned => bossSpawned;
        public bool BossDefeated => bossDefeated;
        public EnemyUnit ActiveBoss { get; private set; }

        // Computed multipliers from Peter's absurd upgrades!
        public float DamageMultiplier => 1f + usdStacks * 0.25f + paranoiaStacks * 0.22f + (hasNoEsim ? 0.35f : 0f);
        public float SpeedMultiplier => 1f + paranoiaStacks * 0.16f;
        public float FireRateMultiplier => 1f + paranoiaStacks * 0.22f + usdStacks * 0.08f;
        public float MagnetMultiplier => 1f + GetLevel(UpgradeId.TwoZilla) * 0.18f + (hasNoEsim ? 0.25f : 0f);
        public float ScoreMultiplier => 1f + paranoiaStacks * 0.35f + (hasNoEsim ? 0.5f : 0f);

        public readonly List<UpgradeDefinition> Catalog = new List<UpgradeDefinition>();
        public readonly Dictionary<UpgradeId, int> UpgradeLevels = new Dictionary<UpgradeId, int>();
        public readonly List<UpgradeDefinition> CurrentChoices = new List<UpgradeDefinition>();

        public event Action<ArenaState> StateChanged;
        public event Action<List<UpgradeDefinition>> LevelUpChoicesReady;
        public event Action<string, Vector3, Color> PopupRequested;

        private float spawnTimer;
        private float invulnTimer;
        private int xpCombo;
        private float xpComboTimer;
        private AudioSource sfx;
        private AudioClip coinClip;
        private AudioClip hitClip;
        private AudioClip blastClip;
        private AudioClip levelClip;
        private AudioClip bossClip;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Time.timeScale = 1f;
            BuildCatalog();
            BuildExtraAudio();
            UpgradeLevels[UpgradeId.TwoZilla] = 1;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Time.timeScale = 1f;
        }

        private void BuildCatalog()
        {
            Catalog.Clear();
            Catalog.Add(new UpgradeDefinition(UpgradeId.TwoZilla, "2 ZILLA COIN", "WEAPON", "Auto-throws spinning Zilla coins + wider XP magnet!"));
            Catalog.Add(new UpgradeDefinition(UpgradeId.LostBags, "LOST BAGS", "WEAPON", "Your friends' suitcases orbit & BONK scammers!"));
            Catalog.Add(new UpgradeDefinition(UpgradeId.DutyFreeBottle, "DUTY FREE BOTTLE", "WEAPON", "Hurls explosive Duty Free bottles! Splash AoE!"));
            Catalog.Add(new UpgradeDefinition(UpgradeId.MysteryCigar, "MYSTERY CIGAR", "AURA", "Bought in Poland for no reason. Burns nearby foes."));
            Catalog.Add(new UpgradeDefinition(UpgradeId.SiriPerfume, "SIRI'S PERFUME", "BLAST", "Periodic giant perfume cloud knocks foes away!"));
            Catalog.Add(new UpgradeDefinition(UpgradeId.OnlyUsd, "ONLY US DOLLARS", "PASSIVE", "Wrong currency! +25% DMG & +8% fire rate per stack."));
            Catalog.Add(new UpgradeDefinition(UpgradeId.HashishParanoia, "HASHISH (GLUTTON)", "CURSED", "+22% DMG, +22% rate, +16% SPD... but EYES STARE!", isCursed: true, maxLevel: 3));
            Catalog.Add(new UpgradeDefinition(UpgradeId.FreePita, "FREE PITA", "HEAL", "Waiter brought free pita! Heal +35 HP & +15 Max HP."));
            Catalog.Add(new UpgradeDefinition(UpgradeId.SparklingWater, "SPARKLING WATER", "BOLD", "Casper pays! Full HP heal + huge Legend Score boost!"));
            Catalog.Add(new UpgradeDefinition(UpgradeId.NoEsim, "NO eSIM", "CURSED", "Zero signal in Cairo! +35% DMG & +50% Legend Score!", isCursed: true, maxLevel: 1));
        }

        private void BuildExtraAudio()
        {
            sfx = gameObject.AddComponent<AudioSource>();
            sfx.spatialBlend = 0f;
            sfx.playOnAwake = false;
            coinClip = MakeTone(0.08f, 920f, 1380f);
            hitClip = MakeTone(0.07f, 240f, 100f);
            blastClip = MakeTone(0.24f, 440f, 110f);
            levelClip = MakeChord(new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.11f);
            bossClip = MakeChord(new[] { 196f, 185f, 146.8f }, 0.22f);
        }

        private AudioClip MakeTone(float secs, float f0, float f1)
        {
            int sr = 22050;
            int n = Mathf.CeilToInt(sr * secs);
            float[] d = new float[n];
            float ph = 0f;
            for (int i = 0; i < n; i++)
            {
                float u = (float)i / n;
                ph += 2f * Mathf.PI * Mathf.Lerp(f0, f1, u) / sr;
                d[i] = Mathf.Sin(ph) * (1f - u) * 0.5f;
            }
            var c = AudioClip.Create("SFX", n, 1, sr, false);
            c.SetData(d, 0);
            return c;
        }

        private AudioClip MakeChord(float[] freqs, float noteLen)
        {
            int sr = 22050;
            int n = Mathf.CeilToInt(sr * noteLen * freqs.Length);
            float[] d = new float[n];
            for (int k = 0; k < freqs.Length; k++)
            {
                int start = Mathf.FloorToInt(k * noteLen * sr);
                int len = Mathf.CeilToInt(noteLen * sr);
                float ph = 0f;
                for (int i = 0; i < len && start + i < n; i++)
                {
                    float u = (float)i / len;
                    ph += 2f * Mathf.PI * freqs[k] / sr;
                    d[start + i] = Mathf.Clamp(d[start + i] + Mathf.Sin(ph) * (1f - u * 0.7f) * 0.45f, -1f, 1f);
                }
            }
            var c = AudioClip.Create("Chord", n, 1, sr, false);
            c.SetData(d, 0);
            return c;
        }

        private void PlayClip(AudioClip clip, float gain = 0.7f, float pitch = 1f)
        {
            if (sfx == null || clip == null) return;
            float vol = ProceduralAudio.Instance != null ? ProceduralAudio.Instance.sfxVolume : 0.8f;
            sfx.pitch = pitch;
            sfx.volume = vol * gain;
            sfx.PlayOneShot(clip);
        }

        public void PlayThrowSound() => PlayClip(hitClip, 0.2f, 1.85f);

        public int GetLevel(UpgradeId id)
        {
            return UpgradeLevels.TryGetValue(id, out int lvl) ? lvl : 0;
        }

        public void StartRun()
        {
            Time.timeScale = 1f;
            SetState(ArenaState.Running);
            ProceduralAudio.Instance?.PlayStart();
        }

        public void TogglePause()
        {
            if (state == ArenaState.Running)
            {
                Time.timeScale = 0f;
                SetState(ArenaState.Paused);
            }
            else if (state == ArenaState.Paused)
            {
                Time.timeScale = 1f;
                SetState(ArenaState.Running);
            }
        }

        public void Restart()
        {
            Time.timeScale = 1f;
            EnemyUnit.Active.Clear();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void ReturnToTitle() => Restart();

        private void SetState(ArenaState next)
        {
            state = next;
            StateChanged?.Invoke(next);
        }

        private void Update()
        {
            if (state != ArenaState.Running) return;

            float dt = Time.deltaTime;
            runTime += dt;
            if (invulnTimer > 0f) invulnTimer -= dt;
            if (xpComboTimer > 0f)
            {
                xpComboTimer -= dt;
                if (xpComboTimer <= 0f) xpCombo = 0;
            }

            // Spawn waves escalating over time!
            float spawnInterval = Mathf.Max(0.32f, 1.15f - (runTime / runDurationSeconds) * 0.78f);
            spawnTimer += dt;
            if (spawnTimer >= spawnInterval && EnemyUnit.Active.Count < 48)
            {
                spawnTimer = 0f;
                int waveCount = 1 + (runTime > 20f ? 1 : 0) + (runTime > 65f ? 1 : 0);
                for (int i = 0; i < waveCount; i++) SpawnRandomEnemy();
            }

            // Spawn THE $10 CIG HUSTLER Boss!
            if (!bossSpawned && runTime >= bossSpawnTime)
            {
                ForceBossSpawn();
            }

            // Win when timer hits 0 OR boss is defeated after spawning!
            if (runTime >= runDurationSeconds || (bossDefeated && runTime >= bossSpawnTime + 2f))
            {
                Win();
            }
        }

        public void ForceBossSpawn()
        {
            if (bossSpawned) return;
            bossSpawned = true;
            Vector3 pos = GetSpawnPointAroundPeter(12f);
            ActiveBoss = SpawnEnemy(EnemyKind.BossHustler, pos);
            PlayClip(bossClip, 0.9f, 1f);
            cameraRig?.AddShake(0.75f);
            PopupRequested?.Invoke("BOSS: $10 CIG HUSTLER!", pos + Vector3.up * 3.2f, Palette.HazardRed);
        }

        private Vector3 GetSpawnPointAroundPeter(float radius)
        {
            float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            Vector3 center = peterTransform != null ? peterTransform.position : Vector3.zero;
            Vector3 p = center + new Vector3(Mathf.Cos(a) * radius, 0.2f, Mathf.Sin(a) * radius);
            p.x = Mathf.Clamp(p.x, -arenaHalfWidth + 1.5f, arenaHalfWidth - 1.5f);
            p.z = Mathf.Clamp(p.z, -arenaHalfLength + 1.5f, arenaHalfLength - 1.5f);
            return p;
        }

        private void SpawnRandomEnemy()
        {
            Vector3 pos = GetSpawnPointAroundPeter(UnityEngine.Random.Range(10.5f, 14.5f));
            float roll = UnityEngine.Random.value;
            EnemyKind kind;
            if (paranoiaStacks > 0 && roll < 0.28f + paranoiaStacks * 0.1f)
                kind = EnemyKind.ParanoidEye;
            else if (runTime > 12f && roll < 0.62f)
                kind = EnemyKind.CigScammer;
            else
                kind = EnemyKind.Suitcase;
            SpawnEnemy(kind, pos);
        }

        private EnemyUnit SpawnEnemy(EnemyKind kind, Vector3 pos)
        {
            var go = new GameObject($"Enemy_{kind}");
            go.transform.position = pos;
            var e = go.AddComponent<EnemyUnit>();
            float scaleMult = 1f + (runTime / 110f) * 0.55f;

            if (kind == EnemyKind.Suitcase)
            {
                var body = MakePrim(PrimitiveType.Cube, go.transform, new Vector3(0f, 0.55f, 0f), new Vector3(0.75f, 0.9f, 1.15f),
                    UnityEngine.Random.value < 0.5f ? suitBlueMat : suitPlumMat);
                MakePrim(PrimitiveType.Cube, body.transform, new Vector3(0f, 0.65f, 0f), new Vector3(0.25f, 0.45f, 0.4f), shadowMat);
                e.Initialize(kind, 22f * scaleMult, 2.5f, 8f, 1, 25, 1, 0.72f);
            }
            else if (kind == EnemyKind.CigScammer)
            {
                MakePrim(PrimitiveType.Capsule, go.transform, new Vector3(0f, 0.9f, 0f), new Vector3(0.65f, 0.72f, 0.65f), scammerCoatMat);
                MakePrim(PrimitiveType.Sphere, go.transform, new Vector3(0f, 1.65f, 0f), new Vector3(0.55f, 0.55f, 0.55f), skinMat);
                MakePrim(PrimitiveType.Cylinder, go.transform, new Vector3(0f, 1.98f, 0f), new Vector3(0.68f, 0.14f, 0.68f), scammerHatMat);
                e.Initialize(kind, 34f * scaleMult, 3.25f, 11f, 2, 45, 2, 0.78f);
            }
            else if (kind == EnemyKind.ParanoidEye)
            {
                MakePrim(PrimitiveType.Sphere, go.transform, new Vector3(0f, 0f, 0f), new Vector3(1.1f, 1.1f, 1.1f), eyeWhiteMat);
                MakePrim(PrimitiveType.Sphere, go.transform, new Vector3(0f, 0f, 0.48f), new Vector3(0.45f, 0.45f, 0.25f), eyePupilMat);
                e.Initialize(kind, 28f * scaleMult, 3.65f, 12f, 2, 65, 2, 0.8f);
            }
            else // BossHustler
            {
                MakePrim(PrimitiveType.Capsule, go.transform, new Vector3(0f, 1.7f, 0f), new Vector3(1.9f, 1.8f, 1.9f), bossMat);
                MakePrim(PrimitiveType.Sphere, go.transform, new Vector3(0f, 3.4f, 0f), new Vector3(1.4f, 1.35f, 1.4f), skinMat);
                MakePrim(PrimitiveType.Cylinder, go.transform, new Vector3(0f, 4.1f, 0f), new Vector3(1.8f, 0.35f, 1.8f), goldMat);
                // Giant overpriced cig box!
                MakePrim(PrimitiveType.Cube, go.transform, new Vector3(1.25f, 1.8f, 0.7f), new Vector3(0.9f, 1.25f, 0.45f), eyeWhiteMat);
                e.Initialize(kind, 1400f, 2.75f, 18f, 8, 1200, 14, 1.65f);
            }
            return e;
        }

        private GameObject MakePrim(PrimitiveType t, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
        {
            var g = GameObject.CreatePrimitive(t);
            Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            g.transform.localScale = localScale;
            g.GetComponent<Renderer>().sharedMaterial = mat;
            return g;
        }

        public void OnEnemyHit(Vector3 pos, float amount)
        {
            PlayClip(hitClip, 0.3f, UnityEngine.Random.Range(0.92f, 1.15f));
            SpawnBurst(pos + Vector3.up * 0.8f, Palette.AccentGold, 4);
        }

        public void OnEnemyKilled(EnemyUnit e)
        {
            kills++;
            legendScore += Mathf.RoundToInt(e.scoreValue * ScoreMultiplier);
            SpawnBurst(e.transform.position + Vector3.up * 0.8f, e.kind == EnemyKind.BossHustler ? Palette.AccentGold : Palette.HazardOrange,
                e.kind == EnemyKind.BossHustler ? 45 : 10);
            cameraRig?.AddShake(e.kind == EnemyKind.BossHustler ? 0.9f : 0.14f);

            int count = Mathf.Max(1, e.xpBurstCount);
            for (int i = 0; i < count; i++)
            {
                var gem = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                gem.name = "ZillaXpGem";
                Destroy(gem.GetComponent<Collider>());
                gem.transform.position = e.transform.position + Vector3.up * 0.6f;
                gem.transform.localScale = new Vector3(0.42f, 0.1f, 0.42f);
                gem.GetComponent<Renderer>().sharedMaterial = xpCoinMaterial;
                var xg = gem.AddComponent<XpGem>();
                xg.xpValue = e.kind == EnemyKind.BossHustler ? 2 : 1;
                xg.scoreValue = 20;
            }

            if (e.kind == EnemyKind.BossHustler)
            {
                bossDefeated = true;
                ActiveBoss = null;
                PopupRequested?.Invoke("SCAMMER DEFEATED! +1200", e.transform.position + Vector3.up * 3f, Palette.AccentGold);
            }
        }

        public void OnPerfumeBlast(Vector3 pos)
        {
            PlayClip(blastClip, 0.65f, 1.25f);
            cameraRig?.AddShake(0.35f);
            SpawnBurst(pos + Vector3.up * 0.8f, Palette.PropTealLight, 20);
            PopupRequested?.Invoke("SIRI'S PERFUME!", pos + Vector3.up * 2.4f, Palette.PropTealLight);
        }

        public void CollectXp(int amount, int score)
        {
            xp += amount;
            legendScore += Mathf.RoundToInt(score * ScoreMultiplier);
            xpCombo = Mathf.Min(12, xpCombo + 1);
            xpComboTimer = 1.2f;
            PlayClip(coinClip, 0.45f, 0.95f + xpCombo * 0.05f);

            if (xp >= xpToNext)
            {
                xp -= xpToNext;
                level++;
                xpToNext = Mathf.RoundToInt(5 + level * 3.5f);
                TriggerLevelUp();
            }
        }

        public void ForceLevelUp() => TriggerLevelUp();

        private void TriggerLevelUp()
        {
            CurrentChoices.Clear();
            var pool = new List<UpgradeDefinition>();
            for (int i = 0; i < Catalog.Count; i++)
            {
                var def = Catalog[i];
                if (GetLevel(def.id) < def.maxLevel) pool.Add(def);
            }

            for (int i = 0; i < 3 && pool.Count > 0; i++)
            {
                int idx = UnityEngine.Random.Range(0, pool.Count);
                CurrentChoices.Add(pool[idx]);
                pool.RemoveAt(idx);
            }

            PlayClip(levelClip, 0.7f, 1f);
            Time.timeScale = 0f;
            SetState(ArenaState.LevelUp);
            LevelUpChoicesReady?.Invoke(CurrentChoices);
        }

        public void PickUpgrade(int choiceIndex)
        {
            if (state != ArenaState.LevelUp) return;
            if (choiceIndex < 0 || choiceIndex >= CurrentChoices.Count) return;

            var chosen = CurrentChoices[choiceIndex];
            int nextLvl = GetLevel(chosen.id) + 1;
            UpgradeLevels[chosen.id] = nextLvl;

            switch (chosen.id)
            {
                case UpgradeId.TwoZilla:
                    if (throwWeapon != null) throwWeapon.zillaLevel = nextLvl;
                    break;
                case UpgradeId.LostBags:
                    bagWeapon?.SetLevel(nextLvl);
                    break;
                case UpgradeId.DutyFreeBottle:
                    if (throwWeapon != null) throwWeapon.bottleLevel = nextLvl;
                    break;
                case UpgradeId.MysteryCigar:
                    cigarWeapon?.SetLevel(nextLvl);
                    break;
                case UpgradeId.SiriPerfume:
                    perfumeWeapon?.SetLevel(nextLvl);
                    break;
                case UpgradeId.OnlyUsd:
                    usdStacks++;
                    break;
                case UpgradeId.HashishParanoia:
                    paranoiaStacks++;
                    PopupRequested?.Invoke("EVERYONE IS STARING!!", peterTransform.position + Vector3.up * 2.5f, Palette.HazardRed);
                    break;
                case UpgradeId.FreePita:
                    maxHp += 15f;
                    hp = Mathf.Min(maxHp, hp + 35f);
                    break;
                case UpgradeId.SparklingWater:
                    hp = maxHp;
                    legendScore += 650;
                    PopupRequested?.Invoke("CASPER PAID FOR SPARKLING!", peterTransform.position + Vector3.up * 2.5f, Palette.AccentGold);
                    break;
                case UpgradeId.NoEsim:
                    hasNoEsim = true;
                    break;
            }

            ProceduralAudio.Instance?.PlayClick();
            Time.timeScale = 1f;
            SetState(ArenaState.Running);
        }

        public void DamagePeter(float dmg, Vector3 sourcePos)
        {
            if (state != ArenaState.Running || invulnTimer > 0f) return;
            invulnTimer = 0.55f;
            hp = Mathf.Max(0f, hp - dmg);
            peter?.TriggerHitSquash();
            cameraRig?.AddShake(0.45f);
            PlayClip(hitClip, 0.7f, 0.65f);
            SpawnBurst(peterTransform.position + Vector3.up, Palette.HazardRed, 10);

            if (hp <= 0f) Lose();
        }

        public void Win()
        {
            if (state != ArenaState.Running && state != ArenaState.LevelUp) return;
            legendScore += 1000;
            SaveBest();
            Time.timeScale = 1f;
            PlayClip(levelClip, 0.9f, 1.0f);
            SetState(ArenaState.Won);
        }

        public void Lose()
        {
            if (state != ArenaState.Running && state != ArenaState.LevelUp) return;
            SaveBest();
            Time.timeScale = 1f;
            PlayClip(bossClip, 0.85f, 0.8f);
            SetState(ArenaState.Lost);
        }

        private void SaveBest()
        {
            int best = PlayerPrefs.GetInt("LP_BestLegend", 0);
            if (legendScore > best)
            {
                PlayerPrefs.SetInt("LP_BestLegend", legendScore);
                PlayerPrefs.Save();
            }
        }

        public int BestLegendScore => Mathf.Max(legendScore, PlayerPrefs.GetInt("LP_BestLegend", 0));

        public string ComputeRank()
        {
            if (legendScore >= 4000) return "S-TIER: CAIRO LEGEND";
            if (legendScore >= 2200) return "A-TIER: SPARKLING WATER MENACE";
            if (legendScore >= 1000) return "B-TIER: BROKE WITH 2 ZILLA";
            return "C-TIER: LOST TOURIST";
        }

        public void SpawnBurst(Vector3 pos, Color tint, int count)
        {
            if (burstParticles == null) return;
            burstParticles.transform.position = pos;
            var m = burstParticles.main;
            m.startColor = tint;
            burstParticles.Emit(count);
        }
    }
}
