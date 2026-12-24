using System.Collections;
using UnityEngine;
using LostPassenger.Core;

namespace LostPassenger.Roguelike
{
    /// <summary>
    /// Siri's Perfume Enlightenment: periodic giant expanding perfume blast
    /// that blasts scammers backward and sends them running!
    /// </summary>
    public class PerfumePulseWeapon : MonoBehaviour
    {
        public int level;
        public float blastRadius = 5.4f;
        public float damage = 34f;
        public float cooldown = 3.8f;
        public Transform pulseRing;

        private float timer;

        public void SetLevel(int lvl)
        {
            level = lvl;
            blastRadius = 4.6f + lvl * 0.9f;
            damage = 28f + lvl * 14f;
            cooldown = Mathf.Max(1.6f, 4.1f - lvl * 0.4f);
            timer = cooldown * 0.65f;
        }

        private void Update()
        {
            var dir = ArenaDirector.Instance;
            if (dir == null || dir.State != ArenaState.Running || level <= 0) return;

            timer += Time.deltaTime;
            if (timer >= cooldown)
            {
                timer = 0f;
                FirePulse();
            }
        }

        private void FirePulse()
        {
            var dir = ArenaDirector.Instance;
            if (dir == null) return;

            float dmg = damage * dir.DamageMultiplier;
            var enemies = EnemyUnit.Active;
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                var e = enemies[i];
                if (e == null || e.IsDead) continue;
                Vector3 d = e.transform.position - transform.position;
                d.y = 0f;
                if (d.magnitude <= blastRadius + e.hitRadius)
                {
                    e.TakeDamage(dmg, transform.position, 13f);
                }
            }

            dir.OnPerfumeBlast(transform.position);
            if (pulseRing != null)
            {
                StartCoroutine(AnimateRing());
            }
        }

        private IEnumerator AnimateRing()
        {
            pulseRing.gameObject.SetActive(true);
            float t = 0f;
            const float dur = 0.35f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Ease.OutCubic(t / dur);
                float d = Mathf.Lerp(0.5f, blastRadius * 2f, u);
                pulseRing.localScale = new Vector3(d, 0.08f, d);
                yield return null;
            }
            pulseRing.gameObject.SetActive(false);
        }
    }
}
