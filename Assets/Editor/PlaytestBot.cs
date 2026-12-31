using System;
using System.Collections.Generic;
using Caravans.Play;

// Picks only the moves a player can make, from prices the run has seen.
public sealed class PlaytestBot
{
    public enum Style
    {
        Greedy,
        Cautious,
        Reckless,
        Smuggler,
        Sarn,
        Planner
    }

    readonly Style style;
    readonly Random rng;
    readonly bool[] seenTown = new bool[WorldIds.PlaceCount];
    readonly int[] seenWater = new int[WorldIds.PlaceCount];
    readonly int[] seenFood = new int[WorldIds.PlaceCount];
    readonly bool[] boughtHere = new bool[WorldIds.GoodCount];
    readonly bool[] soldHere = new bool[WorldIds.GoodCount];
    PlaceId tradeDock;
    PlaceId plannedDest;
    PlaceId plannedSale;
    GoodId plannedGood;
    bool plannedBuy;
    int townActs;
    bool restedThisVisit;
    PlaceId plannerGoal;
    PlaceId plannerHop;
    readonly int[] plannerTake = new int[WorldIds.GoodCount];
    int plannerUnits;
    bool plannerVisitSold;

    public PlaytestBot(Style style, int seed)
    {
        this.style = style;
        rng = new Random(seed * 397 ^ 0x51ED);
        seenTown[(int)PlaceId.Kharun] = true;
        seenWater[(int)PlaceId.Kharun] = 1;
        seenFood[(int)PlaceId.Kharun] = 1;
    }

    public Style PlayStyle
    {
        get { return style; }
    }

    public void NoteTown(CaravanSession session, PlaceId place)
    {
        int index = (int)place;
        if (index < 0 || index >= seenTown.Length)
            return;
        seenTown[index] = true;
        seenWater[index] = session.StockOf(place, GoodId.Water);
        seenFood[index] = session.StockOf(place, GoodId.Rations);
    }

    public bool Act(CaravanSession session, PlaytestRecord record)
    {
        if (!string.IsNullOrEmpty(session.InspectionNotice))
        {
            NoteInspection(session.InspectionNotice, record);
            session.DismissInspection();
            return true;
        }

        if (session.DeathPending || session.EndScreenUp)
            return false;

        if (session.CriticalPending && !(session.EncounterPending && !session.EncounterResolved))
        {
            session.ContinueCritical();
            return true;
        }

        if (session.EncounterPending && !session.EncounterResolved)
            return ChooseEvent(session, record);

        if (session.EncounterPending && session.EncounterResolved)
        {
            session.ContinueEncounter();
            return true;
        }

        if (session.RestPending)
        {
            if (session.MapJourneyUnlocked)
                return session.TryStartFinalRun();
            return session.TryStartReturn();
        }

        if (session.AwaitingPace)
        {
            if (session.CanForage())
                session.TryForage();
            session.ResumeRoad();
            return true;
        }

        if (session.Traveling)
        {
            if (session.HoldTravel)
                return false;
            session.ChoosePace(4);
            session.Tick(TravelScale.RealSeconds);
            return true;
        }

        return ActInTown(session, record);
    }

    bool ActInTown(CaravanSession session, PlaytestRecord record)
    {
        if (tradeDock != session.Dock)
        {
            tradeDock = session.Dock;
            plannedDest = session.Dock;
            plannedSale = session.Dock;
            plannedBuy = false;
            townActs = 0;
            restedThisVisit = false;
            plannerHop = session.Dock;
            plannerUnits = 0;
            plannerVisitSold = false;
            for (int i = 0; i < boughtHere.Length; i++)
            {
                boughtHere[i] = false;
                soldHere[i] = false;
            }

            for (int i = 0; i < plannerTake.Length; i++)
                plannerTake[i] = 0;
        }

        townActs++;
        NoteTown(session, session.Dock);
        NoteLocalShock(session);
        record.Towns.Add(CaravanSession.PlaceName(session.Dock));
        if (style == Style.Planner)
            return ActPlanner(session, record);

        PlanDestination(session);
        if (townActs > 36)
        {
            if (NeedFill(session) && (session.CanFillWater() || session.CanFillFood()))
            {
                if (session.CanFillWater() && FillWater(session, record))
                    return true;
                if (session.CanFillFood() && FillFood(session, record))
                    return true;
            }

            return Depart(session, record);
        }
        if (!string.IsNullOrEmpty(session.StableId))
            record.Mounts.Add(session.StableId);
        NoteAgents(session, record);

        if (NeedFill(session) || KitShort(session))
        {
            if (session.CanFillWater() && FillWater(session, record))
                return true;
            if (session.CanFillFood() && FillFood(session, record))
                return true;
            if (ShouldSellForFill(session) && SellForFill(session, record))
                return true;
        }

        PlanDestination(session);
        if (SellUnwanted(session, record))
            return true;
        if (SellTavern(session, record))
            return true;
        if (ScoutPlannedDest(session))
            return true;
        if (BuyGoods(session, record))
            return true;
        if (BuyHeirloom(session, record))
            return true;
        if (BuyMount(session, record))
            return true;
        if (Hire(session, record))
            return true;

        if (session.CanRest() && (WantRest(session) || session.ActionPoints < session.ActionPointMax || WaitingOnShelf(session))
            && !RestWouldStrand(session))
        {
            session.TryRest();
            restedThisVisit = true;
            return true;
        }

        if (WaitingOnShelf(session) && !restedThisVisit && session.ActionPoints >= session.ActionPointMax
            && !RestWouldStrand(session) && SpendToUnlockRest(session, record))
            return true;

        if (session.CanSocialize() && WantTalk(session) && session.CanRest())
        {
            if (session.TrySocialize())
            {
                NoteRumourShock(session);
                return true;
            }
        }

        if (WantScout(session) && session.CanRest())
        {
            PlaceId scout = ScoutTarget(session);
            if (session.CanScoutMarket(scout) && session.TryScoutMarket(scout))
            {
                NoteTown(session, scout);
                return true;
            }
        }

        return Depart(session, record);
    }

    bool ActPlanner(CaravanSession session, PlaytestRecord record)
    {
        if (!string.IsNullOrEmpty(session.StableId))
            record.Mounts.Add(session.StableId);
        NoteAgents(session, record);

        if (townActs > 48)
        {
            if (NeedFill(session) && session.CanFillWater() && FillWater(session, record))
                return true;
            if (NeedFill(session) && session.CanFillFood() && FillFood(session, record))
                return true;
            return Depart(session, record);
        }

        if (!plannerVisitSold)
        {
            if (SellPlannerCargo(session, record))
                return true;
            plannerVisitSold = true;
        }

        if (NeedFill(session) || KitShort(session))
        {
            if (session.CanFillWater() && FillWater(session, record))
                return true;
            if (session.CanFillFood() && FillFood(session, record))
                return true;
            if (ShouldSellForFill(session) && SellForFill(session, record))
                return true;
        }

        if (BuyPlannerMount(session, record))
            return true;

        if (session.ActionPoints >= 2)
        {
            PlaceId scout = ScoutTarget(session);
            if (!session.HasPriceMemory(scout) && session.CanScoutMarket(scout) && session.TryScoutMarket(scout))
            {
                NoteTown(session, scout);
                return true;
            }
        }

        PlanPlanner(session);
        if (BuyPlannerLoad(session, record))
            return true;

        if (plannerGoal != session.Dock)
        {
            plannedDest = NextHop(session.Dock, plannerGoal);
            plannedSale = plannerGoal;
            plannedBuy = plannerUnits > 0;
        }
        else
        {
            plannedDest = PickRoad(session);
            plannedSale = plannedDest;
        }

        if (session.CanRest() && session.ActionPoints <= 0 && !RestWouldStrand(session))
        {
            session.TryRest();
            restedThisVisit = true;
            return true;
        }

        return Depart(session, record);
    }

    bool SellPlannerCargo(CaravanSession session, PlaytestRecord record)
    {
        for (int i = 0; i < session.CargoCount; i++)
        {
            GoodId good = session.CargoGoodAt(i);
            if (good == GoodId.Water || good == GoodId.Rations)
                continue;
            if (session.CanSell(good))
            {
                int stockBefore = session.StockOf(session.Dock, good);
                int before = session.Coin;
                bool hadBuyLow = session.AchievementUnlocked(RunAchievements.BuyLow);
                if (!session.TrySell(good))
                    continue;
                int gained = session.Coin - before;
                record.MarketSellCoin += gained;
                record.Goods.Add(CaravanSession.GoodName(good));
                soldHere[(int)good] = true;
                if (gained > 0)
                    record.TradeLoop = true;
                if (!hadBuyLow && session.AchievementUnlocked(RunAchievements.BuyLow))
                    record.BuyLowMarket = true;
                if (record.Watch != null)
                    record.Watch.NotePlayerSell(session, good, gained, stockBefore);
                return true;
            }

            if (!session.CanTavernSell(good))
                continue;
            int tavernStock = session.StockOf(session.Dock, good);
            int tavernBefore = session.Coin;
            bool tavernBuyLow = session.AchievementUnlocked(RunAchievements.BuyLow);
            if (!session.TryTavernSell(good))
                continue;
            int tavernGain = session.Coin - tavernBefore;
            record.TavernSellCoin += tavernGain;
            record.Goods.Add(CaravanSession.GoodName(good));
            if (tavernGain > 0)
                record.TradeLoop = true;
            if (!tavernBuyLow && session.AchievementUnlocked(RunAchievements.BuyLow))
                record.BuyLowTavern = true;
            if (record.Watch != null)
                record.Watch.NotePlayerSell(session, good, tavernGain, tavernStock);
            return true;
        }

        return false;
    }

    bool BuyPlannerMount(CaravanSession session, PlaytestRecord record)
    {
        if (!EconomyCatalog.IsCity(session.Dock))
            return false;
        string[] offers = session.CityOfferIds();
        string best = null;
        int bestCost = int.MaxValue;
        int space = session.CargoSpaceCap;
        for (int i = 0; i < offers.Length; i++)
        {
            string id = offers[i];
            if (string.IsNullOrEmpty(id) || session.MountOwned(id))
                continue;
            MountCatalog.Row row = MountCatalog.Find(id);
            if (row == null || row.cargoSpace <= space)
                continue;
            if (!session.CanPayForMount(id) || !session.CargoFits(id))
                continue;
            int cost = session.MountCost(id);
            int keep = 40 + LegReserve(session);
            if (session.Coin - cost < keep)
                continue;
            if (cost < bestCost)
            {
                bestCost = cost;
                best = id;
            }
        }

        if (best == null)
            return false;
        int before = session.Coin;
        if (!session.TryBuyMount(best))
            return false;
        record.MountCoin += before - session.Coin;
        record.Mounts.Add(best);
        return true;
    }

    void PlanPlanner(CaravanSession session)
    {
        plannerGoal = session.Dock;
        plannerHop = session.Dock;
        plannerUnits = 0;
        for (int i = 0; i < plannerTake.Length; i++)
            plannerTake[i] = 0;

        int maxHops = rng.Next(3) == 0 ? 3 : 2;
        float bestScore = float.NegativeInfinity;
        bool found = false;
        int keep = 40;
        int reserve = 0;
        for (int i = 0; i < WorldIds.PlaceCount; i++)
        {
            PlaceId dest = (PlaceId)i;
            if (dest == session.Dock)
                continue;
            if (!seenTown[i] && !session.HasPriceMemory(dest))
                continue;
            if (!session.HasPriceMemory(dest))
                continue;
            int hops = RoadGraph.Hops(session.Dock, dest);
            if (hops < 1 || hops > maxHops)
                continue;
            List<PlaceId> path = RoadGraph.Path(session.Dock, dest, maxHops);
            if (path == null || path.Count < 2)
                continue;
            PlaceId hop = path[1];
            if (RoadGraph.IsSea(session.Dock, hop) && hops == 1)
            {
                // Sea hops are legal roads; keep them when the kit can cover.
            }

            int[] take = new int[WorldIds.GoodCount];
            int units;
            int cost;
            int rev;
            if (!BuildPlannerLoad(session, dest, keep, out units, out cost, out rev, take) || units <= 0)
                continue;
            float hours = PathHours(path);
            float days = hours / 24f;
            if (days < 0.5f)
                days = 0.5f;
            int trip = TripSupplyCost(session, path);
            float score = (rev - cost - trip) / days;
            if (!found || score > bestScore)
            {
                found = true;
                bestScore = score;
                plannerGoal = dest;
                plannerHop = hop;
                plannerUnits = units;
                for (int g = 0; g < plannerTake.Length; g++)
                    plannerTake[g] = take[g];
            }
        }

        if (found)
        {
            plannedDest = plannerHop;
            plannedSale = plannerGoal;
            plannedBuy = plannerUnits > 0;
            reserve = SupplyCost(session, plannerHop);
            if (reserve < 0)
                reserve = 0;
        }
    }

    bool BuildPlannerLoad(CaravanSession session, PlaceId dest, int keep, out int units, out int cost, out int rev, int[] take)
    {
        units = 0;
        cost = 0;
        rev = 0;
        int space = session.CargoSpaceCap - session.CargoSpace();
        int weight = session.CargoWeightCap - session.CargoWeight();
        int[] stock = new int[WorldIds.GoodCount];
        for (int i = 0; i < stock.Length; i++)
            stock[i] = session.StockOf(session.Dock, (GoodId)i);
        float spread = session.MerchantSpread();
        int kinds = 0;
        int guard = 0;
        while (guard < session.CargoSpaceCap + 2 && space > 0 && weight > 0)
        {
            guard++;
            GoodId pick = GoodId.Water;
            int pickGain = 0;
            int pickBuy = 0;
            int pickSell = 0;
            bool pickFound = false;
            for (int i = 0; i < WorldIds.GoodCount; i++)
            {
                GoodId good = (GoodId)i;
                if (good == GoodId.Water || good == GoodId.Rations || good == GoodId.SeaWater)
                    continue;
                if (kinds >= 2 && take[i] <= 0)
                    continue;
                if (stock[i] <= 0)
                    continue;
                if (EconomyCatalog.IsContraband(session.Dock, good) || !EconomyCatalog.Buys(dest, good) || EconomyCatalog.IsContraband(dest, good))
                    continue;
                int needSpace = EconomyCatalog.Space(good);
                int needWeight = EconomyCatalog.Weight(good);
                if (needSpace > space || needWeight > weight)
                    continue;
                int buy = SimBuy(session, good, stock[i], spread);
                if (buy <= 0 || cost + buy > session.Coin - keep)
                    continue;
                int sell = ClimbingSale(session, dest, good, take[i]);
                if (sell < 0)
                    continue;
                int gain = sell - buy;
                if (gain > pickGain)
                {
                    pickFound = true;
                    pickGain = gain;
                    pick = good;
                    pickBuy = buy;
                    pickSell = sell;
                }
            }

            if (!pickFound)
                break;
            take[(int)pick]++;
            if (take[(int)pick] == 1)
                kinds++;
            stock[(int)pick]--;
            space -= EconomyCatalog.Space(pick);
            weight -= EconomyCatalog.Weight(pick);
            cost += pickBuy;
            rev += pickSell;
            units++;
        }

        return units > 0;
    }

    bool BuyPlannerLoad(CaravanSession session, PlaytestRecord record)
    {
        int keep = 40;
        int reserve = plannerHop != session.Dock ? SupplyCost(session, plannerHop) : 0;
        if (reserve > keep)
            keep = reserve;
        for (int i = 0; i < plannerTake.Length; i++)
        {
            if (plannerTake[i] <= 0)
                continue;
            GoodId good = (GoodId)i;
            if (session.CargoOf(good) >= plannerTake[i])
                continue;
            if (!session.CanBuy(good))
                continue;
            int cost = session.DealBuy(good);
            if (session.Coin - cost < keep)
                continue;
            int stockBefore = session.StockOf(session.Dock, good);
            int before = session.Coin;
            if (!session.TryBuy(good))
                continue;
            int paid = before - session.Coin;
            record.MarketBuyCoin += paid;
            record.Goods.Add(CaravanSession.GoodName(good));
            boughtHere[i] = true;
            if (record.Watch != null)
                record.Watch.NotePlayerBuy(session, good, paid, stockBefore);
            return true;
        }

        return false;
    }

    static float PathHours(List<PlaceId> path)
    {
        float hours = 0f;
        if (path == null)
            return hours;
        for (int i = 0; i < path.Count - 1; i++)
            hours += RoadGraph.Hours(path[i], path[i + 1]);
        return hours;
    }

    int TripSupplyCost(CaravanSession session, List<PlaceId> path)
    {
        if (path == null || path.Count < 2)
            return 0;
        int waterPrice = session.BuyCost(session.Dock, GoodId.Water);
        int foodPrice = session.BuyCost(session.Dock, GoodId.Rations);
        if (waterPrice < 1)
            waterPrice = 8;
        if (foodPrice < 1)
            foodPrice = 8;
        float water = 0f;
        float food = 0f;
        for (int i = 0; i < path.Count - 1; i++)
        {
            SupplyForecast forecast = session.ForecastRoad(path[i + 1], RoadPace.Steady);
            water += forecast.WaterNeed;
            food += forecast.RationNeed;
        }

        int waterUnits = UnitsToFill(water, EconomyRates.WaterLitresPerUnit);
        int foodUnits = UnitsToFill(food, EconomyRates.RationsKgPerUnit);
        return waterUnits * waterPrice + foodUnits * foodPrice;
    }

    bool NeedFill(CaravanSession session)
    {
        return session.WaterLitres < FillWaterTarget(session) - 0.05f
            || session.RationKg < FillFoodTarget(session) - 0.05f;
    }

    bool KitShort(CaravanSession session)
    {
        return session.RationKg < session.DailyRations
            || session.WaterLitres < session.DailyWater;
    }

    bool ShouldSellForFill(CaravanSession session)
    {
        bool needWater = session.WaterLitres < FillWaterTarget(session) - 0.05f;
        bool needFood = session.RationKg < FillFoodTarget(session) - 0.05f;
        if (needWater && session.Coin < session.BuyCost(session.Dock, GoodId.Water))
            return true;
        if (needFood && session.Coin < session.BuyCost(session.Dock, GoodId.Rations))
            return true;
        return false;
    }

    bool WaitingOnShelf(CaravanSession session)
    {
        return false;
    }

    float FillWaterTarget(CaravanSession session)
    {
        return session.KitWaterCapacity;
    }

    float FillFoodTarget(CaravanSession session)
    {
        return session.KitRationCapacity;
    }

    bool SellForFill(CaravanSession session, PlaytestRecord record)
    {
        return SellPickedCargo(session, record, true);
    }

    bool FillWater(CaravanSession session, PlaytestRecord record)
    {
        int before = session.Coin;
        if (!session.TryFillWater())
            return false;
        record.FillCoin += before - session.Coin;
        return true;
    }

    bool FillFood(CaravanSession session, PlaytestRecord record)
    {
        int before = session.Coin;
        if (!session.TryFillFood())
            return false;
        record.FillCoin += before - session.Coin;
        return true;
    }

    bool SellUnwanted(CaravanSession session, PlaytestRecord record)
    {
        for (int i = 0; i < session.CargoCount; i++)
        {
            GoodId good = session.CargoGoodAt(i);
            if (good == GoodId.Water || good == GoodId.Rations)
                continue;
            if (EconomyCatalog.IsContraband(session.Dock, good))
                continue;
            if (!session.CanSell(good))
                continue;
            if (boughtHere[(int)good] && !ShouldSellForFill(session) && session.Coin >= LegReserve(session))
                continue;
            int here = session.SellValue(session.Dock, good);
            int known = DestSale(session, plannedSale != session.Dock ? plannedSale : plannedDest, good);
            if (known < 0)
                known = KnownSale(session, good);
            if (known > here && !ShouldSellForFill(session) && session.Coin >= LegReserve(session))
                continue;
            bool dump = (CargoTight(session) && !boughtHere[(int)good])
                || ShouldSellForFill(session)
                || session.Coin < LegReserve(session);
            if (!dump && known >= 0 && here >= known)
                dump = true;
            if (!dump && known < 0 && here > 0 && !boughtHere[(int)good])
                dump = true;
            if (!dump)
                continue;
            if (MaybeHaggle(session, record, here))
                return true;
            int stockBefore = session.StockOf(session.Dock, good);
            int before = session.Coin;
            bool hadBuyLow = session.AchievementUnlocked(RunAchievements.BuyLow);
            if (!session.TrySell(good))
                continue;
            int gained = session.Coin - before;
            record.MarketSellCoin += gained;
            record.Goods.Add(CaravanSession.GoodName(good));
            soldHere[(int)good] = true;
            if (gained > 0)
                record.TradeLoop = true;
            if (!hadBuyLow && session.AchievementUnlocked(RunAchievements.BuyLow))
                record.BuyLowMarket = true;
            if (record.Watch != null)
                record.Watch.NotePlayerSell(session, good, gained, stockBefore);
            NoteHaggleSave(session, record);
            return true;
        }

        return false;
    }

    bool SellTavern(CaravanSession session, PlaytestRecord record)
    {
        for (int i = 0; i < WorldIds.GoodCount; i++)
        {
            GoodId good = (GoodId)i;
            if (!session.CanTavernSell(good))
                continue;
            int stockBefore = session.StockOf(session.Dock, good);
            int before = session.Coin;
            bool hadBuyLow = session.AchievementUnlocked(RunAchievements.BuyLow);
            if (!session.TryTavernSell(good))
                continue;
            int gained = session.Coin - before;
            record.TavernSellCoin += gained;
            record.Goods.Add(CaravanSession.GoodName(good));
            if (gained > 0)
                record.TradeLoop = true;
            if (!hadBuyLow && session.AchievementUnlocked(RunAchievements.BuyLow))
                record.BuyLowTavern = true;
            if (record.Watch != null)
                record.Watch.NotePlayerSell(session, good, gained, stockBefore);
            return true;
        }

        return false;
    }

    void PlanDestination(CaravanSession session)
    {
        PlaceId hop;
        PlaceId sale;
        GoodId good;
        if (BestLoadPlan(session, out hop, out sale, out good))
        {
            plannedDest = hop;
            plannedSale = sale;
            plannedGood = good;
            plannedBuy = true;
            return;
        }

        plannedDest = PickRoad(session);
        if (plannedDest == session.Dock)
            plannedDest = ShortestRoad(session);
        plannedSale = plannedDest;
        plannedBuy = false;
    }

    bool ScoutPlannedDest(CaravanSession session)
    {
        if (plannedDest == session.Dock || session.HasPriceMemory(plannedDest))
            return false;
        if (!WantScout(session))
            return false;
        if (!session.CanScoutMarket(plannedDest) || !session.TryScoutMarket(plannedDest))
            return false;
        NoteTown(session, plannedDest);
        return true;
    }

    bool BuyGoods(CaravanSession session, PlaytestRecord record)
    {
        if (plannedDest == session.Dock)
            PlanDestination(session);
        if (plannedDest == session.Dock)
            return false;
        if (!plannedBuy)
            PlanDestination(session);

        GoodId pick;
        if (!BestBreakEvenGood(session, out pick))
            return false;

        int cost = session.DealBuy(pick);
        int reserve = LegReserve(session);
        if (session.Coin - cost < reserve)
            return false;
        if (MaybeHaggle(session, record, cost))
            return true;
        int stockBefore = session.StockOf(session.Dock, pick);
        int before = session.Coin;
        if (!session.TryBuy(pick))
            return false;
        int paid = before - session.Coin;
        record.MarketBuyCoin += paid;
        record.Goods.Add(CaravanSession.GoodName(pick));
        boughtHere[(int)pick] = true;
        if (record.Watch != null)
            record.Watch.NotePlayerBuy(session, pick, paid, stockBefore);
        NoteHaggleSave(session, record);
        return true;
    }

    int BuyScore(CaravanSession session, GoodId good)
    {
        int buy = session.DealBuy(good);
        if (buy <= 0)
            return 0;
        int sale = DestSale(session, plannedSale != session.Dock ? plannedSale : plannedDest, good);
        if (style == Style.Smuggler && LegalSource(session.Dock, good))
        {
            int tavern = DestTavernPay(session, plannedSale != session.Dock ? plannedSale : plannedDest, good);
            if (tavern > sale)
                sale = tavern;
        }

        if (sale < 0)
            return -1;
        if (sale < buy)
            return -1;
        return sale - buy;
    }

    int ClimbingSale(CaravanSession session, PlaceId dest, GoodId good, int already)
    {
        if (dest == session.Dock)
            return -1;
        if (!session.HasPriceMemory(dest))
            return -1;
        if (good == GoodId.SeaWater)
        {
            if (!EconomyCatalog.Buys(dest, GoodId.SeaWater) && !EconomyCatalog.Buys(dest, GoodId.Water))
                return -1;
        }
        else if (!EconomyCatalog.Buys(dest, good) || EconomyCatalog.IsContraband(dest, good))
            return -1;
        GoodId shelf = good == GoodId.SeaWater ? GoodId.Water : good;
        int stock = session.StockOf(dest, shelf) + already;
        int quote = session.QuoteAtStock(dest, shelf, stock + 1);
        int sell = (int)Math.Round(quote * (1f - session.MerchantSpread()));
        if (sell < 0)
            sell = 0;
        return sell;
    }

    bool BestBreakEvenGood(CaravanSession session, out GoodId pick)
    {
        pick = plannedGood;
        int best = -1;
        bool found = false;
        for (int i = 0; i < WorldIds.GoodCount; i++)
        {
            GoodId good = (GoodId)i;
            if (good == GoodId.Rations || good == GoodId.Water)
                continue;
            if (soldHere[i] || !session.CanBuy(good))
                continue;
            if (session.CargoSpace() + EconomyCatalog.Space(good) > session.CargoSpaceCap)
                continue;
            if (session.CargoWeight() + EconomyCatalog.Weight(good) > session.CargoWeightCap)
                continue;
            int score = BuyScore(session, good);
            if (score < 0)
            {
                PlaceId saleAt = plannedSale != session.Dock ? plannedSale : plannedDest;
                int climbed = ClimbingSale(session, saleAt, good, session.CargoOf(good));
                int buy = session.DealBuy(good);
                if (climbed < 0 || buy <= 0 || climbed < buy)
                    continue;
                score = climbed - buy;
            }

            if (score < 0)
                continue;
            if (!found || score > best)
            {
                found = true;
                best = score;
                pick = good;
            }
        }

        return found;
    }

    int LegReserve(CaravanSession session)
    {
        PlaceId hop = plannedDest != session.Dock ? plannedDest : session.Dock;
        if (hop == session.Dock)
            return 0;
        return SupplyCost(session, hop);
    }

    void NoteLocalShock(CaravanSession session)
    {
        string id;
        string line;
        GoodId good;
        if (session.TryGetActiveShockAt(session.Dock, out id, out line, out good))
            session.NoteHeardShock(id);
    }

    void NoteRumourShock(CaravanSession session)
    {
        string line;
        PlaceId place;
        GoodId good;
        int hops = 2;
        if (session.TryGetNearbyShock(session.Dock, hops, out line, out place, out good))
            session.NoteHeardRumour(line);
    }

    int DestSale(CaravanSession session, PlaceId dest, GoodId good)
    {
        if (dest == session.Dock)
            return -1;
        if (good == GoodId.SeaWater)
        {
            if (!EconomyCatalog.Buys(dest, GoodId.SeaWater))
                return -1;
        }
        else if (!EconomyCatalog.Buys(dest, good) || EconomyCatalog.IsContraband(dest, good))
            return -1;
        if (!session.HasPriceMemory(dest) && dest != session.Dock)
            return -1;
        GoodId shelf = good == GoodId.SeaWater ? GoodId.Water : good;
        int sell = session.ShownSell(dest, shelf);
        if (sell < 0 && good == GoodId.SeaWater)
            sell = session.ShownSell(dest, GoodId.SeaWater);
        if (sell < 0)
            return sell;
        if (session.HasHeardShockAt(dest, shelf) && !session.PriceSeenToday(dest, shelf))
        {
            float shock = session.HeardShockSellFactor(dest, shelf);
            if (shock != 1f)
            {
                sell = (int)System.Math.Round(sell * shock);
                if (sell < 1)
                    sell = 1;
            }
        }

        return sell;
    }

    int DestTavernPay(CaravanSession session, PlaceId dest, GoodId good)
    {
        if (!EconomyCatalog.IsContraband(dest, good))
            return -1;
        return KnownTavernPay(session, good);
    }

    bool BuyHeirloom(CaravanSession session, PlaytestRecord record)
    {
        int piece = session.MapPieceAtDock();
        if (piece <= 0 || !session.MapPieceOnSale(piece))
            return false;
        int price = session.MapPieceAsk(piece);
        if (price < 0 || session.Coin < price)
            return false;
        int keep = TwoFullRefills(session);
        if (style != Style.Sarn)
            keep += 80;
        if (session.Coin - price < keep)
            return false;
        if (style == Style.Sarn && !record.TradeLoop)
            return false;
        if (style != Style.Sarn && style != Style.Greedy && session.OwnedMapPieces == 0 && session.Day < 20)
            return false;
        int before = session.Coin;
        if (!session.TryBuyMapPiece(piece))
            return false;
        record.HeirloomCoin += before - session.Coin;
        return true;
    }

    bool BuyMount(CaravanSession session, PlaytestRecord record)
    {
        if (!EconomyCatalog.IsCity(session.Dock))
            return false;
        string[] offers = session.CityOfferIds();
        string best = null;
        int bestSpace = session.CargoSpaceCap;
        int bestWeight = session.CargoWeightCap;
        for (int i = 0; i < offers.Length; i++)
        {
            string id = offers[i];
            if (string.IsNullOrEmpty(id) || session.MountOwned(id))
                continue;
            MountCatalog.Row row = MountCatalog.Find(id);
            if (row == null)
                continue;
            if (row.cargoSpace < bestSpace || (row.cargoSpace == bestSpace && row.cargoWeight <= bestWeight))
                continue;
            if (!session.CanPayForMount(id) || !session.CargoFits(id))
                continue;
            int cost = session.MountCost(id);
            if (session.Coin - cost < TwoFullRefills(session))
                continue;
            best = id;
            bestSpace = row.cargoSpace;
            bestWeight = row.cargoWeight;
        }

        if (best == null)
            return false;
        int before = session.Coin;
        if (!session.TryBuyMount(best))
            return false;
        record.MountCoin += before - session.Coin;
        record.Mounts.Add(best);
        return true;
    }

    bool Hire(CaravanSession session, PlaytestRecord record)
    {
        if (session.AgentCount >= session.AgentCap)
            return false;
        string role = session.TavernOfferRole();
        if (string.IsNullOrEmpty(role) || !session.CanHireAgent(role))
            return false;
        if (style == Style.Reckless)
            return false;
        if (style == Style.Cautious && role != "Survivalist" && role != "Haggler")
            return false;
        if (style == Style.Smuggler && role != "Smuggler" && session.AgentCount == 0)
            return false;
        int cost = session.AgentHireCost(role);
        int reserve = TwoFullRefills(session);
        if (style == Style.Greedy)
        {
            if (session.Coin < cost * 3 / 2 + reserve)
                return false;
        }
        else if (session.Coin < cost || session.Coin - cost < reserve + session.AgentWage(role) * 6)
            return false;
        int before = session.Coin;
        if (!session.TryHireAgent(role))
            return false;
        record.AgentCoin += before - session.Coin;
        record.Agents.Add(role);
        return true;
    }

    bool WantRest(CaravanSession session)
    {
        if (session.ActionPoints <= 0)
            return true;
        if (style == Style.Reckless)
            return session.ActionPoints <= 0;
        return session.ActionPoints < session.ActionPointMax;
    }

    bool WantTalk(CaravanSession session)
    {
        if (style == Style.Reckless)
            return false;
        return session.ActionPoints >= 2 && rng.Next(3) == 0;
    }

    bool WantScout(CaravanSession session)
    {
        return session.ActionPoints >= 2;
    }

    PlaceId ScoutTarget(CaravanSession session)
    {
        IReadOnlyList<PlaceId> roads = session.RoadsOut();
        PlaceId pick = roads.Count > 0 ? roads[0] : session.Dock;
        int best = int.MinValue;
        bool found = false;
        for (int i = 0; i < roads.Count; i++)
        {
            PlaceId road = roads[i];
            if (seenTown[(int)road] && session.HasPriceMemory(road))
                continue;
            int score = PayScore(session, road);
            if (!found || score > best)
            {
                found = true;
                best = score;
                pick = road;
            }
        }

        return pick;
    }

    int PayScore(CaravanSession session, PlaceId place)
    {
        int score = 0;
        for (int i = 0; i < session.CargoCount; i++)
        {
            GoodId good = session.CargoGoodAt(i);
            if (good == GoodId.Water || good == GoodId.Rations)
                continue;
            if (!EconomyCatalog.Buys(place, good) || EconomyCatalog.IsContraband(place, good))
                continue;
            score += 8;
            if (session.HasPriceMemory(place))
            {
                int sell = session.ShownSell(place, good);
                if (sell > 0)
                    score += sell;
            }
        }

        for (int i = 0; i < WorldIds.GoodCount; i++)
        {
            GoodId good = (GoodId)i;
            if (good == GoodId.Rations || good == GoodId.Water)
                continue;
            if (session.StockOf(session.Dock, good) <= 0)
                continue;
            if (!EconomyCatalog.Buys(place, good) || EconomyCatalog.IsContraband(place, good))
                continue;
            score += 2;
            if (session.HasPriceMemory(place))
            {
                int sell = session.ShownSell(place, good);
                int buy = session.BuyCost(session.Dock, good);
                if (sell > buy)
                    score += sell - buy;
            }
        }

        if (EconomyCatalog.IsCity(place))
            score += 3;
        return score;
    }

    bool Depart(CaravanSession session, PlaytestRecord record)
    {
        if (session.MapJourneyAtGate && session.MapJourneyUnlocked)
        {
            session.ResumeRoad();
            return session.TryStartGateRoad();
        }

        PlaceId dest = plannedDest != session.Dock ? plannedDest : PickRoad(session);
        if (dest == session.Dock)
            return false;
        if (FarSea(dest) && seenTown[(int)dest] && !CarriesSaleFor(session, dest))
        {
            dest = LandRoad(session);
            if (dest == session.Dock || FarSea(dest))
                return false;
        }
        if (FillForLeg(session, dest, record))
            return true;
        if (HaulForLeg(session, dest, record))
            return true;
        if (HaulSpareWater(session, dest, record))
            return true;
        SupplyForecast forecast = session.ForecastRoad(dest, RoadPace.Steady);
        if (!LegCovered(session, dest, 1.3f))
        {
            PlaceId covered = CoveredRoad(session, session.Dock);
            if (covered != session.Dock && covered != dest)
            {
                dest = covered;
                plannedDest = dest;
                if (FillForLeg(session, dest, record))
                    return true;
                if (HaulForLeg(session, dest, record))
                    return true;
            }

            if (!LegCovered(session, dest, 1f))
            {
                if (ShouldSellForFill(session) && SellOneForFill(session, record))
                    return true;
                return WaitForSupplies(session, record);
            }
        }

        if (session.CanRest() && session.ActionPoints < session.ActionPointMax && style != Style.Reckless
            && style != Style.Planner && !RestWouldStrand(session))
        {
            session.TryRest();
            restedThisVisit = true;
            return true;
        }

        if (FillForLeg(session, dest, record))
            return true;
        if (HaulForLeg(session, dest, record))
            return true;
        if (!LegCovered(session, dest, 1f))
            return WaitForSupplies(session, record);

        session.ResumeRoad();
        if (record != null && record.Watch != null)
            record.Watch.NoteDepart(session, dest);
        return session.DepartTo(dest);
    }

    bool WaitForSupplies(CaravanSession session, PlaytestRecord record)
    {
        if (!restedThisVisit && !RestWouldStrand(session))
        {
            if (session.CanRest())
            {
                session.TryRest();
                restedThisVisit = true;
                return true;
            }

            if (session.ActionPoints >= session.ActionPointMax && SpendToUnlockRest(session, record))
                return true;
        }

        PlaceId dest = CoveredRoad(session, session.Dock);
        if (dest == session.Dock || !session.CanTakeRoad() || !LegCovered(session, dest, 1f))
            return false;
        if (FillForLeg(session, dest, record))
            return true;
        if (HaulForLeg(session, dest, record))
            return true;
        if (!LegCovered(session, dest, 1f))
            return false;
        session.ResumeRoad();
        if (record != null && record.Watch != null)
            record.Watch.NoteDepart(session, dest);
        return session.DepartTo(dest);
    }

    bool SpendToUnlockRest(CaravanSession session, PlaytestRecord record)
    {
        PlaceId scout = ScoutTarget(session);
        if (session.CanScoutMarket(scout) && session.TryScoutMarket(scout))
        {
            NoteTown(session, scout);
            return true;
        }

        if (session.CanSocialize() && session.TrySocialize())
        {
            NoteRumourShock(session);
            return true;
        }
        return false;
    }

    PlaceId LeastShortRoad(CaravanSession session)
    {
        IReadOnlyList<PlaceId> roads = session.RoadsOut();
        PlaceId best = session.Dock;
        float bestShort = float.MaxValue;
        float bestHours = float.MaxValue;
        float heldWater = session.WaterLitres + session.CargoOf(GoodId.Water) * EconomyRates.WaterLitresPerUnit;
        float heldFood = session.RationKg + session.CargoOf(GoodId.Rations) * EconomyRates.RationsKgPerUnit;
        for (int i = 0; i < roads.Count; i++)
        {
            PlaceId road = roads[i];
            if (RoadGraph.IsSea(session.Dock, road))
                continue;
            SupplyForecast forecast = session.ForecastRoad(road, RoadPace.Steady);
            float waterShort = forecast.WaterNeed - heldWater;
            float foodShort = forecast.RationNeed - heldFood;
            if (waterShort < 0f)
                waterShort = 0f;
            if (foodShort < 0f)
                foodShort = 0f;
            float shortfall = waterShort > foodShort ? waterShort : foodShort;
            float hours = RoadGraph.Hours(session.Dock, road);
            if (shortfall < bestShort - 0.001f || (shortfall <= bestShort + 0.001f && hours < bestHours))
            {
                bestShort = shortfall;
                bestHours = hours;
                best = road;
            }
        }

        return best;
    }

    bool RestWouldStrand(CaravanSession session)
    {
        if (session.CanFillWater() || session.CanFillFood())
            return false;
        float hours = TravelScale.TownRestHours;
        float day = EconomyRates.DayHours;
        if (day < 1f)
            day = 24f;
        float waterAfter = session.WaterLitres - session.DailyWater * hours / day;
        float foodAfter = session.RationKg - session.DailyRations * hours / day;
        bool coverNow = false;
        bool coverAfter = false;
        IReadOnlyList<PlaceId> roads = session.RoadsOut();
        for (int i = 0; i < roads.Count; i++)
        {
            if (RoadGraph.IsSea(session.Dock, roads[i]))
                continue;
            SupplyForecast forecast = session.ForecastRoad(roads[i], RoadPace.Steady);
            bool now = forecast.WaterNeed <= session.WaterLitres + session.CargoOf(GoodId.Water) * EconomyRates.WaterLitresPerUnit + 0.05f
                && forecast.RationNeed <= session.RationKg + session.CargoOf(GoodId.Rations) * EconomyRates.RationsKgPerUnit + 0.05f;
            bool after = forecast.WaterNeed <= waterAfter + session.CargoOf(GoodId.Water) * EconomyRates.WaterLitresPerUnit + 0.05f
                && forecast.RationNeed <= foodAfter + session.CargoOf(GoodId.Rations) * EconomyRates.RationsKgPerUnit + 0.05f;
            if (now)
                coverNow = true;
            if (after)
                coverAfter = true;
        }

        return coverNow && !coverAfter;
    }

    bool HaulSpareWater(CaravanSession session, PlaceId dest, PlaytestRecord record)
    {
        int destIndex = (int)dest;
        if (destIndex < 0 || destIndex >= seenWater.Length || !seenTown[destIndex] || seenWater[destIndex] > 0)
            return false;
        if (session.WaterLitres < session.KitWaterCapacity - 0.05f)
            return false;
        if (session.CargoOf(GoodId.Water) > 0)
            return false;
        if (!session.CanBuy(GoodId.Water))
            return false;
        int cost = session.DealBuy(GoodId.Water);
        if (session.Coin - cost < TwoFullRefills(session))
            return false;
        int stockBefore = session.StockOf(session.Dock, GoodId.Water);
        int before = session.Coin;
        if (!session.TryBuy(GoodId.Water))
            return false;
        int paid = before - session.Coin;
        record.MarketBuyCoin += paid;
        record.Goods.Add(CaravanSession.GoodName(GoodId.Water));
        boughtHere[(int)GoodId.Water] = true;
        if (record.Watch != null)
            record.Watch.NotePlayerBuy(session, GoodId.Water, paid, stockBefore);
        return true;
    }

    bool FillForLeg(CaravanSession session, PlaceId dest, PlaytestRecord record)
    {
        SupplyForecast forecast = session.ForecastRoad(dest, RoadPace.Steady);
        float waterTarget = session.KitWaterCapacity;
        float foodTarget = session.KitRationCapacity;
        if (forecast.WaterNeed * 1.3f > waterTarget)
            waterTarget = session.KitWaterCapacity;
        if (forecast.RationNeed * 1.3f > foodTarget)
            foodTarget = session.KitRationCapacity;

        if (session.WaterLitres < waterTarget - 0.05f && session.CanFillWater())
            return FillWater(session, record);
        if (session.RationKg < foodTarget - 0.05f && session.CanFillFood())
            return FillFood(session, record);
        return false;
    }

    bool HaulForLeg(CaravanSession session, PlaceId dest, PlaytestRecord record)
    {
        SupplyForecast forecast = session.ForecastRoad(dest, RoadPace.Steady);
        float waterNeed = forecast.WaterNeed * 1.3f;
        if (HeldWater(session) + 0.05f >= waterNeed && forecast.HaulWater <= 0)
            return false;
        if (session.WaterLitres < session.KitWaterCapacity - 0.05f && session.CanFillWater())
            return false;
        GoodId haul = GoodId.Water;
        if (!session.CanBuy(GoodId.Water))
        {
            if (!session.CanBuy(GoodId.SeaWater))
                return false;
            haul = GoodId.SeaWater;
        }

        int stockBefore = session.StockOf(session.Dock, haul);
        int before = session.Coin;
        if (!session.TryBuy(haul))
            return false;
        int paid = before - session.Coin;
        record.MarketBuyCoin += paid;
        record.Goods.Add(CaravanSession.GoodName(haul));
        boughtHere[(int)haul] = true;
        if (record.Watch != null)
            record.Watch.NotePlayerBuy(session, haul, paid, stockBefore);
        return true;
    }

    bool SellOneForFill(CaravanSession session, PlaytestRecord record)
    {
        return SellPickedCargo(session, record, true);
    }

    bool SellPickedCargo(CaravanSession session, PlaytestRecord record, bool mustSell)
    {
        GoodId pick = GoodId.Water;
        int pickRank = 99;
        bool found = false;
        for (int i = 0; i < session.CargoCount; i++)
        {
            GoodId good = session.CargoGoodAt(i);
            if (!session.CanSell(good))
                continue;
            bool kit = good == GoodId.Water || good == GoodId.Rations || good == GoodId.SeaWater;
            int here = session.SellValue(session.Dock, good);
            int known = KnownSale(session, good);
            bool keepBetter = known > here;
            int rank;
            if (!kit && !keepBetter)
                rank = 0;
            else if (!kit && mustSell)
                rank = 1;
            else if (mustSell)
                rank = 2;
            else
                continue;
            if (!found || rank < pickRank)
            {
                found = true;
                pick = good;
                pickRank = rank;
            }
        }

        if (!found)
            return false;
        int stockBefore = session.StockOf(session.Dock, pick);
        int before = session.Coin;
        bool hadBuyLow = session.AchievementUnlocked(RunAchievements.BuyLow);
        if (!session.TrySell(pick))
            return false;
        int gained = session.Coin - before;
        record.MarketSellCoin += gained;
        record.Goods.Add(CaravanSession.GoodName(pick));
        soldHere[(int)pick] = true;
        if (gained > 0)
            record.TradeLoop = true;
        if (!hadBuyLow && session.AchievementUnlocked(RunAchievements.BuyLow))
            record.BuyLowMarket = true;
        if (record.Watch != null)
            record.Watch.NotePlayerSell(session, pick, gained, stockBefore);
        return true;
    }

    static bool HasSellableCargo(CaravanSession session)
    {
        for (int i = 0; i < session.CargoCount; i++)
        {
            if (session.CanSell(session.CargoGoodAt(i)))
                return true;
        }

        return false;
    }

    PlaceId CoveredRoad(CaravanSession session, PlaceId fallback)
    {
        IReadOnlyList<PlaceId> roads = session.RoadsOut();
        PlaceId best = session.Dock;
        float bestHours = float.MaxValue;
        for (int i = 0; i < roads.Count; i++)
        {
            PlaceId road = roads[i];
            if (RoadGraph.IsSea(session.Dock, road))
                continue;
            if (!LegCovered(session, road, 1f) && !CanCoverAfterFill(session, road))
                continue;
            float hours = RoadGraph.Hours(session.Dock, road);
            if (hours < bestHours)
            {
                bestHours = hours;
                best = road;
            }
        }

        if (best != session.Dock)
            return best;
        return fallback;
    }

    PlaceId LandRoad(CaravanSession session)
    {
        IReadOnlyList<PlaceId> roads = session.RoadsOut();
        PlaceId best = session.Dock;
        float bestScore = float.NegativeInfinity;
        for (int i = 0; i < roads.Count; i++)
        {
            if (RoadGraph.IsSea(session.Dock, roads[i]))
                continue;
            float score = RoadScore(session, roads[i]);
            if (score > bestScore)
            {
                bestScore = score;
                best = roads[i];
            }
        }

        return best;
    }

    static bool FarSea(PlaceId place)
    {
        return place == PlaceId.Neth || place == PlaceId.Rukh;
    }

    static bool CarriesSaleFor(CaravanSession session, PlaceId place)
    {
        for (int i = 0; i < session.CargoCount; i++)
        {
            GoodId good = session.CargoGoodAt(i);
            if (good == GoodId.Water || good == GoodId.Rations)
                continue;
            if (good == GoodId.SeaWater)
            {
                if (EconomyCatalog.Buys(place, GoodId.SeaWater))
                    return true;
                continue;
            }

            if (EconomyCatalog.Buys(place, good) && !EconomyCatalog.IsContraband(place, good))
                return true;
        }

        return false;
    }

    static PlaceId ShortestRoad(CaravanSession session)
    {
        System.Collections.Generic.IReadOnlyList<PlaceId> roads = session.RoadsOut();
        PlaceId best = roads.Count > 0 ? roads[0] : session.Dock;
        float bestHours = float.MaxValue;
        for (int i = 0; i < roads.Count; i++)
        {
            if (RoadGraph.IsSea(session.Dock, roads[i]))
                continue;
            float hours = RoadGraph.Hours(session.Dock, roads[i]);
            if (hours < bestHours)
            {
                bestHours = hours;
                best = roads[i];
            }
        }

        if (best == session.Dock && roads.Count > 0)
            best = roads[0];

        return best;
    }

    bool BestLoadPlan(CaravanSession session, out PlaceId hop, out PlaceId sale, out GoodId good)
    {
        hop = session.Dock;
        sale = session.Dock;
        good = GoodId.Water;
        float best = float.NegativeInfinity;
        bool found = false;
        IReadOnlyList<PlaceId> roads = session.RoadsOut();
        for (int i = 0; i < roads.Count; i++)
        {
            PlaceId road = roads[i];
            if (RoadGraph.IsSea(session.Dock, road))
                continue;
            ConsiderPlan(session, road, road, ref found, ref best, ref hop, ref sale, ref good);
            IReadOnlyList<PlaceId> far = RoadGraph.Neighbors(road);
            for (int n = 0; n < far.Count; n++)
            {
                PlaceId dest = far[n];
                if (dest == session.Dock || dest == road)
                    continue;
                if (!session.HasPriceMemory(dest))
                    continue;
                ConsiderPlan(session, road, dest, ref found, ref best, ref hop, ref sale, ref good);
            }
        }

        return found;
    }

    void ConsiderPlan(CaravanSession session, PlaceId hop, PlaceId sale, ref bool found, ref float best, ref PlaceId bestHop, ref PlaceId bestSale, ref GoodId bestGood)
    {
        GoodId next;
        float profit;
        if (!SimulateLoad(session, hop, sale, out next, out profit))
            return;
        float hours = RoadGraph.Hours(session.Dock, hop);
        if (sale != hop)
            hours += RoadGraph.Hours(hop, sale);
        if (hours < 1f)
            hours = 1f;
        float perDay = profit / (hours / 24f);
        if (!found || perDay > best)
        {
            found = true;
            best = perDay;
            bestHop = hop;
            bestSale = sale;
            bestGood = next;
        }
    }

    bool SimulateLoad(CaravanSession session, PlaceId hop, PlaceId sale, out GoodId next, out float profit)
    {
        next = GoodId.Water;
        profit = 0f;
        if (!session.HasPriceMemory(sale) && sale != session.Dock)
            return false;

        int space = session.CargoSpaceCap - session.CargoSpace();
        int weight = session.CargoWeightCap - session.CargoWeight();
        int coin = session.Coin - SupplyCost(session, hop);
        if (coin < 0)
            coin = 0;
        float hours = RoadGraph.Hours(session.Dock, hop);
        if (sale != hop)
            hours += RoadGraph.Hours(hop, sale);
        string weather = session.WeatherForecast(hop).ToString();
        string biome = TravelEvents.Biome(session.Dock, hop, 0.5f);
        float spread = session.MerchantSpread();
        int[] stock = new int[WorldIds.GoodCount];
        for (int i = 0; i < stock.Length; i++)
            stock[i] = session.StockOf(session.Dock, (GoodId)i);

        profit += HeldSale(session, sale, weather, biome, hours);
        bool any = false;
        int guard = 0;
        int[] taken = new int[WorldIds.GoodCount];
        while (guard < 64 && space > 0 && weight > 0 && coin > 0)
        {
            guard++;
            GoodId pick = GoodId.Water;
            int pickBuy = 0;
            float pickMargin = 0f;
            bool pickFound = false;
            for (int i = 0; i < WorldIds.GoodCount; i++)
            {
                GoodId candidate = (GoodId)i;
                if (candidate == GoodId.Rations || candidate == GoodId.Water)
                    continue;
                if (soldHere[i])
                    continue;
                if (stock[i] <= 0)
                    continue;
                int needSpace = EconomyCatalog.Space(candidate);
                int needWeight = EconomyCatalog.Weight(candidate);
                if (needSpace > space || needWeight > weight)
                    continue;
                int salePrice = ClimbingSale(session, sale, candidate, session.CargoOf(candidate) + taken[i]);
                if (salePrice < 0)
                    salePrice = SaleAt(session, sale, candidate);
                if (salePrice < 0)
                    continue;
                int buy = SimBuy(session, candidate, stock[i], spread);
                if (buy <= 0 || buy > coin)
                    continue;
                float remain = RemainAfterDecay(candidate, weather, biome, hours);
                float net = salePrice * remain - buy;
                if (salePrice < buy)
                    continue;
                if (!pickFound || net > pickMargin)
                {
                    pickFound = true;
                    pick = candidate;
                    pickBuy = buy;
                    pickMargin = net;
                }
            }

            if (!pickFound)
                break;
            if (!any)
                next = pick;
            any = true;
            profit += pickMargin;
            coin -= pickBuy;
            space -= EconomyCatalog.Space(pick);
            weight -= EconomyCatalog.Weight(pick);
            stock[(int)pick]--;
            taken[(int)pick]++;
        }

        profit -= SupplyCost(session, hop);
        return any;
    }

    int SaleAt(CaravanSession session, PlaceId sale, GoodId good)
    {
        int price = DestSale(session, sale, good);
        if (style == Style.Smuggler && LegalSource(session.Dock, good))
        {
            int tavern = DestTavernPay(session, sale, good);
            if (tavern > price)
                price = tavern;
        }

        return price;
    }

    float HeldSale(CaravanSession session, PlaceId sale, string weather, string biome, float hours)
    {
        float sum = 0f;
        for (int i = 0; i < session.CargoCount; i++)
        {
            GoodId good = session.CargoGoodAt(i);
            if (good == GoodId.Water || good == GoodId.Rations)
                continue;
            int price = SaleAt(session, sale, good);
            if (price < 0)
                continue;
            sum += price * session.CargoIntegrityAt(i) * RemainAfterDecay(good, weather, biome, hours);
        }

        return sum;
    }

    static float RemainAfterDecay(GoodId good, string weather, string biome, float hours)
    {
        float rate = EconomyCatalog.DecayRatePerHour(good, weather, biome);
        float remain = 1f - rate * hours;
        if (remain < 0f)
            remain = 0f;
        return remain;
    }

    int SimBuy(CaravanSession session, GoodId good, int stock, float spread)
    {
        GoodId shelf = good == GoodId.SeaWater ? GoodId.Water : good;
        int after = stock - 1;
        if (after < 0)
            after = 0;
        int quote = session.QuoteAtStock(session.Dock, shelf, after);
        int ask = (int)Math.Round(quote * (1f + spread));
        if (ask < 1)
            ask = 1;
        return ask;
    }

    int SupplyCost(CaravanSession session, PlaceId hop)
    {
        SupplyForecast forecast = session.ForecastRoad(hop, RoadPace.Steady);
        float waterNeed = forecast.WaterNeed * 1.3f;
        int cost = 0;
        int waterPrice = session.BuyCost(session.Dock, GoodId.Water);
        if (waterPrice < 1)
            waterPrice = 8;
        int foodPrice = session.BuyCost(session.Dock, GoodId.Rations);
        if (foodPrice < 1)
            foodPrice = 8;
        if (session.WaterLitres < session.KitWaterCapacity - 0.05f)
            cost += UnitsToFill(session.KitWaterCapacity - session.WaterLitres, EconomyRates.WaterLitresPerUnit) * waterPrice;
        if (session.RationKg < session.KitRationCapacity - 0.05f)
            cost += UnitsToFill(session.KitRationCapacity - session.RationKg, EconomyRates.RationsKgPerUnit) * foodPrice;
        float fullWater = session.KitWaterCapacity + session.CargoOf(GoodId.Water) * EconomyRates.WaterLitresPerUnit;
        if (fullWater < waterNeed)
        {
            int haul = UnitsToFill(waterNeed - fullWater, EconomyRates.WaterLitresPerUnit);
            int cargoPrice = session.DealBuy(GoodId.Water);
            if (cargoPrice < 1)
                cargoPrice = waterPrice;
            cost += haul * cargoPrice;
        }

        return cost;
    }

    static float HeldWater(CaravanSession session)
    {
        return session.WaterLitres + session.CargoOf(GoodId.Water) * EconomyRates.WaterLitresPerUnit;
    }

    static float HeldFood(CaravanSession session)
    {
        return session.RationKg + session.CargoOf(GoodId.Rations) * EconomyRates.RationsKgPerUnit;
    }

    static bool LegCovered(CaravanSession session, PlaceId dest, float pad)
    {
        if (dest == session.Dock)
            return false;
        SupplyForecast forecast = session.ForecastRoad(dest, RoadPace.Steady);
        float waterNeed = forecast.WaterNeed * pad;
        float foodNeed = forecast.RationNeed * pad;
        return HeldWater(session) + 0.05f >= waterNeed && HeldFood(session) + 0.05f >= foodNeed;
    }

    static bool CanCoverAfterFill(CaravanSession session, PlaceId dest)
    {
        if (dest == session.Dock)
            return false;
        SupplyForecast forecast = session.ForecastRoad(dest, RoadPace.Steady);
        float water = session.KitWaterCapacity + session.CargoOf(GoodId.Water) * EconomyRates.WaterLitresPerUnit;
        float food = session.KitRationCapacity + session.CargoOf(GoodId.Rations) * EconomyRates.RationsKgPerUnit;
        if (food + 0.05f < forecast.RationNeed)
            return false;
        if (water + 0.05f >= forecast.WaterNeed)
            return true;
        int space = session.CargoSpaceCap - session.CargoSpace();
        int weight = session.CargoWeightCap - session.CargoWeight();
        int need = UnitsToFill(forecast.WaterNeed - water, EconomyRates.WaterLitresPerUnit);
        int waterSpace = EconomyCatalog.Space(GoodId.Water);
        int waterWeight = EconomyCatalog.Weight(GoodId.Water);
        if (waterSpace < 1)
            waterSpace = 1;
        if (waterWeight < 1)
            waterWeight = 1;
        int fit = space / waterSpace;
        int fitWeight = weight / waterWeight;
        if (fitWeight < fit)
            fit = fitWeight;
        return fit >= need;
    }

    static bool IsWeatherCard(string id)
    {
        EncounterCard card = EncounterCards.Find(id);
        if (card == null)
            return false;
        if (string.Equals(card.trigger, "weather", StringComparison.Ordinal))
            return true;
        return card.draw != null && string.Equals(card.draw.trigger, "weather", StringComparison.Ordinal);
    }

    static void NoteTrigger(string id, PlaytestRecord record)
    {
        EncounterCard card = EncounterCards.Find(id);
        string trigger = "";
        if (card != null)
        {
            trigger = card.trigger ?? "";
            if (string.IsNullOrEmpty(trigger) && card.draw != null)
                trigger = card.draw.trigger ?? "";
        }

        bool transition = card != null && card.draw != null && card.draw.transitions != null && card.draw.transitions.Length > 0;
        if (transition)
            record.TriggerTransition++;
        else if (trigger == "weather")
            record.TriggerWeather++;
        else if (trigger == "biome")
            record.TriggerBiome++;
        else if (trigger == "rival")
            record.TriggerRival++;
        else
            record.TriggerScripted++;
    }

    int WeatherGuardChoice(CaravanSession session)
    {
        if (!IsWeatherCard(session.EncounterId))
            return -1;
        EncounterCard card = EncounterCards.Find(session.EncounterId);
        if (card == null || card.choices == null)
            return -1;
        int pick = -1;
        float bestFactor = 2f;
        int bestAp = 99;
        for (int i = 0; i < card.choices.Length; i++)
        {
            if (!session.CanChooseEncounter(i))
                continue;
            DecayGuard guard = ChoiceGuard(card.choices[i]);
            if (guard == null)
                continue;
            int protectedValue = ProtectedCargo(session, guard);
            int cost = GuardCost(session, card.choices[i]);
            if (protectedValue <= cost)
                continue;
            int ap = card.choices[i] != null ? card.choices[i].apCost : 0;
            if (guard.factor < bestFactor - 0.001f || (Math.Abs(guard.factor - bestFactor) < 0.001f && ap < bestAp))
            {
                pick = i;
                bestFactor = guard.factor;
                bestAp = ap;
            }
        }

        return pick;
    }

    static DecayGuard ChoiceGuard(EncounterChoice choice)
    {
        if (choice == null || choice.outcomes == null)
            return null;
        for (int i = 0; i < choice.outcomes.Length; i++)
        {
            EncounterOutcome outcome = choice.outcomes[i];
            if (outcome != null && outcome.effects != null && outcome.effects.decayGuard != null)
                return outcome.effects.decayGuard;
        }

        return null;
    }

    static int ProtectedCargo(CaravanSession session, DecayGuard guard)
    {
        int sum = 0;
        for (int i = 0; i < session.CargoCount; i++)
        {
            GoodId good = session.CargoGoodAt(i);
            if (!GuardHits(guard, good))
                continue;
            int value = session.SellValueAt(i);
            if (value < 1)
                value = EconomyCatalog.BasePrice(good);
            sum += value;
        }

        return sum;
    }

    static bool GuardHits(DecayGuard guard, GoodId good)
    {
        if (guard.types == null || guard.types.Length == 0)
            return true;
        string kind = EconomyCatalog.DecayTypeOf(good).ToString();
        for (int i = 0; i < guard.types.Length; i++)
        {
            if (string.Equals(guard.types[i], kind, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    static int GuardCost(CaravanSession session, EncounterChoice choice)
    {
        if (choice == null || choice.outcomes == null || choice.outcomes.Length == 0 || choice.outcomes[0] == null || choice.outcomes[0].effects == null)
            return 0;
        EncounterEffects effects = choice.outcomes[0].effects;
        int cost = 0;
        if (effects.coin < 0)
            cost -= effects.coin;
        if (effects.rationKg < 0f || effects.rationDays < 0f)
        {
            int food = session.BuyCost(session.Dock, GoodId.Rations);
            if (food < 1)
                food = 8;
            cost += food;
        }

        return cost;
    }

    PlaceId PickRoad(CaravanSession session)
    {
        IReadOnlyList<PlaceId> roads = session.RoadsOut();
        if (roads.Count == 0)
            return session.Dock;

        PlaceId supply = SupplyGoal(session);
        if (supply != session.Dock)
        {
            PlaceId hop = NextHop(session.Dock, supply);
            if (hop != session.Dock && !session.ForecastRoad(hop, RoadPace.Steady).Red)
                return hop;
        }

        PlaceId goal = Goal(session);
        if (goal != session.Dock)
        {
            PlaceId hop = NextHop(session.Dock, goal);
            if (hop != session.Dock && !session.ForecastRoad(hop, RoadPace.Steady).Red)
                return hop;
        }

        bool anyCover = false;
        for (int i = 0; i < roads.Count; i++)
        {
            if (!session.ForecastRoad(roads[i], RoadPace.Steady).Red)
            {
                anyCover = true;
                break;
            }
        }

        PlaceId best = roads[0];
        float bestScore = float.NegativeInfinity;
        for (int i = 0; i < roads.Count; i++)
        {
            PlaceId road = roads[i];
            if (anyCover && session.ForecastRoad(road, RoadPace.Steady).Red)
                continue;
            float score = RoadScore(session, road);
            if (score > bestScore)
            {
                bestScore = score;
                best = road;
            }
        }

        return best;
    }

    PlaceId SupplyGoal(CaravanSession session)
    {
        bool waterBlocked = session.WaterLitres < FillWaterTarget(session) - 0.05f
            && !session.CanFillWater() && session.Coin < session.BuyCost(session.Dock, GoodId.Water);
        bool foodBlocked = session.RationKg < FillFoodTarget(session) - 0.05f
            && !session.CanFillFood() && session.Coin < session.BuyCost(session.Dock, GoodId.Rations);
        if (!waterBlocked && !foodBlocked)
            return session.Dock;

        PlaceId best = session.Dock;
        int bestHops = 99;
        for (int i = 0; i < WorldIds.PlaceCount; i++)
        {
            if (!seenTown[i] || i == (int)session.Dock)
                continue;
            bool helps = (waterBlocked && seenWater[i] > 0) || (foodBlocked && seenFood[i] > 0);
            if (!helps)
                continue;
            int hops = RoadGraph.Hops(session.Dock, (PlaceId)i);
            if (hops > 0 && hops < bestHops)
            {
                bestHops = hops;
                best = (PlaceId)i;
            }
        }

        return best;
    }

    PlaceId Goal(CaravanSession session)
    {
        if (style == Style.Sarn)
        {
            if (session.OwnedMapPieces >= 5)
                return PlaceId.Westmark;
            PlaceId city = NextHeirloomCity(session);
            if (city != session.Dock)
                return city;
        }

        if (style == Style.Smuggler)
        {
            GoodId banned = CarriedBanned(session);
            if (banned != GoodId.Water)
                return NearestBannedTown(session, banned);
            return NextSource(session);
        }

        PlaceId saleTown;
        int price;
        GoodId cargo = BestCargo(session);
        if (cargo != GoodId.Rations && BestOtherSale(session, cargo, out saleTown, out price) && saleTown != session.Dock)
            return saleTown;

        for (int i = 0; i < WorldIds.PlaceCount; i++)
        {
            if (seenTown[i])
                continue;
            return (PlaceId)i;
        }

        return session.Dock;
    }

    float RoadScore(CaravanSession session, PlaceId road)
    {
        float hours = RoadGraph.Hours(session.Dock, road);
        if (hours < 0.01f)
            hours = 0.01f;
        float score = seenTown[(int)road] ? 0f : 8f;
        if (style == Style.Reckless)
            score += 20f / hours;
        else
            score += 6f / hours;
        if (style == Style.Cautious)
        {
            WeatherKind weather = session.WeatherForecast(road);
            if (weather == WeatherKind.Sandstorm)
                score -= 6f;
            else if (weather == WeatherKind.Heat)
                score -= 3f;
        }

        return score;
    }

    bool ChooseEvent(CaravanSession session, PlaytestRecord record)
    {
        if (!string.IsNullOrEmpty(session.EncounterId))
        {
            record.Events.Add(session.EncounterId);
            NoteTrigger(session.EncounterId, record);
        }
        int count = session.EncounterChoiceCount;
        if (count <= 0)
        {
            session.ContinueEncounter();
            return true;
        }

        int guard = WeatherGuardChoice(session);
        if (guard >= 0)
        {
            int ap = ChoiceAp(session.EncounterChoiceHint(guard) ?? "");
            if (ap <= 0)
                record.Guard0++;
            else if (ap == 1)
                record.Guard1++;
            else
                record.Guard2++;
            int beforeGuard = session.Coin;
            session.ChooseEncounter(guard);
            record.EventCoin += session.Coin - beforeGuard;
            return true;
        }

        if (IsWeatherCard(session.EncounterId))
            record.Guard0++;

        int pick = -1;
        int best = int.MinValue;
        int freeSupply = int.MinValue;
        bool freeHarsh = false;
        for (int i = 0; i < count; i++)
        {
            if (!session.CanChooseEncounter(i))
                continue;
            string hint = session.EncounterChoiceHint(i) ?? "";
            if (ChoiceAp(hint) > 0)
                continue;
            string text = ((session.EncounterChoiceLabel(i) ?? "") + " " + hint).ToLowerInvariant();
            int supply = SupplyScore(text);
            if (supply > freeSupply)
                freeSupply = supply;
            if (HarshLoss(text))
                freeHarsh = true;
        }

        if (freeSupply == int.MinValue)
            freeHarsh = true;
        bool tight = session.RationKg < session.DailyRations * 2f || session.WaterLitres < session.DailyWater * 2f;
        for (int i = 0; i < count; i++)
        {
            if (!session.CanChooseEncounter(i))
                continue;
            int score = EventScore(session, i, freeSupply, freeHarsh, tight);
            if (score > best)
            {
                best = score;
                pick = i;
            }
        }

        if (pick < 0)
            return false;
        int before = session.Coin;
        session.ChooseEncounter(pick);
        record.EventCoin += session.Coin - before;
        return true;
    }

    int EventScore(CaravanSession session, int index, int freeSupply, bool freeHarsh, bool tight)
    {
        string label = session.EncounterChoiceLabel(index) ?? "";
        string hint = session.EncounterChoiceHint(index) ?? "";
        string text = (label + " " + hint).ToLowerInvariant();
        int score = 0;
        bool risky = text.Contains("may") || text.Contains("risk") || text.Contains("hurt");
        bool safe = text.Contains("safe") || text.Contains("wait") || text.Contains("careful") || text.Contains("slow")
            || text.Contains("nothing");
        int supply = SupplyScore(text);
        int ap = ChoiceAp(hint);
        bool free = hint.Contains("Free with");
        score += supply * (tight || freeHarsh ? 5 : 3);
        if (style == Style.Reckless)
        {
            score += risky ? 2 : 0;
            score += text.Contains("shortcut") || text.Contains("fast") ? 3 : 0;
        }
        else
        {
            score += safe ? 2 : 0;
            score -= risky ? 2 : 0;
        }

        if (free)
            score += 4;
        if (text.Contains("day's rations") || text.Contains("days' rations") || text.Contains("day of rations"))
            score -= tight ? 16 : 8;

        if (ap > 0 && !free)
        {
            int left = session.ActionPoints - ap;
            if (tight || freeHarsh)
            {
                score -= ap;
                if (supply > freeSupply)
                    score += 6;
            }
            else
            {
                score -= ap * 6;
                if (left < 2)
                    score -= 40;
                else if (ap == 1 && supply >= freeSupply + 4)
                    score += 8;
            }
        }

        return score;
    }

    static int ChoiceAp(string hint)
    {
        if (string.IsNullOrEmpty(hint))
            return 0;
        if (hint.StartsWith("2 AP"))
            return 2;
        if (hint.StartsWith("1 AP"))
            return 1;
        return 0;
    }

    static bool HarshLoss(string text)
    {
        return text.Contains("a lot") || text.Contains("lose most") || text.Contains("most of")
            || text.Contains("nearly half");
    }

    static int SupplyScore(string text)
    {
        int score = 0;
        if (text.Contains("no water") || text.Contains("no rations") || text.Contains("lose no")
            || text.Contains("lose nothing") || text.Contains("nothing else is lost"))
            score += 8;
        if (text.Contains("only a few") || text.Contains("only a little") || text.Contains("least")
            || text.Contains("very little"))
            score += 6;
        if (text.Contains("lose less") || text.Contains("less water") || text.Contains("less ration"))
            score += 4;
        if (text.Contains("get water") || text.Contains("fill every") || text.Contains("good amount of water"))
            score += 6;
        if (text.Contains("a lot") || text.Contains("lose most") || text.Contains("most of"))
            score -= 8;
        if (text.Contains("run short"))
            score -= 4;
        if (text.Contains("day's rations") || text.Contains("days' rations") || text.Contains("day of rations"))
            score -= 6;
        if (text.Contains("half a day") || text.Contains("half a day's"))
            score -= 3;
        if (text.Contains("lose water") || text.Contains("lose some") || text.Contains("lose rations"))
            score -= 3;
        return score;
    }

    bool MaybeHaggle(CaravanSession session, PlaytestRecord record, int coin)
    {
        if (session.HagglePending || !session.CanHaggle())
            return false;
        if (style == Style.Reckless || style == Style.Planner)
            return false;
        if (coin < 20 && style != Style.Greedy)
            return false;
        if (!session.TryHaggle())
            return false;
        record.HaggleUses++;
        return true;
    }

    static void NoteHaggleSave(CaravanSession session, PlaytestRecord record)
    {
        string notice = session.HaggleNotice();
        const string prefix = "Haggle saved ";
        if (string.IsNullOrEmpty(notice) || !notice.StartsWith(prefix))
            return;
        int coin;
        string number = notice.Substring(prefix.Length).Replace(" coin", "");
        if (int.TryParse(number, out coin) && coin > 0)
            record.HaggleSaved += coin;
    }

    static void NoteInspection(string notice, PlaytestRecord record)
    {
        string text = notice.ToLowerInvariant();
        if (text.Contains("fine"))
        {
            record.Fines++;
            record.FineCoin += ReadFine(notice);
        }
        else if (text.Contains("take") || text.Contains("confisc"))
            record.Confiscations++;
    }

    static int ReadFine(string notice)
    {
        int at = notice.LastIndexOf("fine of ", StringComparison.OrdinalIgnoreCase);
        if (at < 0)
            return 0;
        int start = at + 8;
        int end = start;
        while (end < notice.Length && char.IsDigit(notice[end]))
            end++;
        int coin;
        return int.TryParse(notice.Substring(start, end - start), out coin) ? coin : 0;
    }

    static void NoteAgents(CaravanSession session, PlaytestRecord record)
    {
        if (session.HagglerHired)
            record.Agents.Add("Haggler");
        if (session.SmugglerHired)
            record.Agents.Add("Smuggler");
        if (session.SurvivalistHired)
            record.Agents.Add("Survivalist");
    }

    int KnownSale(CaravanSession session, GoodId good)
    {
        PlaceId town;
        int price;
        if (BestOtherSale(session, good, out town, out price))
            return price;
        return -1;
    }

    static bool BestOtherSale(CaravanSession session, GoodId good, out PlaceId town, out int price)
    {
        town = session.Dock;
        price = -1;
        bool found = false;
        for (int i = 0; i < WorldIds.PlaceCount; i++)
        {
            PlaceId place = (PlaceId)i;
            if (place == session.Dock || !session.HasPriceMemory(place))
                continue;
            if (!EconomyCatalog.Buys(place, good) || EconomyCatalog.IsContraband(place, good))
                continue;
            int sell = session.ShownSell(place, good);
            if (sell < 0)
                continue;
            if (!found || sell > price)
            {
                found = true;
                town = place;
                price = sell;
            }
        }

        return found;
    }

    int KnownTavernPay(CaravanSession session, GoodId good)
    {
        int best = -1;
        for (int i = 0; i < WorldIds.PlaceCount; i++)
        {
            PlaceId place = (PlaceId)i;
            if (!seenTown[i] || !EconomyCatalog.IsContraband(place, good))
                continue;
            int sell;
            PlaceId town;
            int days;
            if (session.BestSale(good, out town, out sell, out days) && town == place && sell > best)
                best = sell;
        }

        if (best > 0)
            return best;
        int legal = session.BuyCost(session.Dock, good);
        return legal > 0 ? legal + legal / 2 : -1;
    }

    static bool LegalSource(PlaceId place, GoodId good)
    {
        if (good == GoodId.DreamLotusNectar)
            return place == PlaceId.Ghorath;
        if (good == GoodId.SweetBliss)
            return place == PlaceId.Zamath;
        if (good == GoodId.EyesOfArkhul)
            return place == PlaceId.Neth;
        if (good == GoodId.CrimsonEyedMelonJuice)
            return place == PlaceId.Ghorath;
        return false;
    }

    static GoodId CarriedBanned(CaravanSession session)
    {
        for (int i = 0; i < session.CargoCount; i++)
        {
            GoodId good = session.CargoGoodAt(i);
            if (good == GoodId.DreamLotusNectar || good == GoodId.SweetBliss
                || good == GoodId.EyesOfArkhul || good == GoodId.CrimsonEyedMelonJuice)
                return good;
        }

        return GoodId.Water;
    }

    PlaceId NearestBannedTown(CaravanSession session, GoodId good)
    {
        PlaceId best = session.Dock;
        int bestHops = int.MaxValue;
        for (int i = 0; i < WorldIds.PlaceCount; i++)
        {
            PlaceId place = (PlaceId)i;
            if (!EconomyCatalog.IsContraband(place, good))
                continue;
            int hops = RoadGraph.Hops(session.Dock, place);
            if (hops >= 0 && hops < bestHops)
            {
                bestHops = hops;
                best = place;
            }
        }

        return best;
    }

    PlaceId NextSource(CaravanSession session)
    {
        if (session.Dock != PlaceId.Ghorath)
            return PlaceId.Ghorath;
        return PlaceId.Kharun;
    }

    PlaceId NextHeirloomCity(CaravanSession session)
    {
        PlaceId[] cities = { PlaceId.Kharun, PlaceId.Zamath, PlaceId.Thalor, PlaceId.Veythar, PlaceId.Ghorath };
        PlaceId best = session.Dock;
        int bestHops = int.MaxValue;
        for (int i = 0; i < cities.Length; i++)
        {
            int piece = i + 1;
            if (session.MapPieceOwned(piece))
                continue;
            int hops = RoadGraph.Hops(session.Dock, cities[i]);
            if (hops >= 0 && hops < bestHops)
            {
                bestHops = hops;
                best = cities[i];
            }
        }

        return best;
    }

    int NextHeirloomReserve(CaravanSession session)
    {
        for (int i = 1; i <= 5; i++)
        {
            if (!session.MapPieceOwned(i))
                return session.MapPieceListPrice(i);
        }

        return 0;
    }

    static GoodId BestCargo(CaravanSession session)
    {
        if (session.CargoCount <= 0)
            return GoodId.Rations;
        return session.CargoGoodAt(0);
    }

    static bool CargoTight(CaravanSession session)
    {
        return session.CargoSpace() >= session.CargoSpaceCap || session.CargoWeight() >= session.CargoWeightCap;
    }

    static int TwoFullRefills(CaravanSession session)
    {
        int water = session.BuyCost(session.Dock, GoodId.Water);
        int food = session.BuyCost(session.Dock, GoodId.Rations);
        if (water < 1)
            water = 8;
        if (food < 1)
            food = 8;
        int waterUnits = UnitsToFill(session.KitWaterCapacity, EconomyRates.WaterLitresPerUnit);
        int foodUnits = UnitsToFill(session.KitRationCapacity, EconomyRates.RationsKgPerUnit);
        return 2 * (water * waterUnits + food * foodUnits);
    }

    static int UnitsToFill(float capacity, float perUnit)
    {
        if (capacity <= 0f || perUnit <= 0f)
            return 1;
        int units = (int)Math.Ceiling(capacity / perUnit - 0.0001d);
        return units < 1 ? 1 : units;
    }

    static float Days(float hours)
    {
        return hours / 24f;
    }

    static PlaceId NextHop(PlaceId from, PlaceId to)
    {
        if (from == to)
            return from;
        var prev = new int[WorldIds.PlaceCount];
        for (int i = 0; i < prev.Length; i++)
            prev[i] = -1;
        var queue = new Queue<PlaceId>();
        queue.Enqueue(from);
        prev[(int)from] = (int)from;
        while (queue.Count > 0)
        {
            PlaceId at = queue.Dequeue();
            IReadOnlyList<PlaceId> next = RoadGraph.Neighbors(at);
            for (int i = 0; i < next.Count; i++)
            {
                PlaceId step = next[i];
                if (prev[(int)step] >= 0)
                    continue;
                prev[(int)step] = (int)at;
                if (step == to)
                {
                    PlaceId walk = to;
                    while (prev[(int)walk] != (int)from)
                        walk = (PlaceId)prev[(int)walk];
                    return walk;
                }

                queue.Enqueue(step);
            }
        }

        return from;
    }
}
