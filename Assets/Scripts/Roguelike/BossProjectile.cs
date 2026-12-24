using UnityEngine;

namespace LostPassenger.Roguelike
{
    /// <summary>
    /// Spinning $2 Math-Trick projectile fired by the Pyramid Camel Boss!
    /// </summary>
    public class BossProjectile : MonoBehaviour
    {
        public Vector3 direction = Vector3.forward;
        public float speed = 7.5f;
        public float damage = 12f;
        public float lifetime = 4.2f;

        private float age;

        private void Start()
        {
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
            transform.Rotate(0f, 360f * dt, 180f * dt);

            if (dir.peterTransform != null)
            {
                Vector3 d = dir.peterTransform.position - transform.position;
                d.y = 0f;
                if (d.sqrMagnitude <= 0.85f * 0.85f)
                {
                    dir.DamagePeter(damage, transform.position);
                    Destroy(gameObject);
                }
            }
        }
    }
}
