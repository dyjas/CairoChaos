using UnityEngine;

namespace LostPassenger.Roguelike
{
    public class Projectile : MonoBehaviour
    {
        public float speed = 16f;
        public float damage = 14f;
        public float lifetime = 2.4f;
        public int pierce = 1;
        public bool splashOnHit;
        public float splashRadius = 2.9f;
        public float spinSpeed = 580f;
        public Vector3 direction = Vector3.forward;
        public Material puddleMaterial;

        private float age;
        private int hitsLeft;

        private void Start()
        {
            hitsLeft = Mathf.Max(1, pierce);
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f) direction = Vector3.forward;
            direction.Normalize();
        }

        private void Update()
        {
            var dir = ArenaDirector.Instance;
            if (dir == null || dir.State != ArenaState.Running) return;

            float dt = Time.deltaTime;
            age += dt;
            if (age >= lifetime)
            {
                Destroy(gameObject);
                return;
            }

            transform.position += direction * (speed * dt);
            transform.Rotate(0f, spinSpeed * dt, spinSpeed * 0.35f * dt);

            var enemies = EnemyUnit.Active;
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                var e = enemies[i];
                if (e == null || e.IsDead) continue;
                Vector3 delta = e.transform.position - transform.position;
                delta.y = 0f;
                float hitRad = e.hitRadius + 0.6f;
                if (delta.sqrMagnitude <= hitRad * hitRad)
                {
                    bool crit = Random.value < dir.CritChance;
                    float dmg = crit ? damage * 2.3f : damage;

                    if (splashOnHit)
                    {
                        dir.SpawnBurst(transform.position, dir.BottleColor, 16);
                        SpawnFirePuddle(transform.position, dir);
                        var all = EnemyUnit.Active;
                        for (int j = all.Count - 1; j >= 0; j--)
                        {
                            var other = all[j];
                            if (other == null || other.IsDead) continue;
                            if (Vector3.Distance(other.transform.position, transform.position) <= splashRadius)
                            {
                                other.TakeDamage(dmg, transform.position, 6f, crit);
                            }
                        }
                        Destroy(gameObject);
                        return;
                    }
                    else
                    {
                        e.TakeDamage(dmg, transform.position, 4.8f, crit);
                        hitsLeft--;
                        if (hitsLeft <= 0)
                        {
                            Destroy(gameObject);
                            return;
                        }
                    }
                }
            }
        }

        private void SpawnFirePuddle(Vector3 pos, ArenaDirector dir)
        {
            var p = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            p.name = "DutyFreePuddle";
            Destroy(p.GetComponent<Collider>());
            p.transform.position = new Vector3(pos.x, 0.05f, pos.z);
            p.transform.localScale = new Vector3(splashRadius * 1.75f, 0.02f, splashRadius * 1.75f);
            p.GetComponent<Renderer>().sharedMaterial = puddleMaterial != null ? puddleMaterial : dir.bottleMat;
            var fp = p.AddComponent<FirePuddle>();
            fp.radius = splashRadius * 0.9f;
            fp.damagePerTick = 9f + (dir.throwWeapon != null ? dir.throwWeapon.bottleLevel * 4f : 0f);
            fp.duration = 3.1f;
        }
    }
}
