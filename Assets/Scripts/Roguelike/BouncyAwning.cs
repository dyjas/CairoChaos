using UnityEngine;

namespace LostPassenger.Roguelike
{
    /// <summary>
    /// Bouncy striped Bazaar awning / launch tent! Stepping or landing on it
    /// squashes the awning and launches Peter sky-high for mega Air-Slam BONKs.
    /// </summary>
    public class BouncyAwning : MonoBehaviour
    {
        public float bounceRadius = 2.6f;
        public float bounceHeightVelocity = 17.5f;
        public float forwardBoost = 5.5f;
        public float cooldown = 0.45f;

        private float cdTimer;
        private float squashTimer;
        private Vector3 baseScale;

        private void Awake()
        {
            baseScale = transform.localScale;
        }

        private void Update()
        {
            if (cdTimer > 0f) cdTimer -= Time.deltaTime;

            if (squashTimer > 0f)
            {
                squashTimer -= Time.deltaTime;
                float t = Mathf.Clamp01(squashTimer / 0.25f);
                float s = Mathf.Sin(t * Mathf.PI) * 0.34f;
                transform.localScale = new Vector3(baseScale.x * (1f + s), baseScale.y * (1f - s * 0.7f), baseScale.z * (1f + s));
            }
            else if (transform.localScale != baseScale)
            {
                transform.localScale = Vector3.Lerp(transform.localScale, baseScale, Time.deltaTime * 12f);
            }

            if (cdTimer > 0f) return;
            var dir = ArenaDirector.Instance;
            if (dir == null || dir.State != ArenaState.Running || dir.peter == null) return;

            Vector3 pp = dir.peter.transform.position;
            Vector3 ap = transform.position;
            float dx = pp.x - ap.x;
            float dz = pp.z - ap.z;
            float dy = pp.y - ap.y;

            if (dx * dx + dz * dz <= bounceRadius * bounceRadius && dy > -0.8f && dy < 1.9f)
            {
                cdTimer = cooldown;
                squashTimer = 0.25f;
                Vector3 f = dir.peter.transform.forward;
                dir.peter.ApplyBounce(bounceHeightVelocity, f * forwardBoost);
                dir.OnAwningBounce(transform.position);
            }
        }
    }
}
