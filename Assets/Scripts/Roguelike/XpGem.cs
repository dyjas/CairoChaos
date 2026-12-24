using UnityEngine;
using LostPassenger.Core;

namespace LostPassenger.Roguelike
{
    /// <summary>
    /// Bouncing golden Zilla XP coin dropped by defeated enemies.
    /// Magnetizes straight into Peter with a satisfying spin and bob!
    /// </summary>
    public class XpGem : MonoBehaviour
    {
        public int xpValue = 1;
        public int scoreValue = 15;
        public float baseMagnetRadius = 3.8f;
        public float pullSpeed = 14f;

        private bool magnetizing;
        private float spawnTime;
        private Vector3 startBounce;
        private float bounceVelY;
        private float groundY = 0.35f;

        private void Awake()
        {
            spawnTime = Time.time;
            bounceVelY = Random.Range(4.0f, 6.5f);
            startBounce = new Vector3(Random.Range(-1.8f, 1.8f), 0f, Random.Range(-1.8f, 1.8f));
        }

        private void Update()
        {
            var dir = ArenaDirector.Instance;
            if (dir == null || dir.State != ArenaState.Running) return;

            float dt = Time.deltaTime;
            transform.Rotate(0f, 180f * dt, 0f);

            // Brief pop-out bounce on drop
            float age = Time.time - spawnTime;
            if (age < 0.38f && !magnetizing)
            {
                bounceVelY -= 20f * dt;
                Vector3 pos = transform.position + startBounce * (dt * 1.3f);
                pos.y = Mathf.Max(groundY, pos.y + bounceVelY * dt);
                transform.position = pos;
                return;
            }

            Transform peter = dir.peterTransform;
            if (peter == null) return;

            Vector3 target = peter.position + Vector3.up * 0.6f;
            float dist = Vector3.Distance(transform.position, target);
            float effectiveMagnet = baseMagnetRadius * dir.MagnetMultiplier;

            if (dist <= effectiveMagnet) magnetizing = true;

            if (magnetizing)
            {
                pullSpeed += 28f * dt;
                transform.position = Vector3.MoveTowards(transform.position, target, pullSpeed * dt);
                if (dist <= 0.72f)
                {
                    dir.CollectXp(xpValue, scoreValue);
                    Destroy(gameObject);
                }
            }
            else
            {
                Vector3 p = transform.position;
                p.y = groundY + Mathf.Sin(Time.time * 4f + spawnTime) * 0.08f;
                transform.position = p;
            }
        }
    }
}
