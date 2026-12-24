using System.Collections;
using UnityEngine;
using LostPassenger.Core;

namespace LostPassenger.Roguelike
{
    /// <summary>
    /// Casper's Credit Card: calls down blinding gold/cyan lightning strikes
    /// onto random scammers across the swarm (bonus Legend Score on kills!).
    /// </summary>
    public class LightningStrikeWeapon : MonoBehaviour
    {
        public int level;
        public Material beamMaterial;

        private float timer;

        public void SetLevel(int lvl)
        {
            level = lvl;
            timer = 0.6f;
        }

        private void Update()
        {
            var dir = ArenaDirector.Instance;
            if (dir == null || dir.State != ArenaState.Running || level <= 0) return;

            timer += Time.deltaTime * dir.FireRateMultiplier;
            float cd = Mathf.Max(0.7f, 2.5f - level * 0.28f);
            if (timer >= cd)
            {
                timer = 0f;
                int strikes = Mathf.Clamp(level, 1, 4);
                for (int i = 0; i < strikes; i++) FireStrike(dir);
            }
        }

        private void FireStrike(ArenaDirector dir)
        {
            var enemies = EnemyUnit.Active;
            if (enemies.Count == 0) return;

            int idx = Random.Range(0, enemies.Count);
            var target = enemies[idx];
            if (target == null || target.IsDead) return;

            Vector3 pos = target.transform.position;
            float dmg = (42f + level * 18f) * dir.DamageMultiplier;
            bool crit = Random.value < dir.CritChance;
            if (crit) dmg *= 2.2f;

            // AoE splash around strike point
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                var e = enemies[i];
                if (e == null || e.IsDead) continue;
                Vector3 d = e.transform.position - pos;
                d.y = 0f;
                if (d.magnitude <= 2.3f + e.hitRadius)
                {
                    e.TakeDamage(dmg, pos, 7f, crit);
                }
            }

            dir.OnLightningStrike(pos);
            StartCoroutine(SpawnBeam(pos));
        }

        private IEnumerator SpawnBeam(Vector3 pos)
        {
            var beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(beam.GetComponent<Collider>());
            beam.transform.position = pos + Vector3.up * 9f;
            beam.transform.localScale = new Vector3(0.55f, 9f, 0.55f);
            if (beamMaterial != null) beam.GetComponent<Renderer>().sharedMaterial = beamMaterial;

            float t = 0f;
            const float dur = 0.22f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float s = Mathf.Lerp(0.75f, 0.04f, Ease.OutCubic(t / dur));
                beam.transform.localScale = new Vector3(s, 9f, s);
                yield return null;
            }
            Destroy(beam);
        }
    }
}
