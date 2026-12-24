using System.Collections.Generic;
using UnityEngine;
using LostPassenger.Core;

namespace LostPassenger.Roguelike
{
    /// <summary>
    /// Megabonk-style interactive golden Shrine Beacon placed across the big Cairo map.
    /// Stand inside the glowing ring for ~1.1s to charge & claim a FREE Upgrade + Coin Shower!
    /// </summary>
    public class ShrineBeacon : MonoBehaviour
    {
        public static readonly List<ShrineBeacon> Active = new List<ShrineBeacon>();

        public float triggerRadius = 2.9f;
        public float chargeTime = 1.05f;
        public Transform crystalPivot;
        public Transform chargeRing;
        public bool IsClaimed { get; private set; }

        private float charge;
        private Vector3 baseRingScale = Vector3.one;

        private void Awake()
        {
            if (chargeRing != null) baseRingScale = chargeRing.localScale;
        }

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
            if (IsClaimed) return;
            var dir = ArenaDirector.Instance;
            if (dir == null || dir.State != ArenaState.Running) return;

            float dt = Time.deltaTime;
            if (crystalPivot != null)
            {
                crystalPivot.Rotate(0f, 120f * dt, 0f);
                Vector3 lp = crystalPivot.localPosition;
                lp.y = 2.0f + Mathf.Sin(Time.time * 3.5f + transform.position.x) * 0.25f;
                crystalPivot.localPosition = lp;
            }

            if (dir.peterTransform == null) return;
            Vector3 d = dir.peterTransform.position - transform.position;
            d.y = 0f;

            if (d.sqrMagnitude <= triggerRadius * triggerRadius)
            {
                charge += dt;
                float u = Mathf.Clamp01(charge / chargeTime);
                if (chargeRing != null)
                    chargeRing.localScale = new Vector3(baseRingScale.x * (1f + u * 0.35f), baseRingScale.y, baseRingScale.z * (1f + u * 0.35f));

                if (charge >= chargeTime)
                {
                    Claim(dir);
                }
            }
            else if (charge > 0f)
            {
                charge = Mathf.Max(0f, charge - dt * 0.6f);
                if (chargeRing != null) chargeRing.localScale = baseRingScale;
            }
        }

        public void Claim(ArenaDirector dir)
        {
            if (IsClaimed) return;
            IsClaimed = true;
            if (crystalPivot != null) crystalPivot.gameObject.SetActive(false);
            if (chargeRing != null) chargeRing.gameObject.SetActive(false);

            dir.SpawnBurst(transform.position + Vector3.up * 1.5f, Palette.AccentGold, 35);
            dir.NotifyBanner("SHRINE CLAIMED! FREE UPGRADE!", Palette.AccentGold);
            dir.cameraRig?.AddShake(0.42f);
            dir.SpawnXpShower(transform.position + Vector3.up * 1.2f, 8);
            dir.ForceLevelUp();
        }
    }
}
