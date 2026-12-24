using UnityEngine;
using LostPassenger.Core;

namespace LostPassenger.Gameplay
{
    /// <summary>
    /// Animates the Cairo-bound plane outside the terminal windows.
    /// Gently breathes at the gate; taxis & takes off dramatically when the timer runs out!
    /// </summary>
    public class PlaneAnimator : MonoBehaviour
    {
        private Vector3 startPos;
        private Quaternion startRot;
        private float departElapsed;
        private bool departing;

        private void Awake()
        {
            startPos = transform.position;
            startRot = transform.rotation;
        }

        private void Start()
        {
            if (GameLoop.Instance != null)
            {
                GameLoop.Instance.StateChanged += OnStateChanged;
            }
        }

        private void OnDestroy()
        {
            if (GameLoop.Instance != null)
            {
                GameLoop.Instance.StateChanged -= OnStateChanged;
            }
        }

        private void OnStateChanged(RunState state)
        {
            if (state == RunState.Lost)
            {
                departing = true;
                departElapsed = 0f;
            }
            else if (state == RunState.Ready || state == RunState.Running)
            {
                departing = false;
                transform.position = startPos;
                transform.rotation = startRot;
            }
        }

        private void Update()
        {
            if (departing)
            {
                departElapsed += Time.deltaTime;
                float moveZ = departElapsed * departElapsed * 9f;
                float liftY = Mathf.Max(0f, departElapsed - 0.8f);
                liftY = liftY * liftY * 2.8f;
                float pitchUp = Mathf.Clamp(departElapsed * 12f, 0f, 18f);
                transform.position = startPos + new Vector3(0f, liftY, moveZ);
                transform.rotation = startRot * Quaternion.Euler(-pitchUp, 0f, 0f);
            }
            else
            {
                // Subtle idle vibration at the jet bridge
                float hum = Mathf.Sin(Time.time * 4f) * 0.04f;
                transform.position = startPos + new Vector3(0f, hum, 0f);
            }
        }
    }
}
