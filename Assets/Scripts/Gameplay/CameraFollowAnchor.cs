using UnityEngine;

namespace LostPassenger.Gameplay
{
    /// <summary>
    /// Simple position-only follow anchor so the Third-Person Cinemachine camera
    /// tracks Peter downrange toward Gate B42 without whipping into walls when Peter turns.
    /// </summary>
    public class CameraFollowAnchor : MonoBehaviour
    {
        public Transform target;
        public Vector3 offset = new Vector3(0f, 1.4f, 0f);
        public float lateralFollow = 0.65f;

        private void LateUpdate()
        {
            if (target == null) return;
            transform.position = new Vector3(
                target.position.x * lateralFollow + offset.x,
                target.position.y + offset.y,
                target.position.z + offset.z);
            transform.rotation = Quaternion.identity;
        }
    }
}
