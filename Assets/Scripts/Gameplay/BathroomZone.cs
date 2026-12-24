using UnityEngine;
using LostPassenger.Player;

namespace LostPassenger.Gameplay
{
    /// <summary>
    /// Frankfurt Terminal WC detour: relieves bladder back to 0%,
    /// but holds Peter for a moment while the boarding timer keeps ticking!
    /// </summary>
    public class BathroomZone : MonoBehaviour
    {
        private void OnTriggerEnter(Collider other)
        {
            var peter = other.GetComponentInParent<PeterController>();
            if (peter != null)
            {
                peter.BeginBathroomRelief();
            }
        }

        private void OnTriggerExit(Collider other)
        {
            var peter = other.GetComponentInParent<PeterController>();
            if (peter != null)
            {
                peter.ClearBathroomFlag();
            }
        }
    }
}
