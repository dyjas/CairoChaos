using UnityEngine;
using LostPassenger.Core;

namespace LostPassenger.Roguelike
{
    public enum PickupKind
    {
        XpMagnet,
        FreePitaHeal
    }

    /// <summary>
    /// Rare juicy world drops:
    /// - XpMagnet: pulls EVERY golden Zilla coin across the whole plaza into Peter!
    /// - FreePitaHeal: instant +30 HP plate!
    /// </summary>
    public class SpecialPickup : MonoBehaviour
    {
        public PickupKind kind;
        private float spawnTime;

        private void Awake()
        {
            spawnTime = Time.time;
        }

        private void Update()
        {
            var dir = ArenaDirector.Instance;
            if (dir == null || dir.State != ArenaState.Running) return;

            transform.Rotate(0f, 110f * Time.deltaTime, 0f);
            Vector3 p = transform.position;
            p.y = 0.8f + Mathf.Sin(Time.time * 4.5f + spawnTime) * 0.18f;
            transform.position = p;

            if (dir.peterTransform == null) return;
            float dist = Vector3.Distance(transform.position, dir.peterTransform.position + Vector3.up * 0.7f);
            if (dist <= 2.2f)
            {
                if (kind == PickupKind.XpMagnet)
                {
                    dir.TriggerGlobalMagnet(transform.position);
                }
                else
                {
                    dir.HealPeter(30f, "FREE PITA! +30 HP", transform.position);
                }
                Destroy(gameObject);
            }
            else if (Time.time - spawnTime > 25f)
            {
                Destroy(gameObject);
            }
        }
    }
}
