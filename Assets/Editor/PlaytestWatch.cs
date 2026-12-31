using System;
using System.Collections.Generic;
using System.Reflection;
using Caravans.Play;

// Observes one playtest run: trades, lean-kit dry-outs, and rival shelf work.
public sealed class PlaytestWatch
{
    static readonly MethodInfo NpcDockMethod = typeof(CaravanSession).GetMethod(
        "NpcDock", BindingFlags.Instance | BindingFlags.NonPublic);

    readonly int[,] openStock = new int[WorldIds.PlaceCount, WorldIds.GoodCount];
    readonly int[,] lastStock = new int[WorldIds.PlaceCount, WorldIds.GoodCount];
    readonly int[,] rivalDelivered = new int[WorldIds.PlaceCount, WorldIds.GoodCount];
    readonly int[,] playerSold = new int[WorldIds.PlaceCount, WorldIds.GoodCount];
    readonly int[] npcCargo = new int[16 * WorldIds.GoodCount];
    readonly bool[] npcTraveling = new bool[16];
    readonly PlaceId[] npcPlace = new PlaceId[16];
    readonly List<ShelfWait> waits = new List<ShelfWait>();
    readonly List<int> buyoutDays = new List<int>();
    readonly List<int> floodDays = new List<int>();
    readonly List<int> neighborGaps = new List<int>();
    readonly Dictionary<string, int> rivalGoods = new Dictionary<string, int>();
    readonly Dictionary<string, int> playerGoods = new Dictionary<string, int>();
    readonly List<int> loadDistinct = new List<int>();
    readonly List<int> loadSlots = new List<int>();
    readonly List<int> loadWeights = new List<int>();
    readonly List<float> lastIntegrity = new List<float>();
    readonly List<int> lastSell = new List<int>();
    int lastCargo;
    int decayCoinLost;
    readonly List<int>[] waterSells = NewTownLists();
    int seaWaterBought;
    int seaWaterSold;
    readonly List<RivalBuy> rivalBuys = new List<RivalBuy>();
    readonly List<float> priceRises = new List<float>();
    readonly List<int> tradeProfits = new List<int>();
    readonly List<OpenBuy> openBuys = new List<OpenBuy>();
    int boughtUnits;
    int soldUnits;
    int soldAtLoss;
    int rivalUnits;
    int shockedSaleCoin;
    int rivalSweeps;
    int[] workshopMade = new int[0];
    int[] workshopTrickle = new int[0];
    int[] workshopPlayer = new int[0];
    readonly Dictionary<string, int> shockFires = new Dictionary<string, int>();
    int competeHits;
    int competeChances;
    int lastDay = -1;
    int daysSeen;
    bool started;
    bool leanFullDepart;
    string leanLeg;
    int leanDepartDay;

    struct ShelfWait
    {
        public PlaceId Place;
        public GoodId Good;
        public int Target;
        public int StartDay;
        public bool Flood;
        public int Refill;
        public int Rival;
        public int Player;
    }

    struct RivalBuy
    {
        public int Day;
        public PlaceId Place;
        public GoodId Good;
    }

    struct OpenBuy
    {
        public GoodId Good;
        public int Cost;
        public PlaceId Town;
    }

    public int BoughtUnits { get { return boughtUnits; } }
    public int SoldUnits { get { return soldUnits; } }
    public int SoldAtLoss { get { return soldAtLoss; } }
    public int RivalUnits { get { return rivalUnits; } }
    public int CompeteHits { get { return competeHits; } }
    public int CompeteChances { get { return competeChances; } }
    public int DaysSeen { get { return daysSeen; } }
    public int BuyoutNever { get; private set; }
    public int FloodNever { get; private set; }
    public int BuyoutRefill { get; private set; }
    public int BuyoutRival { get; private set; }
    public int BuyoutPlayer { get; private set; }
    public IList<int> BuyoutDays { get { return buyoutDays; } }
    public IList<int> FloodDays { get { return floodDays; } }
    public IList<int> NeighborGaps { get { return neighborGaps; } }
    public IList<float> PriceRises { get { return priceRises; } }
    public IList<int> TradeProfits { get { return tradeProfits; } }
    public Dictionary<string, int> RivalGoods { get { return rivalGoods; } }
    public Dictionary<string, int> PlayerGoods { get { return playerGoods; } }
    public IList<int> LoadDistinct { get { return loadDistinct; } }
    public IList<int> LoadSlots { get { return loadSlots; } }
    public IList<int> LoadWeights { get { return loadWeights; } }
    public int DecayCoinLost { get { return decayCoinLost; } }
    public int SeaWaterBought { get { return seaWaterBought; } }
    public int SeaWaterSold { get { return seaWaterSold; } }
    public int ShockedSaleCoin { get { return shockedSaleCoin; } }
    public int RivalSweeps { get { return rivalSweeps; } }
    public int[] WorkshopMade { get { return workshopMade; } }
    public int[] WorkshopTrickle { get { return workshopTrickle; } }
    public int[] WorkshopPlayer { get { return workshopPlayer; } }
    public Dictionary<string, int> ShockFires { get { return shockFires; } }
    public List<int>[] WaterSells { get { return waterSells; } }
    public readonly List<string> FullLeanDry = new List<string>();
    public int ShortDeparts { get; private set; }

    public void Begin(CaravanSession session)
    {
        started = true;
        lastDay = session.Day;
        daysSeen = 1;
        SnapshotShelves(session, true);
        SnapshotNpcs(session);
        SampleGaps(session);
    }

    public void Observe(CaravanSession session)
    {
        if (!started)
            Begin(session);
        NoteNpcTrades(session);
        NoteShelfMoves(session);
        if (session.Day != lastDay)
        {
            daysSeen += Math.Max(1, session.Day - lastDay);
            lastDay = session.Day;
            SampleGaps(session);
            CheckWaits(session);
        }

        if (leanFullDepart && session.Traveling
            && session.WaterLitres <= 0.0001f && session.CargoOf(GoodId.Water) == 0)
            NoteLeanDry(session, "water");
        if (leanFullDepart && session.Traveling
            && session.RationKg <= 0.0001f && session.CargoOf(GoodId.Rations) == 0)
            NoteLeanDry(session, "food");
        if (session.Traveling)
            NoteDecay(session);
        if (!session.Traveling)
        {
            leanFullDepart = false;
            NoteWaterSell(session);
            lastCargo = -1;
        }
    }

    public void NoteDepart(CaravanSession session, PlaceId dest)
    {
        bool lean = string.IsNullOrEmpty(session.StableId) || session.StableId == "thrask_1";
        bool full = session.WaterLitres >= session.KitWaterCapacity - 0.05f
            && session.RationKg >= session.KitRationCapacity - 0.05f;
        leanFullDepart = lean && full;
        leanLeg = CaravanSession.PlaceName(session.Dock) + "-" + CaravanSession.PlaceName(dest);
        leanDepartDay = session.Day;
        loadDistinct.Add(DistinctCargo(session));
        loadSlots.Add(session.CargoSpace());
        loadWeights.Add(session.CargoWeight());
        SupplyForecast forecast = session.ForecastRoad(dest, RoadPace.Steady);
        float heldWater = session.WaterLitres + session.CargoOf(GoodId.Water) * EconomyRates.WaterLitresPerUnit;
        float heldFood = session.RationKg + session.CargoOf(GoodId.Rations) * EconomyRates.RationsKgPerUnit;
        if (heldWater + 0.05f < forecast.WaterNeed || heldFood + 0.05f < forecast.RationNeed)
            ShortDeparts++;
        SnapshotCargo(session);
    }

    void NoteDecay(CaravanSession session)
    {
        if (session.CargoCount != lastCargo || lastIntegrity.Count != session.CargoCount)
        {
            SnapshotCargo(session);
            return;
        }

        for (int i = 0; i < session.CargoCount; i++)
        {
            float now = session.CargoIntegrityAt(i);
            float was = lastIntegrity[i];
            if (now + 0.0001f < was)
            {
                int full = lastSell[i];
                if (was > 0.001f)
                    full = (int)Math.Round(lastSell[i] / was);
                int lost = (int)Math.Round((was - now) * full);
                if (lost > 0)
                    decayCoinLost += lost;
            }

            lastIntegrity[i] = now;
            lastSell[i] = session.SellValueAt(i);
        }
    }

    void SnapshotCargo(CaravanSession session)
    {
        lastCargo = session.CargoCount;
        lastIntegrity.Clear();
        lastSell.Clear();
        for (int i = 0; i < session.CargoCount; i++)
        {
            lastIntegrity.Add(session.CargoIntegrityAt(i));
            lastSell.Add(session.SellValueAt(i));
        }
    }

    public void NotePlayerBuy(CaravanSession session, GoodId good, int cost, int stockBefore)
    {
        boughtUnits++;
        string boughtName = CaravanSession.GoodName(good);
        int boughtHave;
        playerGoods.TryGetValue(boughtName, out boughtHave);
        playerGoods[boughtName] = boughtHave + 1;
        if (good == GoodId.SeaWater)
            seaWaterBought++;
        openBuys.Add(new OpenBuy { Good = good, Cost = cost, Town = session.Dock });
        int stockAfter = session.StockOf(session.Dock, good);
        if (stockAfter < stockBefore)
            StartWait(session.Dock, good, stockBefore, session.Day, false);
        int next = session.StockOf(session.Dock, good) > 0 ? session.BuyCost(session.Dock, good) : -1;
        if (next > 0)
            priceRises.Add(next - cost);
        NoteCompetition(session, good);
    }

    public void NotePlayerSell(CaravanSession session, GoodId good, int proceeds, int stockBefore)
    {
        soldUnits++;
        if (good == GoodId.SeaWater)
            seaWaterSold++;
        int basis = TakeBuy(good);
        if (basis >= 0)
        {
            tradeProfits.Add(proceeds - basis);
            if (proceeds < basis)
                soldAtLoss++;
        }

        if (session.ActiveShockTouches(session.Dock, good))
            shockedSaleCoin += proceeds;
        int stockAfter = session.StockOf(session.Dock, good);
        if (stockAfter > stockBefore)
            StartWait(session.Dock, good, stockBefore, session.Day, true);
        int sold = stockAfter - stockBefore;
        if (sold > 0)
            playerSold[(int)session.Dock, (int)good] += sold;
    }

    public void Finish(CaravanSession session)
    {
        Observe(session);
        CheckWaits(session);
        for (int i = 0; i < waits.Count; i++)
        {
            if (waits[i].Flood)
                FloodNever++;
            else
                BuyoutNever++;
        }

        waits.Clear();
        rivalSweeps = session.RivalSweeps;
        int shops = session.WorkshopCount;
        workshopMade = new int[shops];
        workshopTrickle = new int[shops];
        workshopPlayer = new int[shops];
        for (int i = 0; i < shops; i++)
        {
            workshopMade[i] = session.WorkshopMade(i);
            workshopTrickle[i] = session.WorkshopTrickleUsed(i);
            workshopPlayer[i] = session.WorkshopPlayerSold(i);
        }

        shockFires.Clear();
        string[] ids = session.ShockFireIds();
        for (int i = 0; i < ids.Length; i++)
            shockFires[ids[i]] = session.ShockFireCount(ids[i]);
    }

    void NoteLeanDry(CaravanSession session, string kind)
    {
        string line = kind + " on " + leanLeg + " / " + session.LegWeather + " day " + leanDepartDay;
        if (!FullLeanDry.Contains(line))
            FullLeanDry.Add(line);
    }

    int TakeBuy(GoodId good)
    {
        for (int i = 0; i < openBuys.Count; i++)
        {
            if (openBuys[i].Good != good)
                continue;
            int cost = openBuys[i].Cost;
            openBuys.RemoveAt(i);
            return cost;
        }

        return -1;
    }

    void StartWait(PlaceId place, GoodId good, int target, int day, bool flood)
    {
        waits.Add(new ShelfWait
        {
            Place = place,
            Good = good,
            Target = target,
            StartDay = day,
            Flood = flood
        });
    }

    void CheckWaits(CaravanSession session)
    {
        for (int i = waits.Count - 1; i >= 0; i--)
        {
            ShelfWait wait = waits[i];
            int stock = session.StockOf(wait.Place, wait.Good);
            bool done = wait.Flood ? stock <= wait.Target : stock >= wait.Target;
            if (!done)
                continue;
            int days = session.Day - wait.StartDay;
            if (days < 0)
                days = 0;
            if (wait.Flood)
                floodDays.Add(days);
            else
            {
                buyoutDays.Add(days);
                BuyoutRefill += wait.Refill;
                BuyoutRival += wait.Rival;
                BuyoutPlayer += wait.Player;
            }

            waits.RemoveAt(i);
        }
    }

    void SnapshotShelves(CaravanSession session, bool opening)
    {
        for (int p = 0; p < WorldIds.PlaceCount; p++)
        {
            for (int g = 0; g < WorldIds.GoodCount; g++)
            {
                int stock = session.StockOf((PlaceId)p, (GoodId)g);
                lastStock[p, g] = stock;
                if (opening)
                    openStock[p, g] = stock;
            }
        }
    }

    void NoteShelfMoves(CaravanSession session)
    {
        for (int p = 0; p < WorldIds.PlaceCount; p++)
        {
            for (int g = 0; g < WorldIds.GoodCount; g++)
            {
                int now = session.StockOf((PlaceId)p, (GoodId)g);
                int rise = now - lastStock[p, g];
                if (rise > 0)
                    NoteBuyoutGain((PlaceId)p, (GoodId)g, rise);
                lastStock[p, g] = now;
                rivalDelivered[p, g] = 0;
                playerSold[p, g] = 0;
            }
        }
    }

    void NoteBuyoutGain(PlaceId place, GoodId good, int rise)
    {
        int p = (int)place;
        int g = (int)good;
        int rival = rivalDelivered[p, g];
        if (rival > rise)
            rival = rise;
        int left = rise - rival;
        int player = playerSold[p, g];
        if (player > left)
            player = left;
        int refill = left - player;
        for (int i = 0; i < waits.Count; i++)
        {
            ShelfWait wait = waits[i];
            if (wait.Flood || wait.Place != place || wait.Good != good)
                continue;
            wait.Refill += refill;
            wait.Rival += rival;
            wait.Player += player;
            waits[i] = wait;
        }
    }

    void SnapshotNpcs(CaravanSession session)
    {
        int n = Math.Min(session.NpcCount, 16);
        for (int i = 0; i < n; i++)
        {
            npcTraveling[i] = session.NpcTraveling(i);
            npcPlace[i] = DockOf(session, i);
            for (int g = 0; g < WorldIds.GoodCount; g++)
                npcCargo[i * WorldIds.GoodCount + g] = session.NpcCargoOf(i, (GoodId)g);
        }
    }

    void NoteNpcTrades(CaravanSession session)
    {
        int n = Math.Min(session.NpcCount, 16);
        for (int i = 0; i < n; i++)
        {
            PlaceId place = DockOf(session, i);
            bool traveling = session.NpcTraveling(i);
            for (int g = 0; g < WorldIds.GoodCount; g++)
            {
                int now = session.NpcCargoOf(i, (GoodId)g);
                int was = npcCargo[i * WorldIds.GoodCount + g];
                if (now > was)
                {
                    int gained = now - was;
                    rivalUnits += gained;
                    string name = CaravanSession.GoodName((GoodId)g);
                    int have;
                    rivalGoods.TryGetValue(name, out have);
                    rivalGoods[name] = have + gained;
                    rivalBuys.Add(new RivalBuy { Day = session.Day, Place = place, Good = (GoodId)g });
                }
                else if (now < was)
                    rivalDelivered[(int)place, g] += was - now;

                npcCargo[i * WorldIds.GoodCount + g] = now;
            }

            npcTraveling[i] = traveling;
            npcPlace[i] = place;
        }
    }

    void NoteCompetition(CaravanSession session, GoodId good)
    {
        competeChances++;
        for (int i = 0; i < rivalBuys.Count; i++)
        {
            RivalBuy buy = rivalBuys[i];
            if (buy.Day == session.Day && buy.Place == session.Dock && buy.Good == good)
            {
                competeHits++;
                return;
            }
        }
    }

    void SampleGaps(CaravanSession session)
    {
        for (int p = 0; p < WorldIds.PlaceCount; p++)
        {
            PlaceId a = (PlaceId)p;
            IReadOnlyList<PlaceId> roads = RoadGraph.Neighbors(a);
            for (int n = 0; n < roads.Count; n++)
            {
                PlaceId b = roads[n];
                if ((int)b <= p)
                    continue;
                for (int g = 0; g < WorldIds.GoodCount; g++)
                {
                    GoodId good = (GoodId)g;
                    if (good == GoodId.Rations)
                        continue;
                    if (!EconomyCatalog.Buys(a, good) && good != GoodId.Water && good != GoodId.SeaWater)
                        continue;
                    int left = session.BuyCost(a, good);
                    int right = session.BuyCost(b, good);
                    if (left <= 0 || right <= 0)
                        continue;
                    neighborGaps.Add(Math.Abs(left - right));
                }
            }
        }
    }

    void NoteWaterSell(CaravanSession session)
    {
        int index = (int)session.Dock;
        if (index < 0 || index >= waterSells.Length)
            return;
        if (!EconomyCatalog.Buys(session.Dock, GoodId.Water))
            return;
        int sell = session.SellValue(session.Dock, GoodId.Water);
        if (sell > 0)
            waterSells[index].Add(sell);
    }

    static int DistinctCargo(CaravanSession session)
    {
        var seen = new bool[WorldIds.GoodCount];
        int n = 0;
        for (int i = 0; i < session.CargoCount; i++)
        {
            int good = (int)session.CargoGoodAt(i);
            if (good < 0 || good >= seen.Length || seen[good])
                continue;
            seen[good] = true;
            n++;
        }

        return n;
    }

    static List<int>[] NewTownLists()
    {
        var lists = new List<int>[WorldIds.PlaceCount];
        for (int i = 0; i < lists.Length; i++)
            lists[i] = new List<int>();
        return lists;
    }

    static PlaceId DockOf(CaravanSession session, int index)
    {
        if (NpcDockMethod == null)
            return session.Dock;
        object value = NpcDockMethod.Invoke(session, new object[] { index });
        return value is PlaceId ? (PlaceId)value : session.Dock;
    }
}
