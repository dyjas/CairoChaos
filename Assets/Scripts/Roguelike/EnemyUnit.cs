using System.Collections.Generic;
using UnityEngine;
using LostPassenger.Core;

namespace LostPassenger.Roguelike
{
    public enum EnemyKind
    {
        Suitcase,
        CigScammer,
        ParanoidEye,
        Scarab,
        TukTuk,
        BossHustler,
        MathCamelBoss
    }

    /// <summary>
    /// Goofy Cairo & Frankfurt enemy chasing Peter Rubclub.
    /// Flashes on hit, bounces back, and explodes into magnetized golden Zilla XP coins!
    /// </summary>
    public class EnemyUnit : MonoBehaviour
    {
        public static readonly List<EnemyUnit> Active = new List<EnemyUnit>();

        public EnemyKind kind;
        public float maxHp = 24f;
        public float moveSpeed = 2.6f;
        public float contactDamage = 8f;
        public float hitRadius = 0.7f;
        public int xpDrop = 1;
        public int scoreValue = 25;
        public int xpBurstCount = 1;

        public float CurrentHp { get; private set; }
        public bool IsDead { get; private set; }

        private Vector3 knockVel;
        private float flashTimer;
        private float wobblePhase;
        private Vector3 baseScale;
        private Renderer[] renderers;
        private Color[] baseColors;
        private float attackCooldown;
        private float bossShootTimer = 2.0f;

        private void Awake()
        {
            CurrentHp = maxHp;
            baseScale = transform.localScale;
            wobblePhase = Random.Range(0f, Mathf.PI * 2f);
            renderers = GetComponentsInChildren<Renderer>();
            baseColors = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i].material != null)
                {
                    baseColors[i] = renderers[i].material.HasProperty("_BaseColor")
                        ? renderers[i].material.GetColor("_BaseColor")
                        : Palette.HazardOrange;
                }
            }
        }

        private void OnEnable()
        {
            if (!Active.Contains(this)) Active.Add(this);
        }

        private void OnDisable()
        {
            Active.Remove(this);
        }

        public void Initialize(EnemyKind k, float hp, float speed, float dmg, int xp, int score, int drops, float radius)
        {
            kind = k;
            maxHp = hp;
            CurrentHp = hp;
            moveSpeed = speed;
            contactDamage = dmg;
            xpDrop = xp;
            scoreValue = score;
            xpBurstCount = drops;
            hitRadius = radius;
        }

        private void Update()
        {
            var dir = ArenaDirector.Instance;
            if (dir == null || dir.State != ArenaState.Running || IsDead) return;

            float dt = Time.deltaTime;
            if (attackCooldown > 0f) attackCooldown -= dt;

            if (flashTimer > 0f)
            {
                flashTimer -= dt;
                if (flashTimer <= 0f) SetTint(flash: false);
            }

            Transform peter = dir.peterTransform;
            if (peter == null) return;

            Vector3 toPeter = peter.position - transform.position;
            toPeter.y = 0f;
            float dist = toPeter.magnitude;
            Vector3 moveDir = dist > 0.01f ? toPeter / dist : Vector3.forward;

            // Slight separation from neighboring enemies so hordes look lush instead of stacking
            Vector3 sep = Vector3.zero;
            for (int i = 0; i < Active.Count; i++)
            {
                var other = Active[i];
                if (other == null || other == this || other.IsDead) continue;
                Vector3 d = transform.position - other.transform.position;
                d.y = 0f;
                float sq = d.sqrMagnitude;
                if (sq > 0.0001f && sq < 1.35f)
                {
                    sep += d.normalized * (1.2f - Mathf.Sqrt(sq));
                }
            }

            knockVel = Vector3.Lerp(knockVel, Vector3.zero, Mathf.Clamp01(10f * dt));
            Vector3 vel = (moveDir * moveSpeed) + (sep * 1.9f) + knockVel;
            Vector3 nextPos = transform.position + vel * dt;
            float groundY = dir.SampleGroundY(nextPos);
            if (kind == EnemyKind.ParanoidEye)
                nextPos.y = groundY + 1.6f + Mathf.Sin(Time.time * 4f + wobblePhase) * 0.35f;
            else
                nextPos.y = groundY + Mathf.Abs(Mathf.Sin(Time.time * 8f + wobblePhase)) * 0.10f;

            // Keep inside the open courtyard bounds
            nextPos.x = Mathf.Clamp(nextPos.x, -dir.arenaHalfWidth + 1f, dir.arenaHalfWidth - 1f);
            nextPos.z = Mathf.Clamp(nextPos.z, -dir.arenaHalfLength + 1f, dir.arenaHalfLength - 1f);
            transform.position = nextPos;

            if (moveDir.sqrMagnitude > 0.01f)
            {
                Quaternion targetRot = Quaternion.LookRotation(moveDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Mathf.Clamp01(8f * dt));
            }

            // Squashy bounce scale for slapstick juice
            float squish = 1f + Mathf.Sin(Time.time * 10f + wobblePhase) * 0.06f;
            transform.localScale = new Vector3(baseScale.x * (2f - squish), baseScale.y * squish, baseScale.z);

            // Contact hit on Peter
            if (dist <= hitRadius + 0.62f && attackCooldown <= 0f)
            {
                attackCooldown = 0.65f;
                dir.DamagePeter(contactDamage, transform.position);
            }

            // $2 Math-Trick Camel Boss shoots radial spinning math projectiles!
            if (kind == EnemyKind.MathCamelBoss)
            {
                bossShootTimer -= dt;
                if (bossShootTimer <= 0f)
                {
                    bossShootTimer = 2.4f;
                    dir.FireBossMathRing(transform.position + Vector3.up * 1.4f, 6);
                }
            }
        }

        public void TakeDamage(float amount, Vector3 sourcePos, float knockForce = 6f, bool isCrit = false)
        {
            if (IsDead) return;
            CurrentHp -= amount;
            Vector3 push = transform.position - sourcePos;
            push.y = 0f;
            if (push.sqrMagnitude < 0.001f) push = -transform.forward;
            knockVel = push.normalized * ((kind == EnemyKind.BossHustler || kind == EnemyKind.MathCamelBoss) ? knockForce * 0.2f : knockForce);

            flashTimer = 0.09f;
            SetTint(flash: true);
            ArenaDirector.Instance?.OnEnemyHit(transform.position, amount, isCrit);

            if (CurrentHp <= 0f)
            {
                Die();
            }
        }

        private void SetTint(bool flash)
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null || r.material == null) continue;
                Color c = flash ? Palette.LightText : baseColors[i];
                if (r.material.HasProperty("_BaseColor"))
                    r.material.SetColor("_BaseColor", c);
            }
        }

        private void Die()
        {
            if (IsDead) return;
            IsDead = true;
            Active.Remove(this);
            ArenaDirector.Instance?.OnEnemyKilled(this);
            Destroy(gameObject);
        }
    }
}
