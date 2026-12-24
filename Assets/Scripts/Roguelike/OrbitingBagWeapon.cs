using System.Collections.Generic;
using UnityEngine;
using LostPassenger.Core;

namespace LostPassenger.Roguelike
{
    /// <summary>
    /// Peter's friends' LOST BAGS swinging violently around him!
    /// Each upgrade level adds another spinning suitcase & boosts speed/damage.
    /// </summary>
    public class OrbitingBagWeapon : MonoBehaviour
    {
        public int bagCount;
        public float orbitRadius = 2.6f;
        public float orbitSpeed = 200f;
        public float damage = 18f;
        public Material bagMaterialA;
        public Material bagMaterialB;
        public Material handleMaterial;

        private readonly List<Transform> bags = new List<Transform>();
        private readonly Dictionary<EnemyUnit, float> hitCooldowns = new Dictionary<EnemyUnit, float>();
        private float angle;

        public void SetLevel(int level)
        {
            bagCount = Mathf.Clamp(level, 0, 6);
            damage = 16f + level * 7f;
            orbitSpeed = 195f + level * 22f;
            RebuildBags();
        }

        private void RebuildBags()
        {
            for (int i = 0; i < bags.Count; i++)
                if (bags[i] != null) Destroy(bags[i].gameObject);
            bags.Clear();

            for (int i = 0; i < bagCount; i++)
            {
                var pivot = new GameObject($"OrbitBag_{i}").transform;
                pivot.SetParent(transform, false);

                var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
                body.transform.SetParent(pivot, false);
                body.transform.localScale = new Vector3(0.55f, 0.72f, 0.92f);
                Destroy(body.GetComponent<Collider>());
                body.GetComponent<Renderer>().sharedMaterial = (i % 2 == 0) ? bagMaterialA : bagMaterialB;

                var handle = GameObject.CreatePrimitive(PrimitiveType.Cube);
                handle.transform.SetParent(pivot, false);
                handle.transform.localPosition = new Vector3(0f, 0.50f, 0f);
                handle.transform.localScale = new Vector3(0.14f, 0.28f, 0.36f);
                Destroy(handle.GetComponent<Collider>());
                handle.GetComponent<Renderer>().sharedMaterial = handleMaterial;

                bags.Add(pivot);
            }
        }

        private void Update()
        {
            var dir = ArenaDirector.Instance;
            if (dir == null || dir.State != ArenaState.Running || bags.Count == 0) return;

            float dt = Time.deltaTime;
            angle += orbitSpeed * dt;

            // Prune hit cooldowns
            if (hitCooldowns.Count > 0)
            {
                var keys = new List<EnemyUnit>(hitCooldowns.Keys);
                for (int i = 0; i < keys.Count; i++)
                {
                    if (keys[i] == null) { hitCooldowns.Remove(keys[i]); continue; }
                    hitCooldowns[keys[i]] -= dt;
                    if (hitCooldowns[keys[i]] <= 0f) hitCooldowns.Remove(keys[i]);
                }
            }

            float dmgMult = dir.DamageMultiplier;
            var enemies = EnemyUnit.Active;

            for (int i = 0; i < bags.Count; i++)
            {
                float a = (angle + i * (360f / bags.Count)) * Mathf.Deg2Rad;
                Vector3 localPos = new Vector3(Mathf.Cos(a) * orbitRadius, 0.95f, Mathf.Sin(a) * orbitRadius);
                bags[i].localPosition = localPos;
                bags[i].localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);

                Vector3 bagWorld = bags[i].position;
                for (int eIdx = enemies.Count - 1; eIdx >= 0; eIdx--)
                {
                    var e = enemies[eIdx];
                    if (e == null || e.IsDead) continue;
                    if (hitCooldowns.ContainsKey(e)) continue;
                    Vector3 d = e.transform.position - bagWorld;
                    d.y = 0f;
                    float rad = e.hitRadius + 0.72f;
                    if (d.sqrMagnitude <= rad * rad)
                    {
                        hitCooldowns[e] = 0.35f;
                        e.TakeDamage(damage * dmgMult, transform.position, 8.5f);
                    }
                }
            }
        }
    }
}
