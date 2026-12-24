using UnityEngine;
using LostPassenger.Core;

namespace LostPassenger.Roguelike
{
    /// <summary>
    /// Glowing teal speed-boost pad that launches Peter across the huge Cairo map!
    /// </summary>
    public class BoostPad : MonoBehaviour
    {
        public Vector3 boostDirection = Vector3.forward;
        public float boostStrength = 26f;
        public float triggerRadius = 2.0f;

        private float cooldown;
        private Vector3 baseScale;

        private void Awake()
        {
            baseScale = transform.localScale;
            boostDirection.y = 0f;
            if (boostDirection.sqrMagnitude < 0.01f) boostDirection = Vector3.forward;
            boostDirection.Normalize();
        }

        private void Update()
        {
            var dir = ArenaDirector.Instance;
            if (dir == null || dir.State != ArenaState.Running) return;

            if (cooldown > 0f) cooldown -= Time.deltaTime;
            float pulse = 1f + Mathf.Sin(Time.time * 7f) * 0.06f;
            transform.localScale = new Vector3(baseScale.x * pulse, baseScale.y, baseScale.z * pulse);

            if (cooldown > 0f || dir.peterTransform == null) return;
            Vector3 d = dir.peterTransform.position - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude <= triggerRadius * triggerRadius)
            {
                cooldown = 1.0f;
                dir.peter?.ApplyBoost(boostDirection, boostStrength);
                dir.SpawnBurst(transform.position + Vector3.up * 0.5f, Palette.PropTealLight, 18);
                dir.cameraRig?.AddShake(0.22f);
            }
        }
    }
}
