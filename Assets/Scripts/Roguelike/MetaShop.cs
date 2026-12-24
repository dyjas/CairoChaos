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

    /// <summary>
    /// Persistent between-run Meta-Shop ("Spend Your Leftover 2 Zilla!").
    /// Saved locally via PlayerPrefs so every run makes Peter stronger!
    /// </summary>
    public static class MetaShop
    {
        private const string BankKey = "LP_MetaZillaBank";

        public static int Bank
        {
            get => PlayerPrefs.GetInt(BankKey, 0);
            set { PlayerPrefs.SetInt(BankKey, Mathf.Max(0, value)); PlayerPrefs.Save(); }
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
