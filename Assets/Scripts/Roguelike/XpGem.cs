using System.Collections.Generic;
using UnityEngine;
using LostPassenger.Core;

namespace LostPassenger.Roguelike
{
    /// <summary>
    /// Bouncing golden Zilla XP coin dropped by defeated enemies.
    /// Supports global magnet avalanche via ForceMagnetize()!
    /// </summary>
    public class XpGem : MonoBehaviour
    {
        public static readonly List<XpGem> Active = new List<XpGem>();

        public int xpValue = 1;
        public int scoreValue = 15;
        public float baseMagnetRadius = 4.2f;
        public float pullSpeed = 14f;

        private bool magnetizing;
        private float spawnTime;
        private Vector3 startBounce;
        private float bounceVelY;
        private float groundY = 0.35f;

        private void OnEnable()
        {
            if (!Active.Contains(this)) Active.Add(this);
        }

        private void OnDisable()
        {
            Active.Remove(this);
        }

        private void Awake()
        {
            spawnTime = Time.time;
            bounceVelY = Random.Range(4.2f, 6.8f);
            startBounce = new Vector3(Random.Range(-2.2f, 2.2f), 0f, Random.Range(-2.2f, 2.2f));
        }

        public void ForceMagnetize()
        {
            magnetizing = true;
            pullSpeed = Mathf.Max(pullSpeed, 22f);
        }

        private void Update()
        {
            var dir = ArenaDirector.Instance;
            if (dir == null || dir.State != ArenaState.Running) return;

            float dt = Time.deltaTime;
            transform.Rotate(0f, 220f * dt, 0f);

            float age = Time.time - spawnTime;
            if (age < 0.36f && !magnetizing)
            {
                bounceVelY -= 22f * dt;
                Vector3 pos = transform.position + startBounce * (dt * 1.4f);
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
                pullSpeed += 34f * dt;
                transform.position = Vector3.MoveTowards(transform.position, target, pullSpeed * dt);
                if (dist <= 0.78f)
                {
                    dir.CollectXp(xpValue, scoreValue);
                    Destroy(gameObject);
                }
            }
            else
            {
                Vector3 p = transform.position;
                p.y = groundY + Mathf.Sin(Time.time * 4.5f + spawnTime) * 0.08f;
                transform.position = p;
            }
        }
    }
}
