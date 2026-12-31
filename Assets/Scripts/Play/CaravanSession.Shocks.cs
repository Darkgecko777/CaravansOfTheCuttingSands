using System.Collections.Generic;
using UnityEngine;

namespace Caravans.Play
{
    public sealed partial class CaravanSession
    {
        sealed class ActiveShock
        {
            public string Id;
            public int EndDay;
        }

        sealed class ShockCooldown
        {
            public string Id;
            public int UntilDay;
        }

        readonly List<ActiveShock> activeShocks = new List<ActiveShock>();
        readonly List<ShockCooldown> shockCooldowns = new List<ShockCooldown>();
        readonly HashSet<string> heardShocks = new HashSet<string>(System.StringComparer.Ordinal);
        readonly HashSet<string> spokenShockMarkets = new HashSet<string>(System.StringComparer.Ordinal);
        readonly Dictionary<string, int> shockFires = new Dictionary<string, int>(System.StringComparer.Ordinal);
        internal RunRandom shockRandom;
        int lastShockCheckDay = -1;

        public int ActiveShockCount
        {
            get { return activeShocks.Count; }
        }

        public string ActiveShockIdAt(int index)
        {
            if (index < 0 || index >= activeShocks.Count)
                return string.Empty;
            return activeShocks[index].Id ?? string.Empty;
        }

        public int ShockFireCount(string id)
        {
            int count;
            return !string.IsNullOrEmpty(id) && shockFires.TryGetValue(id, out count) ? count : 0;
        }

        public string[] ShockFireIds()
        {
            var ids = new string[shockFires.Count];
            shockFires.Keys.CopyTo(ids, 0);
            return ids;
        }

        public void NoteHeardShock(string id)
        {
            if (!string.IsNullOrEmpty(id))
                heardShocks.Add(id);
        }

        public bool HasHeardShock(string id)
        {
            return !string.IsNullOrEmpty(id) && heardShocks.Contains(id);
        }

        public bool ShockMarketSpoken(string id)
        {
            return !string.IsNullOrEmpty(id) && spokenShockMarkets.Contains(id);
        }

        public void NoteShockMarketSpoken(string id)
        {
            if (!string.IsNullOrEmpty(id))
                spokenShockMarkets.Add(id);
        }

        public void NoteHeardRumour(string rumourLine)
        {
            if (string.IsNullOrEmpty(rumourLine))
                return;
            for (int i = 0; i < activeShocks.Count; i++)
            {
                MarketShockRow row = FindShockRow(activeShocks[i].Id);
                if (row != null && row.rumourLine == rumourLine)
                    NoteHeardShock(row.id);
            }
        }

        public bool TryGetActiveShockAt(PlaceId place, out string id, out string marketLine, out GoodId good)
        {
            id = string.Empty;
            marketLine = string.Empty;
            good = GoodId.Water;
            MarketShockRow row;
            if (!FindActiveShockAt(place, out row))
                return false;
            id = row.id ?? string.Empty;
            marketLine = row.marketLine ?? string.Empty;
            GoodId parsed;
            if (System.Enum.TryParse(row.good, false, out parsed))
                good = parsed;
            return !string.IsNullOrEmpty(marketLine);
        }

        public bool TryGetNearbyShock(PlaceId from, int maxHops, out string rumourLine, out PlaceId targetPlace, out GoodId good)
        {
            rumourLine = string.Empty;
            targetPlace = from;
            good = GoodId.Water;
            MarketShocksFile file = GameConfig.MarketShocks;
            if (file == null || file.shocks == null)
                return false;
            int hopsLimit = maxHops > 0 ? maxHops : file.rumourMaxHops;
            int bestHops = 99;
            MarketShockRow best = null;
            PlaceId bestPlace = from;
            for (int i = 0; i < activeShocks.Count; i++)
            {
                MarketShockRow row = FindShockRow(activeShocks[i].Id);
                if (row == null)
                    continue;
                PlaceId place;
                int hops;
                if (!NearestShockPlace(from, row, out place, out hops))
                    continue;
                if (hops > hopsLimit)
                    continue;
                if (best == null || hops < bestHops)
                {
                    best = row;
                    bestHops = hops;
                    bestPlace = place;
                }
            }

            if (best == null || string.IsNullOrEmpty(best.rumourLine))
                return false;
            rumourLine = best.rumourLine;
            targetPlace = bestPlace;
            GoodId parsed;
            if (System.Enum.TryParse(best.good, false, out parsed))
                good = parsed;
            return true;
        }

        public bool HasHeardShockAt(PlaceId place, GoodId good)
        {
            MarketShockRow row;
            if (!FindActiveShockFor(place, good, out row) || !HasHeardShock(row.id))
                return false;
            return true;
        }

        public float HeardShockSellFactor(PlaceId place, GoodId good)
        {
            MarketShockRow row;
            if (!FindActiveShockFor(place, good, out row))
                return 1f;
            if (!HasHeardShock(row.id))
                return 1f;
            return ShockPriceFactor(place, good);
        }

        float ShockEatFactor(PlaceId place, GoodId good)
        {
            MarketShockRow row;
            if (!FindActiveShockFor(place, good, out row))
                return 1f;
            if (!string.Equals(row.type, "demand", System.StringComparison.OrdinalIgnoreCase))
                return 1f;
            return row.magnitude > 0f ? row.magnitude : 1f;
        }

        float ShockMakeFactor(PlaceId place, GoodId good)
        {
            MarketShockRow row;
            if (!FindActiveShockFor(place, good, out row))
                return 1f;
            if (!string.Equals(row.type, "supply", System.StringComparison.OrdinalIgnoreCase))
                return 1f;
            return row.magnitude > 0f ? row.magnitude : 1f;
        }

        float ShockPriceFactor(PlaceId place, GoodId good)
        {
            if (good == GoodId.Water || good == GoodId.Rations || good == GoodId.SeaWater)
                return 1f;
            MarketShockRow row;
            if (!FindActiveShockFor(place, good, out row))
                return 1f;
            if (string.Equals(row.type, "price", System.StringComparison.OrdinalIgnoreCase))
                return row.magnitude > 0f ? row.magnitude : 1f;
            if (string.Equals(row.type, "demand", System.StringComparison.OrdinalIgnoreCase))
            {
                float urgency = GameConfig.MarketShocks != null ? GameConfig.MarketShocks.demandPriceMult : 1.25f;
                return urgency > 0f ? urgency : 1f;
            }

            return 1f;
        }

        void CaptureShocks(RunSave save)
        {
            save.activeShocks = new RunSave.ShockRow[activeShocks.Count];
            for (int i = 0; i < activeShocks.Count; i++)
            {
                save.activeShocks[i] = new RunSave.ShockRow
                {
                    id = activeShocks[i].Id,
                    endDay = activeShocks[i].EndDay
                };
            }

            save.shockCooldowns = new RunSave.ShockCooldownRow[shockCooldowns.Count];
            for (int i = 0; i < shockCooldowns.Count; i++)
            {
                save.shockCooldowns[i] = new RunSave.ShockCooldownRow
                {
                    id = shockCooldowns[i].Id,
                    untilDay = shockCooldowns[i].UntilDay
                };
            }
        }

        void RestoreShocks(RunSave save)
        {
            ClearShocks();
            if (save == null || save.activeShocks == null)
                return;
            for (int i = 0; i < save.activeShocks.Length; i++)
            {
                RunSave.ShockRow row = save.activeShocks[i];
                if (row == null || string.IsNullOrEmpty(row.id))
                    continue;
                activeShocks.Add(new ActiveShock { Id = row.id, EndDay = row.endDay });
            }

            if (save.shockCooldowns == null)
                return;
            for (int i = 0; i < save.shockCooldowns.Length; i++)
            {
                RunSave.ShockCooldownRow row = save.shockCooldowns[i];
                if (row == null || string.IsNullOrEmpty(row.id))
                    continue;
                shockCooldowns.Add(new ShockCooldown { Id = row.id, UntilDay = row.untilDay });
            }
        }

        void ClearShocks()
        {
            activeShocks.Clear();
            shockCooldowns.Clear();
            heardShocks.Clear();
            spokenShockMarkets.Clear();
            shockFires.Clear();
            lastShockCheckDay = -1;
        }

        public bool ActiveShockTouches(PlaceId place, GoodId good)
        {
            MarketShockRow row;
            return FindActiveShockFor(place, good, out row);
        }

        void TickShocks()
        {
            MarketShocksFile file = GameConfig.MarketShocks;
            if (file == null || file.shocks == null || file.shocks.Length == 0 || shockRandom == null)
                return;
            for (int i = activeShocks.Count - 1; i >= 0; i--)
            {
                if (Day < activeShocks[i].EndDay)
                    continue;
                string id = activeShocks[i].Id;
                activeShocks.RemoveAt(i);
                SetShockCooldown(id, Day + Mathf.Max(1, file.cooldownDays));
            }

            int minActive = file.minActive > 0 ? file.minActive : 2;
            int maxActive = file.maxActive > 0 ? file.maxActive : 3;
            int interval = file.checkIntervalDays > 0 ? file.checkIntervalDays : 1;
            bool due = lastShockCheckDay < 0 || Day - lastShockCheckDay >= interval;
            int guard = 0;
            while (activeShocks.Count < minActive && guard++ < 8)
            {
                if (!TryStartShock(file))
                    break;
            }

            if (due && activeShocks.Count < maxActive)
            {
                lastShockCheckDay = Day;
                if (activeShocks.Count >= minActive)
                    TryStartShock(file);
            }
        }

        bool TryStartShock(MarketShocksFile file)
        {
            float total = 0f;
            for (int i = 0; i < file.shocks.Length; i++)
            {
                MarketShockRow row = file.shocks[i];
                if (!ShockAvailable(row))
                    continue;
                total += row.weight > 0f ? row.weight : 1f;
            }

            if (total <= 0f)
                return false;
            float pick = (float)shockRandom.NextDouble() * total;
            MarketShockRow chosen = null;
            for (int i = 0; i < file.shocks.Length; i++)
            {
                MarketShockRow row = file.shocks[i];
                if (!ShockAvailable(row))
                    continue;
                pick -= row.weight > 0f ? row.weight : 1f;
                if (pick <= 0f)
                {
                    chosen = row;
                    break;
                }
            }

            if (chosen == null)
            {
                for (int i = file.shocks.Length - 1; i >= 0; i--)
                {
                    if (ShockAvailable(file.shocks[i]))
                    {
                        chosen = file.shocks[i];
                        break;
                    }
                }
            }

            if (chosen == null)
                return false;
            int minDays = chosen.minDays > 0 ? chosen.minDays : 3;
            int maxDays = chosen.maxDays >= minDays ? chosen.maxDays : minDays;
            int duration = shockRandom.Next(minDays, maxDays + 1);
            activeShocks.Add(new ActiveShock { Id = chosen.id, EndDay = Day + duration });
            int fires;
            shockFires.TryGetValue(chosen.id, out fires);
            shockFires[chosen.id] = fires + 1;
            ApplySupplyShockStart(chosen);
            return true;
        }

        bool ShockAvailable(MarketShockRow row)
        {
            if (row == null || string.IsNullOrEmpty(row.id))
                return false;
            for (int i = 0; i < activeShocks.Count; i++)
            {
                if (activeShocks[i].Id == row.id)
                    return false;
            }

            for (int i = 0; i < shockCooldowns.Count; i++)
            {
                if (shockCooldowns[i].Id == row.id && Day < shockCooldowns[i].UntilDay)
                    return false;
            }

            return true;
        }

        void SetShockCooldown(string id, int untilDay)
        {
            for (int i = 0; i < shockCooldowns.Count; i++)
            {
                if (shockCooldowns[i].Id != id)
                    continue;
                shockCooldowns[i].UntilDay = untilDay;
                return;
            }

            shockCooldowns.Add(new ShockCooldown { Id = id, UntilDay = untilDay });
        }

        void ApplySupplyShockStart(MarketShockRow row)
        {
            if (row == null || !string.Equals(row.type, "supply", System.StringComparison.OrdinalIgnoreCase))
                return;
            GoodId good;
            if (!System.Enum.TryParse(row.good, false, out good))
                return;
            MarketShocksFile file = GameConfig.MarketShocks;
            float collapse = file != null && file.supplyCollapseStockMult > 0f ? file.supplyCollapseStockMult : 0.5f;
            float glut = file != null && file.supplyGlutStockAddFrac > 0f ? file.supplyGlutStockAddFrac : 0.5f;
            for (int place = 0; place < WorldIds.PlaceCount; place++)
            {
                var id = (PlaceId)place;
                if (!ShockHitsPlace(row, id) || !EconomyCatalog.IsProducer(id, good))
                    continue;
                int stock = shelves[place, (int)good].Stock;
                int cap = shelves[place, (int)good].Cap;
                if (row.magnitude < 1f)
                {
                    int cut = Mathf.FloorToInt(stock * collapse);
                    int cover = Mathf.FloorToInt(EconomyRates.OrdinaryCoverDays * EconomyCatalog.DepthUnit(id, good));
                    int next = Mathf.Min(cut, cover);
                    if (next < 0)
                        next = 0;
                    PutStock(id, good, next);
                }
                else if (row.magnitude > 1f)
                {
                    int add = Mathf.FloorToInt(cap * glut);
                    int next = stock + add;
                    if (next > cap)
                        next = cap;
                    PutStock(id, good, next);
                }
            }
        }

        bool FindActiveShockAt(PlaceId place, out MarketShockRow row)
        {
            row = null;
            for (int i = 0; i < activeShocks.Count; i++)
            {
                MarketShockRow found = FindShockRow(activeShocks[i].Id);
                if (found != null && ShockHitsPlace(found, place))
                {
                    row = found;
                    return true;
                }
            }

            return false;
        }

        bool FindActiveShockFor(PlaceId place, GoodId good, out MarketShockRow row)
        {
            row = null;
            for (int i = 0; i < activeShocks.Count; i++)
            {
                MarketShockRow found = FindShockRow(activeShocks[i].Id);
                if (found == null || !ShockHitsPlace(found, place))
                    continue;
                GoodId parsed;
                if (!System.Enum.TryParse(found.good, false, out parsed) || parsed != good)
                    continue;
                row = found;
                return true;
            }

            return false;
        }

        static MarketShockRow FindShockRow(string id)
        {
            MarketShocksFile file = GameConfig.MarketShocks;
            if (file == null || file.shocks == null || string.IsNullOrEmpty(id))
                return null;
            for (int i = 0; i < file.shocks.Length; i++)
            {
                if (file.shocks[i] != null && file.shocks[i].id == id)
                    return file.shocks[i];
            }

            return null;
        }

        static bool ShockHitsPlace(MarketShockRow row, PlaceId place)
        {
            if (row == null)
                return false;
            if (string.Equals(row.targetKind, "region", System.StringComparison.OrdinalIgnoreCase))
                return GameConfig.RegionContains(row.target, place);
            PlaceId target;
            return System.Enum.TryParse(row.target, false, out target) && target == place;
        }

        static bool NearestShockPlace(PlaceId from, MarketShockRow row, out PlaceId place, out int hops)
        {
            place = from;
            hops = 99;
            if (row == null)
                return false;
            if (!string.Equals(row.targetKind, "region", System.StringComparison.OrdinalIgnoreCase))
            {
                PlaceId target;
                if (!System.Enum.TryParse(row.target, false, out target))
                    return false;
                place = target;
                hops = from == target ? 0 : RoadGraph.Hops(from, target);
                return hops >= 0;
            }

            bool found = false;
            for (int i = 0; i < WorldIds.PlaceCount; i++)
            {
                var id = (PlaceId)i;
                if (!GameConfig.RegionContains(row.target, id))
                    continue;
                int distance = from == id ? 0 : RoadGraph.Hops(from, id);
                if (distance < 0)
                    continue;
                if (!found || distance < hops)
                {
                    found = true;
                    hops = distance;
                    place = id;
                }
            }

            return found;
        }
    }
}
