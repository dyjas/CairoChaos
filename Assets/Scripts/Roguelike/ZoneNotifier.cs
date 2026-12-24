using UnityEngine;
using LostPassenger.Core;

namespace LostPassenger.Roguelike
{
    /// <summary>
    /// Simple zone landmark notifier so Peter sees a crisp banner as he crosses
    /// from Airport Arrival -> Old Cairo Bazaar -> Pyramid Plateau -> Oasis Dunes!
    /// </summary>
    public class ZoneNotifier : MonoBehaviour
    {
        private string currentZone = "";
        private float checkTimer;

        private void Update()
        {
            var dir = ArenaDirector.Instance;
            if (dir == null || dir.State != ArenaState.Running || dir.peterTransform == null) return;

            checkTimer -= Time.deltaTime;
            if (checkTimer > 0f) return;
            checkTimer = 0.25f;

            Vector3 p = dir.peterTransform.position;
            string z;
            Color c;

            if (p.z < -12f)
            {
                z = "AIRPORT ARRIVAL PLAZA";
                c = Palette.SkyMorning;
            }
            else if (p.z > 20f)
            {
                z = "THE PYRAMID PLATEAU";
                c = Palette.AccentGold;
            }
            else if (Mathf.Abs(p.x) > 22f)
            {
                z = "PALM OASIS & DUNES";
                c = Palette.PropTealLight;
            }
            else
            {
                z = "OLD CAIRO BAZAAR";
                c = Palette.HazardOrange;
            }

            if (z != currentZone)
            {
                currentZone = z;
                dir.NotifyBanner(z, c);
                if (z == "THE PYRAMID PLATEAU")
                    GroupChatUI.Send("CASPER", "they said we can only get here by camel (lie)", Palette.AccentGold, "zone_pyr");
                else if (z == "PALM OASIS & DUNES")
                    GroupChatUI.Send("YOU", "watch out for the oasis hustlers!!", Palette.PropTealLight, "zone_oasis");
            }
        }
    }
}
