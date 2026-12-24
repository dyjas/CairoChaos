using UnityEngine;

namespace LostPassenger.Roguelike
{
    public class Projectile : MonoBehaviour
    {
        public float speed = 15f;
        public float damage = 12f;
        public float lifetime = 2.4f;
        public int pierce = 1;
        public bool splashOnHit;
        public float splashRadius = 2.8f;
        public float spinSpeed = 540f;
        public Vector3 direction = Vector3.forward;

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

            // Check hits cleanly via distance so high-speed items never tunnel
            var enemies = EnemyUnit.Active;
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                var e = enemies[i];
                if (e == null || e.IsDead) continue;
                Vector3 delta = e.transform.position - transform.position;
                delta.y = 0f;
                float hitRad = e.hitRadius + 0.55f;
                if (delta.sqrMagnitude <= hitRad * hitRad)
                {
                    if (splashOnHit)
                    {
                        ArenaDirector.Instance?.SpawnBurst(transform.position, ArenaDirector.Instance.BottleColor, 14);
                        var all = EnemyUnit.Active;
                        for (int j = all.Count - 1; j >= 0; j--)
                        {
                            var other = all[j];
                            if (other == null || other.IsDead) continue;
                            if (Vector3.Distance(other.transform.position, transform.position) <= splashRadius)
                            {
                                other.TakeDamage(damage, transform.position, 5.5f);
                            }
                        }
                        Destroy(gameObject);
                        return;
                    }
                    else
                    {
                        e.TakeDamage(damage, transform.position, 4.5f);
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
    }
}
