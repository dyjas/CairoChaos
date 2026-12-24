using UnityEngine;
using LostPassenger.Core;
using LostPassenger.Player;

namespace LostPassenger.Gameplay
{
    public class BoardingGateZone : MonoBehaviour
    {
        private void OnTriggerEnter(Collider other)
        {
            var peter = other.GetComponentInParent<PeterController>();
            if (peter != null && GameLoop.Instance != null && GameLoop.Instance.State == RunState.Running)
            {
                GameLoop.Instance.Win();
            }
        }
    }
}
