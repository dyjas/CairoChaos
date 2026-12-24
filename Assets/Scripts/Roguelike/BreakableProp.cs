using System.Collections.Generic;
using UnityEngine;
using LostPassenger.Core;

namespace LostPassenger.Roguelike
{
    /// <summary>
    /// Destructible Cairo clay urns & lost luggage crates scattered across the map.
    /// Smash them by dashing, orbiting bags, or shooting to pop out XP coins, Pita heals, or Magnets!
    /// </summary>
    public class BreakableProp : MonoBehaviour
    {
        public static readonly List<BreakableProp> Active = new List<BreakableProp>();

        public float hitRadius = 1.05f;
        public bool isBroken { get; private set; }

        private void OnEnable()
        {
            if (!Active.Contains(this)) Active.Add(this);
        }

        private void OnDisable()
        {
            Active.Remove(this);
        }

        private void Update()
        {
            if (isBroken) return;
            var dir = ArenaDirector.Instance;
            if (dir == null || dir.State != ArenaState.Running || dir.peterTransform == null) return;

            Vector3 d = dir.peterTransform.position - transform.position;
            d.y = 0f;
            float smashDist = dir.peter != null && dir.peter.IsDashing ? hitRadius + 1.25f : hitRadius + 0.55f;
            if (d.sqrMagnitude <= smashDist * smashDist)
            {
                Smash(dir);
            }
        }

        public void Smash(ArenaDirector dir)
        {
            if (isBroken) return;
            isBroken = true;
            Active.Remove(this);

            dir.SpawnBurst(transform.position + Vector3.up * 0.6f, Palette.PropTan, 16);
            dir.cameraRig?.AddShake(0.15f);
            dir.SpawnXpShower(transform.position + Vector3.up * 0.6f, 3);

            float r = Random.value;
            if (r < 0.22f) dir.SpawnExternalPickup(PickupKind.XpMagnet, transform.position + Vector3.right * 0.5f);
            else if (r < 0.55f) dir.SpawnExternalPickup(PickupKind.FreePitaHeal, transform.position + Vector3.left * 0.4f);

            Destroy(gameObject);
        }
    }
}
