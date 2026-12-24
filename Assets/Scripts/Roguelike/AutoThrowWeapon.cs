using UnityEngine;
using LostPassenger.Core;

namespace LostPassenger.Roguelike
{
    /// <summary>
    /// Auto-throws 2 Zilla coins (fast piercing) and Duty Free Bottles (explosive splash!)
    /// toward the nearest enemy — classic Megabonk / Vampire Survivors satisfaction!
    /// </summary>
    public class AutoThrowWeapon : MonoBehaviour
    {
        public int zillaLevel = 1;
        public int bottleLevel;
        public int boardingPassLevel;
        public Material zillaMaterial;
        public Material bottleMaterial;
        public Material puddleMaterial;
        public Material boardingPassMaterial;

        private float zillaTimer;
        private float bottleTimer;

        private void Update()
        {
            var dir = ArenaDirector.Instance;
            if (dir == null || dir.State != ArenaState.Running) return;

            float dt = Time.deltaTime;
            float rate = dir.FireRateMultiplier;

            if (zillaLevel > 0)
            {
                zillaTimer += dt * rate;
                float cd = Mathf.Max(0.28f, 0.92f - zillaLevel * 0.11f);
                if (zillaTimer >= cd)
                {
                    zillaTimer = 0f;
                    FireZillaBurst(dir);
                }
            }

            if (bottleLevel > 0)
            {
                bottleTimer += dt * rate;
                float cd = Mathf.Max(0.9f, 2.5f - bottleLevel * 0.25f);
                if (bottleTimer >= cd)
                {
                    bottleTimer = 0f;
                    FireBottle(dir);
                }
            }
        }

        private EnemyUnit FindNearestEnemy()
        {
            var enemies = EnemyUnit.Active;
            EnemyUnit best = null;
            float bestSq = float.MaxValue;
            Vector3 myPos = transform.position;
            for (int i = 0; i < enemies.Count; i++)
            {
                var e = enemies[i];
                if (e == null || e.IsDead) continue;
                float sq = (e.transform.position - myPos).sqrMagnitude;
                if (sq < bestSq)
                {
                    bestSq = sq;
                    best = e;
                }
            }
            return best;
        }

        private void FireZillaBurst(ArenaDirector dir)
        {
            var target = FindNearestEnemy();
            Vector3 baseDir = target != null
                ? (target.transform.position - transform.position)
                : transform.forward;
            baseDir.y = 0f;
            if (baseDir.sqrMagnitude < 0.001f) baseDir = Vector3.forward;
            baseDir.Normalize();

            int count = Mathf.Clamp(1 + (zillaLevel - 1) / 2, 1, 4);
            float spread = 12f;
            for (int i = 0; i < count; i++)
            {
                float angle = (i - (count - 1) * 0.5f) * spread;
                Vector3 shotDir = Quaternion.Euler(0f, angle, 0f) * baseDir;

                var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                go.name = "ZillaCoin";
                Destroy(go.GetComponent<Collider>());
                go.transform.position = transform.position + Vector3.up * 1.0f + shotDir * 0.6f;
                go.transform.localScale = new Vector3(0.45f, 0.08f, 0.45f);
                go.GetComponent<Renderer>().sharedMaterial = zillaMaterial;

                var p = go.AddComponent<Projectile>();
                p.direction = shotDir;
                p.speed = 18f;
                p.damage = (15f + zillaLevel * 5f) * dir.DamageMultiplier;
                p.pierce = 1 + (zillaLevel >= 3 ? 1 : 0);
                p.lifetime = 2.0f;
            }
            dir.PlayThrowSound();
        }

        private void FireBottle(ArenaDirector dir)
        {
            var target = FindNearestEnemy();
            Vector3 shotDir = target != null
                ? (target.transform.position - transform.position)
                : transform.forward;
            shotDir.y = 0f;
            if (shotDir.sqrMagnitude < 0.001f) shotDir = Vector3.forward;
            shotDir.Normalize();

            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = "DutyFreeBottle";
            Destroy(go.GetComponent<Collider>());
            go.transform.position = transform.position + Vector3.up * 1.1f + shotDir * 0.6f;
            go.transform.localScale = new Vector3(0.32f, 0.48f, 0.32f);
            go.GetComponent<Renderer>().sharedMaterial = bottleMaterial;

            var p = go.AddComponent<Projectile>();
            p.direction = shotDir;
            p.speed = 12f;
            p.damage = (30f + bottleLevel * 12f) * dir.DamageMultiplier;
            p.splashOnHit = true;
            p.splashRadius = 2.9f + bottleLevel * 0.45f;
            p.puddleMaterial = puddleMaterial;
            p.lifetime = 2.3f;
        }

        public void FireBoardingPassFan(Vector3 origin, Vector3 forward, ArenaDirector dir)
        {
            if (boardingPassLevel <= 0) return;
            int count = 3 + boardingPassLevel * 2;
            float arc = 75f;
            for (int i = 0; i < count; i++)
            {
                float angle = -arc * 0.5f + (arc / Mathf.Max(1, count - 1)) * i;
                Vector3 shotDir = Quaternion.Euler(0f, angle, 0f) * -forward;
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "BoardingPass";
                Destroy(go.GetComponent<Collider>());
                go.transform.position = origin + Vector3.up * 0.9f;
                go.transform.localScale = new Vector3(0.45f, 0.08f, 0.72f);
                go.GetComponent<Renderer>().sharedMaterial = boardingPassMaterial != null ? boardingPassMaterial : zillaMaterial;
                var p = go.AddComponent<Projectile>();
                p.direction = shotDir;
                p.speed = 16f;
                p.damage = (22f + boardingPassLevel * 10f) * dir.DamageMultiplier;
                p.pierce = 2;
                p.lifetime = 1.6f;
            }
        }
    }
}
