using UnityEngine;

namespace LostPassenger.Core
{
    /// <summary>
    /// Single source of truth for Lost Passenger's Frankfurt Terminal palette.
    /// Every material, light tint, fog, particle, and UI color reads from here.
    /// Edit hex values here to restyle the whole game at once.
    /// </summary>
    public static class Palette
    {
        public static readonly Color FloorTile = Hex("#CBD5DF");
        public static readonly Color FloorLane = Hex("#E9EFF5");
        public static readonly Color FloorCarpet = Hex("#35526B");
        public static readonly Color WallPanel = Hex("#526478");
        public static readonly Color Trim = Hex("#2C3947");
        public static readonly Color GlassTint = Hex("#A9CBE8");

        // Peter Rubclub (pops warmly against cool terminal slate)
        public static readonly Color PeterShirt = Hex("#E0523C");
        public static readonly Color PeterShirtShade = Hex("#B83B28");
        public static readonly Color PeterSkin = Hex("#F2C6A0");
        public static readonly Color PeterHair = Hex("#5A3E2B");
        public static readonly Color PeterPants = Hex("#2D5B88");
        public static readonly Color PeterBackpack = Hex("#D9A760");
        public static readonly Color PeterShoe = Hex("#F4EFE6");

        // Environment & story props
        public static readonly Color PropTeal = Hex("#2F8F83");
        public static readonly Color PropTealLight = Hex("#4EC4B4");
        public static readonly Color PropTan = Hex("#D9A760");
        public static readonly Color PropPlant = Hex("#4F7F52");
        public static readonly Color HazardOrange = Hex("#FF7A2F");
        public static readonly Color HazardRed = Hex("#D93838");
        public static readonly Color LuggageBlue = Hex("#386FA4");
        public static readonly Color LuggageYellow = Hex("#E8B93A");
        public static readonly Color LuggagePlum = Hex("#7A496B");

        // Atmosphere & exterior
        public static readonly Color KeySun = Hex("#FFF0D4");
        public static readonly Color SkyMorning = Hex("#BBD7F0");
        public static readonly Color SkyHorizon = Hex("#DCEBF7");
        public static readonly Color GroundBounce = Hex("#6A635A");
        public static readonly Color FogTint = Hex("#C6D6E4");
        public static readonly Color Tarmac = Hex("#4B5560");
        public static readonly Color PlaneWhite = Hex("#ECEFF2");
        public static readonly Color PlaneBlue = Hex("#2B5C9E");

        // UI & accent roles
        public static readonly Color ShadowDark = Hex("#1E2833");
        public static readonly Color PanelDark = Hex("#243140");
        public static readonly Color LightText = Hex("#F5F2EB");
        public static readonly Color MutedText = Hex("#B9C6D3");
        public static readonly Color AccentGold = Hex("#F7C948");
        public static readonly Color Clear = new Color(0f, 0f, 0f, 0f);

        public static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        public static Color Hex(string hex)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color c))
                return c;
            return new Color(1f, 0f, 1f, 1f);
        }
    }
}
