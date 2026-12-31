using System.Collections.Generic;
using UnityEngine;

namespace Caravans.Play
{
    public sealed partial class CaravanSession
    {
        int actionPoints;
        public bool GeshSawPerishableBuy { get; private set; }
        public bool HasPurchased { get; private set; }
        public bool SpentActionPoint { get; private set; }
        public bool GeshSawTownGoods { get; private set; }
        public bool GeshSawTavern { get; private set; }
        bool rumourActive;
        int rumourGood;
        int rumourTown;
        int rumourBuy;
        int rumourSell;
        int rumourExpiry;
        readonly List<string> messengerReports = new List<string>();
        readonly List<string> rumoursHeard = new List<string>();
        string rumourPopupLine = string.Empty;
        string swiftHeader = string.Empty;
        string swiftAllPrices = string.Empty;
        string swiftBestSale = string.Empty;
        string swiftCheapestBuy = string.Empty;
        bool hagglePending;
        int haggleDock;
        string haggleSavedNotice = string.Empty;
        bool foragedThisCamp;
        bool townRestFilledActions;
        bool legCampFilledActions;

        internal static System.Action<CaravanSession> SaveNow;
        int socializeDraw;

        public int ActionPoints
        {
            get { return actionPoints; }
        }

        public int ActionPointMax
        {
            get { return ActionMax(); }
        }

        internal bool RestedThisVisit
        {
            get { return townRestFilledActions; }
        }

        public bool HagglePending
        {
            get { return HaggleLive(); }
        }

        public string RumourPopupLine()
        {
            return rumourPopupLine ?? string.Empty;
        }

        public bool CanSocialize()
        {
            return !Traveling && actionPoints >= GameConfig.Actions.socialize;
        }

        public bool TrySocialize()
        {
            if (!CanSocialize())
                return false;
            string rumourLine;
            PlaceId shockPlace;
            GoodId shockGood;
            int rumourHops = GameConfig.MarketShocks != null ? GameConfig.MarketShocks.rumourMaxHops : 2;
            if (TryGetNearbyShock(Dock, rumourHops, out rumourLine, out shockPlace, out shockGood))
            {
                if (!TrySpend(GameConfig.Actions.socialize))
                    return false;
                RecordSell(shockPlace, shockGood);
                NoteHeardRumour(rumourLine);
                rumourPopupLine = rumourLine;
                Touch();
                NoteSpend();
                return true;
            }

            GoodId good;
            if (!PickRumourGood(out good))
                return false;
            PlaceId town;
            int price;
            if (!FindBestSellTown(good, out town, out price))
                return false;
            if (!TrySpend(GameConfig.Actions.socialize))
                return false;
            RecordSell(town, good);
            rumourPopupLine = RumourLine(good, town, price);
            Touch();
            NoteSpend();
            return true;
        }

        public bool CanHaggle()
        {
            return !Traveling && !hagglePending && actionPoints >= GameConfig.Actions.haggle;
        }

        public bool TryHaggle()
        {
            if (!CanHaggle())
                return false;
            if (!TrySpend(GameConfig.Actions.haggle))
                return false;
            haggleSavedNotice = string.Empty;
            hagglePending = true;
            haggleDock = (int)Dock;
            Touch();
            NoteSpend();
            return true;
        }

        public bool CanScoutMarket(PlaceId place)
        {
            if (Traveling || place == Dock)
                return false;
            if (RoadGraph.Hops(Dock, place) != 1)
                return false;
            return actionPoints >= GameConfig.Actions.scout;
        }

        public string SwiftHeader
        {
            get { return swiftHeader ?? string.Empty; }
        }

        public string SwiftAllPrices
        {
            get { return swiftAllPrices ?? string.Empty; }
        }

        public string SwiftBestSale
        {
            get { return swiftBestSale ?? string.Empty; }
        }

        public string SwiftCheapestBuy
        {
            get { return swiftCheapestBuy ?? string.Empty; }
        }

        public bool TryScoutMarket(PlaceId place)
        {
            if (!CanScoutMarket(place))
                return false;
            if (!TrySpend(GameConfig.Actions.scout))
                return false;
            CommitSwift(place);
            Touch();
            NoteSpend();
            return true;
        }

        public bool CanForage()
        {
            return Traveling && AwaitingPace && !foragedThisCamp && !EncounterPending
                && actionPoints >= GameConfig.Actions.forage;
        }

        public string TryForage()
        {
            if (!CanForage())
                return null;
            if (!TrySpend(GameConfig.Actions.forage))
                return null;
            foragedThisCamp = true;
            float scale = ForageScale();
            float water = GameConfig.Actions.forageWaterLitres * scale;
            float food = GameConfig.Actions.forageRationKg * scale;
            float waterRoom = KitWaterCapacity - WaterLitres;
            float foodRoom = KitRationCapacity - RationKg;
            if (waterRoom < 0f)
                waterRoom = 0f;
            if (foodRoom < 0f)
                foodRoom = 0f;
            if (water > waterRoom)
                water = waterRoom;
            if (food > foodRoom)
                food = foodRoom;
            if (water < 0f)
                water = 0f;
            if (food < 0f)
                food = 0f;
            WaterLitres += water;
            RationKg += food;
            string line = water <= 0.0001f && food <= 0.0001f
                ? "Foraging turns up nothing."
                : "Forage added " + Amount(water) + " L of water and " + Amount(food) + " kg of food.";
            lastNotice = line;
            Touch();
            NoteSpend();
            return line;
        }

        public int DealBuy(GoodId good)
        {
            return PricedBuy(Dock, good);
        }

        public int DealSell(int index)
        {
            if (index < 0 || index >= stacks.Count)
                return 0;
            if (!HaggleLive())
                return SellValueAt(index);
            CargoUnit unit = stacks[index];
            return NetAt(Dock, unit.Good, unit.Integrity, DealSpread());
        }

        internal int PricedBuy(PlaceId place, GoodId good)
        {
            if (HaggleLive() && place == Dock)
                return BuyPaidAt(place, good, DealSpread());
            return BuyCost(place, good);
        }

        void ResetActions()
        {
            actionPoints = ActionMax();
            rumourPopupLine = string.Empty;
            swiftHeader = string.Empty;
            swiftAllPrices = string.Empty;
            swiftBestSale = string.Empty;
            swiftCheapestBuy = string.Empty;
            messengerReports.Clear();
            rumoursHeard.Clear();
            hagglePending = false;
            haggleDock = 0;
            haggleSavedNotice = string.Empty;
            foragedThisCamp = false;
            townRestFilledActions = false;
            legCampFilledActions = false;
            socializeDraw = 0;
        }

        void RefillActions()
        {
            actionPoints = ActionMax();
        }

        public string HaggleLiveLine()
        {
            if (!HagglePending)
                return string.Empty;
            int percent = Mathf.RoundToInt(DealSpread() * 100f);
            return "Haggled: spread " + percent + "% on your next trade here";
        }

        public string HaggleNotice()
        {
            if (HagglePending)
                return HaggleLiveLine();
            return haggleSavedNotice ?? string.Empty;
        }

        void NoteHaggleSave(int saved)
        {
            if (saved <= 0)
            {
                haggleSavedNotice = string.Empty;
                return;
            }

            haggleSavedNotice = "Haggle saved " + saved + " coin";
        }

        void ClearHaggle()
        {
            hagglePending = false;
            haggleSavedNotice = string.Empty;
        }

        void NoteSpend()
        {
            if (SaveNow != null)
                SaveNow(this);
        }

        void CaptureActions(RunSave save)
        {
            save.actionPointsKnown = true;
            save.actionPoints = actionPoints;
            save.rumourActive = rumourActive;
            save.rumourGood = rumourGood;
            save.rumourTown = rumourTown;
            save.rumourBuy = rumourBuy;
            save.rumourSell = rumourSell;
            save.rumourExpiry = rumourExpiry;
            save.rumours = new RunSave.RumourRow[0];
            save.hagglePending = hagglePending;
            save.haggleDock = haggleDock;
            save.pushHours = 0f;
            save.foragedThisCamp = foragedThisCamp;
            save.townRestFilledActions = townRestFilledActions;
            save.legCampFilledActions = legCampFilledActions;
        }

        void ApplyActions(RunSave save)
        {
            int max = ActionMax();
            if (save == null || !save.actionPointsKnown)
                actionPoints = max;
            else
            {
                actionPoints = save.actionPoints;
                if (actionPoints < 0)
                    actionPoints = 0;
                if (actionPoints > max)
                    actionPoints = max;
            }

            rumourActive = false;
            rumourGood = 0;
            rumourTown = 0;
            rumourBuy = -1;
            rumourSell = -1;
            rumourExpiry = 0;
            rumourPopupLine = string.Empty;

            hagglePending = save != null && save.hagglePending;
            haggleDock = save == null ? 0 : save.haggleDock;
            if (haggleDock < 0 || haggleDock >= WorldIds.PlaceCount)
                hagglePending = false;

            foragedThisCamp = save != null && save.foragedThisCamp;
            townRestFilledActions = save != null && save.townRestFilledActions;
            legCampFilledActions = save != null && save.legCampFilledActions;
        }

        int ActionMax()
        {
            int max = GameConfig.Actions.maxPoints;
            if (max < 1)
                max = 4;
            return max;
        }

        bool TrySpend(int cost)
        {
            if (cost < 0)
                cost = 0;
            if (actionPoints < cost)
                return false;
            actionPoints -= cost;
            if (cost > 0)
                SpentActionPoint = true;
            return true;
        }

        bool HaggleLive()
        {
            return hagglePending && !Traveling && haggleDock == (int)Dock;
        }

        float DealSpread()
        {
            if (hagglerHired)
                return GameConfig.Actions.haggleTravellingSpread;
            return GameConfig.Actions.haggleSpread;
        }

        bool PickRumourGood(out GoodId good)
        {
            good = GoodId.ShimmersteelJars;
            var produced = new List<GoodId>();
            for (int i = 0; i < WorldIds.GoodCount; i++)
            {
                GoodId id = (GoodId)i;
                if (SkipRumourGood(id))
                    continue;
                if (EconomyCatalog.IsProducer(Dock, id))
                    produced.Add(id);
            }

            if (produced.Count > 0)
            {
                int seed = runSeed;
                seed = unchecked(seed * 31 + Day);
                seed = unchecked(seed * 31 + Mathf.FloorToInt(Hour * 10f));
                seed = unchecked(seed * 31 + socializeDraw);
                socializeDraw++;
                var rng = new System.Random(seed);
                good = produced[rng.Next(produced.Count)];
                return true;
            }

            int best = -1;
            bool found = false;
            for (int i = 0; i < WorldIds.GoodCount; i++)
            {
                GoodId id = (GoodId)i;
                if (SkipRumourGood(id) || EconomyCatalog.IsContraband(Dock, id))
                    continue;
                int buy = QuoteBuy(Dock, id);
                if (buy < 0)
                    continue;
                if (!found || buy < best)
                {
                    found = true;
                    best = buy;
                    good = id;
                }
            }

            return found;
        }

        static bool SkipRumourGood(GoodId good)
        {
            return good == GoodId.Water || good == GoodId.SeaWater || good == GoodId.Rations;
        }

        bool FindBestSellTown(GoodId good, out PlaceId town, out int price)
        {
            town = Dock;
            price = -1;
            bool found = false;
            int bestHops = 0;
            for (int place = 0; place < WorldIds.PlaceCount; place++)
            {
                int sell = QuoteSell((PlaceId)place, good);
                if (sell < 0)
                    continue;
                int hops = RoadGraph.Hops(Dock, (PlaceId)place);
                if (hops < 0)
                    hops = int.MaxValue;
                if (!found || sell > price || (sell == price && hops < bestHops))
                {
                    found = true;
                    town = (PlaceId)place;
                    price = sell;
                    bestHops = hops;
                }
            }

            return found;
        }

        float ForageScale()
        {
            if (WeatherAt(CaravanPoint) == WeatherKind.Sandstorm)
                return 0f;
            string biome = RoadBiome(LegProgress);
            if (biome == "Dry Scrub" || biome == "Highlands" || biome == "Coast")
                return GameConfig.Actions.forageBetter;
            if (biome == "Dune Sea" || biome == "Salt Flats")
                return GameConfig.Actions.foragePoorer;
            return 1f;
        }

        void CommitSwift(PlaceId place)
        {
            RecordMarket(place);
            string town = PlaceName(place);
            swiftHeader = "Sand swift from " + town;
            swiftAllPrices = "All prices in " + town + " are now in your logbook.";
            swiftBestSale = string.Empty;
            swiftCheapestBuy = string.Empty;
            TownQuote quote = townQuotes[(int)place];
            bool saleFound = false;
            bool buyFound = false;
            GoodId saleGood = GoodId.ShimmersteelJars;
            GoodId buyGood = GoodId.ShimmersteelJars;
            int salePrice = -1;
            int buyPrice = -1;
            for (int i = 0; i < WorldIds.GoodCount; i++)
            {
                GoodId id = (GoodId)i;
                if (id == GoodId.Rations)
                    continue;
                int sell = quote.Sell[i];
                if (sell >= 0 && (!saleFound || sell > salePrice))
                {
                    saleFound = true;
                    saleGood = id;
                    salePrice = sell;
                }

                int buy = quote.Buy[i];
                if (buy >= 0 && (!buyFound || buy < buyPrice))
                {
                    buyFound = true;
                    buyGood = id;
                    buyPrice = buy;
                }
            }

            if (saleFound)
                swiftBestSale = "Best sale there: " + GoodName(saleGood) + ", sells for " + salePrice + " coin";
            if (buyFound)
                swiftCheapestBuy = "Cheapest buy there: " + GoodName(buyGood) + ", costs " + buyPrice + " coin";
        }

        internal void PlantShotRumour(PlaceId town, GoodId good)
        {
            RecordSell(town, good);
            int price = QuoteSell(town, good);
            rumourPopupLine = RumourLine(good, town, price);
        }

        string RumourLine(GoodId good, PlaceId town, int price)
        {
            string text = GameConfig.TownRumour(Dock);
            if (string.IsNullOrEmpty(text))
                text = "You'd get a good price for {good} in {place}: {price} coin.";
            return text.Replace("{good}", GoodName(good))
                .Replace("{place}", PlaceName(town))
                .Replace("{price}", price.ToString());
        }

        static string Amount(float value)
        {
            return value.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
