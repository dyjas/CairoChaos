using UnityEngine;

namespace LostPassenger.Roguelike
{
    /// <summary>
    /// Megabonk / Vampire Survivors angled 3D top-down follow camera.
    /// Smoothly follows Peter with subtle micro-shake on hits, blasts, and boss spawns.
    /// </summary>
    public class ArenaCameraRig : MonoBehaviour
    {
        public Transform target;
        public Vector3 followOffset = new Vector3(0f, 14.5f, -12.5f);
        public Vector3 titleOffset = new Vector3(-5.8f, 7.6f, -12.5f);
        public float smoothSpeed = 6.5f;

        private float shakeAmp;
        private float dynamicZoom = 1f;

        public void AddShake(float amount)
        {
            shakeAmp = Mathf.Min(1.2f, shakeAmp + amount);
        }

        private void LateUpdate()
        {
            if (target == null) return;
            var dir = ArenaDirector.Instance;
            bool isTitle = dir == null || dir.State == ArenaState.Ready;

            Vector3 desired;
            if (isTitle)
            {
                float yaw = Mathf.Sin(Time.unscaledTime * 0.25f) * 20f;
                Vector3 rotOffset = Quaternion.Euler(0f, yaw, 0f) * titleOffset;
                desired = target.position + rotOffset;
                transform.position = Vector3.Lerp(transform.position, desired, Mathf.Clamp01(Time.unscaledDeltaTime * 3.5f));
                transform.LookAt(target.position + new Vector3(0f, 1.5f, 3.0f));
            }
            else
            {
                float targetZoom = (dir.peter != null && dir.peter.IsDashing) ? 1.18f : (dir.ActiveBoss != null ? 1.12f : 1.0f);
                dynamicZoom = Mathf.Lerp(dynamicZoom, targetZoom, Mathf.Clamp01(Time.unscaledDeltaTime * 3.5f));
                desired = target.position + followOffset * dynamicZoom;
                Vector3 pos = Vector3.Lerp(transform.position, desired, Mathf.Clamp01(Time.unscaledDeltaTime * smoothSpeed));
                if (shakeAmp > 0.001f)
                {
                    pos += Random.insideUnitSphere * shakeAmp;
                    shakeAmp = Mathf.MoveTowards(shakeAmp, 0f, Time.unscaledDeltaTime * 3.5f);
                }
                transform.position = pos;
                transform.LookAt(target.position + Vector3.up * 0.9f);
            }
        }
    }
}
