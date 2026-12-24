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
    /// Full SWARM Megabonk-style roguelike director:
    /// - Up to 160 simultaneous enemies (Suitcases, Scarabs, Tuk-Tuks, $10 Cig Scammers, Paranoid Eyes, $10 Cig Hustler Boss)
    /// - 18 hilarious Peter Rubclub upgrades (weapons, passives, dashes, cursed items!)
    /// - Rare global XP Magnet & Free Pita Heal drops
    /// - Floating damage numbers (bold gold crits!), kill combo counter, paranoia edge tint!
    /// </summary>
    public class ArenaDirector : MonoBehaviour
    {
        public static ArenaDirector Instance { get; private set; }

        [Header("Arena Bounds")]
        public float arenaHalfWidth = 44f;
        public float arenaHalfLength = 44f;
        public float runDurationSeconds = 115f;
        public float bossSpawnTime = 46f;
        public float camelBossSpawnTime = 78f;
        public int maxEnemies = 200;

        /// <summary>
        /// Smooth height sampling for the elevated Pyramid Plateau dais (north end)
        /// so Peter & enemies run smoothly up/down the sandstone ramp with zero collisions/clipping!
        /// </summary>
        public float SampleGroundY(Vector3 pos)
        {
            // North Pyramid Plateau dais: z in [24, 44], x in [-26, 26], height 1.6m with ramp from z=18..24
            if (Mathf.Abs(pos.x) <= 26f && pos.z >= 18f)
            {
                float t = Mathf.Clamp01((pos.z - 18f) / 6f);
                return t * 1.6f;
            }
            return 0f;
        }

        public void SpawnXpShower(Vector3 pos, int count)
        {
            for (int i = 0; i < count; i++) SpawnXpCoin(pos, 1);
        }

        public void SpawnExternalPickup(PickupKind kind, Vector3 pos)
        {
            SpawnSpecialDrop(kind, pos);
        }

        [Header("References")]
        public Transform peterTransform;
        public ArenaPlayer peter;
        public ArenaCameraRig cameraRig;
        public OrbitingBagWeapon bagWeapon;
        public CigarAuraWeapon cigarWeapon;
        public PerfumePulseWeapon perfumeWeapon;
        public AutoThrowWeapon throwWeapon;
        public LightningStrikeWeapon lightningWeapon;
        public ParticleSystem burstParticles;

        [Header("Materials")]
        public Material xpCoinMaterial;
        public Material magnetMaterial;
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
        public Material tealMat;
        [Header("Keffiyeh Seller Boss Materials")]
        public Material sellerShirtMat;
        public Material sellerSkinMat;
        public Material sellerJeansMat;
        public Material sellerLanyardMat;
        public Material sellerToteMat;
        public Material sellerCapBlackMat;
        public Material sellerPatchRedMat;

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
        [SerializeField] private int killCombo;
        [SerializeField] private int paranoiaStacks;
        [SerializeField] private int usdStacks;
        [SerializeField] private int coffeeStacks;
        [SerializeField] private int camelTaxiStacks;
        [SerializeField] private int mathTrickStacks;
        [SerializeField] private int sandalsStacks;
        [SerializeField] private int sunscreenStacks;
        [SerializeField] private int magnetPassportStacks;
        [SerializeField] private bool hasNoEsim;
        [SerializeField] private bool bossSpawned;
        [SerializeField] private bool bossDefeated;
        [SerializeField] private bool camelBossSpawned;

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
        public int KillCombo => killCombo;
        public int LegendScore => legendScore;
        public int ParanoiaStacks => paranoiaStacks;
        public int SandalsDashBonus => sandalsStacks;
        public bool BossSpawned => bossSpawned;
        public bool BossDefeated => bossDefeated;
        public EnemyUnit ActiveBoss { get; private set; }

        // Computed multipliers from all 18 Peter upgrades + persistent MetaShop!
        public float DamageMultiplier => (1f + usdStacks * 0.25f + paranoiaStacks * 0.22f + (hasNoEsim ? 0.35f : 0f)) * MetaShop.DamageBonus;
        public float SpeedMultiplier => (1f + paranoiaStacks * 0.14f + camelTaxiStacks * 0.24f) * MetaShop.SpeedBonus;
        public float FireRateMultiplier => 1f + paranoiaStacks * 0.20f + usdStacks * 0.08f + coffeeStacks * 0.22f;
        public float MagnetMultiplier => (1f + GetLevel(UpgradeId.TwoZilla) * 0.18f + magnetPassportStacks * 0.60f + (hasNoEsim ? 0.25f : 0f)) * MetaShop.MagnetBonus;
        public float CritChance => Mathf.Clamp(0.08f + mathTrickStacks * 0.15f, 0f, 0.85f);
        public float ScoreMultiplier => 1f + paranoiaStacks * 0.35f + (hasNoEsim ? 0.50f : 0f);

        public readonly List<UpgradeDefinition> Catalog = new List<UpgradeDefinition>();
        public readonly Dictionary<UpgradeId, int> UpgradeLevels = new Dictionary<UpgradeId, int>();
        public readonly List<UpgradeDefinition> CurrentChoices = new List<UpgradeDefinition>();

        public event Action<ArenaState> StateChanged;
        public event Action<List<UpgradeDefinition>> LevelUpChoicesReady;
        public event Action<string, Vector3, Color> PopupRequested;
        public event Action<Vector3, string, Color, float> DamageNumberRequested;

        private float spawnTimer;
        private float invulnTimer;
        private float comboTimer;
        private float regenAccum;
        private int xpCombo;
        private float xpComboTimer;
        private float dmgPopupThrottle;

        private AudioSource sfx;
        private AudioClip coinClip;
        private AudioClip hitClip;
        private AudioClip blastClip;
        private AudioClip levelClip;
        private AudioClip bossClip;
        private AudioClip dashClip;
        private AudioClip magnetClip;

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
            Catalog.Add(new UpgradeDefinition(UpgradeId.LostBags, "LOST BAGS", "WEAPON", "Your friends' suitcases orbit & BONK scammers!", maxLevel: 6));
            Catalog.Add(new UpgradeDefinition(UpgradeId.DutyFreeBottle, "DUTY FREE BOTTLE", "WEAPON", "Hurls bottles that splash into burning puddles!"));
            Catalog.Add(new UpgradeDefinition(UpgradeId.MysteryCigar, "MYSTERY CIGAR", "AURA", "Bought in Poland for no reason. Burns nearby foes."));
            Catalog.Add(new UpgradeDefinition(UpgradeId.SiriPerfume, "SIRI'S PERFUME", "BLAST", "Periodic giant perfume cloud knocks foes away!"));
            Catalog.Add(new UpgradeDefinition(UpgradeId.CasperCard, "CASPER'S CARD", "LIGHTNING", "Calls down receipt lightning strikes from the sky!"));
            Catalog.Add(new UpgradeDefinition(UpgradeId.WrongGateSprint, "WRONG GATE SPRINT", "DASH", "Fires a blazing fan of boarding passes when dashing!"));
            Catalog.Add(new UpgradeDefinition(UpgradeId.OnlyUsd, "ONLY US DOLLARS", "PASSIVE", "Wrong currency! +25% DMG & +8% fire rate."));
            Catalog.Add(new UpgradeDefinition(UpgradeId.MathTrick, "$2 MATH TRICK", "CRIT", "+15% Crit Chance! Massive gold 2.3x hits!"));
            Catalog.Add(new UpgradeDefinition(UpgradeId.AirportCoffee, "AIRPORT COFFEE", "SPEED", "+22% fire rate & faster Spacebar Dash!"));
            Catalog.Add(new UpgradeDefinition(UpgradeId.CamelTaxi, "CAMEL TAXI", "SPEED", "+24% move speed & dash flattens nearby foes!"));
            Catalog.Add(new UpgradeDefinition(UpgradeId.StolenSandals, "STOLEN SANDALS", "DASH", "Longer, faster Spacebar Dash dodge!"));
            Catalog.Add(new UpgradeDefinition(UpgradeId.EgyptianSunscreen, "SUNSCREEN SPF90", "SURVIVE", "+20 Max HP & +1.8 HP/s passive regen!"));
            Catalog.Add(new UpgradeDefinition(UpgradeId.MagneticPassport, "MAGNET PASSPORT", "LOOT", "+60% XP magnet radius & pulls coin waves!"));
            Catalog.Add(new UpgradeDefinition(UpgradeId.FreePita, "FREE PITA", "HEAL", "Waiter brought free pita! Heal +35 HP & +15 Max HP."));
            Catalog.Add(new UpgradeDefinition(UpgradeId.SparklingWater, "SPARKLING WATER", "BOLD", "Casper pays! Full HP heal + +650 Legend Score!"));
            Catalog.Add(new UpgradeDefinition(UpgradeId.HashishParanoia, "HASHISH (GLUTTON)", "CURSED", "+22% DMG/rate, +14% SPD... EYES STARE!", isCursed: true, maxLevel: 3));
            Catalog.Add(new UpgradeDefinition(UpgradeId.NoEsim, "NO eSIM", "CURSED", "Zero signal in Cairo! +35% DMG & +50% Score!", isCursed: true, maxLevel: 1));
        }

        private void BuildExtraAudio()
        {
            sfx = gameObject.AddComponent<AudioSource>();
            sfx.spatialBlend = 0f;
            sfx.playOnAwake = false;
            coinClip = MakeTone(0.075f, 940f, 1440f);
            hitClip = MakeTone(0.06f, 250f, 105f);
            blastClip = MakeTone(0.24f, 440f, 100f);
            dashClip = MakeTone(0.14f, 680f, 240f);
            magnetClip = MakeChord(new[] { 659.25f, 880f, 1174.66f, 1567.98f }, 0.08f);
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

        public void PlayThrowSound() => PlayClip(hitClip, 0.16f, 1.9f);

        public int GetLevel(UpgradeId id)
        {
            return UpgradeLevels.TryGetValue(id, out int lvl) ? lvl : 0;
        }

        public string GetActiveLoadoutSummary()
        {
            var list = new List<string>();
            foreach (var kv in UpgradeLevels)
            {
                if (kv.Value <= 0) continue;
                list.Add($"{kv.Key}:{kv.Value}");
            }
            return list.Count > 0 ? string.Join("  ", list) : "2 Zilla";
        }

        public void StartRun()
        {
            maxHp = 100f + MetaShop.HpBonus;
            hp = maxHp;
            if (MetaShop.StartingBags > 0 && bagWeapon != null)
            {
                UpgradeLevels[UpgradeId.LostBags] = MetaShop.StartingBags;
                bagWeapon.SetLevel(MetaShop.StartingBags);
            }
            Time.timeScale = 1f;
            GroupChatUI.Instance?.ResetRun();
            SetState(ArenaState.Running);
            ProceduralAudio.Instance?.PlayStart();
            // Kick off with an instant exciting mini-swarm!
            for (int i = 0; i < 10; i++) SpawnRandomEnemy();
            GroupChatUI.Send("YOU", "krakow flight delayed!! RUN to gate B42!", Palette.PropTealLight, "start_1");
            GroupChatUI.Send("PETER", "which gate to go to?", Palette.AccentGold, "start_2");
        }

        public void NotifyBanner(string message, Color color)
        {
            if (peterTransform != null)
                PopupRequested?.Invoke(message, peterTransform.position + Vector3.up * 3.0f, color);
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
            XpGem.Active.Clear();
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
            if (dmgPopupThrottle > 0f) dmgPopupThrottle -= dt;

            if (comboTimer > 0f)
            {
                comboTimer -= dt;
                if (comboTimer <= 0f) killCombo = 0;
            }
            if (xpComboTimer > 0f)
            {
                xpComboTimer -= dt;
                if (xpComboTimer <= 0f) xpCombo = 0;
            }

            if (sunscreenStacks > 0 && hp < maxHp)
            {
                regenAccum += dt * (1.8f * sunscreenStacks);
                if (regenAccum >= 1f)
                {
                    hp = Mathf.Min(maxHp, hp + 1f);
                    regenAccum -= 1f;
                }
            }

            // TRUE SWARM escalation! Big juicy ring clusters!
            float spawnInterval = Mathf.Max(0.28f, 0.95f - (runTime / runDurationSeconds) * 0.62f);
            spawnTimer += dt;
            if (spawnTimer >= spawnInterval && EnemyUnit.Active.Count < maxEnemies)
            {
                spawnTimer = 0f;
                int swarmSize = 3 + Mathf.FloorToInt(runTime / 14f);
                swarmSize = Mathf.Min(swarmSize, maxEnemies - EnemyUnit.Active.Count);
                for (int i = 0; i < swarmSize; i++) SpawnRandomEnemy();
            }

            if (!bossSpawned && runTime >= bossSpawnTime)
            {
                ForceBossSpawn();
            }

            if (!camelBossSpawned && runTime >= camelBossSpawnTime)
            {
                ForceCamelBossSpawn();
            }

            if (runTime >= runDurationSeconds || (bossDefeated && camelBossSpawned && ActiveBoss == null))
            {
                Win();
            }
        }

        public void ForceCamelBossSpawn()
        {
            if (camelBossSpawned) return;
            camelBossSpawned = true;
            Vector3 pos = GetSpawnPointAroundPeter(12.5f);
            ActiveBoss = SpawnEnemy(EnemyKind.MathCamelBoss, pos);
            PlayClip(bossClip, 0.95f, 0.9f);
            cameraRig?.AddShake(0.95f);
            PopupRequested?.Invoke("BOSS: $2 MATH CAMEL!", pos + Vector3.up * 3.8f, Palette.AccentGold);
            GroupChatUI.Send("CASPER", "DO NOT FALL FOR THE $2 MATH TRICK", Palette.HazardRed, "boss_camel");
        }

        public void FireBossMathRing(Vector3 origin, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float a = (360f / count) * i * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
                p.name = "MathTrickShot";
                Destroy(p.GetComponent<Collider>());
                p.transform.position = origin + dir * 1.1f;
                p.transform.localScale = new Vector3(0.55f, 0.55f, 0.16f);
                p.GetComponent<Renderer>().sharedMaterial = suitOrangeMat;
                var bp = p.AddComponent<BossProjectile>();
                bp.direction = dir;
                bp.speed = 7.6f;
                bp.damage = 12f;
            }
        }

        public void ForceSwarmBurst(int count = 20)
        {
            for (int i = 0; i < count && EnemyUnit.Active.Count < maxEnemies; i++)
            {
                SpawnRandomEnemy();
            }
            PopupRequested?.Invoke("SWARM INCOMING!", peterTransform.position + Vector3.up * 3f, Palette.HazardOrange);
        }

        public void ForceBossSpawn()
        {
            if (bossSpawned) return;
            bossSpawned = true;
            Vector3 pos = GetSpawnPointAroundPeter(11.5f);
            ActiveBoss = SpawnEnemy(EnemyKind.BossHustler, pos);
            PlayClip(bossClip, 0.95f, 1f);
            cameraRig?.AddShake(0.85f);
            PopupRequested?.Invoke("BOSS: KEFFIYEH SELLER!", pos + Vector3.up * 3.8f, Palette.AccentGold);
            GroupChatUI.Send("YOU", "bro he just wrapped a scarf on your head for $20!!", Palette.HazardOrange, "boss_cig");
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
            Vector3 pos = GetSpawnPointAroundPeter(UnityEngine.Random.Range(10f, 15.5f));
            float roll = UnityEngine.Random.value;
            EnemyKind kind;
            if (paranoiaStacks > 0 && roll < 0.24f + paranoiaStacks * 0.08f)
                kind = EnemyKind.ParanoidEye;
            else if (runTime > 16f && roll < 0.42f)
                kind = EnemyKind.TukTuk;
            else if (roll < 0.65f)
                kind = EnemyKind.Scarab;
            else if (roll < 0.85f)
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
            float scaleMult = 1f + (runTime / 115f) * 0.55f;

            if (kind == EnemyKind.Scarab)
            {
                // Fast tiny swarm critters! So satisfying to shred in bunches!
                MakePrim(PrimitiveType.Sphere, go.transform, new Vector3(0f, 0.35f, 0f), new Vector3(0.75f, 0.42f, 0.9f), suitOrangeMat);
                MakePrim(PrimitiveType.Sphere, go.transform, new Vector3(0f, 0.42f, 0.38f), new Vector3(0.32f, 0.28f, 0.32f), shadowMat);
                e.Initialize(kind, 12f * scaleMult, 3.7f, 5f, 1, 15, 1, 0.52f);
            }
            else if (kind == EnemyKind.Suitcase)
            {
                var body = MakePrim(PrimitiveType.Cube, go.transform, new Vector3(0f, 0.55f, 0f), new Vector3(0.75f, 0.9f, 1.15f),
                    UnityEngine.Random.value < 0.5f ? suitBlueMat : suitPlumMat);
                MakePrim(PrimitiveType.Cube, body.transform, new Vector3(0f, 0.65f, 0f), new Vector3(0.25f, 0.45f, 0.4f), shadowMat);
                MakePrim(PrimitiveType.Cube, body.transform, new Vector3(0.52f, 0f, 0f), new Vector3(0.12f, 0.16f, 0.9f), goldMat);
                e.Initialize(kind, 22f * scaleMult, 2.6f, 8f, 1, 25, 1, 0.72f);
            }
            else if (kind == EnemyKind.TukTuk)
            {
                // Speeding Cairo Tuk-Tuk scooter!
                MakePrim(PrimitiveType.Cube, go.transform, new Vector3(0f, 0.55f, 0f), new Vector3(1.1f, 0.7f, 1.7f), tealMat);
                MakePrim(PrimitiveType.Cube, go.transform, new Vector3(0f, 1.08f, -0.15f), new Vector3(1.15f, 0.45f, 1.25f), goldMat);
                MakePrim(PrimitiveType.Cylinder, go.transform, new Vector3(0f, 0.35f, 0.85f), new Vector3(0.4f, 0.25f, 0.4f), shadowMat);
                e.Initialize(kind, 42f * scaleMult, 4.1f, 12f, 2, 55, 2, 0.95f);
            }
            else if (kind == EnemyKind.CigScammer)
            {
                MakePrim(PrimitiveType.Capsule, go.transform, new Vector3(0f, 0.9f, 0f), new Vector3(0.65f, 0.72f, 0.65f), scammerCoatMat);
                MakePrim(PrimitiveType.Sphere, go.transform, new Vector3(0f, 1.65f, 0f), new Vector3(0.55f, 0.55f, 0.55f), skinMat);
                MakePrim(PrimitiveType.Cylinder, go.transform, new Vector3(0f, 1.98f, 0f), new Vector3(0.68f, 0.14f, 0.68f), scammerHatMat);
                MakePrim(PrimitiveType.Cube, go.transform, new Vector3(0f, 1.68f, 0.24f), new Vector3(0.38f, 0.12f, 0.08f), shadowMat);
                e.Initialize(kind, 34f * scaleMult, 3.3f, 11f, 2, 45, 2, 0.78f);
            }
            else if (kind == EnemyKind.ParanoidEye)
            {
                MakePrim(PrimitiveType.Sphere, go.transform, Vector3.zero, new Vector3(1.15f, 1.15f, 1.15f), eyeWhiteMat);
                MakePrim(PrimitiveType.Sphere, go.transform, new Vector3(0f, 0f, 0.50f), new Vector3(0.48f, 0.48f, 0.26f), eyePupilMat);
                e.Initialize(kind, 28f * scaleMult, 3.7f, 12f, 2, 65, 2, 0.8f);
            }
            else if (kind == EnemyKind.MathCamelBoss)
            {
                // $2 Math-Trick Camel Boss: chunky golden camel + turbaned scammer + floating sign!
                MakePrim(PrimitiveType.Cube, go.transform, new Vector3(0f, 1.35f, 0f), new Vector3(1.5f, 1.3f, 2.8f), goldMat);
                MakePrim(PrimitiveType.Sphere, go.transform, new Vector3(0f, 2.25f, -0.15f), new Vector3(1.1f, 1.15f, 1.3f), suitOrangeMat);
                MakePrim(PrimitiveType.Cube, go.transform, new Vector3(0f, 2.0f, 1.55f), new Vector3(0.65f, 1.3f, 0.65f), goldMat);
                MakePrim(PrimitiveType.Sphere, go.transform, new Vector3(0f, 2.75f, 1.8f), new Vector3(0.85f, 0.7f, 1.1f), goldMat);
                MakePrim(PrimitiveType.Capsule, go.transform, new Vector3(0f, 3.0f, -0.15f), new Vector3(0.95f, 1.0f, 0.95f), bossMat);
                MakePrim(PrimitiveType.Cylinder, go.transform, new Vector3(0f, 4.15f, -0.15f), new Vector3(1.05f, 0.25f, 1.05f), tealMat);
                e.Initialize(kind, 2200f, 3.1f, 20f, 12, 2200, 22, 1.85f);
            }
            else
            {
                // BossHustler -> The Iconic KEFFIYEH SELLER BOSS (from the real Cairo photo!)
                var bRoot = new GameObject("KeffiyehSellerModel").transform;
                bRoot.SetParent(go.transform, false);
                bRoot.localScale = Vector3.one * 2.05f;

                var mShirtS = sellerShirtMat != null ? sellerShirtMat : eyeWhiteMat;
                var mSkinS = sellerSkinMat != null ? sellerSkinMat : skinMat;
                var mJeansS = sellerJeansMat != null ? sellerJeansMat : tealMat;
                var mLanS = sellerLanyardMat != null ? sellerLanyardMat : tealMat;
                var mToteS = sellerToteMat != null ? sellerToteMat : goldMat;
                var mCapS = sellerCapBlackMat != null ? sellerCapBlackMat : shadowMat;
                var mRedS = sellerPatchRedMat != null ? sellerPatchRedMat : bossMat;

                // Light-blue distressed jeans + black belt + dark shoes
                MakePrim(PrimitiveType.Cylinder, bRoot, new Vector3(-0.19f, 0.34f, 0f), new Vector3(0.22f, 0.34f, 0.22f), mJeansS);
                MakePrim(PrimitiveType.Cylinder, bRoot, new Vector3(0.19f, 0.34f, 0f), new Vector3(0.22f, 0.34f, 0.22f), mJeansS);
                MakePrim(PrimitiveType.Cube, bRoot, new Vector3(-0.19f, 0.07f, 0.08f), new Vector3(0.22f, 0.12f, 0.36f), shadowMat);
                MakePrim(PrimitiveType.Cube, bRoot, new Vector3(0.19f, 0.07f, 0.08f), new Vector3(0.22f, 0.12f, 0.36f), shadowMat);
                MakePrim(PrimitiveType.Cube, bRoot, new Vector3(0f, 0.68f, 0f), new Vector3(0.68f, 0.09f, 0.44f), shadowMat);

                // Pale ice-blue button-up long-sleeve shirt + dark buttons
                MakePrim(PrimitiveType.Cube, bRoot, new Vector3(0f, 1.12f, 0f), new Vector3(0.70f, 0.84f, 0.44f), mShirtS);
                for (int bi = 0; bi < 4; bi++)
                    MakePrim(PrimitiveType.Sphere, bRoot, new Vector3(0f, 0.86f + bi * 0.17f, 0.225f), new Vector3(0.05f, 0.05f, 0.03f), shadowMat);

                // Bright lime-green lanyard V-strap + tourist guide ID badge!
                var lanL = MakePrim(PrimitiveType.Cube, bRoot, new Vector3(-0.08f, 1.24f, 0.24f), new Vector3(0.06f, 0.56f, 0.03f), mLanS);
                lanL.transform.localRotation = Quaternion.Euler(0f, 0f, 18f);
                var lanR = MakePrim(PrimitiveType.Cube, bRoot, new Vector3(0.08f, 1.24f, 0.24f), new Vector3(0.06f, 0.56f, 0.03f), mLanS);
                lanR.transform.localRotation = Quaternion.Euler(0f, 0f, -18f);
                MakePrim(PrimitiveType.Cube, bRoot, new Vector3(0f, 0.90f, 0.255f), new Vector3(0.24f, 0.17f, 0.04f), eyeWhiteMat);
                MakePrim(PrimitiveType.Cube, bRoot, new Vector3(0f, 0.945f, 0.278f), new Vector3(0.22f, 0.04f, 0.02f), mLanS);

                // Beige canvas shoulder tote bag on his LEFT shoulder overflowing with dangling keffiyeh scarves!
                MakePrim(PrimitiveType.Cube, bRoot, new Vector3(-0.46f, 0.94f, -0.02f), new Vector3(0.28f, 0.54f, 0.48f), mToteS);
                var scarf1 = MakePrim(PrimitiveType.Cube, bRoot, new Vector3(-0.48f, 0.55f, -0.08f), new Vector3(0.08f, 0.42f, 0.16f), shadowMat);
                scarf1.transform.localRotation = Quaternion.Euler(8f, 0f, 12f);
                var scarf2 = MakePrim(PrimitiveType.Cube, bRoot, new Vector3(-0.50f, 0.53f, 0.08f), new Vector3(0.07f, 0.44f, 0.14f), eyeWhiteMat);
                scarf2.transform.localRotation = Quaternion.Euler(-6f, 0f, 16f);

                // Arms: ice-blue sleeves + olive-tan hands (right arm bent forward casually holding a lit cigarette!)
                var lArmPivot = new GameObject("LeftArm").transform;
                lArmPivot.SetParent(bRoot, false);
                lArmPivot.localPosition = new Vector3(-0.44f, 1.44f, 0f);
                lArmPivot.localRotation = Quaternion.Euler(0f, 0f, 10f);
                MakePrim(PrimitiveType.Cylinder, lArmPivot, new Vector3(0f, -0.27f, 0f), new Vector3(0.18f, 0.27f, 0.18f), mShirtS);
                MakePrim(PrimitiveType.Sphere, lArmPivot, new Vector3(0f, -0.57f, 0f), new Vector3(0.16f, 0.16f, 0.16f), mSkinS);

                var rArmPivot = new GameObject("RightArm").transform;
                rArmPivot.SetParent(bRoot, false);
                rArmPivot.localPosition = new Vector3(0.44f, 1.44f, 0f);
                rArmPivot.localRotation = Quaternion.Euler(-68f, -12f, -12f);
                MakePrim(PrimitiveType.Cylinder, rArmPivot, new Vector3(0f, -0.27f, 0f), new Vector3(0.18f, 0.27f, 0.18f), mShirtS);
                MakePrim(PrimitiveType.Sphere, rArmPivot, new Vector3(0f, -0.57f, 0f), new Vector3(0.16f, 0.16f, 0.16f), mSkinS);
                var hCig = MakePrim(PrimitiveType.Cylinder, rArmPivot, new Vector3(0f, -0.66f, 0.10f), new Vector3(0.036f, 0.10f, 0.036f), eyeWhiteMat);
                hCig.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                MakePrim(PrimitiveType.Sphere, rArmPivot, new Vector3(0f, -0.66f, 0.20f), new Vector3(0.04f, 0.04f, 0.04f), suitOrangeMat);

                // Head (warm olive-tan skin) + dark wrap-around sunglasses + stubble!
                MakePrim(PrimitiveType.Sphere, bRoot, new Vector3(0f, 1.78f, 0.02f), new Vector3(0.52f, 0.56f, 0.50f), mSkinS);
                MakePrim(PrimitiveType.Sphere, bRoot, new Vector3(0f, 1.75f, 0.27f), new Vector3(0.11f, 0.11f, 0.13f), mSkinS);
                MakePrim(PrimitiveType.Cube, bRoot, new Vector3(0f, 1.83f, 0.23f), new Vector3(0.46f, 0.125f, 0.12f), shadowMat);
                MakePrim(PrimitiveType.Cube, bRoot, new Vector3(0f, 1.66f, 0.24f), new Vector3(0.22f, 0.045f, 0.06f), shadowMat);

                // Black crown baseball cap + WHITE curved brim + white/red front patch!
                MakePrim(PrimitiveType.Sphere, bRoot, new Vector3(0f, 1.94f, 0f), new Vector3(0.56f, 0.34f, 0.55f), mCapS);
                var brim = MakePrim(PrimitiveType.Sphere, bRoot, new Vector3(0f, 1.91f, 0.26f), new Vector3(0.48f, 0.06f, 0.35f), eyeWhiteMat);
                brim.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
                var cPatch = MakePrim(PrimitiveType.Cube, bRoot, new Vector3(0f, 2.02f, 0.248f), new Vector3(0.19f, 0.12f, 0.02f), eyeWhiteMat);
                cPatch.transform.localRotation = Quaternion.Euler(-22f, 0f, 0f);
                var cRed = MakePrim(PrimitiveType.Cube, bRoot, new Vector3(0f, 2.02f, 0.258f), new Vector3(0.08f, 0.08f, 0.015f), mRedS);
                cRed.transform.localRotation = Quaternion.Euler(-22f, 0f, 0f);

                e.Initialize(kind, 1600f, 2.95f, 18f, 8, 1500, 18, 1.65f);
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

        public void OnEnemyHit(Vector3 pos, float amount, bool isCrit = false)
        {
            PlayClip(hitClip, 0.24f, isCrit ? 1.45f : UnityEngine.Random.Range(0.92f, 1.15f));
            SpawnBurst(pos + Vector3.up * 0.8f, isCrit ? Palette.AccentGold : Palette.HazardOrange, isCrit ? 8 : 3);
            if (isCrit || dmgPopupThrottle <= 0f)
            {
                dmgPopupThrottle = isCrit ? 0.02f : 0.07f;
                string txt = isCrit ? $"{Mathf.RoundToInt(amount)}!" : $"{Mathf.RoundToInt(amount)}";
                DamageNumberRequested?.Invoke(pos + Vector3.up * 1.4f, txt, isCrit ? Palette.AccentGold : Palette.LightText, isCrit ? 1.45f : 1f);
            }
        }

        public void OnEnemyKilled(EnemyUnit e)
        {
            kills++;
            killCombo++;
            comboTimer = 2.6f;
            legendScore += Mathf.RoundToInt(e.scoreValue * ScoreMultiplier * (1f + Mathf.Min(1f, killCombo * 0.02f)));
            SpawnBurst(e.transform.position + Vector3.up * 0.8f, e.kind == EnemyKind.BossHustler ? Palette.AccentGold : Palette.HazardOrange,
                e.kind == EnemyKind.BossHustler ? 60 : 8);
            cameraRig?.AddShake(e.kind == EnemyKind.BossHustler ? 0.95f : 0.09f);

            int count = Mathf.Max(1, e.xpBurstCount);
            for (int i = 0; i < count; i++) SpawnXpCoin(e.transform.position, e.kind == EnemyKind.BossHustler ? 2 : 1);

            // Rare juicy special drops!
            float dropRoll = UnityEngine.Random.value;
            if (e.kind == EnemyKind.BossHustler || dropRoll < 0.045f)
            {
                SpawnSpecialDrop(PickupKind.XpMagnet, e.transform.position + Vector3.right * 0.7f);
            }
            else if (dropRoll < 0.085f && hp < maxHp * 0.9f)
            {
                SpawnSpecialDrop(PickupKind.FreePitaHeal, e.transform.position);
            }

            if (e.kind == EnemyKind.BossHustler)
            {
                bossDefeated = true;
                ActiveBoss = null;
                PopupRequested?.Invoke("KEFFIYEH SELLER DEFEATED! +1500", e.transform.position + Vector3.up * 3f, Palette.AccentGold);
                GroupChatUI.Send("CASPER", "we got a free scarf out of it tho", Palette.PropTealLight, "boss_down");
            }
            if (killCombo == 25)
                GroupChatUI.Send("CASPER", "ok wait peter is actually cooking??", Palette.PropTealLight, "combo_25");
            else if (killCombo == 60)
                GroupChatUI.Send("YOU", "WHO IS THIS MAN?! cairo legend", Palette.AccentGold, "combo_60");
        }

        private void SpawnXpCoin(Vector3 pos, int xpVal)
        {
            var gem = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            gem.name = "ZillaXpGem";
            Destroy(gem.GetComponent<Collider>());
            gem.transform.position = pos + Vector3.up * 0.6f;
            gem.transform.localScale = new Vector3(0.42f, 0.1f, 0.42f);
            gem.GetComponent<Renderer>().sharedMaterial = xpCoinMaterial;
            var xg = gem.AddComponent<XpGem>();
            xg.xpValue = xpVal;
            xg.scoreValue = 20;
        }

        private void SpawnSpecialDrop(PickupKind kind, Vector3 pos)
        {
            var go = GameObject.CreatePrimitive(kind == PickupKind.XpMagnet ? PrimitiveType.Cube : PrimitiveType.Cylinder);
            go.name = $"Drop_{kind}";
            Destroy(go.GetComponent<Collider>());
            go.transform.position = new Vector3(pos.x, 0.8f, pos.z);
            go.transform.localScale = kind == PickupKind.XpMagnet ? new Vector3(0.55f, 0.55f, 0.55f) : new Vector3(0.75f, 0.18f, 0.75f);
            if (kind == PickupKind.XpMagnet) go.transform.rotation = Quaternion.Euler(45f, 0f, 45f);
            go.GetComponent<Renderer>().sharedMaterial = kind == PickupKind.XpMagnet ? magnetMaterial : goldMat;
            var sp = go.AddComponent<SpecialPickup>();
            sp.kind = kind;
        }

        public void TriggerGlobalMagnet(Vector3 pos)
        {
            PlayClip(magnetClip, 0.85f, 1f);
            SpawnBurst(pos, Palette.PropTealLight, 28);
            cameraRig?.AddShake(0.32f);
            for (int i = 0; i < XpGem.Active.Count; i++)
            {
                if (XpGem.Active[i] != null) XpGem.Active[i].ForceMagnetize();
            }
            PopupRequested?.Invoke("2 ZILLA VACUUM!", pos + Vector3.up * 2.2f, Palette.PropTealLight);
        }

        public void HealPeter(float amount, string label, Vector3 pos)
        {
            hp = Mathf.Min(maxHp, hp + amount);
            PlayClip(levelClip, 0.5f, 1.3f);
            SpawnBurst(pos, Palette.AccentGold, 16);
            PopupRequested?.Invoke(label, pos + Vector3.up * 2.2f, Palette.AccentGold);
        }

        public void OnPeterJump(Vector3 pos, bool isDoubleJump)
        {
            PlayClip(hitClip, 0.28f, isDoubleJump ? 1.65f : 1.32f);
            SpawnBurst(pos + Vector3.up * 0.15f, isDoubleJump ? Palette.PropTealLight : Palette.LightText, isDoubleJump ? 10 : 6);
            if (isDoubleJump) cameraRig?.AddFovPunch(3.5f);
        }

        public void OnAwningBounce(Vector3 pos)
        {
            PlayClip(levelClip, 0.48f, 1.45f);
            SpawnBurst(pos + Vector3.up * 0.5f, Palette.AccentGold, 16);
            cameraRig?.AddFovPunch(7f);
            cameraRig?.AddShake(0.22f);
            PopupRequested?.Invoke("BOING!", pos + Vector3.up * 2.2f, Palette.AccentGold);
            GroupChatUI.Send("CASPER", "bro stop bouncing on the bazaar tents", Palette.PropTealLight, "awning_1");
        }

        public void OnGroundSlam(Vector3 pos, float peakHeight)
        {
            float radius = Mathf.Lerp(5.4f, 8.2f, Mathf.Clamp01((peakHeight - 1.5f) / 6f));
            float dmg = (48f + peakHeight * 14f) * DamageMultiplier;
            PlayClip(blastClip, 0.85f, 0.82f);
            cameraRig?.AddShake(0.68f);
            cameraRig?.AddFovPunch(9f);
            SpawnBurst(pos + Vector3.up * 0.25f, Palette.AccentGold, 28);
            SpawnBurst(pos + Vector3.up * 0.4f, Palette.HazardOrange, 16);
            StartCoroutine(DoHitstop(0.045f));

            int bonked = 0;
            var enemies = EnemyUnit.Active;
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                var e = enemies[i];
                if (e == null || e.IsDead) continue;
                float d = Vector3.Distance(new Vector3(e.transform.position.x, pos.y, e.transform.position.z), pos);
                if (d <= radius)
                {
                    e.TakeDamage(dmg, pos, 15f, isCrit: true);
                    bonked++;
                }
            }
            PopupRequested?.Invoke(bonked >= 4 ? $"MEGA BONK x{bonked}!" : "BONK!", pos + Vector3.up * 2.3f, Palette.AccentGold);
            if (bonked >= 4)
                GroupChatUI.Send("YOU", $"OHHH he just flattened {bonked} scammers from space!!", Palette.AccentGold, "slam_hype");
        }

        private System.Collections.IEnumerator DoHitstop(float duration)
        {
            if (state != ArenaState.Running) yield break;
            float prev = Time.timeScale;
            Time.timeScale = 0.08f;
            yield return new WaitForSecondsRealtime(duration);
            if (state == ArenaState.Running) Time.timeScale = prev > 0.5f ? prev : 1f;
        }

        public void OnPeterDash(Vector3 pos, Vector3 dir)
        {
            PlayClip(dashClip, 0.45f, 1.15f);
            SpawnBurst(pos + Vector3.up * 0.4f, Palette.LightText, 12);
            cameraRig?.AddShake(0.14f);
            if (camelTaxiStacks > 0)
            {
                // Camel Taxi shockwave flattens nearby foes!
                var enemies = EnemyUnit.Active;
                for (int i = enemies.Count - 1; i >= 0; i--)
                {
                    var e = enemies[i];
                    if (e == null || e.IsDead) continue;
                    if (Vector3.Distance(e.transform.position, pos) <= 3.6f)
                    {
                        e.TakeDamage(32f * camelTaxiStacks * DamageMultiplier, pos, 11f, isCrit: true);
                    }
                }
            }
            throwWeapon?.FireBoardingPassFan(pos, dir, this);
        }

        public void OnLightningStrike(Vector3 pos)
        {
            PlayClip(blastClip, 0.48f, 1.55f);
            SpawnBurst(pos + Vector3.up * 0.6f, Palette.PropTealLight, 14);
            cameraRig?.AddShake(0.18f);
        }

        public void OnPerfumeBlast(Vector3 pos)
        {
            PlayClip(blastClip, 0.65f, 1.25f);
            cameraRig?.AddShake(0.35f);
            SpawnBurst(pos + Vector3.up * 0.8f, Palette.PropTealLight, 24);
            PopupRequested?.Invoke("SIRI'S PERFUME!", pos + Vector3.up * 2.4f, Palette.PropTealLight);
        }

        public void CollectXp(int amount, int score)
        {
            xp += amount;
            legendScore += Mathf.RoundToInt(score * ScoreMultiplier);
            xpCombo = Mathf.Min(16, xpCombo + 1);
            xpComboTimer = 1.2f;
            PlayClip(coinClip, 0.42f, 0.95f + xpCombo * 0.055f);

            if (xp >= xpToNext)
            {
                xp -= xpToNext;
                level++;
                xpToNext = Mathf.RoundToInt(5 + level * 3.8f);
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
            SpawnBurst(peterTransform.position + Vector3.up * 1.2f, Palette.AccentGold, 30);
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
                    GroupChatUI.Send("CASPER", "2 bottles per passport bro thats the rule!", Palette.AccentGold, "upg_duty");
                    break;
                case UpgradeId.MysteryCigar:
                    cigarWeapon?.SetLevel(nextLvl);
                    break;
                case UpgradeId.SiriPerfume:
                    perfumeWeapon?.SetLevel(nextLvl);
                    GroupChatUI.Send("YOU", "did u just buy perfume for siri with $30 left??", Palette.HazardOrange, "upg_perfume");
                    break;
                case UpgradeId.CasperCard:
                    lightningWeapon?.SetLevel(nextLvl);
                    GroupChatUI.Send("CASPER", "fine put it on my card i guess", Palette.PropTealLight, "upg_casper");
                    break;
                case UpgradeId.WrongGateSprint:
                    if (throwWeapon != null) throwWeapon.boardingPassLevel = nextLvl;
                    break;
                case UpgradeId.OnlyUsd:
                    usdStacks++;
                    break;
                case UpgradeId.MathTrick:
                    mathTrickStacks++;
                    break;
                case UpgradeId.AirportCoffee:
                    coffeeStacks++;
                    break;
                case UpgradeId.CamelTaxi:
                    camelTaxiStacks++;
                    break;
                case UpgradeId.StolenSandals:
                    sandalsStacks++;
                    break;
                case UpgradeId.EgyptianSunscreen:
                    sunscreenStacks++;
                    maxHp += 20f;
                    hp = Mathf.Min(maxHp, hp + 20f);
                    break;
                case UpgradeId.MagneticPassport:
                    magnetPassportStacks++;
                    TriggerGlobalMagnet(peterTransform.position);
                    break;
                case UpgradeId.HashishParanoia:
                    paranoiaStacks++;
                    PopupRequested?.Invoke("EVERYONE IS STARING!!", peterTransform.position + Vector3.up * 2.6f, Palette.HazardRed);
                    GroupChatUI.Send("PETER", "guys everyone in cairo is staring at me", Palette.HazardRed, "upg_hashish");
                    break;
                case UpgradeId.FreePita:
                    maxHp += 15f;
                    hp = Mathf.Min(maxHp, hp + 35f);
                    GroupChatUI.Send("PETER", "is the pita free? what about water?", Palette.AccentGold, "upg_pita");
                    break;
                case UpgradeId.SparklingWater:
                    hp = maxHp;
                    legendScore += 650;
                    PopupRequested?.Invoke("CASPER PAID FOR SPARKLING!", peterTransform.position + Vector3.up * 2.6f, Palette.AccentGold);
                    GroupChatUI.Send("CASPER", "bro I offered FREE still water why sparkling??", Palette.PropTealLight, "upg_sparkling");
                    break;
                case UpgradeId.NoEsim:
                    hasNoEsim = true;
                    GroupChatUI.Send("YOU", "he didn't even buy an eSIM before flying...", Palette.HazardOrange, "upg_esim");
                    break;
            }

            ProceduralAudio.Instance?.PlayClick();
            Time.timeScale = 1f;
            SetState(ArenaState.Running);
        }

        public void DamagePeter(float dmg, Vector3 sourcePos)
        {
            if (state != ArenaState.Running || invulnTimer > 0f || (peter != null && peter.IsDashing)) return;
            invulnTimer = 0.5f;
            hp = Mathf.Max(0f, hp - dmg);
            peter?.TriggerHitSquash();
            cameraRig?.AddShake(0.42f);
            PlayClip(hitClip, 0.7f, 0.65f);
            SpawnBurst(peterTransform.position + Vector3.up, Palette.HazardRed, 10);
            if (hp > 0f && hp < maxHp * 0.35f)
                GroupChatUI.Send("PETER", "we're going to egyptian jail bro help", Palette.HazardRed, "low_hp");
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
            // Award persistent Meta-Shop 2 Zilla coins every run!
            int earned = Mathf.Max(20, Mathf.RoundToInt(legendScore * 0.1f));
            MetaShop.AddBank(earned);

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
            if (legendScore >= 6000) return "S+-TIER: PYRAMID GOD";
            if (legendScore >= 3800) return "S-TIER: CAIRO LEGEND";
            if (legendScore >= 2000) return "A-TIER: SPARKLING WATER MENACE";
            if (legendScore >= 900) return "B-TIER: BROKE WITH 2 ZILLA";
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
