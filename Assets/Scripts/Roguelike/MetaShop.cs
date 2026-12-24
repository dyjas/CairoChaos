using UnityEngine;

namespace LostPassenger.Roguelike
{
    public enum MetaUpgradeId
    {
        Damage,
        MaxHp,
        Magnet,
        Speed,
        StartBag
    }

    public enum PeterSkinId
    {
        PyramidDrip = 0,
        KeffiyehLegend = 1,
        CairoTank = 2
    }

    /// <summary>
    /// Persistent between-run Meta-Shop ("Spend Your Leftover 2 Zilla!").
    /// Saved locally via PlayerPrefs so every run makes Peter stronger!
    /// </summary>
    public static class MetaShop
    {
        private const string BankKey = "LP_MetaZillaBank";
        private const string EquippedSkinKey = "LP_EquippedSkin";

        public static event System.Action<PeterSkinId> SkinChanged;

        public static int Bank
        {
            get => PlayerPrefs.GetInt(BankKey, 0);
            set { PlayerPrefs.SetInt(BankKey, Mathf.Max(0, value)); PlayerPrefs.Save(); }
        }

        public static PeterSkinId EquippedSkin
        {
            get => (PeterSkinId)Mathf.Clamp(PlayerPrefs.GetInt(EquippedSkinKey, 0), 0, 2);
            set
            {
                PlayerPrefs.SetInt(EquippedSkinKey, (int)value);
                PlayerPrefs.Save();
                SkinChanged?.Invoke(value);
            }
        }

        public static int GetSkinCost(PeterSkinId skin) => skin switch
        {
            PeterSkinId.PyramidDrip => 0,
            PeterSkinId.KeffiyehLegend => 150,
            PeterSkinId.CairoTank => 300,
            _ => 0
        };

        public static string GetSkinName(PeterSkinId skin) => skin switch
        {
            PeterSkinId.PyramidDrip => "PYRAMID DRIP",
            PeterSkinId.KeffiyehLegend => "KEFFIYEH",
            PeterSkinId.CairoTank => "CAIRO TANK",
            _ => "PYRAMID DRIP"
        };

        public static string GetSkinDesc(PeterSkinId skin) => skin switch
        {
            PeterSkinId.PyramidDrip => "Black VANS cap, tie-dye shirt, cig & pocket water",
            PeterSkinId.KeffiyehLegend => "White desert headwrap, wholesome grin, zero cigs",
            PeterSkinId.CairoTank => "Flat cap, grey tank top, dark jorts & pure aura",
            _ => ""
        };

        public static bool IsSkinUnlocked(PeterSkinId skin)
        {
            if (skin == PeterSkinId.PyramidDrip) return true;
            return PlayerPrefs.GetInt($"LP_SkinUnlocked_{(int)skin}", 0) == 1;
        }

        public static bool TryBuyOrEquipSkin(PeterSkinId skin)
        {
            if (IsSkinUnlocked(skin))
            {
                EquippedSkin = skin;
                return true;
            }
            int cost = GetSkinCost(skin);
            if (Bank < cost) return false;
            Bank -= cost;
            PlayerPrefs.SetInt($"LP_SkinUnlocked_{(int)skin}", 1);
            EquippedSkin = skin;
            return true;
        }

        public static void AddBank(int amount)
        {
            if (amount > 0) Bank += amount;
        }

        public static int GetLevel(MetaUpgradeId id)
        {
            return PlayerPrefs.GetInt($"LP_Meta_{id}", 0);
        }

        public static int GetMaxLevel(MetaUpgradeId id)
        {
            return id == MetaUpgradeId.StartBag ? 2 : 5;
        }

        public static int GetCost(MetaUpgradeId id)
        {
            int lvl = GetLevel(id);
            return id == MetaUpgradeId.StartBag ? 150 + lvl * 200 : 80 + lvl * 75;
        }

        public static bool CanBuy(MetaUpgradeId id)
        {
            return GetLevel(id) < GetMaxLevel(id) && Bank >= GetCost(id);
        }

        public static bool TryBuy(MetaUpgradeId id)
        {
            if (!CanBuy(id)) return false;
            Bank -= GetCost(id);
            PlayerPrefs.SetInt($"LP_Meta_{id}", GetLevel(id) + 1);
            PlayerPrefs.Save();
            return true;
        }

        public static float DamageBonus => 1f + GetLevel(MetaUpgradeId.Damage) * 0.14f;
        public static float HpBonus => GetLevel(MetaUpgradeId.MaxHp) * 20f;
        public static float MagnetBonus => 1f + GetLevel(MetaUpgradeId.Magnet) * 0.22f;
        public static float SpeedBonus => 1f + GetLevel(MetaUpgradeId.Speed) * 0.08f;
        public static int StartingBags => GetLevel(MetaUpgradeId.StartBag);
    }
}
