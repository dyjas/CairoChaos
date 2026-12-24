using UnityEngine;
using LostPassenger.Core;

namespace LostPassenger.Roguelike
{
    /// <summary>
    /// Mystery Polish Cigar: Peter bought it before Frankfurt for zero reason.
    /// Now it burns every scammer who stands too close!
    /// </summary>
    public class CigarAuraWeapon : MonoBehaviour
    {
        public int level;
        public float radius = 2.9f;
        public float damagePerTick = 9f;
        public float tickInterval = 0.45f;
        public Transform visualRing;

        private float tickTimer;

        public void SetLevel(int lvl)
        {
            level = lvl;
            radius = 2.6f + lvl * 0.55f;
            damagePerTick = 8f + lvl * 5f;
            if (visualRing != null)
            {
                visualRing.gameObject.SetActive(lvl > 0);
                visualRing.localScale = new Vector3(radius * 2f, 0.04f, radius * 2f);
            }
        }

        private void Update()
        {
            var dir = ArenaDirector.Instance;
            if (dir == null || dir.State != ArenaState.Running || level <= 0) return;

            if (visualRing != null)
            {
                float pulse = 1f + Mathf.Sin(Time.time * 5f) * 0.04f;
                visualRing.localScale = new Vector3(radius * 2f * pulse, 0.04f, radius * 2f * pulse);
            }

            tickTimer += Time.deltaTime;
            if (tickTimer < tickInterval) return;
            tickTimer = 0f;

            float dmg = damagePerTick * dir.DamageMultiplier;
            var enemies = EnemyUnit.Active;
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                var e = enemies[i];
                if (e == null || e.IsDead) continue;
                Vector3 d = e.transform.position - transform.position;
                d.y = 0f;
                float r = radius + e.hitRadius;
                if (d.sqrMagnitude <= r * r)
                {
                    e.TakeDamage(dmg, transform.position, 2.2f);
                }
            }
        }
    }
}
