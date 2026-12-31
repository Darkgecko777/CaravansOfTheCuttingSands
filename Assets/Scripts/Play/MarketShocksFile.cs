using System;

namespace Caravans.Play
{
    [Serializable]
    public class MarketShocksFile
    {
        public int schemaVersion;
        public int minActive;
        public int maxActive;
        public int checkIntervalDays;
        public int cooldownDays;
        public int rumourMaxHops;
        public MarketShockRow[] shocks;
        public float demandPriceMult;
        public float supplyCollapseStockMult;
        public float supplyGlutStockAddFrac;
    }

    [Serializable]
    public class MarketShockRow
    {
        public string id;
        public string title;
        public string archetype;
        public string type;
        public string good;
        public string targetKind;
        public string target;
        public float magnitude;
        public int minDays;
        public int maxDays;
        public float weight;
        public string marketLine;
        public string rumourLine;
    }

    public struct MarketRegion
    {
        public string Name;
        public string[] Places;
    }
}
