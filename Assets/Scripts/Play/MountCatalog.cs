using System;

namespace Caravans.Play
{
    // One table for every mount variant. Play reads the owned row for cargo, kit, price, speed, and daily use.
    [Serializable]
    public class MountCatalog
    {
        public const string StarterId = "thrask_1";

        public Row[] rows;

        [Serializable]
        public class Row
        {
            public string id;
            public string name;
            public int cargoSpace;
            public int cargoWeight;
            public float rationKg;
            public float waterLitres;
            public int price;
            public int rarity;
            public float speed;
            public float dailyWater;
            public float dailyRations;
        }

        public static Row Find(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            MountCatalog file = GameConfig.Mounts;
            if (file == null || file.rows == null)
                return null;
            for (int i = 0; i < file.rows.Length; i++)
            {
                Row row = file.rows[i];
                if (row != null && row.id == id)
                    return row;
            }

            return null;
        }

        public static Row[] SaleRows()
        {
            MountCatalog file = GameConfig.Mounts;
            if (file == null || file.rows == null)
                return new Row[0];
            int count = 0;
            for (int i = 0; i < file.rows.Length; i++)
            {
                Row row = file.rows[i];
                if (row != null && row.rarity > 0)
                    count++;
            }

            var sale = new Row[count];
            int n = 0;
            for (int i = 0; i < file.rows.Length; i++)
            {
                Row row = file.rows[i];
                if (row != null && row.rarity > 0)
                    sale[n++] = row;
            }

            return sale;
        }

        public static int Tier(string id)
        {
            if (!string.IsNullOrEmpty(id) && id.StartsWith("pincer", StringComparison.Ordinal))
                return 3;
            if (!string.IsNullOrEmpty(id) && id.StartsWith("duzhu", StringComparison.Ordinal))
                return 2;
            return 1;
        }

        public static string Representative(int tier)
        {
            if (tier >= 3)
                return "pincer_3";
            if (tier == 2)
                return "duzhu_3";
            return StarterId;
        }

        public static string Picture(string id)
        {
            int tier = Tier(id);
            if (tier >= 3)
                return "Art/Travel/Avatar/avatar_t1_pincer_01";
            if (tier == 2)
                return "Art/Travel/Avatar/avatar_t1_duzhu_02";
            return "Art/Travel/Avatar/avatar_t1_bird_02";
        }
    }
}
