using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using Caravans.Steam;
using UnityEngine;

[assembly: InternalsVisibleTo("Caravans.Play.EditModeTests")]

namespace Caravans.Play
{
    public enum WeatherKind
    {
        Clear,
        Heat,
        Wind,
        Sandstorm
    }

    public enum RoadPace
    {
        Careful,
        Steady,
        Rush
    }

    public sealed class WeatherMass
    {
        public WeatherKind Kind;
        public Vector2 Center;
        public float Radius;
        public Vector2 Velocity;
    }

    public struct Shelf
    {
        public int Stock;
        public int Cap;
        public int BasePrice;
    }

    public struct NpcMark
    {
        public Vector2 Point;
        public HouseId House;
        public string Master;
        public string Mount;
        public string Rider;
        public bool Traveling;
        public float HeadingX;
    }

    public sealed partial class CaravanSession
    {
        sealed class NpcCaravan
        {
            public HouseId House;
            public string Master;
            public string Mount;
            public string Rider;
            public PlaceId Dock;
            public bool Traveling;
            public PlaceId From;
            public PlaceId To;
            public float Distance;
            public float EdgeLength;
            public readonly List<PlaceId> Path = new List<PlaceId>();
            public readonly int[] Cargo = new int[WorldIds.GoodCount];
        }

        struct CargoUnit
        {
            public GoodId Good;
            public float Integrity;
            public int DecayedOnDay;
            public int Basis;
        }

        struct LoggedPrice
        {
            public bool Seen;
            public int Coin;
            public PlaceId Place;
        }

        readonly Shelf[,] shelves = new Shelf[WorldIds.PlaceCount, WorldIds.GoodCount];
        readonly float[,] eatAcc = new float[WorldIds.PlaceCount, WorldIds.GoodCount];
        readonly float[,] makeAcc = new float[WorldIds.PlaceCount, WorldIds.GoodCount];
        readonly float[,] influence = new float[WorldIds.PlaceCount, WorldIds.HouseCount];
        readonly bool[] kharunFlipSeen = new bool[WorldIds.PlaceCount];
        readonly HouseId?[] patron = new HouseId?[WorldIds.PlaceCount];
        float kharunPoints;
        readonly List<CargoUnit> stacks = new List<CargoUnit>();
        readonly LoggedPrice[] loggedBuy = new LoggedPrice[WorldIds.GoodCount];
        readonly LoggedPrice[] loggedSale = new LoggedPrice[WorldIds.GoodCount];
        readonly int[] boughtHere = new int[WorldIds.GoodCount];
        readonly bool[] loreGoods = new bool[WorldIds.GoodCount];
        readonly int[] tavernVisits = new int[WorldIds.PlaceCount];
        readonly List<LoreAddedNote> loreAdded = new List<LoreAddedNote>();
        bool loreNoticesLive;

        struct LoreAddedNote
        {
            public bool Place;
            public int Id;
        }
        bool tavernEntrySeen;
        readonly List<NpcCaravan> npcs = new List<NpcCaravan>();
        readonly List<WeatherMass> masses = new List<WeatherMass>();

        PlaceId travelFrom;
        PlaceId travelTo;
        float edgeLength;

        public int Revision { get; private set; }
        public int Coin { get; private set; }
        public int LastSoldNet { get; private set; }
        public int LastSoldBasis { get; private set; }
        public float WaterLitres { get; private set; }
        public float RationKg { get; private set; }
        public int Day { get; private set; }
        public float Hour { get; private set; }
        public PlaceId Dock { get; private set; }
        public bool Traveling { get; private set; }
        public float TravelDistance { get; private set; }
        public float TravelHours { get; private set; }
        public int Pace { get; private set; }
        public bool HoldTravel { get; private set; }
        public RoadPace ChosenPace { get; private set; }
        public bool CampPending { get; private set; }
        public bool Spent { get; private set; }
        public bool AwaitingPace { get; private set; }
        public bool EncounterPending { get; private set; }
        public string EncounterId { get; private set; }
        public bool EncounterResolved { get; private set; }
        public string EncounterResult { get; private set; }
        public int StretchChecks { get; private set; }
        public float LegTravelHours { get; private set; }
        public float EncounterHour { get; private set; }
        public WeatherKind LegWeather { get; private set; }
        public float LegScale { get; private set; }
        public HouseId? House { get; private set; }
        public bool TravelConsequences { get; set; }
        public bool SuppressEncounters { get; set; }

        public PlaceId LegOrigin
        {
            get { return travelFrom; }
        }

        public PlaceId LegDestination
        {
            get { return travelTo; }
        }

        public float LegProgress
        {
            get
            {
                if (edgeLength <= 0.000001f)
                    return 0f;
                return TravelDistance / edgeLength;
            }
        }

        float kitFactor = 1f;
        bool roadDrink;
        bool encounterArmed;
        int runSeed;
        int pinnedSeed;
        internal RunRandom encounterRandom;
        internal RunRandom npcRandom;
        RunRandom weatherRandom;

        internal int RunSeed
        {
            get { return runSeed; }
        }
        bool friendOfBandits;
        readonly HashSet<string> runFlags = new HashSet<string>(System.StringComparer.Ordinal);

        public IReadOnlyList<WeatherMass> Masses
        {
            get { return masses; }
        }

        public int NpcCount
        {
            get { return npcs.Count; }
        }

        public Vector2 CaravanPoint
        {
            get
            {
                Vector2 landmark;
                if (TryLandmarkPoint(out landmark))
                    return landmark;
                if (!Traveling)
                    return RoadGraph.DockPoint(Dock);
                return RoadGraph.PointAlong(travelFrom, travelTo, TravelDistance);
            }
        }

        public float TravelHeadingX()
        {
            if (!Traveling)
                return 0f;
            Vector2 from;
            Vector2 to;
            if (OnMapRoute(out from, out to))
                return to.x - from.x;
            const float step = 0.01f;
            Vector2 here = RoadGraph.PointAlong(travelFrom, travelTo, TravelDistance);
            Vector2 ahead = RoadGraph.PointAlong(travelFrom, travelTo, TravelDistance + step);
            return ahead.x - here.x;
        }

        public CaravanSession()
            : this(0)
        {
        }

        internal CaravanSession(int runSeed)
        {
            pinnedSeed = runSeed;
            ResetCaravan();
            SitAtKharun();
            MarkSaveDue();
        }

        public int CargoOf(GoodId good)
        {
            int count = 0;
            for (int i = 0; i < stacks.Count; i++)
            {
                if (stacks[i].Good == good)
                    count += 1;
            }

            return count;
        }

        public int CargoSpace()
        {
            int used = 0;
            for (int i = 0; i < stacks.Count; i++)
                used += EconomyCatalog.Space(stacks[i].Good);
            return used;
        }

        public int CargoWeight()
        {
            int used = 0;
            for (int i = 0; i < stacks.Count; i++)
                used += EconomyCatalog.Weight(stacks[i].Good);
            return used;
        }

        public int CargoCount
        {
            get { return stacks.Count; }
        }

        public GoodId CargoGoodAt(int index)
        {
            return stacks[index].Good;
        }

        public float CargoIntegrityAt(int index)
        {
            return stacks[index].Integrity;
        }

        public int SellValueAt(int index)
        {
            CargoUnit unit = stacks[index];
            return Net(Dock, unit.Good, unit.Integrity, TariffPercent(Dock));
        }

        public float IntegrityOf(GoodId good)
        {
            int index = WorstStack(good);
            if (index < 0)
                return 1f;
            return stacks[index].Integrity;
        }

        public int StockOf(PlaceId place, GoodId good)
        {
            return shelves[(int)place, (int)good].Stock;
        }

        public int CapOf(PlaceId place, GoodId good)
        {
            return shelves[(int)place, (int)good].Cap;
        }

        // A travelling haggler uses the tighter spread. A parked haggler does not. Standing does not change it.
        public float MerchantSpread()
        {
            if (hagglerHired && !hagglerParked)
                return EconomyRates.HagglerSpread;
            return EconomyRates.MerchantSpread;
        }

        public int PriceOf(PlaceId place, GoodId good)
        {
            good = ShelfGood(good);
            return ShelfQuote(place, good, shelves[(int)place, (int)good].Stock);
        }

        public int BuyCost(PlaceId place, GoodId good)
        {
            return BuyPaid(place, good, TariffPercent(place));
        }

        public int SellValue(PlaceId place, GoodId good)
        {
            return Net(place, good, IntegrityOf(good), TariffPercent(place));
        }

        public bool HasLoggedBuy(GoodId good)
        {
            return loggedBuy[(int)good].Seen;
        }

        public int LoggedBuy(GoodId good)
        {
            return loggedBuy[(int)good].Coin;
        }

        public PlaceId LoggedBuyPlace(GoodId good)
        {
            return loggedBuy[(int)good].Place;
        }

        public bool HasLoggedSale(GoodId good)
        {
            return loggedSale[(int)good].Seen;
        }

        public int LoggedSale(GoodId good)
        {
            return loggedSale[(int)good].Coin;
        }

        public PlaceId LoggedSalePlace(GoodId good)
        {
            return loggedSale[(int)good].Place;
        }

        public void NoteMarketShown(bool selling)
        {
            if (SkipMarketNote())
                return;

            for (int i = 0; i < WorldIds.GoodCount; i++)
            {
                GoodId good = (GoodId)i;
                if (good == GoodId.Rations)
                    continue;
                if (EconomyCatalog.IsContraband(Dock, good))
                    continue;
                if (selling)
                {
                    if (CargoOf(good) <= 0)
                        continue;
                    RememberSale(good, SellValue(Dock, good), Dock);
                }
                else
                {
                    if (StockOf(Dock, good) <= 0)
                        continue;
                    RememberBuy(good, BuyCost(Dock, good), Dock);
                }
            }
        }

        public void NoteShownBuy(GoodId good)
        {
            if (SkipMarketNote() || good == GoodId.Rations || EconomyCatalog.IsContraband(Dock, good))
                return;
            if (StockOf(Dock, good) <= 0)
                return;
            RememberBuy(good, BuyCost(Dock, good), Dock);
        }

        public void NoteShownSale(int index)
        {
            if (SkipMarketNote() || index < 0 || index >= stacks.Count)
                return;
            GoodId good = stacks[index].Good;
            if (good == GoodId.Rations || !EconomyCatalog.Buys(Dock, good))
                return;
            RememberSale(good, SellValueAt(index), Dock);
        }

        bool SkipMarketNote()
        {
            return Traveling || CampPending || AwaitingPace;
        }

        void RememberBuy(GoodId good, int price, PlaceId place)
        {
            if (price < 0)
                return;
            int i = (int)good;
            LoggedPrice seen = loggedBuy[i];
            if (seen.Seen && price >= seen.Coin)
                return;
            seen.Seen = true;
            seen.Coin = price;
            seen.Place = place;
            loggedBuy[i] = seen;
        }

        void RememberSale(GoodId good, int price, PlaceId place)
        {
            if (price < 0)
                return;
            int i = (int)good;
            LoggedPrice seen = loggedSale[i];
            if (seen.Seen && price <= seen.Coin)
                return;
            seen.Seen = true;
            seen.Coin = price;
            seen.Place = place;
            loggedSale[i] = seen;
        }

        sealed class TownQuote
        {
            public bool Known;
            public int Day;
            public readonly int[] Buy = new int[WorldIds.GoodCount];
            public readonly int[] Sell = new int[WorldIds.GoodCount];
        }

        readonly TownQuote[] townQuotes = NewTownQuotes();

        static TownQuote[] NewTownQuotes()
        {
            var rows = new TownQuote[WorldIds.PlaceCount];
            for (int i = 0; i < rows.Length; i++)
                rows[i] = new TownQuote();
            return rows;
        }

        public bool PricesLive(PlaceId place)
        {
            return PricesLiveAt(place);
        }

        public bool HasPriceMemory(PlaceId place)
        {
            int index = (int)place;
            if (index < 0 || index >= townQuotes.Length)
                return false;
            return townQuotes[index].Known;
        }

        public int PriceMemoryDay(PlaceId place)
        {
            if (!HasPriceMemory(place))
                return 0;
            return townQuotes[(int)place].Day;
        }

        public int ShownBuy(PlaceId place, GoodId good)
        {
            if (PricesLiveAt(place))
                return QuoteBuy(place, good);
            if (!HasPriceMemory(place))
                return -1;
            int index = (int)good;
            if (index < 0 || index >= WorldIds.GoodCount)
                return -1;
            return townQuotes[(int)place].Buy[index];
        }

        public int ShownSell(PlaceId place, GoodId good)
        {
            if (PricesLiveAt(place))
                return QuoteSell(place, good);
            if (!HasPriceMemory(place))
                return -1;
            int index = (int)good;
            if (index < 0 || index >= WorldIds.GoodCount)
                return -1;
            return townQuotes[(int)place].Sell[index];
        }

        void ClearTownQuotes()
        {
            for (int i = 0; i < townQuotes.Length; i++)
            {
                townQuotes[i].Known = false;
                townQuotes[i].Day = 0;
            }
        }

        public struct ElsewherePrice
        {
            public string Town;
            public int Coin;
            public int DaysAgo;
        }

        struct TradeNote
        {
            public int Good;
            public int Place;
            public int Coin;
            public int Day;
            public bool Buy;
            public int Saved;
        }

        const int TradeKeep = 8;
        readonly System.Collections.Generic.List<TradeNote> trades = new System.Collections.Generic.List<TradeNote>();

        public int RecentTradeCount()
        {
            int count = trades.Count;
            return count > 3 ? 3 : count;
        }

        public string RecentTradeLine(int newestFirst)
        {
            int index = trades.Count - 1 - newestFirst;
            if (index < 0 || index >= trades.Count)
                return string.Empty;
            TradeNote note = trades[index];
            if (note.Good < 0 || note.Good >= WorldIds.GoodCount)
                return string.Empty;
            if (note.Place < 0 || note.Place >= WorldIds.PlaceCount)
                return string.Empty;
            string verb = note.Buy ? "Bought" : "Sold";
            string line = verb + " " + GoodName((GoodId)note.Good)
                + " at " + PlaceName((PlaceId)note.Place)
                + " for " + note.Coin + " coin";
            if (note.Saved > 0)
                line += "\nHaggle saved " + note.Saved + " coin";
            return line;
        }

        // The newest note for this good, plus the run of consecutive same-good, same-side notes that ends on it.
        public bool CopyLastRun(GoodId good, out bool buy, out int count, out int coin)
        {
            buy = false;
            count = 0;
            coin = 0;
            int id = (int)good;
            int end = -1;
            for (int i = trades.Count - 1; i >= 0; i--)
            {
                if (trades[i].Good != id)
                    continue;
                end = i;
                break;
            }

            if (end < 0)
                return false;
            buy = trades[end].Buy;
            coin = trades[end].Coin;
            count = 1;
            for (int i = end - 1; i >= 0; i--)
            {
                TradeNote note = trades[i];
                if (note.Good != id || note.Buy != buy)
                    break;
                count++;
            }

            return true;
        }

        public int CurrentSidePrice(GoodId good, bool buy)
        {
            if (buy)
                return DealBuy(good);
            int index = WorstStack(good);
            if (index >= 0)
                return DealSell(index);
            float spread = HaggleLive() ? DealSpread() : MerchantSpread();
            return NetFromStock(Dock, good, StockOf(Dock, ShelfGood(good)), 1f, TariffPercent(Dock), spread);
        }

        public int CopyElsewhere(GoodId good, ElsewherePrice[] into)
        {
            if (into == null || into.Length == 0)
                return 0;
            int goodIndex = (int)good;
            if (goodIndex < 0 || goodIndex >= WorldIds.GoodCount)
                return 0;
            int count = 0;
            for (int place = 0; place < townQuotes.Length; place++)
            {
                if ((PlaceId)place == Dock)
                    continue;
                TownQuote quote = townQuotes[place];
                if (quote == null || !quote.Known)
                    continue;
                int coin = quote.Buy[goodIndex];
                if (coin < 0)
                    coin = quote.Sell[goodIndex];
                if (coin < 0)
                    continue;
                int ago = Day - quote.Day;
                if (ago < 0)
                    ago = 0;
                var row = new ElsewherePrice
                {
                    Town = PlaceName((PlaceId)place),
                    Coin = coin,
                    DaysAgo = ago
                };
                count = InsertElsewhere(into, count, row);
            }

            return count;
        }

        static int InsertElsewhere(ElsewherePrice[] into, int count, ElsewherePrice row)
        {
            int slot = count;
            if (slot > into.Length)
                slot = into.Length;
            int at = slot;
            for (int i = 0; i < slot; i++)
            {
                if (EarlierPrice(row, into[i]))
                {
                    at = i;
                    break;
                }
            }

            if (at >= into.Length)
                return count;
            int last = count < into.Length ? count : into.Length - 1;
            for (int i = last; i > at; i--)
                into[i] = into[i - 1];
            into[at] = row;
            if (count < into.Length)
                count++;
            return count;
        }

        static bool EarlierPrice(ElsewherePrice row, ElsewherePrice other)
        {
            if (row.DaysAgo != other.DaysAgo)
                return row.DaysAgo < other.DaysAgo;
            return string.CompareOrdinal(row.Town, other.Town) < 0;
        }

        void NoteTrade(GoodId good, bool buy, int coin, int saved)
        {
            trades.Add(new TradeNote
            {
                Good = (int)good,
                Place = (int)Dock,
                Coin = coin,
                Day = Day,
                Buy = buy,
                Saved = saved > 0 ? saved : 0
            });
            while (trades.Count > TradeKeep)
                trades.RemoveAt(0);
            if (TariffPercent(Dock) > 0)
                GeshSawTariff = true;
        }

        void ClearTrades()
        {
            trades.Clear();
        }

        RunSave.TradeRow[] TradeRows()
        {
            var rows = new RunSave.TradeRow[trades.Count];
            for (int i = 0; i < trades.Count; i++)
            {
                TradeNote note = trades[i];
                rows[i] = new RunSave.TradeRow
                {
                    good = note.Good,
                    place = note.Place,
                    coin = note.Coin,
                    day = note.Day,
                    buy = note.Buy,
                    saved = note.Saved
                };
            }

            return rows;
        }

        void CopyTrades(RunSave.TradeRow[] source)
        {
            trades.Clear();
            if (source == null)
                return;
            for (int i = 0; i < source.Length; i++)
            {
                RunSave.TradeRow row = source[i];
                if (row == null)
                    continue;
                if (row.good < 0 || row.good >= WorldIds.GoodCount)
                    continue;
                if (row.place < 0 || row.place >= WorldIds.PlaceCount)
                    continue;
                trades.Add(new TradeNote
                {
                    Good = row.good,
                    Place = row.place,
                    Coin = row.coin,
                    Day = row.day,
                    Buy = row.buy,
                    Saved = row.saved
                });
                if (trades.Count >= TradeKeep)
                    break;
            }
        }

        void RememberTown(PlaceId place)
        {
            int index = (int)place;
            if (index < 0 || index >= townQuotes.Length)
                return;
            TownQuote row = townQuotes[index];
            row.Known = true;
            row.Day = Day;
            for (int good = 0; good < WorldIds.GoodCount; good++)
            {
                GoodId id = (GoodId)good;
                row.Buy[good] = QuoteBuy(place, id);
                row.Sell[good] = QuoteSell(place, id);
            }
        }

        void RememberParkedTowns()
        {
            if (hagglerHired && hagglerParked)
                RememberTown((PlaceId)hagglerPark);
            if (guardHired && guardParked)
                RememberTown((PlaceId)guardPark);
        }

        int QuoteBuy(PlaceId place, GoodId good)
        {
            if (good == GoodId.Rations || EconomyCatalog.Cap(place, good) <= 0 || EconomyCatalog.IsContraband(place, good))
                return -1;
            return BuyCost(place, good);
        }

        int QuoteSell(PlaceId place, GoodId good)
        {
            if (!EconomyCatalog.Buys(place, good))
                return -1;
            return Net(place, good, 1f, TariffPercent(place));
        }

        public int TariffPercent(PlaceId place)
        {
            if (House == null)
                return 0;
            HouseId? holder = PatronOf(place);
            if (holder == null || holder.Value == House.Value)
                return 0;
            return EconomyRates.TariffBase;
        }

        public HouseId? PatronOf(PlaceId place)
        {
            return patron[(int)place];
        }

        public float InfluenceOf(PlaceId place, HouseId house)
        {
            return influence[(int)place, (int)house];
        }

        public string PatronCaption()
        {
            HouseId? holder = PatronOf(Dock);
            if (holder == null)
                return "Patron: none";
            return "Patron: House " + HouseName(holder.Value);
        }

        public string PatronTip()
        {
            if (EconomyCatalog.IsCity(Dock))
                return "This is a house seat. The city belongs to its own house and can't change hands.";
            return "A rival patron takes " + EconomyRates.TariffBase
                + "% of your trades here. Sell goods from other towns here to raise House "
                + HouseName(HouseId.Kharun)
                + "'s influence. The house with the most influence holds the place. Influence falls by a quarter every morning.";
        }

        public string BoundLabel()
        {
            string landmark = LandmarkLabel();
            if (landmark != null)
                return landmark;
            if (!Traveling)
                return PlaceName(Dock);
            return "Road to " + PlaceName(travelTo);
        }

        public IReadOnlyList<PlaceId> RoadsOut()
        {
            return RoadGraph.Neighbors(Dock);
        }

        public NpcMark NpcMarkAt(int index)
        {
            NpcCaravan npc = npcs[index];
            Vector2 point = npc.Traveling
                ? RoadGraph.PointAlong(npc.From, npc.To, npc.Distance)
                : RoadGraph.DockPoint(npc.Dock);
            float heading = 0f;
            if (npc.Traveling)
            {
                Vector2 ahead = RoadGraph.PointAlong(npc.From, npc.To, npc.Distance + 0.01f);
                heading = ahead.x - point.x;
            }

            return new NpcMark
            {
                Point = point,
                House = npc.House,
                Master = npc.Master,
                Mount = npc.Mount,
                Rider = npc.Rider,
                Traveling = npc.Traveling,
                HeadingX = heading
            };
        }

        public int NpcSpace(int index)
        {
            return UsedSpace(npcs[index]);
        }

        public int NpcWeight(int index)
        {
            return UsedWeight(npcs[index]);
        }

        public bool NpcTraveling(int index)
        {
            return npcs[index].Traveling;
        }

        internal PlaceId NpcDock(int index)
        {
            return npcs[index].Dock;
        }

        // Turns on when a parked or travelling agent of the player is near that caravan.
        public bool AgentEyesOn(int npcIndex)
        {
            if (npcIndex < 0 || npcIndex >= npcs.Count)
                return false;
            return false;
        }

        public int NpcHopsRemaining(int index)
        {
            NpcCaravan npc = npcs[index];
            if (!npc.Traveling)
                return 0;
            return 1 + npc.Path.Count;
        }

        public bool CanBuy(GoodId good)
        {
            if (Traveling || good == GoodId.Rations || EconomyCatalog.IsContraband(Dock, good))
                return false;
            int stock = StockOf(Dock, good);
            if (stock <= 0 || Coin < PricedBuy(Dock, good))
                return false;
            if (CargoSpace() + EconomyCatalog.Space(good) > CargoSpaceCap)
                return false;
            if (CargoWeight() + EconomyCatalog.Weight(good) > CargoWeightCap)
                return false;
            return true;
        }

        public bool TryBuy(GoodId good)
        {
            if (!CanBuy(good))
                return false;

            int stock = StockOf(Dock, good);
            bool deal = HaggleLive();
            int price = PricedBuy(Dock, good);
            int saved = 0;
            if (deal)
            {
                saved = BuyCost(Dock, good) - price;
                if (saved < 0)
                    saved = 0;
            }

            PutStock(Dock, good, stock - 1);
            stacks.Add(new CargoUnit
            {
                Good = good,
                Integrity = 1f,
                DecayedOnDay = DecayStamp(),
                Basis = price
            });
            Coin -= price;
            NoteBuyCoin(price);
            NoteVisitBuy(good);
            NoteTrade(good, true, price, saved);
            if (deal)
            {
                ClearHaggle();
                NoteHaggleSave(saved);
            }
            Touch();
            return true;
        }

        public bool CanFillWater()
        {
            return CanFill(GoodId.Water, WaterLitres, KitWaterCapacity);
        }

        public bool CanFillFood()
        {
            return CanFill(GoodId.Rations, RationKg, KitRationCapacity);
        }

        public bool TryFillWater()
        {
            return TryFill(GoodId.Water, WaterLitres, KitWaterCapacity, EconomyRates.WaterLitresPerUnit, value => WaterLitres = value);
        }

        public bool TryFillFood()
        {
            return TryFill(GoodId.Rations, RationKg, KitRationCapacity, EconomyRates.RationsKgPerUnit, value => RationKg = value);
        }

        bool CanFill(GoodId good, float held, float capacity)
        {
            if (Traveling || held >= capacity - 0.0001f)
                return false;
            int stock = StockOf(Dock, good);
            int price = BuyCost(Dock, good);
            return stock > 0 && Coin >= price;
        }

        bool TryFill(GoodId good, float held, float capacity, float perUnit, System.Action<float> store)
        {
            if (perUnit <= 0f || !CanFill(good, held, capacity))
                return false;
            int stock = StockOf(Dock, good);
            int price = BuyCost(Dock, good);
            PutStock(Dock, good, stock - 1);
            Coin -= price;
            store(Mathf.Min(capacity, held + perUnit));
            Touch();
            return true;
        }

        public bool CanSell(GoodId good)
        {
            if (Traveling || good == GoodId.Rations || !EconomyCatalog.Buys(Dock, good))
                return false;
            return WorstStack(good) >= 0;
        }

        public bool CanSellStack(int index)
        {
            if (Traveling || index < 0 || index >= stacks.Count)
                return false;
            GoodId good = stacks[index].Good;
            return good != GoodId.Rations && EconomyCatalog.Buys(Dock, good);
        }

        public bool TrySell(GoodId good)
        {
            if (!CanSell(good))
                return false;
            SellUnit(WorstStack(good));
            return true;
        }

        public bool TrySellStack(int index)
        {
            if (!CanSellStack(index))
                return false;
            SellUnit(index);
            return true;
        }

        void SellUnit(int index)
        {
            CargoUnit unit = stacks[index];
            GoodId good = unit.Good;
            float integrity = unit.Integrity;
            int basis = unit.Basis;
            bool deal = HaggleLive();
            float spread = deal ? DealSpread() : MerchantSpread();
            int gross = GrossAt(Dock, good, integrity, spread);
            int net = NetAt(Dock, good, integrity, TariffPercent(Dock), spread);
            LastSoldNet = net;
            LastSoldBasis = basis;
            int saved = 0;
            if (deal)
            {
                int ordinary = NetAt(Dock, good, integrity, TariffPercent(Dock), MerchantSpread());
                saved = net - ordinary;
                if (saved < 0)
                    saved = 0;
            }
            HouseId? patronBefore = PatronOf(Dock);
            int rankBefore = GetKharunRank();
            stacks.RemoveAt(index);
            GoodId shelf = ShelfGood(good);
            PutStock(Dock, shelf, StockOf(Dock, shelf) + 1);
            Coin += net;
            NoteSale(good, net, Dock);
            NoteTrade(good, false, net, saved);
            bool sameVisit = TakeVisitBuy(good);
            bool refreshed = false;
            if (!sameVisit && House != null && !EconomyCatalog.IsCity(Dock))
            {
                influence[(int)Dock, (int)House.Value] += gross;
                RefreshPatron(Dock);
                refreshed = true;
            }

            if (basis >= 0 && !sameVisit && good != GoodId.Rations)
            {
                int profit = net - basis;
                if (profit > 0)
                {
                    float divisor = EconomyRates.StandingCoinPerPointBase
                        + EconomyRates.StandingCoinPerPointStep * (float)rankBefore;
                    if (divisor > 0f)
                        AddPoints(profit / divisor, false);
                }
            }

            if (refreshed && patronBefore != HouseId.Kharun && !kharunFlipSeen[(int)Dock])
            {
                HouseId? patronAfter = PatronOf(Dock);
                if (patronAfter == HouseId.Kharun)
                {
                    kharunFlipSeen[(int)Dock] = true;
                    AddPoints(EconomyRates.StandingFlipBonus, false);
                }
            }

            if (GetKharunRank() > rankBefore)
                RankUpNotice = "Your standing with House Kharûn has risen to rank " + GetKharunRank() + ".";

            NoteStandingAchievements();
            if (deal)
            {
                ClearHaggle();
                NoteHaggleSave(saved);
            }
            Touch();
        }

        public void ApplyIntegrityHit(GoodId good, float loss)
        {
            if (loss <= 0f)
                return;
            for (int i = stacks.Count - 1; i >= 0; i--)
            {
                if (stacks[i].Good != good)
                    continue;
                CargoUnit unit = stacks[i];
                unit.Integrity -= loss;
                if (unit.Integrity <= 0.001f)
                    stacks.RemoveAt(i);
                else
                    stacks[i] = unit;
            }

            Touch();
        }

        public bool CanTakeRoad()
        {
            return !Traveling && TravelHours > TravelScale.ReserveHours + 0.0001f;
        }

        public bool CanWait()
        {
            return !Traveling && TravelHours - 1f >= TravelScale.ReserveHours - 0.0001f;
        }

        public bool CanRest()
        {
            return !Traveling && TravelHours < TravelScale.WindowHours - 0.001f;
        }

        public bool DepartTo(PlaceId destination)
        {
            if (atRest || endScreen || !CanTakeRoad() || destination == Dock)
                return false;
            return BeginTravel(destination);
        }

        public void ChooseRoadPace(RoadPace pace)
        {
            ChosenPace = pace;
            if (AwaitingPace)
            {
                AwaitingPace = false;
                HoldTravel = false;
                if (Pace <= 0)
                    Pace = 1;
            }

            SyncFinalCardHour();
            Touch();
        }

        public void ContinueEncounter()
        {
            if (!EncounterPending)
                return;
            if (EncounterCards.Find(EncounterId) != null && !EncounterResolved)
                return;
            DismissEncounter();
        }

        internal void SkipEncounter()
        {
            if (!EncounterPending)
                return;
            DismissEncounter();
        }

        public bool CanChooseEncounter(int choice)
        {
            if (!EncounterPending || EncounterResolved)
                return false;
            EncounterCard card = EncounterCards.Find(EncounterId);
            if (card == null || card.choices == null || choice < 0 || choice >= card.choices.Length)
                return false;
            EncounterChoice row = card.choices[choice];
            if (row == null)
                return false;
            if (EncounterApCost(row) > 0 && ActionPoints <= 0)
                return false;
            int coin = EncounterCoinCost(row);
            if (coin > 0 && Coin < coin)
                return false;
            if (string.Equals(EncounterId, "TE-RU-01", System.StringComparison.Ordinal) && ChoiceTurnsBack(row) && !RumourQuickerViaOrigin())
                return false;
            return true;
        }

        public void ChooseEncounter(int choice)
        {
            if (!EncounterPending || EncounterResolved)
                return;
            EncounterCard card = EncounterCards.Find(EncounterId);
            if (card == null || card.choices == null || choice < 0 || choice >= card.choices.Length)
                return;
            if (!CanChooseEncounter(choice))
                return;
            EncounterOutcome[] outcomes = EncounterCards.Adjust(card, card.choices[choice], HasTrait(card.traitTag), HasSkill(card.skillTag), BadShiftNow());
            EncounterOutcome picked = EncounterCards.Roll(outcomes, encounterRandom);
            if (picked == null)
                return;
            int cost = EncounterApCost(card.choices[choice]);
            if (!TrySpend(cost))
                return;
            CommitOutcome(picked);
            NoteSpend();
        }

        int EncounterApCost(EncounterChoice choice)
        {
            if (choice == null || choice.apCost <= 0)
                return 0;
            if (!string.IsNullOrEmpty(choice.waivedBy) && HasSkill(choice.waivedBy))
                return 0;
            return choice.apCost;
        }

        static int EncounterCoinCost(EncounterChoice choice)
        {
            if (choice == null || choice.outcomes == null || choice.outcomes.Length == 0)
                return 0;
            int cost = 0;
            for (int i = 0; i < choice.outcomes.Length; i++)
            {
                EncounterOutcome outcome = choice.outcomes[i];
                if (outcome == null || outcome.effects == null || outcome.effects.coin >= 0)
                    return 0;
                int pay = -outcome.effects.coin;
                if (pay > cost)
                    cost = pay;
            }

            return cost;
        }

        internal string ResolveOutcome(int choice, string key)
        {
            EncounterCard card = EncounterCards.Find(EncounterId);
            if (card == null || card.choices == null || choice < 0 || choice >= card.choices.Length)
                throw new System.InvalidOperationException("No encounter choice to resolve.");
            EncounterOutcome[] outcomes = EncounterCards.Adjust(card, card.choices[choice], HasTrait(card.traitTag), HasSkill(card.skillTag), BadShiftNow());
            for (int i = 0; i < outcomes.Length; i++)
            {
                if (outcomes[i].key != key)
                    continue;
                CommitOutcome(outcomes[i]);
                return outcomes[i].key;
            }

            throw new System.InvalidOperationException("Encounter " + card.id + " has no outcome " + key + ".");
        }

        internal void GiveCargo(GoodId good, float integrity)
        {
            stacks.Add(new CargoUnit
            {
                Good = good,
                Integrity = integrity,
                DecayedOnDay = DecayStamp(),
                Basis = -1
            });
            Touch();
        }

        internal void SetKit(float water, float rations)
        {
            WaterLitres = water < 0f ? 0f : water;
            RationKg = rations < 0f ? 0f : rations;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        System.Random debugPick;

        internal void DebugSetKit(float water, float rations)
        {
            float waterCap = KitWaterCapacity;
            float rationCap = KitRationCapacity;
            if (water < 0f)
                water = 0f;
            if (water > waterCap)
                water = waterCap;
            if (rations < 0f)
                rations = 0f;
            if (rations > rationCap)
                rations = rationCap;
            SetKit(water, rations);
            Touch();
        }

        internal void DebugSetCoin(int coin)
        {
            SetCoin(coin);
            Touch();
        }

        internal void DebugClearCargo()
        {
            stacks.Clear();
            Touch();
        }

        internal bool DebugAddRandomCargo()
        {
            int used = CargoSpace();
            int cap = CargoSpaceCap;
            var fits = new List<GoodId>();
            for (int i = 0; i < WorldIds.GoodCount; i++)
            {
                GoodId good = (GoodId)i;
                if (good == GoodId.Water || good == GoodId.Rations || good == GoodId.SeaWater)
                    continue;
                int space = EconomyCatalog.Space(good);
                if (space <= 0 || used + space > cap)
                    continue;
                fits.Add(good);
            }

            if (fits.Count == 0)
                return false;
            if (debugPick == null)
                debugPick = new System.Random();
            GiveCargo(fits[debugPick.Next(fits.Count)], 1f);
            return true;
        }

        internal void DebugSetProgress(float t)
        {
            if (!Traveling)
                return;
            if (t < 0f)
                t = 0f;
            if (t > 0.999f)
                t = 0.999f;
            TravelDistance = t * edgeLength;
            Touch();
        }
#endif

        internal void ApplyCardKit(float waterLitres, float rationKg)
        {
            ApplyKitDelta(waterLitres, rationKg);
        }

        internal void SetFriendOfBandits(bool on)
        {
            friendOfBandits = on;
        }

        internal bool HasRunFlag(string id)
        {
            return !string.IsNullOrEmpty(id) && runFlags.Contains(id);
        }

        internal void SetRunFlag(string id)
        {
            if (!string.IsNullOrEmpty(id))
                runFlags.Add(id);
        }

        public bool HasSkill(string tag)
        {
            if (tag == "Guard")
                return guardHired && !guardParked;
            if (tag == "Haggler")
                return hagglerHired && !hagglerParked;
            return false;
        }

        public bool HasTrait(string tag)
        {
            // TODO: the merchant has no way to gain traits yet. FriendOfBandits stays off unless a test turns it on.
            if (tag == "FriendOfBandits")
                return friendOfBandits;
            return false;
        }

        public bool EncounterWritten
        {
            get { return EncounterCards.Find(EncounterId) != null; }
        }

        public string EncounterTitle
        {
            get
            {
                if (scriptCard && !string.IsNullOrEmpty(scriptTitle))
                    return scriptTitle;
                EncounterCard card = EncounterCards.Find(EncounterId);
                if (card != null && !string.IsNullOrEmpty(card.title))
                    return FillTravelText(card.title);
                return "On the Road";
            }
        }

        public string EncounterBody
        {
            get
            {
                if (EncounterResolved && !string.IsNullOrEmpty(EncounterResult))
                    return FillTravelText(EncounterResult);
                if (scriptCard && !string.IsNullOrEmpty(scriptBody))
                    return scriptBody;
                EncounterCard card = EncounterCards.Find(EncounterId);
                if (card != null && !string.IsNullOrEmpty(card.scene))
                    return FillTravelText(card.scene);
                return "Nothing happens this time.";
            }
        }

        public int EncounterChoiceCount
        {
            get
            {
                if (EncounterResolved)
                    return 0;
                EncounterCard card = EncounterCards.Find(EncounterId);
                if (card == null || card.choices == null)
                    return 0;
                return card.choices.Length;
            }
        }

        public string EncounterChoiceLabel(int index)
        {
            EncounterCard card = EncounterCards.Find(EncounterId);
            if (card == null || card.choices == null || index < 0 || index >= card.choices.Length)
                return "";
            return FillTravelText(card.choices[index].label);
        }

        void DismissEncounter()
        {
            NoteResolvedEncounter();
            EncounterPending = false;
            EncounterResolved = false;
            EncounterResult = null;
            EncounterId = null;
            ClearScriptCard();
            if (!string.IsNullOrEmpty(heldArmId))
            {
                EncounterId = heldArmId;
                heldArmId = null;
            }

            ReleaseAfterCard();
            if (mapLeg == MapLegKind.Final)
                SyncFinalCardHour();
            Touch();
        }

        void DropScheduledEncounter()
        {
            EncounterPending = false;
            EncounterId = null;
            HoldTravel = false;
            Touch();
        }

        internal void OpenEncounter(string id)
        {
            encounterArmed = false;
            EncounterId = id;
            EncounterPending = true;
            EncounterResolved = false;
            EncounterResult = null;
            HoldTravel = true;
            Touch();
        }

        public void SplitUntilStop(PlaceId destination, RoadPace pace, out float dayHours, out float nightHours)
        {
            TravelScale.SplitDayNight(Hour, ClockHoursUntilStop(destination, pace), out dayHours, out nightHours);
        }

        public bool CanWaitUntilDawn()
        {
            return CanWaitUntil(EconomyRates.MorningHour);
        }

        public bool CanWaitUntilDusk()
        {
            return CanWaitUntil(EconomyRates.NightHour);
        }

        public void WaitUntilDawn()
        {
            WaitUntil(EconomyRates.MorningHour);
        }

        public void WaitUntilDusk()
        {
            WaitUntil(EconomyRates.NightHour);
        }

        public void ChoosePace(int pace)
        {
            if (pace != 1 && pace != 2 && pace != 4)
                return;
            Pace = pace;
            Touch();
        }

        public void SetPaused(bool paused)
        {
            if (HoldTravel)
                return;
            if (paused)
                Pace = 0;
            else if (Pace == 0)
                Pace = 1;
            Touch();
        }

        public void Tick(float realSeconds)
        {
            if (!Traveling || HoldTravel || Pace <= 0 || realSeconds <= 0f)
                return;
            if (edgeLength <= 0.000001f)
            {
                if (!FinishMapLegIfAny())
                    Arrive(travelTo);
                return;
            }

            float real = TravelScale.RealSeconds;
            if (real < 0.00001f)
                real = 0.00001f;
            float left = Pace * realSeconds / real * TravelScale.BaseLegHours;
#if UNITY_EDITOR
            if (TrailerMarchScale > 0.001f)
                left *= TrailerMarchScale;
#endif
            float room = edgeLength - TravelDistance;
            if (room < 0f)
                room = 0f;
            float toEnd = HoursForDistance(room);
            if (left > toEnd)
                left = toEnd;
            int guard = 0;
            while (left > 0.00001f && guard < 8)
            {
                guard++;
                float untilEvent = HoursUntilEncounter();
                float untilCross = HoursUntilCrossing();
                bool crossFirst = untilCross <= left + 0.00001f && untilCross + 0.00001f < untilEvent;
                if (crossFirst)
                {
                    if (untilCross > 0.00001f)
                        MoveRoadHours(untilCross);
                    left -= untilCross;
                    if (left < 0f)
                        left = 0f;
                    if (deathPending)
                        return;
                    RollCrossing();
                    if (HoldTravel || deathPending)
                        return;
                    continue;
                }

                if (untilEvent <= left + 0.00001f)
                {
                    if (untilEvent > 0.00001f)
                        MoveRoadHours(untilEvent);
                    left -= untilEvent;
                    if (left < 0f)
                        left = 0f;
                    if (deathPending)
                        return;
                    OpenScheduledEncounter();
                    if (HoldTravel || deathPending)
                        return;
                    continue;
                }

                MoveRoadHours(left);
                left = 0f;
            }

            if (deathPending)
                return;
            if (TravelDistance >= edgeLength - 0.000001f && !FinishMapLegIfAny())
                Arrive(travelTo);
        }

        float HoursUntilEncounter()
        {
            if (!encounterArmed)
                return float.PositiveInfinity;
            float left = EncounterHour - LegTravelHours;
            if (left < 0f)
                left = 0f;
            return left;
        }

        void MoveRoadHours(float hours)
        {
            if (hours <= 0.00001f)
                return;
            DecayRoadHours(hours, MoveSpeed(ChosenPace));
            float from = TravelDistance;
            TravelDistance += DistanceAt(hours, MoveSpeed(ChosenPace));
            if (TravelDistance > edgeLength)
                TravelDistance = edgeLength;
            WatchPass(from, TravelDistance, hours);
            SpendWindow(hours, TravelScale.Kit(ChosenPace), true);
            EndPass();
            LegTravelHours += hours;
        }

        void OpenScheduledEncounter()
        {
            if (SuppressEncounters)
            {
                encounterArmed = false;
                return;
            }

            if (!TravelConsequences && Traveling)
                return;
            if (beatSchedule && mapLeg == MapLegKind.None)
            {
                StepBeat();
                return;
            }

            encounterArmed = false;
            if (mapLeg == MapLegKind.Final)
            {
                if (!TryOpenFinalCard())
                    DropScheduledEncounter();
                return;
            }

            if (mapLeg == MapLegKind.ToRest || mapLeg == MapLegKind.Return)
            {
                if (!TryOpenMapPoolCard())
                    DropScheduledEncounter();
                return;
            }

            string id = EncounterId;
            if (string.IsNullOrEmpty(id))
            {
                id = EncounterCards.Pick(
                    EncounterTable.Eligible(travelFrom, travelTo, LegWeather),
                    travelFrom,
                    travelTo,
                    Hour,
                    HasRunFlag,
                    encounterRandom);
            }

            if (string.IsNullOrEmpty(id))
            {
                DropScheduledEncounter();
                return;
            }

            EncounterId = id;
            EncounterPending = true;
            EncounterResolved = false;
            EncounterResult = null;
            HoldTravel = true;
            Touch();
        }

        public void MakeCamp()
        {
            if (!Traveling || EncounterPending)
                return;

            CampPending = false;
            kitFactor = 1f;
            roadDrink = false;
            float hours = TravelScale.CampHours;
            DecayStillHours(hours, false);
            AdvanceClock(hours);
            if (deathPending)
            {
                Touch();
                return;
            }

            TravelHours = TravelScale.WindowHours;
            if (!legCampFilledActions)
            {
                RefillActions();
                legCampFilledActions = true;
            }

            foragedThisCamp = false;
            ResampleWeather();
            Spent = false;
            AwaitingPace = true;
            HoldTravel = true;
            lastNotice = CampSentence(hours);
            TryCampCard();
            Touch();
        }

        static string CampSentence(float hours)
        {
            int whole = Mathf.RoundToInt(hours);
            bool exact = Mathf.Abs(hours - whole) <= 0.001f;
            string count = exact ? HourWord(whole) : hours.ToString("0.#", CultureInfo.InvariantCulture);
            bool one = exact && whole == 1;
            return "You make camp. " + count + (one ? " hour passes." : " hours pass.");
        }

        static string HourWord(int hours)
        {
            switch (hours)
            {
                case 0: return "Zero";
                case 1: return "One";
                case 2: return "Two";
                case 3: return "Three";
                case 4: return "Four";
                case 5: return "Five";
                case 6: return "Six";
                case 7: return "Seven";
                case 8: return "Eight";
                case 9: return "Nine";
                case 10: return "Ten";
                case 11: return "Eleven";
                case 12: return "Twelve";
                default: return hours.ToString(CultureInfo.InvariantCulture);
            }
        }

        void ReleaseAfterCard()
        {
            CampPending = false;
            HoldTravel = false;
            if (Pace <= 0)
                Pace = 1;
            if (AwaitingPace)
                HoldTravel = true;
        }

        public bool TryRest()
        {
            if (!CanRest())
                return false;

            kitFactor = 1f;
            DecayStillHours(TravelScale.TownRestHours, true);
            AdvanceClock(TravelScale.TownRestHours);
            TravelHours = TravelScale.WindowHours;
            if (!deathPending && !townRestFilledActions)
            {
                RefillActions();
                townRestFilledActions = true;
            }

            Touch();
            return true;
        }

        public void WaitOneHour()
        {
            if (!CanWait())
                return;
            SpendWindow(1f, 1f, false);
            Touch();
        }

        public void AdvanceHours(float hours)
        {
            if (hours <= 0f)
                return;
            AdvanceClock(hours);
            Touch();
        }

        public void TickMorning()
        {
            RunMorning();
            Touch();
        }

        public void TickNight()
        {
            RunNight();
            Touch();
        }

        public void SetShelf(PlaceId place, GoodId good, int stock)
        {
            PutStock(place, good, Mathf.Max(0, stock));
            Touch();
        }

        public float KharunPoints
        {
            get { return kharunPoints; }
        }

        public string RankUpNotice { get; private set; }

        public int GetKharunRank()
        {
            int span = EconomyRates.StandingPointsPerRank;
            if (span <= 0)
                return 0;
            int rank = Mathf.FloorToInt(kharunPoints / span);
            int cap = EconomyRates.StandingCap;
            if (rank > cap)
                rank = cap;
            if (rank < 0)
                rank = 0;
            return rank;
        }

        public string StandingLine()
        {
            int rank = GetKharunRank();
            string line = "House " + HouseName(HouseId.Kharun) + "  ·  Rank " + rank;
            int cap = EconomyRates.StandingCap;
            if (rank >= cap && cap > 0)
                return line;
            int span = EconomyRates.StandingPointsPerRank;
            if (span <= 0)
                return line;
            int into = Mathf.FloorToInt(kharunPoints) - rank * span;
            if (into < 0)
                into = 0;
            if (into > span)
                into = span;
            return line + "  ·  " + into + " / " + span;
        }

        public void AddKharunPoints(float delta)
        {
            AddPoints(delta, true);
            if (delta > 0f)
                Touch();
        }

        public void SetKharunPoints(float points)
        {
            kharunPoints = points < 0f ? 0f : points;
            RaiseAgentCap();
            NoteStandingAchievements();
            Touch();
        }

        public void ClearRankUpNotice()
        {
            RankUpNotice = null;
        }

        internal int BasisAt(int index)
        {
            return stacks[index].Basis;
        }

        internal bool KharunFlipSeen(PlaceId place)
        {
            return kharunFlipSeen[(int)place];
        }

        void AddPoints(float delta, bool toast)
        {
            if (delta <= 0f)
                return;
            int before = GetKharunRank();
            kharunPoints += delta;
            RaiseAgentCap();
            if (toast && GetKharunRank() > before)
                RankUpNotice = "Your standing with House Kharûn has risen to rank " + GetKharunRank() + ".";
            NoteStandingAchievements();
        }

        const string RankAchievement = "ACH_RANK_5";
        const string FlipAchievement = "ACH_FIRST_FLIP";

        void NoteStandingAchievements()
        {
            if (GetKharunRank() >= 5 && !achievements.IsUnlocked(RankAchievement))
                achievements.Unlock(RankAchievement);
            if (AnyFlipSeen() && !achievements.IsUnlocked(FlipAchievement))
                achievements.Unlock(FlipAchievement);
        }

        bool AnyFlipSeen()
        {
            for (int i = 0; i < kharunFlipSeen.Length; i++)
            {
                if (kharunFlipSeen[i])
                    return true;
            }

            return false;
        }

        internal void PushAchievementsToSteam()
        {
            string[] ids;
            int[] counts;
            achievements.Export(out ids, out counts);
            SteamAchievements.Push(ids);
        }

        public void AddPresence(PlaceId place, HouseId house, int coin)
        {
            if (coin <= 0 || EconomyCatalog.IsCity(place))
                return;
            influence[(int)place, (int)house] += coin;
            RefreshPatron(place);
            Touch();
        }

        public WeatherKind WeatherAt(Vector2 topLeft)
        {
            WeatherKind best = WeatherKind.Clear;
            float bestDist = float.MaxValue;
            for (int i = 0; i < masses.Count; i++)
            {
                WeatherMass mass = masses[i];
                float dist = RoadPath.MapDistance(topLeft, mass.Center);
                if (dist > mass.Radius)
                    continue;
                int severity = TravelScale.Severity(mass.Kind);
                int bestSeverity = TravelScale.Severity(best);
                if (severity > bestSeverity || (severity == bestSeverity && dist < bestDist))
                {
                    best = mass.Kind;
                    bestDist = dist;
                }
            }

            return best;
        }

        public WeatherKind WeatherAlongRoad()
        {
            if (OnMapLeg())
                return WeatherOnSegment(mapFrom, mapTo);
            if (Traveling)
                return WeatherOn(travelFrom, travelTo);
            return WeatherKind.Clear;
        }

        public WeatherKind WeatherForecast(PlaceId dest)
        {
            if (OnMapLeg())
                return WeatherOnSegment(mapFrom, mapTo);
            if (Traveling)
                return WeatherOn(travelFrom, travelTo);
            return WeatherOn(Dock, dest);
        }

        public string OutlookLine()
        {
            return Describe(WeatherAlongRoad(), "Ahead: ", "The leg takes longer.");
        }

        public string OutlookLine(PlaceId dest)
        {
            return Describe(WeatherForecast(dest), "Ahead: ", "The leg takes longer.");
        }

        public string LegWeatherLine()
        {
            return Describe(LegWeather, "On this leg: ", "It takes longer.");
        }

        public float VisionRadius()
        {
            return TravelScale.VisionRadius(Hour, WeatherAt(CaravanPoint));
        }

        public static string PlaceName(PlaceId place)
        {
            return EconomyCatalog.PlaceName(place);
        }

        public static string GoodName(GoodId good)
        {
            return EconomyCatalog.GoodName(good);
        }

        public static string HouseName(HouseId house)
        {
            return EconomyCatalog.HouseName(house);
        }

        bool BeginTravel(PlaceId destination)
        {
            if (!RoadGraph.Connects(Dock, destination))
                return false;

            RememberTown(Dock);
            ClearVisitBuys();
            ClearHaggle();
            ClearTavernEntry();
            ClearMapTravel();
            travelFrom = Dock;
            travelTo = destination;
            edgeLength = RoadGraph.Length(Dock, destination);
            TravelDistance = 0f;
            Traveling = true;
            CampPending = false;
            Spent = false;
            AwaitingPace = false;
            LegWeather = WeatherOn(travelFrom, travelTo);
            LegScale = TravelScale.TimeScale(LegWeather);
            Pace = 1;
            HoldTravel = false;
            LegTravelHours = 0f;
            criticalShown = false;
            criticalPending = false;
            ClearEncounter();
            legCampFilledActions = false;
            campCardThisLeg = false;
            if (edgeLength <= 0.000001f)
            {
                Arrive(destination);
                return true;
            }

            CheckLeg();
            Touch();
            return true;
        }

        void CheckLeg()
        {
            if (SuppressEncounters || (!TravelConsequences && Traveling))
                return;
            StretchChecks++;
            string scripted;
            if (mapLeg == MapLegKind.None && EncounterCards.ScriptedReplacement(travelFrom, travelTo, HasRunFlag, out scripted))
            {
                ArmEncounter(scripted);
                return;
            }

            if (mapLeg == MapLegKind.None && TravelEvents.HasChart(travelFrom, travelTo))
            {
                BeginBeats();
                return;
            }

            float chance = EncounterTable.Chance(ChosenPace);
            if (encounterRandom.NextDouble() >= chance)
            {
                ClearEncounter();
                return;
            }

            ArmEncounter(null);
        }

        void ArmEncounter(string lockedId)
        {
            ResetBeatArm();
            int min = GameConfig.Encounters.fireHourMin;
            int max = GameConfig.Encounters.fireHourMax;
            if (min < 1)
                min = 1;
            if (max < min)
                max = min;
            EncounterId = lockedId;
            EncounterHour = encounterRandom.Next(min, max + 1);
            encounterArmed = true;
            EncounterPending = false;
            EncounterResolved = false;
            EncounterResult = null;
            HoldTravel = false;
        }

        // Arrive drops an arm that has not fired. The flag stays, so the next matching departure arms it again.
        void ClearEncounter()
        {
            encounterArmed = false;
            EncounterPending = false;
            EncounterResolved = false;
            EncounterResult = null;
            EncounterId = null;
            EncounterHour = -1f;
            ClearScriptCard();
            ResetBeatArm();
        }

        void ApplyOutcome(EncounterOutcome outcome)
        {
            bool camp = false;
            cargoNoRoom = false;
            EncounterEffects effects = outcome == null ? null : outcome.effects;
            if (effects != null)
            {
                if (effects.coin != 0)
                {
                    Coin += effects.coin;
                    if (Coin < 0)
                        Coin = 0;
                }

                float waterBefore = WaterLitres;
                float foodBefore = RationKg;
                float waterPacks = PourableLitres(GoodId.Water);
                float foodPacks = PourableKg(GoodId.Rations);
                suppressDeath = true;
                ApplyKitDelta(
                    effects.waterLitres + effects.waterDays * DailyWater,
                    effects.rationKg + effects.rationDays * DailyRations);
                if (effects.delayHours > 0f)
                {
                    float room = TravelHours - TravelScale.ReserveHours;
                    if (room < 0f)
                        room = 0f;
                    float spend = effects.delayHours;
                    if (spend > room)
                        spend = room;
                    if (spend > 0f)
                        SpendWindow(spend, TravelScale.Kit(ChosenPace), true);
                    if (TravelHours <= TravelScale.ReserveHours + 0.001f)
                        camp = true;
                }

                HoldKitFloor(waterBefore, foodBefore, waterPacks, foodPacks);
                if (effects.shortcutHours > 0f && Traveling && edgeLength > 0.000001f)
                {
                    TravelDistance += DistanceForHours(effects.shortcutHours);
                    if (TravelDistance > edgeLength)
                        TravelDistance = edgeLength;
                }

                if (effects.camp)
                    camp = true;
                if (effects.fillKit)
                {
                    WaterLitres = KitWaterCapacity;
                    RationKg = KitRationCapacity;
                }

                suppressDeath = false;
                CheckDeath();

                if (effects.ageDays > 0f)
                    AgePerishables(effects.ageDays, effects.ageTypes);
                if (effects.cargo != null)
                {
                    for (int i = 0; i < effects.cargo.Length; i++)
                        ApplyCargo(effects.cargo[i]);
                }

                int standingGrant = effects.kharunPoints;
                if (standingGrant > 25)
                    standingGrant = 25;
                if (standingGrant > 0)
                    AddKharunPoints(standingGrant);
                if (effects.setFlags != null)
                {
                    for (int i = 0; i < effects.setFlags.Length; i++)
                        SetRunFlag(effects.setFlags[i]);
                }

                if (effects.clearFlags != null)
                {
                    for (int i = 0; i < effects.clearFlags.Length; i++)
                        ClearRunFlag(effects.clearFlags[i]);
                }

                ApplyPriceMods(effects.priceMods);
            }

            EncounterResult = outcome == null ? null : FillTravelText(outcome.result);
            if (effects != null && effects.turnBack)
                TurnBack();
            if (cargoNoRoom)
                EncounterResult = string.IsNullOrEmpty(EncounterResult) ? "You don't have room to carry it." : EncounterResult + "You don't have room to carry it.";
            EncounterResolved = true;
            if (camp)
                OpenCamp();
            else
                Touch();
        }

        void ApplyKitDelta(float waterDelta, float rationDelta)
        {
            WaterLitres = AdjustSupply(WaterLitres, waterDelta, KitWaterCapacity, KitReserve(DailyWater), PourableLitres(GoodId.Water));
            RationKg = AdjustSupply(RationKg, rationDelta, KitRationCapacity, KitReserve(DailyRations), PourableKg(GoodId.Rations));
        }

        void HoldKitFloor(float waterBefore, float foodBefore, float waterPacks, float foodPacks)
        {
            WaterLitres = HoldSupply(WaterLitres, waterBefore, waterPacks, PourableLitres(GoodId.Water), KitWaterCapacity, KitReserve(DailyWater));
            RationKg = HoldSupply(RationKg, foodBefore, foodPacks, PourableKg(GoodId.Rations), KitRationCapacity, KitReserve(DailyRations));
        }

        float KitReserve(float perDay)
        {
            float day = EconomyRates.DayHours;
            if (day <= 0f || perDay <= 0f)
                return 0f;
            return (6f / day) * perDay * TravelScale.Kit(ChosenPace);
        }

        void ApplyCargo(EncounterCargoOp op)
        {
            if (op == null || string.IsNullOrEmpty(op.select))
                return;
            if (op.units > 0 && op.select == "good")
            {
                GoodId added;
                if (!System.Enum.TryParse(op.good, false, out added))
                    return;
                int space = EconomyCatalog.Space(added) * op.units;
                int weight = EconomyCatalog.Weight(added) * op.units;
                if (CargoSpace() + space > CargoSpaceCap || CargoWeight() + weight > CargoWeightCap)
                {
                    cargoNoRoom = true;
                    return;
                }

                for (int n = 0; n < op.units; n++)
                    GiveCargo(added, 1f);
                return;
            }

            if (op.select == "mostValuable" || op.select == "heaviest")
            {
                int need = op.units < 0 ? -op.units : 0;
                int removed = 0;
                for (int n = 0; n < need; n++)
                {
                    int index = op.select == "heaviest" ? HeaviestIndex() : ValuableIndex();
                    if (index < 0)
                        break;
                    stacks.RemoveAt(index);
                    removed++;
                }

                NoteBanditUnits(removed);
                TakeFallback(need - removed, op.fallbackCoin);
                if (op.integrityHit > 0f && need == 0)
                {
                    int index = op.select == "heaviest" ? HeaviestIndex() : ValuableIndex();
                    HitIntegrity(index, op.integrityHit);
                }

                return;
            }

            GoodId pinned = GoodId.Water;
            bool random = op.select == "random" && TryPickCargoGood(out pinned);
            List<int> indexes = CollectCargo(op, random, pinned);
            int take = op.units < 0 ? -op.units : 0;
            int gone = 0;
            for (int n = indexes.Count - 1; n >= 0 && gone < take; n--)
            {
                int index = indexes[n];
                if (index < 0 || index >= stacks.Count)
                    continue;
                stacks.RemoveAt(index);
                gone++;
            }

            NoteBanditUnits(gone);
            TakeFallback(take - gone, op.fallbackCoin);
            if (op.integrityHit <= 0f)
                return;
            List<int> again = CollectCargo(op, random, pinned);
            for (int n = again.Count - 1; n >= 0; n--)
                HitIntegrity(again[n], op.integrityHit);
        }

        List<int> CollectCargo(EncounterCargoOp op, bool random, GoodId pinned)
        {
            var indexes = new List<int>();
            if (op.select == "random")
            {
                if (random)
                    AddGood(indexes, pinned);
                return indexes;
            }

            if (op.select == "food")
            {
                for (int i = 0; i < stacks.Count; i++)
                {
                    if (EconomyCatalog.IsEncounterFood(stacks[i].Good))
                        indexes.Add(i);
                }

                return indexes;
            }

            if (op.select == "all")
            {
                for (int i = 0; i < stacks.Count; i++)
                    indexes.Add(i);
                return indexes;
            }

            if (op.select == "good")
            {
                GoodId good;
                if (System.Enum.TryParse(op.good, false, out good))
                    AddGood(indexes, good);
            }

            return indexes;
        }

        void AddGood(List<int> indexes, GoodId good)
        {
            for (int i = 0; i < stacks.Count; i++)
            {
                if (stacks[i].Good == good)
                    indexes.Add(i);
            }
        }

        bool TryPickCargoGood(out GoodId good)
        {
            var goods = new List<GoodId>();
            for (int i = 0; i < stacks.Count; i++)
            {
                GoodId item = stacks[i].Good;
                bool seen = false;
                for (int g = 0; g < goods.Count; g++)
                {
                    if (goods[g] == item)
                    {
                        seen = true;
                        break;
                    }
                }

                if (!seen)
                    goods.Add(item);
            }

            if (goods.Count == 0)
            {
                good = GoodId.Water;
                return false;
            }

            good = goods[encounterRandom.Next(goods.Count)];
            return true;
        }

        int ValuableIndex()
        {
            int best = -1;
            float score = float.MinValue;
            for (int i = 0; i < stacks.Count; i++)
            {
                float value = EconomyCatalog.BasePrice(stacks[i].Good) * stacks[i].Integrity;
                if (value > score)
                {
                    score = value;
                    best = i;
                }
            }

            return best;
        }

        int HeaviestIndex()
        {
            int best = -1;
            int weight = int.MinValue;
            int price = int.MinValue;
            for (int i = 0; i < stacks.Count; i++)
            {
                int unitWeight = EconomyCatalog.Weight(stacks[i].Good);
                int unitPrice = EconomyCatalog.BasePrice(stacks[i].Good);
                if (unitWeight > weight || (unitWeight == weight && unitPrice > price))
                {
                    weight = unitWeight;
                    price = unitPrice;
                    best = i;
                }
            }

            return best;
        }

        void HitIntegrity(int index, float loss)
        {
            if (loss <= 0f || index < 0 || index >= stacks.Count)
                return;
            GoodId good = stacks[index].Good;
            if (good == GoodId.Water || good == GoodId.SeaWater)
                return;
            CargoUnit unit = stacks[index];
            unit.Integrity -= loss;
            if (unit.Integrity <= 0.001f)
                stacks.RemoveAt(index);
            else
                stacks[index] = unit;
        }

        void TakeFallback(int missing, int fallback)
        {
            if (missing <= 0 || fallback <= 0)
                return;
            NoteBanditCoin(fallback * missing);
            Coin -= fallback * missing;
            if (Coin < 0)
                Coin = 0;
        }

        void ClearRunFlag(string id)
        {
            if (!string.IsNullOrEmpty(id))
                runFlags.Remove(id);
        }

        void Arrive(PlaceId place)
        {
            NoteLeg();
            Dock = place;
            Traveling = false;
            HoldTravel = false;
            CampPending = false;
            Spent = false;
            AwaitingPace = false;
            Pace = 1;
            TravelDistance = 0f;
            LegTravelHours = 0f;
            ClearEncounter();
            criticalShown = false;
            criticalPending = false;
            ClearTavernEntry();
            RememberTown(place);
            ClearHaggle();
            townRestFilledActions = false;
            InspectOnArrival();
            MarkSaveDue();
            Touch();
        }

        // An encounter outcome can still open camp. The reserve does not.
        void OpenCamp()
        {
            HoldTravel = true;
            CampPending = true;
            ResampleWeather();
            Touch();
        }

        void SpendWindow(float hours, float kit, bool onRoad)
        {
            if (hours <= 0f)
                return;
            bool aboveReserve = TravelHours > TravelScale.ReserveHours;
            kitFactor = kit;
            roadDrink = onRoad;
            AdvanceClock(hours);
            kitFactor = 1f;
            roadDrink = false;
            TravelHours -= hours;
            if (TravelHours < 0f)
                TravelHours = 0f;
            if (onRoad && aboveReserve && TravelHours <= TravelScale.ReserveHours)
                MarkSpent();
        }

        void MarkSpent()
        {
            if (!Spent)
                Spent = true;
        }

        float ClockHoursUntilStop(PlaceId destination, RoadPace pace)
        {
            float speed = Mathf.Max(0.01f, MoveSpeed(pace));
            float leg;
            if (OnMapLeg())
                leg = MapHoursRemaining(pace);
            else if (Traveling && destination == travelTo && edgeLength > 0.000001f)
            {
                float remaining = (edgeLength - TravelDistance) / edgeLength;
                if (remaining < 0f)
                    remaining = 0f;
                leg = RoadGraph.Hours(travelFrom, travelTo) * remaining * Mathf.Max(0.01f, LegScale) / speed;
            }
            else if (RoadGraph.Connects(Dock, destination))
            {
                float scale = TravelScale.TimeScale(WeatherOn(Dock, destination));
                leg = RoadGraph.Hours(Dock, destination) * Mathf.Max(0.01f, scale) / speed;
            }
            else
            {
                leg = 0f;
            }

            return leg;
        }

        // In town the inn can wait out the clock. On the road the same wait is only after camp.
        bool CanWaitUntil(int mark)
        {
            if (CampPending)
                return false;
            if (Traveling && !AwaitingPace)
                return false;
            return HoursUntil(mark) < EconomyRates.DayHours - 0.001f;
        }

        void WaitUntil(int mark)
        {
            if (!CanWaitUntil(mark))
                return;
            kitFactor = 1f;
            roadDrink = false;
            AdvanceClock(HoursUntil(mark));
            Touch();
        }

        float HoursForDistance(float distance)
        {
            if (distance <= 0f)
                return 0f;
            float chosen = Mathf.Max(0.01f, MoveSpeed(ChosenPace));
            return HoursAt(distance, chosen);
        }

        float HoursAt(float distance, float speed)
        {
            if (distance <= 0f)
                return 0f;
            speed = Mathf.Max(0.01f, speed);
            return distance / RoadPath.Length * TravelScale.BaseLegHours * Mathf.Max(0.01f, LegScale) / speed;
        }

        float DistanceAt(float hours, float speed)
        {
            if (hours <= 0f)
                return 0f;
            speed = Mathf.Max(0.01f, speed);
            float perHour = RoadPath.Length * speed / (TravelScale.BaseLegHours * Mathf.Max(0.01f, LegScale));
            return hours * perHour;
        }

        float DistanceForHours(float hours)
        {
            return DistanceAt(hours, MoveSpeed(ChosenPace));
        }

        void AdvanceClock(float hours)
        {
#if UNITY_EDITOR
            if (TrailerHoldClock)
                return;
#endif
            float span = EconomyRates.DayHours;
            int wraps = 0;
            while (span > 0.0001f && Hour >= span && wraps++ < 8)
            {
                Hour -= span;
                Day += 1;
            }

            float left = hours;
            int guard = 0;
            while (left > 0.00005f && guard++ < 64)
            {
                float toMorning = HoursUntil(EconomyRates.MorningHour);
                float toNight = HoursUntil(EconomyRates.NightHour);
                float toMidnight = HoursUntil(0);
                float step = left;
                int hit = 0;
                Consider(ref step, ref hit, toMidnight, 3);
                Consider(ref step, ref hit, toMorning, 1);
                Consider(ref step, ref hit, toNight, 2);
                MoveNpcs(step);
                MoveWeather(step);
                Drink(step);
                left -= step;
                if (hit == 3)
                {
                    Hour = 0f;
                    Day += 1;
                }
                else if (hit == 1)
                {
                    Hour = EconomyRates.MorningHour;
                    RunMorning();
                }
                else if (hit == 2)
                {
                    Hour = EconomyRates.NightHour;
                    RunNight();
                }
                else
                {
                    Hour += step;
                }

                if (deathPending)
                    break;
            }

            EnsureMountStock();
            EnsureTavernStock();
        }

        static void Consider(ref float step, ref int hit, float threshold, int id)
        {
            if (threshold < step - 0.00001f)
            {
                step = threshold;
                hit = id;
            }
            else if (hit == 0 && Mathf.Abs(threshold - step) <= 0.00001f)
            {
                step = threshold;
                hit = id;
            }
        }

        void Drink(float hours)
        {
            if (!TravelConsequences && Traveling)
                return;
            float day = EconomyRates.DayHours;
            if (hours <= 0f || day <= 0f)
                return;
            float scale = kitFactor;
            if (roadDrink && TravelScale.IsDayHour(Hour))
                scale *= TravelScale.DayKit;
            float days = hours / day * scale;
            WaterLitres = Mathf.Max(0f, WaterLitres - days * DailyWater);
            RationKg = Mathf.Max(0f, RationKg - days * DailyRations);
            PourIfLow();
            NoteSupply();
            if (!suppressDeath)
                CheckDeath();
        }

        float HoursUntil(int mark)
        {
            float day = EconomyRates.DayHours;
            if (mark == 0)
            {
                if (Hour <= 0.0001f || Hour >= day)
                    return day;
                return day - Hour;
            }

            if (Mathf.Abs(Hour - mark) <= 0.0001f)
                return day;
            if (Hour < mark)
                return mark - Hour;
            return day - Hour + mark;
        }

        void RunMorning()
        {
            MarkSaveDue();
            PayWages();
            for (int place = 0; place < WorldIds.PlaceCount; place++)
            {
                for (int good = 0; good < WorldIds.GoodCount; good++)
                {
                    float amount = EconomyCatalog.Eat((PlaceId)place, (GoodId)good);
                    if (amount <= 0f)
                        continue;
                    if (shelves[place, good].Stock <= 0)
                    {
                        eatAcc[place, good] = 0f;
                        continue;
                    }

                    eatAcc[place, good] += amount;
                    int want = Mathf.FloorToInt(eatAcc[place, good]);
                    int take = Mathf.Min(shelves[place, good].Stock, want);
                    PutStock((PlaceId)place, (GoodId)good, shelves[place, good].Stock - take);
                    eatAcc[place, good] -= take;
                    if (shelves[place, good].Stock <= 0)
                        eatAcc[place, good] = 0f;
                }
            }

            for (int place = 0; place < WorldIds.PlaceCount; place++)
            {
                if (EconomyCatalog.IsCity((PlaceId)place))
                    continue;
                for (int house = 0; house < WorldIds.HouseCount; house++)
                {
                    influence[place, house] *= EconomyRates.InfluenceKeep;
                    if (influence[place, house] < 0.001f)
                        influence[place, house] = 0f;
                }

                RefreshPatron((PlaceId)place);
            }

            ReplanDocked();
            if (!Traveling)
                RememberTown(Dock);
            RememberParkedTowns();
        }

        void RunNight()
        {
            for (int good = 0; good < WorldIds.GoodCount; good++)
            {
                GoodId id = (GoodId)good;
                if (EconomyCatalog.IsRecipeOutput(id))
                    continue;
                for (int place = 0; place < WorldIds.PlaceCount; place++)
                {
                    if (EconomyCatalog.IsProducer((PlaceId)place, id))
                        Make((PlaceId)place, id, false, default);
                }
            }

            for (int i = 0; i < EconomyRates.Recipes.Length; i++)
            {
                Recipe recipe = EconomyRates.Recipes[i];
                Make(recipe.Place, recipe.Output, true, recipe);
            }

            ReplanDocked();
        }

        void Make(PlaceId place, GoodId good, bool crafted, Recipe recipe)
        {
            int p = (int)place;
            int g = (int)good;
            float want = EconomyCatalog.MakeAmount(place, good);
            makeAcc[p, g] += want;
            int limit = shelves[p, g].Cap;
            if (shelves[p, g].Stock >= limit)
            {
                makeAcc[p, g] = 0f;
                return;
            }

            int room = limit - shelves[p, g].Stock;
            int ready = Mathf.FloorToInt(makeAcc[p, g]);
            int affordable = int.MaxValue;
            if (crafted)
            {
                affordable = EconomyCatalog.Affordable(recipe, input => shelves[p, (int)input].Stock);
            }

            int make = ready;
            if (make > room)
                make = room;
            if (make > affordable)
                make = affordable;
            if (make < 0)
                make = 0;

            PutStock(place, good, shelves[p, g].Stock + make);
            makeAcc[p, g] -= make;
            if (crafted && make > 0)
            {
                PutStock(place, recipe.InputA, shelves[p, (int)recipe.InputA].Stock - recipe.CountA * make);
                if (recipe.HasSecond)
                    PutStock(place, recipe.InputB, shelves[p, (int)recipe.InputB].Stock - recipe.CountB * make);
            }

            if (shelves[p, g].Stock >= limit)
                makeAcc[p, g] = 0f;
            else if (crafted && affordable <= make)
                makeAcc[p, g] = Mathf.Min(makeAcc[p, g], want);
        }

        void DecayRoadHours(float hours, float speed)
        {
            if (hours <= 0.00001f)
                return;
            float left = hours;
            float hour = Hour;
            float distance = TravelDistance;
            float length = edgeLength;
            int guard = 0;
            while (left > 0.00001f && guard++ < 48)
            {
                bool night = !TravelScale.IsDayHour(hour);
                float toClock = HoursUntilBoundary(hour, night);
                float fraction = length > 0.000001f ? Mathf.Clamp01(distance / length) : 0f;
                float toBiome = HoursUntilBiome(fraction, length, speed);
                float step = left;
                if (toClock < step)
                    step = toClock;
                if (toBiome < step)
                    step = toBiome;
                if (step <= 0.00001f)
                    step = left < 0.0001f ? left : 0.0001f;
                Vector2 point = length <= 0.000001f
                    ? CaravanPoint
                    : RoadGraph.PointAlong(travelFrom, travelTo, Mathf.Min(distance, length));
                ApplyCargoDecay(step, WeatherAt(point).ToString(), RoadBiome(fraction), night, false);
                left -= step;
                hour = WrapHour(hour + step);
                distance += DistanceAt(step, speed);
                if (length > 0f && distance > length)
                    distance = length;
            }
        }

        void DecayStillHours(float hours, bool town)
        {
            if (town && stacks.Count > 0)
                GeshSawTownGoods = true;
            if (hours <= 0.00001f)
                return;
            float left = hours;
            float hour = Hour;
            string weather = WeatherAt(CaravanPoint).ToString();
            string biome = RoadBiome(LegProgress);
            int guard = 0;
            while (left > 0.00001f && guard++ < 16)
            {
                bool night = !TravelScale.IsDayHour(hour);
                float toClock = HoursUntilBoundary(hour, night);
                float step = left < toClock ? left : toClock;
                if (step <= 0.00001f)
                    step = left;
                ApplyCargoDecay(step, weather, biome, night, town);
                left -= step;
                hour = WrapHour(hour + step);
            }
        }

        void ApplyCargoDecay(float hours, string weather, string biome, bool night, bool town)
        {
            if (hours <= 0f)
                return;
            for (int i = stacks.Count - 1; i >= 0; i--)
            {
                float rate = EconomyCatalog.DecayRatePerHour(stacks[i].Good, weather, biome, night, town);
                if (rate <= 0f)
                    continue;
                CargoUnit unit = stacks[i];
                unit.Integrity -= rate * hours;
                if (unit.Integrity <= 0.001f)
                    stacks.RemoveAt(i);
                else
                    stacks[i] = unit;
            }
        }

        static float HoursUntilBoundary(float hour, bool night)
        {
            float mark = night ? NextMorningMark(hour) : EconomyRates.NightHour;
            float span = mark - hour;
            if (span <= 0.00001f)
                span = EconomyRates.DayHours;
            return span;
        }

        static float NextMorningMark(float hour)
        {
            float morning = EconomyRates.MorningHour;
            if (hour < morning)
                return morning;
            return EconomyRates.DayHours + morning;
        }

        float HoursUntilBiome(float fraction, float length, float speed)
        {
            if (speed <= 0.00001f || length <= 0.000001f)
                return float.PositiveInfinity;
            float end = TravelEvents.BiomeEnd(travelFrom, travelTo, fraction);
            if (end <= fraction + 0.0000001f)
                return float.PositiveInfinity;
            return HoursAt((end - fraction) * length, speed);
        }

        static float WrapHour(float hour)
        {
            float day = EconomyRates.DayHours;
            if (day <= 0.00001f)
                return hour;
            while (hour >= day)
                hour -= day;
            while (hour < 0f)
                hour += day;
            return hour;
        }

        int DecayStamp()
        {
            if (Hour + 0.001f >= EconomyRates.MorningHour)
                return Day;
            return Day - 1;
        }

        void RefreshPatron(PlaceId place)
        {
            if (EconomyCatalog.IsCity(place))
            {
                patron[(int)place] = EconomyCatalog.CityHouse(place);
                return;
            }

            int index = (int)place;
            HouseId? current = patron[index];
            HouseId? best = null;
            float bestValue = 0f;
            if (current.HasValue && influence[index, (int)current.Value] > 0.001f)
            {
                best = current;
                bestValue = influence[index, (int)current.Value];
            }

            for (int house = 0; house < WorldIds.HouseCount; house++)
            {
                float value = influence[index, house];
                if (value <= 0.001f)
                    continue;
                if (best == null || value > bestValue + 0.001f)
                {
                    best = (HouseId)house;
                    bestValue = value;
                }
            }

            patron[index] = best;
        }

        void SpawnNpcs()
        {
            npcs.Clear();
            HouseId[] houses =
            {
                HouseId.Kharun,
                HouseId.Zamath, HouseId.Zamath,
                HouseId.Thalor, HouseId.Thalor,
                HouseId.Veythar, HouseId.Veythar,
                HouseId.Ghorath, HouseId.Ghorath
            };
            for (int i = 0; i < houses.Length; i++)
            {
                var npc = new NpcCaravan();
                npc.House = houses[i];
                npc.Dock = (PlaceId)npcRandom.Next(WorldIds.PlaceCount);
                npcs.Add(npc);
            }

            StampNpcMasters();
            ReplanDocked();
        }

        void StampNpcMasters()
        {
            RivalMaster[] masters = GameConfig.Rivals.masters;
            for (int i = 0; i < npcs.Count; i++)
            {
                string master = null;
                string mount = null;
                string rider = null;
                if (masters != null && i < masters.Length && masters[i] != null)
                {
                    master = masters[i].name;
                    mount = masters[i].mount;
                    rider = masters[i].rider;
                }
                if (string.IsNullOrEmpty(master))
                    master = HouseName(npcs[i].House);
                npcs[i].Master = master;
                npcs[i].Mount = mount;
                npcs[i].Rider = rider;
            }
        }

        void ReplanDocked()
        {
            for (int i = 0; i < npcs.Count; i++)
            {
                NpcCaravan npc = npcs[i];
                if (npc.Traveling)
                    continue;
                SellCargo(npc);
                Plan(npc);
            }
        }

        void Plan(NpcCaravan npc)
        {
            PlaceId origin = npc.Dock;
            float bestScore = 0f;
            int bestHops = 99;
            PlaceId bestDest = origin;
            int[] bestLoad = null;
            for (int place = 0; place < WorldIds.PlaceCount; place++)
            {
                var dest = (PlaceId)place;
                if (dest == origin)
                    continue;
                int hops = RoadGraph.Hops(origin, dest);
                if (hops <= 0 || hops > EconomyRates.NpcHopLimit)
                    continue;
                List<PlaceId> path = RoadGraph.Path(origin, dest, EconomyRates.NpcHopLimit);
                if (path.Count < 2)
                    continue;
                var load = new int[WorldIds.GoodCount];
                int space = UsedSpace(npc);
                int weight = UsedWeight(npc);
                int profit = FillLoad(origin, dest, npc.House, load, ref space, ref weight);
                if (profit <= 0)
                    continue;
                float score = profit / Mathf.Max(TripHours(path), EconomyRates.SeaHourFloor);
                bool better = bestLoad == null
                    || score > bestScore + 0.001f
                    || (Mathf.Abs(score - bestScore) <= 0.001f && hops < bestHops)
                    || (Mathf.Abs(score - bestScore) <= 0.001f && hops == bestHops && (int)dest < (int)bestDest);
                if (!better)
                    continue;
                bestScore = score;
                bestHops = hops;
                bestDest = dest;
                bestLoad = load;
            }

            if (bestLoad == null)
            {
                npc.Traveling = false;
                return;
            }

            BuyLoad(npc, bestLoad);
            StartPath(npc, RoadGraph.Path(origin, bestDest, EconomyRates.NpcHopLimit));
        }

        int FillLoad(PlaceId origin, PlaceId dest, HouseId house, int[] load, ref int space, ref int weight)
        {
            int profit = 0;
            int guard = 0;
            int limit = EconomyRates.WagonSpace + 4;
            while (guard++ < limit)
            {
                int bestGood = -1;
                int bestUnit = 0;
                for (int good = 0; good < WorldIds.GoodCount; good++)
                {
                    if (shelves[(int)origin, good].Stock - load[good] <= 0)
                        continue;
                    var id = (GoodId)good;
                    if (EconomyCatalog.IsContraband(origin, id) || !EconomyCatalog.Buys(dest, id))
                        continue;
                    int unitSpace = EconomyCatalog.Space(id);
                    int unitWeight = EconomyCatalog.Weight(id);
                    if (space + unitSpace > EconomyRates.WagonSpace)
                        continue;
                    if (weight + unitWeight > EconomyRates.WagonWeight)
                        continue;
                    int unit = UnitProfit(origin, dest, house, id);
                    if (unit > bestUnit)
                    {
                        bestUnit = unit;
                        bestGood = good;
                    }
                }

                if (bestGood < 0)
                    break;
                load[bestGood] += 1;
                space += EconomyCatalog.Space((GoodId)bestGood);
                weight += EconomyCatalog.Weight((GoodId)bestGood);
                profit += bestUnit;
            }

            return profit;
        }

        int UnitProfit(PlaceId origin, PlaceId dest, HouseId house, GoodId good)
        {
            int paid = BuyPaid(origin, good, NpcPercent(origin, house));
            int received = Net(dest, good, 1f, NpcPercent(dest, house));
            return received - paid;
        }

        static float TripHours(List<PlaceId> path)
        {
            float sum = 0f;
            for (int i = 1; i < path.Count; i++)
            {
                float hours = RoadGraph.Hours(path[i - 1], path[i]);
                if (hours <= 0f)
                    hours = EconomyRates.SeaHourFloor;
                sum += hours;
            }

            return sum;
        }

        void BuyLoad(NpcCaravan npc, int[] load)
        {
            for (int good = 0; good < load.Length; good++)
            {
                int count = load[good];
                if (count <= 0)
                    continue;
                int have = shelves[(int)npc.Dock, good].Stock;
                if (count > have)
                    count = have;
                var id = (GoodId)good;
                while (count > 0 && UsedSpace(npc) + EconomyCatalog.Space(id) <= EconomyRates.WagonSpace
                    && UsedWeight(npc) + EconomyCatalog.Weight(id) <= EconomyRates.WagonWeight)
                {
                    PutStock(npc.Dock, id, shelves[(int)npc.Dock, good].Stock - 1);
                    npc.Cargo[good] += 1;
                    count -= 1;
                }
            }
        }

        void SellCargo(NpcCaravan npc)
        {
            bool touched = false;
            for (int good = 0; good < npc.Cargo.Length; good++)
            {
                int count = npc.Cargo[good];
                if (count <= 0)
                    continue;
                var id = (GoodId)good;
                if (!EconomyCatalog.Buys(npc.Dock, id))
                    continue;
                GoodId shelf = ShelfGood(id);
                int added = 0;
                for (int n = 0; n < count; n++)
                {
                    added += Gross(npc.Dock, id, 1f);
                    PutStock(npc.Dock, shelf, StockOf(npc.Dock, shelf) + 1);
                }

                npc.Cargo[good] = 0;
                if (!EconomyCatalog.IsCity(npc.Dock))
                {
                    influence[(int)npc.Dock, (int)npc.House] += added;
                    touched = true;
                }
            }

            if (touched)
                RefreshPatron(npc.Dock);
        }

        void StartPath(NpcCaravan npc, List<PlaceId> path)
        {
            if (path == null || path.Count < 2)
            {
                npc.Traveling = false;
                return;
            }

            npc.Path.Clear();
            for (int i = 2; i < path.Count; i++)
                npc.Path.Add(path[i]);
            npc.From = path[0];
            npc.To = path[1];
            npc.Distance = 0f;
            npc.EdgeLength = RoadGraph.Length(npc.From, npc.To);
            npc.Traveling = true;
        }

        void MoveNpcs(float hours)
        {
            if (hours <= 0f)
                return;
            float origin = passCursor;
            for (int i = 0; i < npcs.Count; i++)
            {
                float left = hours;
                int guard = 0;
                while (npcs[i].Traveling && left > 0.00001f && guard++ < 32)
                    StepNpc(npcs[i], i, ref left, origin + (hours - left));
            }

            if (passWatch)
                passCursor += hours;
        }

        void StepNpc(NpcCaravan npc, int index, ref float left, float at)
        {
            if (npc.EdgeLength <= 0.000001f)
            {
                float cost = Mathf.Min(left, EconomyRates.SeaHourFloor);
                left -= cost;
                if (cost <= 0f)
                    left = 0f;
                FinishEdge(npc);
                return;
            }

            float hours = RoadGraph.Hours(npc.From, npc.To);
            if (hours <= 0.0001f)
                hours = EconomyRates.SeaHourFloor;
            float remain = Mathf.Max(0f, npc.EdgeLength - npc.Distance);
            float remainHours = hours * (remain / npc.EdgeLength);
            if (remainHours > left + 0.00001f)
            {
                float start = npc.Distance;
                float step = left;
                npc.Distance += npc.EdgeLength * (left / hours);
                if (npc.Distance > npc.EdgeLength)
                    npc.Distance = npc.EdgeLength;
                NoteNpcPass(npc, index, start, npc.Distance, at, at + step);
                left = 0f;
                return;
            }

            float begun = npc.Distance;
            NoteNpcPass(npc, index, begun, npc.EdgeLength, at, at + remainHours);
            left -= remainHours;
            npc.Distance = npc.EdgeLength;
            FinishEdge(npc);
        }

        void FinishEdge(NpcCaravan npc)
        {
            PlaceId arrived = npc.To;
            npc.Dock = arrived;
            if (npc.Path.Count > 0)
            {
                npc.From = arrived;
                npc.To = npc.Path[0];
                npc.Path.RemoveAt(0);
                npc.Distance = 0f;
                npc.EdgeLength = RoadGraph.Length(npc.From, npc.To);
                npc.Traveling = true;
                return;
            }

            npc.Traveling = false;
            npc.Distance = 0f;
            SellCargo(npc);
            Plan(npc);
        }

        int NpcPercent(PlaceId place, HouseId house)
        {
            HouseId? holder = PatronOf(place);
            if (holder == null || holder.Value == house)
                return 0;
            return EconomyRates.TariffBase;
        }

        static int UsedSpace(NpcCaravan npc)
        {
            int used = 0;
            for (int good = 0; good < npc.Cargo.Length; good++)
            {
                if (npc.Cargo[good] > 0)
                    used += npc.Cargo[good] * EconomyCatalog.Space((GoodId)good);
            }

            return used;
        }

        static int UsedWeight(NpcCaravan npc)
        {
            int used = 0;
            for (int good = 0; good < npc.Cargo.Length; good++)
            {
                if (npc.Cargo[good] > 0)
                    used += npc.Cargo[good] * EconomyCatalog.Weight((GoodId)good);
            }

            return used;
        }

        void PutStock(PlaceId place, GoodId good, int stock)
        {
            Shelf shelf = shelves[(int)place, (int)good];
            shelf.Stock = stock;
            shelves[(int)place, (int)good] = shelf;
        }

        int WorstStack(GoodId good)
        {
            int best = -1;
            float worst = 2f;
            for (int i = 0; i < stacks.Count; i++)
            {
                if (stacks[i].Good != good || stacks[i].Integrity >= worst)
                    continue;
                worst = stacks[i].Integrity;
                best = i;
            }

            return best;
        }

        static GoodId ShelfGood(GoodId good)
        {
            return good == GoodId.SeaWater ? GoodId.Water : good;
        }

        int ShelfQuote(PlaceId place, GoodId good, int stock)
        {
            if (stock < 0)
                stock = 0;
            good = ShelfGood(good);
            Shelf shelf = shelves[(int)place, (int)good];
            int quote = EconomyCatalog.ShelfPrice(shelf.BasePrice, stock, EconomyCatalog.DayUnit(place, good));
            float tip = TipFactor(place, good);
            if (tip != 1f)
                quote = Mathf.RoundToInt(quote * tip);
            return quote;
        }

        int Ask(PlaceId place, GoodId good)
        {
            return AskAt(place, good, MerchantSpread());
        }

        int AskAt(PlaceId place, GoodId good, float spread)
        {
            GoodId shelf = ShelfGood(good);
            return AskFromStock(place, good, shelves[(int)place, (int)shelf].Stock, spread);
        }

        int AskFromStock(PlaceId place, GoodId good, int stock, float spread)
        {
            GoodId shelf = ShelfGood(good);
            int after = stock - 1;
            int ask = Mathf.RoundToInt(ShelfQuote(place, shelf, after) * (1f + spread));
            if (ask < 1)
                ask = 1;
            return ask;
        }

        int BuyPaid(PlaceId place, GoodId good, int percent)
        {
            return BuyPaidAt(place, good, percent, MerchantSpread());
        }

        int BuyPaidAt(PlaceId place, GoodId good, int percent, float spread)
        {
            GoodId shelf = ShelfGood(good);
            return BuyPaidFromStock(place, good, shelves[(int)place, (int)shelf].Stock, percent, spread);
        }

        int BuyPaidFromStock(PlaceId place, GoodId good, int stock, int percent, float spread)
        {
            int ask = AskFromStock(place, good, stock, spread);
            return ask + CutCoin(ask, percent);
        }

        // Coin for up to `units` one-at-a-time buys. The pending haggle prices the first unit only.
        public int QuoteBuyRun(GoodId good, int units, out int taken)
        {
            taken = 0;
            if (units < 1 || Traveling || good == GoodId.Rations)
                return 0;
            int left = StockOf(Dock, good);
            GoodId shelf = ShelfGood(good);
            int priceStock = StockOf(Dock, shelf);
            int coin = Coin;
            int space = CargoSpace();
            int weight = CargoWeight();
            int spaceOne = EconomyCatalog.Space(good);
            int weightOne = EconomyCatalog.Weight(good);
            bool deal = HaggleLive();
            int percent = TariffPercent(Dock);
            int total = 0;
            while (taken < units && left > 0)
            {
                float spread = deal ? DealSpread() : MerchantSpread();
                int price = BuyPaidFromStock(Dock, good, priceStock, percent, spread);
                if (coin < price)
                    break;
                if (space + spaceOne > CargoSpaceCap)
                    break;
                if (weight + weightOne > CargoWeightCap)
                    break;
                coin -= price;
                left--;
                if (shelf == good)
                    priceStock--;
                space += spaceOne;
                weight += weightOne;
                total += price;
                taken++;
                deal = false;
            }

            return total;
        }

        // Coin for up to `units` sales of this good, worst integrity first. The pending haggle prices the first unit only.
        public int QuoteSellRun(GoodId good, int units, out int taken)
        {
            taken = 0;
            if (units < 1 || Traveling || good == GoodId.Rations || !EconomyCatalog.Buys(Dock, good))
                return 0;
            int held = 0;
            for (int i = 0; i < stacks.Count; i++)
            {
                if (stacks[i].Good == good)
                    held++;
            }

            if (held < 1)
                return 0;
            var integrity = new float[held];
            int n = 0;
            for (int i = 0; i < stacks.Count; i++)
            {
                if (stacks[i].Good != good)
                    continue;
                integrity[n++] = stacks[i].Integrity;
            }

            var used = new bool[n];
            int stock = StockOf(Dock, ShelfGood(good));
            bool deal = HaggleLive();
            int percent = TariffPercent(Dock);
            int total = 0;
            int limit = units < n ? units : n;
            while (taken < limit)
            {
                int worst = -1;
                float worstIntegrity = 2f;
                for (int i = 0; i < n; i++)
                {
                    if (used[i] || integrity[i] >= worstIntegrity)
                        continue;
                    worstIntegrity = integrity[i];
                    worst = i;
                }

                if (worst < 0)
                    break;
                used[worst] = true;
                float spread = deal ? DealSpread() : MerchantSpread();
                total += NetFromStock(Dock, good, stock, integrity[worst], percent, spread);
                stock++;
                taken++;
                deal = false;
            }

            return total;
        }

        int Gross(PlaceId place, GoodId good, float integrity)
        {
            return GrossAt(place, good, integrity, MerchantSpread());
        }

        int GrossAt(PlaceId place, GoodId good, float integrity, float spread)
        {
            GoodId shelf = ShelfGood(good);
            return GrossFromStock(place, good, shelves[(int)place, (int)shelf].Stock, integrity, spread);
        }

        int GrossFromStock(PlaceId place, GoodId good, int stock, float integrity, float spread)
        {
            GoodId shelf = ShelfGood(good);
            int after = stock + 1;
            float factor = Mathf.Clamp01(integrity) * (1f - spread);
            return Mathf.Max(0, Mathf.RoundToInt(ShelfQuote(place, shelf, after) * factor));
        }

        int NetFromStock(PlaceId place, GoodId good, int stock, float integrity, int percent, float spread)
        {
            int gross = GrossFromStock(place, good, stock, integrity, spread);
            return Mathf.Max(0, gross - CutCoin(gross, percent));
        }

        int Net(PlaceId place, GoodId good, float integrity, int percent)
        {
            return NetAt(place, good, integrity, percent, MerchantSpread());
        }

        int NetAt(PlaceId place, GoodId good, float integrity, int percent, float spread)
        {
            int gross = GrossAt(place, good, integrity, spread);
            return Mathf.Max(0, gross - CutCoin(gross, percent));
        }

        void NoteVisitBuy(GoodId good)
        {
            HasPurchased = true;
            boughtHere[(int)ShelfGood(good)] += 1;
            UnlockLoreGood(good);
            if (EconomyCatalog.DecayTypeOf(good) != DecayKind.Hardy)
                GeshSawPerishableBuy = true;
        }

        public bool LoreGoodOpen(GoodId good)
        {
            int index = (int)good;
            return index >= 0 && index < loreGoods.Length && loreGoods[index];
        }

        public int TavernVisits(PlaceId place)
        {
            int index = (int)place;
            if (index < 0 || index >= tavernVisits.Length)
                return 0;
            return tavernVisits[index];
        }

        void UnlockLoreGood(GoodId good)
        {
            int index = (int)good;
            if (index < 0 || index >= loreGoods.Length || loreGoods[index])
                return;
            loreGoods[index] = true;
            NoteLoreAdded(false, index);
        }

        void ClearLore()
        {
            for (int i = 0; i < loreGoods.Length; i++)
                loreGoods[i] = false;
            for (int i = 0; i < tavernVisits.Length; i++)
                tavernVisits[i] = 0;
            loreAdded.Clear();
        }

        internal void EnableLoreNotices()
        {
            loreNoticesLive = true;
        }

        internal void ClearLoreAdded()
        {
            loreAdded.Clear();
        }

        internal bool TryTakeLoreAdded(out bool place, out int id)
        {
            if (loreAdded.Count == 0)
            {
                place = false;
                id = 0;
                return false;
            }

            LoreAddedNote note = loreAdded[0];
            loreAdded.RemoveAt(0);
            place = note.Place;
            id = note.Id;
            return true;
        }

        void NoteLoreAdded(bool place, int id)
        {
            if (!loreNoticesLive)
                return;
            loreAdded.Add(new LoreAddedNote { Place = place, Id = id });
        }

        bool TakeVisitBuy(GoodId good)
        {
            int index = (int)ShelfGood(good);
            if (boughtHere[index] <= 0)
                return false;
            boughtHere[index] -= 1;
            return true;
        }

        void ClearVisitBuys()
        {
            for (int i = 0; i < boughtHere.Length; i++)
                boughtHere[i] = 0;
        }

        public bool TavernEntrySeen
        {
            get { return tavernEntrySeen; }
        }

        public string TavernEntryTitle
        {
            get { return PlaceName(Dock) + " Tavern"; }
        }

        public string TavernEntryBody
        {
            get { return GameConfig.TavernEntry(Dock, WorldClock.TavernTime(Hour)); }
        }

        public void NoteTavernEntry()
        {
            GeshSawTavern = true;
            if (tavernEntrySeen)
                return;
            tavernEntrySeen = true;
            int index = (int)Dock;
            if (index >= 0 && index < tavernVisits.Length)
            {
                int before = GameConfig.LoreTier(tavernVisits[index]);
                tavernVisits[index] += 1;
                int after = GameConfig.LoreTier(tavernVisits[index]);
                if (after > before)
                    NoteLoreAdded(true, index);
            }

            Touch();
        }

        public void ShotForgetTavernEntry()
        {
            tavernEntrySeen = false;
        }

        void ClearTavernEntry()
        {
            tavernEntrySeen = false;
        }

        static int CutCoin(int price, int percent)
        {
            if (price <= 0 || percent <= 0)
                return 0;
            return (price * percent + 50) / 100;
        }

        void ResampleWeather()
        {
            WeatherKind again = WeatherAlongRoad();
            if (TravelScale.Severity(again) > TravelScale.Severity(LegWeather))
            {
                LegWeather = again;
                LegScale = TravelScale.TimeScale(again);
            }
        }

        WeatherKind WeatherOn(PlaceId from, PlaceId to)
        {
            WeatherKind worst = WeatherKind.Clear;
            IReadOnlyList<Vector2> samples = RoadGraph.Samples(from, to);
            for (int i = 0; i < samples.Count; i++)
            {
                WeatherKind kind = WeatherAt(samples[i]);
                if (TravelScale.Severity(kind) > TravelScale.Severity(worst))
                    worst = kind;
            }

            return worst;
        }

        void MoveWeather(float hours)
        {
            for (int i = 0; i < masses.Count; i++)
            {
                WeatherMass mass = masses[i];
                Vector2 next = mass.Center + mass.Velocity * hours;
                next.x = Mathf.Repeat(next.x, 1f);
                next.y = Mathf.Repeat(next.y, 1f);
                mass.Center = next;
            }
        }

        void OpenShelves()
        {
            for (int place = 0; place < WorldIds.PlaceCount; place++)
            {
                var id = (PlaceId)place;
                patron[place] = EconomyCatalog.IsCity(id) ? EconomyCatalog.CityHouse(id) : (HouseId?)null;
                for (int house = 0; house < WorldIds.HouseCount; house++)
                    influence[place, house] = 0f;
                for (int good = 0; good < WorldIds.GoodCount; good++)
                {
                    var item = (GoodId)good;
                    eatAcc[place, good] = 0f;
                    makeAcc[place, good] = 0f;
                    shelves[place, good] = new Shelf
                    {
                        Stock = EconomyCatalog.StartingStock(id, item),
                        Cap = EconomyCatalog.Cap(id, item),
                        BasePrice = EconomyCatalog.BasePrice(item)
                    };
                }
            }
        }

        void BindStreams(int seed)
        {
            if (seed == 0)
                seed = RunRandom.FreshSeed();
            runSeed = seed;
            encounterRandom = RunRandom.ForStream(seed, 0xE5C04111UL);
            rescueRandom = RunRandom.ForStream(seed, 0x5E5C0E01UL);
            npcRandom = RunRandom.ForStream(seed, 0x4E5C0DE5UL);
            weatherRandom = RunRandom.ForStream(seed, 0x57EA7E12UL);
            BindMountStream(seed);
            lineRandom = null;
        }

        void ResetCaravan()
        {
            EconomyCatalog.EnsureLoaded();
            stacks.Clear();
            OpenShelves();

            kharunPoints = 0f;
            agentCap = 0;
            ClearTownQuotes();
            RankUpNotice = null;
            for (int i = 0; i < kharunFlipSeen.Length; i++)
                kharunFlipSeen[i] = false;
            ClearVisitBuys();
            ClearLore();
            ClearTavernEntry();

            ApplyDefaultCaravan();
            Coin = TravelScale.StartingCoin;
            WaterLitres = KitWaterCapacity;
            RationKg = KitRationCapacity;
            ClearSupplyFlags();
            lastRescueText = null;
            rescueCount = 0;
            Day = 1;
            Hour = EconomyRates.MorningHour;
            TravelHours = TravelScale.WindowHours;
            Dock = PlaceId.Kharun;
            Traveling = false;
            TravelDistance = 0f;
            travelFrom = PlaceId.Kharun;
            travelTo = PlaceId.Draven;
            edgeLength = RoadGraph.Length(PlaceId.Kharun, PlaceId.Draven);
            Pace = 1;
            HoldTravel = false;
            ChosenPace = RoadPace.Steady;
            CampPending = false;
            Spent = false;
            AwaitingPace = false;
            EncounterPending = false;
            EncounterResolved = false;
            EncounterResult = null;
            EncounterId = null;
            EncounterHour = -1f;
            encounterArmed = false;
            runFlags.Clear();
            friendOfBandits = false;
            LegTravelHours = 0f;
            StretchChecks = 0;
            int seed = pinnedSeed;
            pinnedSeed = 0;
            if (seed == 0)
                seed = RunRandom.FreshSeed();
            BindStreams(seed);
            kitFactor = 1f;
            LegWeather = WeatherKind.Clear;
            LegScale = 1f;
            House = null;
            SeedWeather();
            SpawnNpcs();
            ClearMapProgress();
            ClearDeadEvents();
            ResetActions();
            ClearSpokenMemory();
            EnsureMountStock();
            tavernStockWeek = -1;
            EnsureTavernStock();
        }

        void SitAtKharun()
        {
            House = HouseId.Kharun;
            Dock = PlaceId.Kharun;
            Traveling = false;
            HoldTravel = false;
            CampPending = false;
            AwaitingPace = false;
            TravelDistance = 0f;
            travelFrom = Dock;
            Pace = 1;
        }

        void Touch()
        {
            Revision += 1;
        }

        void SeedWeather()
        {
            GameConfig.EnsureLoaded();
            if (weatherRandom == null)
                weatherRandom = RunRandom.ForStream(runSeed == 0 ? 1 : runSeed, 0x57EA7E12UL);
            masses.Clear();
            WeatherFile weather = GameConfig.Weather;
            bool stormNear = weatherRandom.NextDouble() < weather.sandstormNearStartChance;
            bool heatNear = weatherRandom.NextDouble() < weather.mildNearStartChance;
            bool windNear = weatherRandom.NextDouble() < weather.mildNearStartChance;
            PlaceSeededMass(WeatherKind.Sandstorm, 0.16f, 0.00447f, stormNear, weather.sandstormNearHours, true);
            PlaceSeededMass(WeatherKind.Heat, 0.18f, 0.00632f, heatNear, weather.mildNearHours, false);
            PlaceSeededMass(WeatherKind.Wind, 0.14f, 0.005f, windNear, weather.mildNearHours, false);
        }

        void SeedFixedWeather()
        {
            masses.Clear();
            masses.Add(new WeatherMass
            {
                Kind = WeatherKind.Sandstorm,
                Center = new Vector2(0.82f, 0.72f),
                Radius = 0.16f,
                Velocity = new Vector2(-0.004f, 0.002f)
            });
            masses.Add(new WeatherMass
            {
                Kind = WeatherKind.Heat,
                Center = new Vector2(0.16f, 0.88f),
                Radius = 0.18f,
                Velocity = new Vector2(0.006f, -0.002f)
            });
            masses.Add(new WeatherMass
            {
                Kind = WeatherKind.Wind,
                Center = new Vector2(0.72f, 0.08f),
                Radius = 0.14f,
                Velocity = new Vector2(-0.004f, 0.003f)
            });
        }

        void PlaceSeededMass(WeatherKind kind, float radius, float speed, bool near, float hours, bool sandstormStart)
        {
            const int retries = 48;
            WeatherMass mass = new WeatherMass
            {
                Kind = kind,
                Radius = radius,
                Velocity = DriftVelocity(speed)
            };
            masses.Add(mass);
            for (int attempt = 0; attempt < retries; attempt++)
            {
                mass.Center = new Vector2((float)weatherRandom.NextDouble(), (float)weatherRandom.NextDouble());
                mass.Velocity = DriftVelocity(speed);
                if (MassSeparated(mass) && MassMeetsReach(mass, near, hours, sandstormStart))
                    return;
            }

            PlaceFallbackMass(mass, near, hours, sandstormStart);
        }

        Vector2 DriftVelocity(float speed)
        {
            float angle = (float)(weatherRandom.NextDouble() * Mathf.PI * 2.0);
            return new Vector2(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed);
        }

        bool MassSeparated(WeatherMass mass)
        {
            float gap = GameConfig.Weather.massMinSeparation;
            for (int i = 0; i < masses.Count; i++)
            {
                WeatherMass other = masses[i];
                if (other == mass)
                    continue;
                if (RoadPath.MapDistance(mass.Center, other.Center) < gap)
                    return false;
            }

            return true;
        }

        bool MassMeetsReach(WeatherMass mass, bool near, float hours, bool sandstormStart)
        {
            bool hit = sandstormStart
                ? MassHitsKharunStart(mass, hours)
                : MassHitsNearRoads(mass, hours);
            return near ? hit : !hit;
        }

        bool MassHitsKharunStart(WeatherMass mass, float hours)
        {
            Vector2[] saved = SaveMassCenters();
            int steps = Mathf.Max(1, Mathf.CeilToInt(hours));
            bool hit = false;
            for (int step = 0; step <= steps && !hit; step++)
            {
                if (RoadPath.MapDistance(RoadGraph.DockPoint(PlaceId.Kharun), mass.Center) <= mass.Radius)
                    hit = true;
                IReadOnlyList<PlaceId> roads = RoadGraph.Neighbors(PlaceId.Kharun);
                for (int i = 0; i < roads.Count && !hit; i++)
                {
                    if (RoadHitsMass(PlaceId.Kharun, roads[i], mass))
                        hit = true;
                }

                if (step < steps)
                    MoveWeather(1f);
            }

            RestoreMassCenters(saved);
            return hit;
        }

        bool MassHitsNearRoads(WeatherMass mass, float hours)
        {
            Vector2[] saved = SaveMassCenters();
            int steps = Mathf.Max(1, Mathf.CeilToInt(hours));
            bool hit = false;
            var from = new List<PlaceId>();
            var to = new List<PlaceId>();
            RoadGraph.CopyRoads(from, to);
            for (int step = 0; step <= steps && !hit; step++)
            {
                for (int i = 0; i < from.Count && !hit; i++)
                {
                    int hopsA = RoadGraph.Hops(PlaceId.Kharun, from[i]);
                    int hopsB = RoadGraph.Hops(PlaceId.Kharun, to[i]);
                    if (hopsA > 2 && hopsB > 2)
                        continue;
                    if (RoadHitsMass(from[i], to[i], mass))
                        hit = true;
                }

                if (step < steps)
                    MoveWeather(1f);
            }

            RestoreMassCenters(saved);
            return hit;
        }

        bool RoadHitsMass(PlaceId from, PlaceId to, WeatherMass mass)
        {
            IReadOnlyList<Vector2> samples = RoadGraph.Samples(from, to);
            for (int i = 0; i < samples.Count; i++)
            {
                if (RoadPath.MapDistance(samples[i], mass.Center) <= mass.Radius)
                    return true;
            }

            return false;
        }

        void PlaceFallbackMass(WeatherMass mass, bool near, float hours, bool sandstormStart)
        {
            Vector2[] spots = near
                ? (sandstormStart ? KharunRoadSpots() : NearRoadSpots())
                : FarMapSpots();
            for (int i = 0; i < spots.Length; i++)
            {
                mass.Center = spots[i];
                if (MassSeparated(mass) && MassMeetsReach(mass, near, hours, sandstormStart))
                    return;
            }

            for (int i = 0; i < spots.Length; i++)
            {
                mass.Center = spots[i];
                if (MassSeparated(mass))
                    return;
            }

            mass.Center = spots[0];
        }

        Vector2[] KharunRoadSpots()
        {
            IReadOnlyList<PlaceId> roads = RoadGraph.Neighbors(PlaceId.Kharun);
            var spots = new Vector2[roads.Count + 1];
            spots[0] = RoadGraph.DockPoint(PlaceId.Kharun);
            for (int i = 0; i < roads.Count; i++)
            {
                IReadOnlyList<Vector2> samples = RoadGraph.Samples(PlaceId.Kharun, roads[i]);
                spots[i + 1] = samples[samples.Count / 2];
            }

            return spots;
        }

        Vector2[] NearRoadSpots()
        {
            var spots = new List<Vector2>();
            var from = new List<PlaceId>();
            var to = new List<PlaceId>();
            RoadGraph.CopyRoads(from, to);
            for (int i = 0; i < from.Count; i++)
            {
                int hopsA = RoadGraph.Hops(PlaceId.Kharun, from[i]);
                int hopsB = RoadGraph.Hops(PlaceId.Kharun, to[i]);
                if (hopsA > 2 && hopsB > 2)
                    continue;
                IReadOnlyList<Vector2> samples = RoadGraph.Samples(from[i], to[i]);
                if (samples.Count == 0)
                    continue;
                spots.Add(samples[samples.Count / 2]);
            }

            if (spots.Count == 0)
                spots.Add(RoadGraph.DockPoint(PlaceId.Kharun));
            return spots.ToArray();
        }

        static Vector2[] FarMapSpots()
        {
            return new[]
            {
                new Vector2(0.08f, 0.08f),
                new Vector2(0.92f, 0.08f),
                new Vector2(0.08f, 0.92f),
                new Vector2(0.92f, 0.92f),
                new Vector2(0.50f, 0.08f),
                new Vector2(0.50f, 0.92f),
                new Vector2(0.08f, 0.50f),
                new Vector2(0.92f, 0.50f)
            };
        }

        Vector2[] SaveMassCenters()
        {
            var saved = new Vector2[masses.Count];
            for (int i = 0; i < masses.Count; i++)
                saved[i] = masses[i].Center;
            return saved;
        }

        void RestoreMassCenters(Vector2[] saved)
        {
            int count = saved.Length < masses.Count ? saved.Length : masses.Count;
            for (int i = 0; i < count; i++)
                masses[i].Center = saved[i];
        }

        static string Describe(WeatherKind kind, string lead, string longer)
        {
            switch (kind)
            {
                case WeatherKind.Heat:
                    return lead + "heat. " + longer;
                case WeatherKind.Wind:
                    return lead + "wind. " + longer;
                case WeatherKind.Sandstorm:
                    return lead + "sandstorm. " + longer;
                default:
                    return lead + "clear.";
            }
        }

#if UNITY_EDITOR
        internal const int EditorShotSeed = 4817;

        internal void ShotPinRun()
        {
            OpenShelves();
            BindStreams(EditorShotSeed);
            SpawnNpcs();
            SeedFixedWeather();
        }

        PlaceId[] shotNpcDock;
        PlaceId[] shotNpcFrom;
        PlaceId[] shotNpcTo;
        float[] shotNpcDistance;
        bool[] shotNpcTraveling;
        bool shotNpcsMoved;

        internal void ShotShowNpcTokens()
        {
            if (npcs.Count < 3)
                return;
            if (!shotNpcsMoved)
            {
                shotNpcDock = new PlaceId[3];
                shotNpcFrom = new PlaceId[3];
                shotNpcTo = new PlaceId[3];
                shotNpcDistance = new float[3];
                shotNpcTraveling = new bool[3];
                for (int i = 0; i < 3; i++)
                {
                    shotNpcDock[i] = npcs[i].Dock;
                    shotNpcFrom[i] = npcs[i].From;
                    shotNpcTo[i] = npcs[i].To;
                    shotNpcDistance[i] = npcs[i].Distance;
                    shotNpcTraveling[i] = npcs[i].Traveling;
                }

                shotNpcsMoved = true;
            }

            float length = RoadGraph.Length(PlaceId.Kharun, PlaceId.Draven);
            for (int i = 0; i < 3; i++)
            {
                NpcCaravan npc = npcs[i];
                npc.Traveling = true;
                npc.From = PlaceId.Kharun;
                npc.To = PlaceId.Draven;
                npc.Distance = length * (0.22f + 0.22f * i);
                npc.EdgeLength = length;
            }
        }

        internal void ShotClearNpcTokens()
        {
            if (!shotNpcsMoved || shotNpcDock == null || npcs.Count < 3)
                return;
            for (int i = 0; i < 3; i++)
            {
                NpcCaravan npc = npcs[i];
                npc.Dock = shotNpcDock[i];
                npc.From = shotNpcFrom[i];
                npc.To = shotNpcTo[i];
                npc.Distance = shotNpcDistance[i];
                npc.Traveling = shotNpcTraveling[i];
                npc.EdgeLength = npc.Traveling ? RoadGraph.Length(npc.From, npc.To) : 0f;
            }

            shotNpcsMoved = false;
        }

        public void ShotSeed()
        {
            bool live = loreNoticesLive;
            loreNoticesLive = false;
            int bought = 0;
            for (int i = 0; i < WorldIds.GoodCount; i++)
            {
                GoodId good = (GoodId)i;
                if (good == GoodId.Rations)
                    continue;
                if (StockOf(Dock, good) > 0)
                    NoteShownBuy(good);
                if (bought < 4 && TryBuy(good))
                    bought++;
            }

            for (int i = 0; i < CargoCount; i++)
                NoteShownSale(i);
            ShotDressStore();
            loreNoticesLive = live;
            loreAdded.Clear();
        }

        bool storeDressed;

        internal bool ShotStoreDressed
        {
            get { return storeDressed; }
        }

        internal void ShotHoldStore()
        {
            if (!storeDressed)
                return;
            RememberStable("duzhu_3");
            SetCaravan(2, 0);
            if (WaterLitres < KitWaterCapacity)
                WaterLitres = KitWaterCapacity;
            if (RationKg < KitRationCapacity)
                RationKg = KitRationCapacity;
            Coin = TravelScale.StartingCoin + 400;
            actionPoints = 2;
            RestoreStorePacks();
            RememberTown(PlaceId.Zamath);
            RememberTown(PlaceId.Thalor);
            RememberTown(PlaceId.Veythar);
            RememberTown(PlaceId.Westmark);
            StampQuote(PlaceId.Zamath, Day - 1);
            StampQuote(PlaceId.Thalor, Day - 3);
            StampQuote(PlaceId.Veythar, Day - 6);
            ShotPlantStoreRumours();
            // Store capture, editor-only. The review screenshots leave this flag off.
            if (storeCapture)
                ShotApplyStoreCapture();
        }

        bool storeCapture;

        // Store capture, editor-only. Rank, lore, the map piece, and the fifth pack sit on top of ShotSeed.
        internal void ShotArmStoreCapture()
        {
            storeCapture = true;
            if (!storeDressed)
            {
                ShotPinRun();
                ShotSeed();
            }

            ShotApplyStoreCapture();
        }

        // Store capture, editor-only. Draven pays above the stored basis so the sell still is a profit.
        internal int ShotStoreSellReady()
        {
            ShotDockAt(PlaceId.Draven);
            int pick = -1;
            for (int i = 0; i < CargoCount; i++)
            {
                if (!Sells(PlaceId.Draven, stacks[i].Good))
                    continue;
                int worth = SellValueAt(i);
                if (worth <= 8)
                    continue;
                CargoUnit unit = stacks[i];
                unit.Basis = worth - 8;
                stacks[i] = unit;
                if (pick < 0)
                    pick = i;
            }

            RememberStorePacks();
            Touch();
            if (Dock != PlaceId.Draven || pick < 0 || SellValueAt(pick) <= stacks[pick].Basis)
                return -1;
            return pick;
        }

        void ShotApplyStoreCapture()
        {
            RememberStable("duzhu_3");
            SetCaravan(2, 0);
            if (WaterLitres < KitWaterCapacity)
                WaterLitres = KitWaterCapacity;
            if (RationKg < KitRationCapacity)
                RationKg = KitRationCapacity;
            if (Coin < TravelScale.StartingCoin + 400)
                Coin = TravelScale.StartingCoin + 400;
            if (actionPoints < 2)
                actionPoints = 2;
            SetKharunPoints(3f * EconomyRates.StandingPointsPerRank);
            ShotDressLore();
            ShotPlantLogNotes();
            ShotPlantStoreRumours();
            if (!MapPieceOwned(1))
                ShotOwnPieces(1, true);
            EnsureStorePacks();
        }

        void EnsureStorePacks()
        {
            int guard = 0;
            while (CargoCount < 5 && guard++ < WorldIds.GoodCount)
            {
                if (!AddStorePack())
                    break;
            }

            RememberStorePacks();
        }

        bool AddStorePack()
        {
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < WorldIds.GoodCount; i++)
                {
                    GoodId good = (GoodId)i;
                    if (good == GoodId.Rations || good == GoodId.Water || good == GoodId.SeaWater)
                        continue;
                    if (CargoOf(good) > 0)
                        continue;
                    if (pass == 0)
                    {
                        if (TryBuy(good))
                            return true;
                        continue;
                    }

                    GiveCargo(good, 1f);
                    return true;
                }
            }

            return false;
        }

        void ShotDressStore()
        {
            storeDressed = true;
            RememberStable("duzhu_3");
            SetCaravan(2, 0);
            WaterLitres = KitWaterCapacity;
            RationKg = KitRationCapacity;
            Coin = TravelScale.StartingCoin + 400;
            actionPoints = 2;
            RememberTown(PlaceId.Zamath);
            RememberTown(PlaceId.Thalor);
            RememberTown(PlaceId.Veythar);
            RememberTown(PlaceId.Westmark);
            StampQuote(PlaceId.Zamath, Day - 1);
            StampQuote(PlaceId.Thalor, Day - 3);
            StampQuote(PlaceId.Veythar, Day - 6);
            PlantShotRumour(PlaceId.Zamath, GoodId.ShimmersteelJars);
            PlantShotRumour(PlaceId.Thalor, GoodId.GiantDuzhuHide);
            RememberStorePacks();
        }

        struct ShotPack
        {
            public GoodId Good;
            public float Integrity;
            public int DecayedOnDay;
            public int Basis;
        }

        readonly List<ShotPack> storePacks = new List<ShotPack>();

        void RememberStorePacks()
        {
            storePacks.Clear();
            for (int i = 0; i < stacks.Count; i++)
            {
                CargoUnit unit = stacks[i];
                storePacks.Add(new ShotPack
                {
                    Good = unit.Good,
                    Integrity = unit.Integrity,
                    DecayedOnDay = unit.DecayedOnDay,
                    Basis = unit.Basis
                });
            }
        }

        void RestoreStorePacks()
        {
            if (storePacks.Count == 0)
                return;
            stacks.Clear();
            for (int i = 0; i < storePacks.Count; i++)
            {
                ShotPack pack = storePacks[i];
                stacks.Add(new CargoUnit
                {
                    Good = pack.Good,
                    Integrity = pack.Integrity,
                    DecayedOnDay = pack.DecayedOnDay,
                    Basis = pack.Basis
                });
            }

            Touch();
        }

        void StampQuote(PlaceId place, int day)
        {
            int index = (int)place;
            if (index < 0 || index >= townQuotes.Length || !townQuotes[index].Known)
                return;
            townQuotes[index].Day = day;
        }

        public void ShotDockAt(PlaceId place)
        {
            ClearVisitBuys();
            ClearMapTravel();
            Dock = place;
            Traveling = false;
            HoldTravel = false;
            CampPending = false;
            AwaitingPace = false;
            EncounterPending = false;
            EncounterResolved = false;
            EncounterResult = null;
            EncounterId = null;
            encounterArmed = false;
            Pace = 1;
            TravelDistance = 0f;
            Touch();
        }

        public bool ShotDepartPaused(PlaceId destination)
        {
            if (!DepartTo(destination))
                return false;
            Pace = 0;
            HoldTravel = false;
            Touch();
            return Traveling && TravelDistance <= 0.000001f;
        }

        public void ShotEncounter(string id)
        {
            OpenEncounter(id);
        }

        internal void ShotSetActionPoints(int value)
        {
            if (value < 0)
                value = 0;
            int max = ActionMax();
            if (value > max)
                value = max;
            actionPoints = value;
            Touch();
        }

        internal void ShotHireGuardTravelling()
        {
            SetHired(2, true);
            SetParked(2, false, Dock);
            SyncHiredCount();
            Touch();
        }

        public void ShotCamp()
        {
            EncounterPending = false;
            EncounterResolved = false;
            EncounterResult = null;
            EncounterId = null;
            encounterArmed = false;
            if (!Traveling)
                ShotDepartPaused(PlaceId.Draven);
            MakeCamp();
        }

        public void ShotResumePace()
        {
            if (!AwaitingPace)
                ShotCamp();
            ChooseRoadPace(RoadPace.Steady);
            SetPaused(true);
        }

        internal bool ShotPlaceWeather(WeatherKind kind, Vector2 center, float radius)
        {
            for (int i = 0; i < masses.Count; i++)
            {
                WeatherMass mass = masses[i];
                if (mass.Kind != kind)
                    continue;
                mass.Center = center;
                mass.Radius = radius;
                Touch();
                return true;
            }

            return false;
        }

        internal void ShotResetWeather()
        {
            SeedFixedWeather();
            Touch();
        }

        internal void ShotDressLore()
        {
            bool live = loreNoticesLive;
            loreNoticesLive = false;
            UnlockLoreGood(GoodId.ShimmersteelJars);
            UnlockLoreGood(GoodId.FingerFungus);
            UnlockLoreGood(GoodId.Water);
            UnlockLoreGood(GoodId.LurkthornFlesh);
            UnlockLoreGood(GoodId.ScrubcastResin);
            UnlockLoreGood(GoodId.LivingLumber);
            UnlockLoreGood(GoodId.FireSalt);
            tavernVisits[(int)PlaceId.Kharun] = 3;
            tavernVisits[(int)PlaceId.Draven] = 1;
            loreNoticesLive = live;
            loreAdded.Clear();
            Touch();
        }
#endif
    }
}
