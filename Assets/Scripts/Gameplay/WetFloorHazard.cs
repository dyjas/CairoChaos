using UnityEngine;
using LostPassenger.Player;

namespace LostPassenger.Gameplay
{
    public class WetFloorHazard : MonoBehaviour
    {
        private void OnTriggerEnter(Collider other)
        {
            var peter = other.GetComponentInParent<PeterController>();
            if (peter != null)
            {
                peter.ApplyWetSlip();
            }
        }
    }
}
