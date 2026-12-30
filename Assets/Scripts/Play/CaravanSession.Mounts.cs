using UnityEngine;

namespace Caravans.Play
{
    public sealed partial class CaravanSession
    {
        const ulong MountSalt = 0xA0C7A15UL;
        const int StockCount = 5;

        static readonly PlaceId[] StableCities =
        {
            PlaceId.Kharun,
            PlaceId.Zamath,
            PlaceId.Thalor,
            PlaceId.Veythar,
            PlaceId.Ghorath,
        };

        int mountStockMonth = -1;
        int tavernStockWeek = -1;
        RunSave.CityStock[] mountStock;
        RunRandom mountRandom;

        public string[] CityOfferIds()
        {
            EnsureMountStock();
            if (!EconomyCatalog.IsCity(Dock) || mountStock == null)
                return new string[0];
            for (int i = 0; i < mountStock.Length; i++)
            {
                RunSave.CityStock city = mountStock[i];
                if (city == null || city.place != (int)Dock || city.ids == null)
                    continue;
                var copy = new string[city.ids.Length];
                for (int n = 0; n < city.ids.Length; n++)
                    copy[n] = city.ids[n];
                return copy;
            }

            return new string[0];
        }

        public int TradeIn()
        {
            MountCatalog.Row row = OwnedMount();
            if (row == null || row.price <= 0)
                return 0;
            return row.price / 2;
        }

        public int MountCost(string id)
        {
            MountCatalog.Row row = MountCatalog.Find(id);
            int price = row == null || row.price < 0 ? 0 : row.price;
            return price - TradeIn();
        }

        public bool CanPayForMount(string id)
        {
            MountCatalog.Row row = MountCatalog.Find(id);
            if (row == null || row.rarity <= 0)
                return false;
            int cost = MountCost(id);
            return cost <= 0 || Coin >= cost;
        }

        public bool CargoFits(string id)
        {
            return CargoFits(id, null);
        }

        public bool CargoFits(string id, bool[] sell)
        {
            MountCatalog.Row row = MountCatalog.Find(id);
            if (row == null)
                return false;
            return CargoSpaceKept(sell) <= row.cargoSpace && CargoWeightKept(sell) <= row.cargoWeight;
        }

        public int CargoSpaceKept(bool[] sell)
        {
            int used = 0;
            for (int i = 0; i < stacks.Count; i++)
            {
                if (Marked(sell, i))
                    continue;
                used += EconomyCatalog.Space(stacks[i].Good);
            }

            return used;
        }

        public int CargoWeightKept(bool[] sell)
        {
            int used = 0;
            for (int i = 0; i < stacks.Count; i++)
            {
                if (Marked(sell, i))
                    continue;
                used += EconomyCatalog.Weight(stacks[i].Good);
            }

            return used;
        }

        public int ShedCoin(bool[] sell)
        {
            int coin = 0;
            for (int i = 0; i < stacks.Count; i++)
            {
                if (Marked(sell, i))
                    coin += ShedCoinAt(i);
            }

            return coin;
        }

        public int ShedCoinAt(int index)
        {
            if (index < 0 || index >= stacks.Count)
                return 0;
            CargoUnit unit = stacks[index];
            if (EconomyCatalog.Buys(Dock, unit.Good))
                return SellValueAt(index);
            float integrity = unit.Integrity;
            if (integrity < 0f)
                integrity = 0f;
            if (integrity > 1f)
                integrity = 1f;
            return Mathf.FloorToInt(EconomyCatalog.BasePrice(unit.Good) * 0.5f * integrity);
        }

        public bool MountOwned(string id)
        {
            return !string.IsNullOrEmpty(id) && stableId == id;
        }

        public bool TryBuyMount(string id)
        {
            return TryCompleteMountBuy(id, null);
        }

        public bool TryCompleteMountBuy(string id, bool[] sell)
        {
            EnsureMountStock();
            MountCatalog.Row row = MountCatalog.Find(id);
            if (row == null || row.rarity <= 0)
                return false;
            int cost = MountCost(id);
            if (cost > 0 && Coin < cost)
                return false;
            if (!CargoFits(id, sell))
                return false;
            if (sell != null)
                Coin += ShedChosen(sell);
            Coin -= cost;
            stableId = row.id;
            merchantMountTier = MountCatalog.Tier(row.id);
            UnlockLoreMount(row.id);
            TakeFromStock(row.id);
            Touch();
            MarkSaveDue();
            return true;
        }

        public string MountTitle(string id)
        {
            MountCatalog.Row row = MountCatalog.Find(id);
            if (row == null || string.IsNullOrEmpty(row.name))
                return "";
            return row.name;
        }

        internal void ReapplyStable()
        {
            MountCatalog.Row row = MountCatalog.Find(stableId);
            if (row == null)
            {
                stableId = MountCatalog.StarterId;
                row = MountCatalog.Find(stableId);
            }

            merchantMountTier = row == null ? 1 : MountCatalog.Tier(row.id);
            UnlockLoreMount(stableId);
        }

        internal void RememberStable(string id)
        {
            stableId = id ?? "";
            ReapplyStable();
        }

        internal void EnsureMountStock()
        {
            int month = MonthIndex(Day);
            if (StockFresh(month))
                return;
            RollMountStock(month);
        }

        internal void EnsureTavernStock()
        {
            TavernStockFile stock = GameConfig.Prices.tavernStock;
            int refillDays = stock != null && stock.refillDays > 0 ? stock.refillDays : 7;
            int week = (Day - 1) / refillDays;
            if (week <= tavernStockWeek)
                return;

            int cityCap = stock != null && stock.cityCap > 0 ? stock.cityCap : 4;
            int villagePostCap = stock != null && stock.villagePostCap > 0 ? stock.villagePostCap : 2;
            for (int place = 0; place < WorldIds.PlaceCount; place++)
            {
                var id = (PlaceId)place;
                int cap = EconomyCatalog.IsCity(id) ? cityCap : villagePostCap;
                for (int good = 0; good < WorldIds.GoodCount; good++)
                {
                    var item = (GoodId)good;
                    if (!EconomyCatalog.IsContraband(id, item))
                        continue;
                    PutStock(id, item, cap);
                    eatAcc[place, good] = 0f;
                }
            }

            tavernStockWeek = week;
        }

        internal void CaptureMountStock(RunSave save)
        {
            EnsureMountStock();
            save.mountStockMonth = mountStockMonth;
            save.mountRngState = mountRandom != null ? mountRandom.State : 0L;
            if (mountStock == null)
            {
                save.mountStock = new RunSave.CityStock[0];
                return;
            }

            save.mountStock = new RunSave.CityStock[mountStock.Length];
            for (int i = 0; i < mountStock.Length; i++)
            {
                RunSave.CityStock city = mountStock[i];
                var copy = new RunSave.CityStock();
                if (city != null)
                {
                    copy.place = city.place;
                    copy.ids = city.ids == null ? new string[0] : (string[])city.ids.Clone();
                }

                save.mountStock[i] = copy;
            }
        }

        internal void ApplyMountStock(RunSave save)
        {
            bool kept = save.mountStock != null && save.mountStock.Length > 0;
            if (kept)
            {
                if (mountRandom != null)
                    mountRandom.State = save.mountRngState;
                mountStockMonth = save.mountStockMonth;
                mountStock = new RunSave.CityStock[save.mountStock.Length];
                for (int i = 0; i < save.mountStock.Length; i++)
                {
                    RunSave.CityStock city = save.mountStock[i];
                    var copy = new RunSave.CityStock();
                    if (city != null)
                    {
                        copy.place = city.place;
                        copy.ids = city.ids == null ? null : (string[])city.ids.Clone();
                    }

                    mountStock[i] = copy;
                }
            }
            else
            {
                mountStock = null;
                mountStockMonth = -1;
            }

            EnsureMountStock();
        }

        internal void BindMountStream(int seed)
        {
            mountRandom = RunRandom.ForStream(seed, MountSalt);
        }

        MountCatalog.Row OwnedMount()
        {
            MountCatalog.Row row = MountCatalog.Find(stableId);
            if (row != null)
                return row;
            return MountCatalog.Find(MountCatalog.StarterId);
        }

        void RollMountStock(int month)
        {
            if (mountRandom == null)
                mountRandom = RunRandom.ForStream(runSeed == 0 ? 1 : runSeed, MountSalt);
            var next = new RunSave.CityStock[StableCities.Length];
            for (int i = 0; i < StableCities.Length; i++)
            {
                next[i] = new RunSave.CityStock
                {
                    place = (int)StableCities[i],
                    ids = DrawFive(),
                };
            }

            mountStock = next;
            mountStockMonth = month;
        }

        string[] DrawFive()
        {
            MountCatalog.Row[] pool = MountCatalog.SaleRows();
            int count = pool.Length;
            var open = new bool[count];
            int live = 0;
            for (int i = 0; i < count; i++)
            {
                open[i] = pool[i] != null && pool[i].rarity > 0;
                if (open[i])
                    live++;
            }

            int take = live < StockCount ? live : StockCount;
            var ids = new string[take];
            for (int pick = 0; pick < take; pick++)
            {
                int total = 0;
                for (int i = 0; i < count; i++)
                {
                    if (open[i])
                        total += pool[i].rarity;
                }

                if (total <= 0)
                    break;
                int roll = mountRandom.Next(total);
                int chosen = -1;
                for (int i = 0; i < count; i++)
                {
                    if (!open[i])
                        continue;
                    if (roll < pool[i].rarity)
                    {
                        chosen = i;
                        break;
                    }

                    roll -= pool[i].rarity;
                }

                if (chosen < 0)
                    break;
                open[chosen] = false;
                ids[pick] = pool[chosen].id;
            }

            return ids;
        }

        bool StockFresh(int month)
        {
            if (mountStockMonth < month || mountStock == null || mountStock.Length != StableCities.Length)
                return false;
            for (int i = 0; i < StableCities.Length; i++)
            {
                RunSave.CityStock city = mountStock[i];
                if (city == null || city.place != (int)StableCities[i] || !UniqueSale(city.ids))
                    return false;
            }

            return true;
        }

        static bool UniqueSale(string[] ids)
        {
            if (ids == null || ids.Length > StockCount)
                return false;
            for (int i = 0; i < ids.Length; i++)
            {
                MountCatalog.Row row = MountCatalog.Find(ids[i]);
                if (row == null || row.rarity <= 0)
                    return false;
                for (int j = 0; j < i; j++)
                {
                    if (ids[j] == ids[i])
                        return false;
                }
            }

            return true;
        }

        void TakeFromStock(string id)
        {
            if (!EconomyCatalog.IsCity(Dock) || mountStock == null)
                return;
            for (int c = 0; c < mountStock.Length; c++)
            {
                RunSave.CityStock city = mountStock[c];
                if (city == null || city.place != (int)Dock || city.ids == null)
                    continue;
                int found = -1;
                for (int i = 0; i < city.ids.Length; i++)
                {
                    if (city.ids[i] == id)
                    {
                        found = i;
                        break;
                    }
                }

                if (found < 0)
                    return;
                var next = new string[city.ids.Length - 1];
                int n = 0;
                for (int i = 0; i < city.ids.Length; i++)
                {
                    if (i == found)
                        continue;
                    next[n++] = city.ids[i];
                }

                city.ids = next;
                return;
            }
        }

        int ShedChosen(bool[] sell)
        {
            int coin = 0;
            for (int i = stacks.Count - 1; i >= 0; i--)
            {
                if (!Marked(sell, i))
                    continue;
                coin += ShedCoinAt(i);
                stacks.RemoveAt(i);
            }

            return coin;
        }

        static bool Marked(bool[] sell, int index)
        {
            return sell != null && index >= 0 && index < sell.Length && sell[index];
        }

        static int MonthIndex(int day)
        {
            if (day < 1)
                return 0;
            return (day - 1) / 30;
        }
    }
}
