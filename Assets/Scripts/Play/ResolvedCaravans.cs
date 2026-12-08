using System;

namespace Caravans.Play
{
    // The resolved caravan sheet. Price and speed sit on the rows the stables sell.
    [Serializable]
    public class ResolvedCaravans
    {
        public Row[] rows;

        [Serializable]
        public class Row
        {
            public string id;
            public int merchantMountTier;
            public int agents;
            public float dailyWater;
            public float dailyRations;
            public float kitWater;
            public float kitRations;
            public int cargoSpace;
            public int cargoWeight;
            public int price;
            public float speed;
        }
    }
}
