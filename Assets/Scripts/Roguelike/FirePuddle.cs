using UnityEngine;
using LostPassenger.Core;

namespace LostPassenger.Roguelike
{
    /// <summary>
    /// Glowing spilled Duty Free Bottle puddle that burns every enemy walking through it.
    /// </summary>
    public class FirePuddle : MonoBehaviour
    {
        public float radius = 2.6f;
        public float damagePerTick = 12f;
        public float duration = 3.2f;
        public float tickInterval = 0.35f;

        private float elapsed;
        private float tickTimer;
        private Vector3 baseScale;

        private void Awake()
        {
            baseScale = transform.localScale;
        }

        private void Update()
        {
            var dir = ArenaDirector.Instance;
            if (dir == null || dir.State != ArenaState.Running) return;

            float dt = Time.deltaTime;
            elapsed += dt;
            if (elapsed >= duration)
            {
                Destroy(gameObject);
                return;
            }

            // Pulse and shrink smoothly at end of life
            float lifeFade = elapsed > duration - 0.6f ? Mathf.Clamp01((duration - elapsed) / 0.6f) : 1f;
            float pulse = 1f + Mathf.Sin(Time.time * 12f) * 0.05f;
            transform.localScale = new Vector3(baseScale.x * pulse * lifeFade, baseScale.y, baseScale.z * pulse * lifeFade);

            tickTimer += dt;
            if (tickTimer < tickInterval) return;
            tickTimer = 0f;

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
                    e.TakeDamage(damagePerTick * dir.DamageMultiplier, transform.position, 1.4f, isCrit: false);
                }
            }
        }
    }
}
