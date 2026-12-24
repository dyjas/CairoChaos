using UnityEngine;
using LostPassenger.Player;

namespace LostPassenger.Gameplay
{
    /// <summary>
    /// Rolling suitcase hazard patrolling across a terminal lane.
    /// Bumping it knocks Peter back, spikes his bladder meter, and triggers slapstick shake.
    /// </summary>
    public class RollingSuitcaseHazard : MonoBehaviour
    {
        public float startX = -5.5f;
        public float endX = 5.5f;
        public float speed = 3.2f;
        public float phaseOffset;
        public float bumpForce = 12f;

        private float baseY;
        private float baseZ;
        private float prevX;

        private void Awake()
        {
            baseY = transform.position.y;
            baseZ = transform.position.z;
            prevX = transform.position.x;
        }

        private void Update()
        {
            float span = Mathf.Max(0.1f, Mathf.Abs(endX - startX));
            float t = Mathf.PingPong((Time.time * speed / span) + phaseOffset, 1f);
            float x = Mathf.Lerp(startX, endX, t);
            float dir = x >= prevX ? 1f : -1f;
            float wobble = Mathf.Sin(Time.time * 16f + phaseOffset * 5f) * 3.5f;

            transform.position = new Vector3(x, baseY + Mathf.Abs(Mathf.Sin(Time.time * 10f)) * 0.03f, baseZ);
            transform.rotation = Quaternion.Euler(wobble, dir > 0f ? 90f : -90f, 0f);
            prevX = x;
        }

        private void OnTriggerEnter(Collider other)
        {
            var peter = other.GetComponentInParent<PeterController>();
            if (peter != null)
            {
                peter.ApplyBump(transform.position, bumpForce);
            }
        }
    }
}
