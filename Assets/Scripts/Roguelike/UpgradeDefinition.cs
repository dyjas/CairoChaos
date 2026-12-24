using System;

namespace LostPassenger.Roguelike
{
    public enum UpgradeId
    {
        TwoZilla,
        LostBags,
        MysteryCigar,
        SiriPerfume,
        OnlyUsd,
        DutyFreeBottle,
        HashishParanoia,
        FreePita,
        SparklingWater,
        NoEsim,
        CasperCard,
        CamelTaxi,
        MathTrick,
        WrongGateSprint,
        AirportCoffee,
        StolenSandals,
        EgyptianSunscreen,
        MagneticPassport
    }

    [Serializable]
    public class UpgradeDefinition
    {
        public UpgradeId id;
        public string title;
        public string tag;
        public string description;
        public bool isCursed;
        public int maxLevel = 5;

        public UpgradeDefinition(UpgradeId id, string title, string tag, string description, bool isCursed = false, int maxLevel = 5)
        {
            this.id = id;
            this.title = title;
            this.tag = tag;
            this.description = description;
            this.isCursed = isCursed;
            this.maxLevel = maxLevel;
        }
    }
}
