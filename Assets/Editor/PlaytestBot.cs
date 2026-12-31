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
        Sarn
    }

    readonly Style style;
    readonly Random rng;
    readonly bool[] seenTown = new bool[WorldIds.PlaceCount];
    readonly bool[] boughtHere = new bool[WorldIds.GoodCount];
    PlaceId tradeDock;
    int townActs;

    public PlaytestBot(Style style, int seed)
    {
        this.style = style;
        rng = new Random(seed * 397 ^ 0x51ED);
        seenTown[(int)PlaceId.Kharun] = true;
    }

    public Style PlayStyle
    {
        get { return style; }
    }

    public void NoteTown(PlaceId place)
    {
        int index = (int)place;
        if (index >= 0 && index < seenTown.Length)
            seenTown[index] = true;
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
            session.ChooseRoadPace(RoadPace.Steady);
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
            townActs = 0;
            for (int i = 0; i < boughtHere.Length; i++)
                boughtHere[i] = false;
        }

        townActs++;
        NoteTown(session.Dock);
        record.Towns.Add(CaravanSession.PlaceName(session.Dock));
        if (townActs > 36)
            return Depart(session);
        if (!string.IsNullOrEmpty(session.StableId))
            record.Mounts.Add(session.StableId);
        NoteAgents(session, record);

        if (NeedFill(session) || KitShort(session))
        {
            if (session.CanFillWater() && FillWater(session, record))
                return true;
            if (session.CanFillFood() && FillFood(session, record))
                return true;
            if (KitShort(session) && SellForFill(session, record))
                return true;
        }

        if (SellUnwanted(session, record))
            return true;
        if (SellTavern(session, record))
            return true;
        if (BuyGoods(session, record))
            return true;
        if (BuyHeirloom(session, record))
            return true;
        if (BuyMount(session, record))
            return true;
        if (Hire(session, record))
            return true;

        if (session.CanRest() && (WantRest(session) || session.ActionPoints < 2))
        {
            session.TryRest();
            return true;
        }

        if (session.CanSocialize() && WantTalk(session) && session.CanRest())
        {
            session.TrySocialize();
            return true;
        }

        if (WantScout(session) && session.CanRest())
        {
            PlaceId scout = ScoutTarget(session);
            if (session.CanScoutMarket(scout) && session.TryScoutMarket(scout))
            {
                NoteTown(scout);
                return true;
            }
        }

        return Depart(session);
    }

    bool NeedFill(CaravanSession session)
    {
        if (style == Style.Reckless)
            return Days(session.WaterSupplyHours) < 0.8f || Days(session.RationSupplyHours) < 0.8f;
        return session.WaterLitres < session.KitWaterCapacity - 0.05f
            || session.RationKg < session.KitRationCapacity - 0.05f;
    }

    bool KitShort(CaravanSession session)
    {
        return session.RationKg < session.DailyRations * 1.5f
            || session.WaterLitres < session.DailyWater * 1.5f;
    }

    bool SellForFill(CaravanSession session, PlaytestRecord record)
    {
        for (int i = 0; i < session.CargoCount; i++)
        {
            GoodId good = session.CargoGoodAt(i);
            if (!session.CanSell(good))
                continue;
            int before = session.Coin;
            if (!session.TrySell(good))
                continue;
            record.MarketSellCoin += session.Coin - before;
            record.Goods.Add(CaravanSession.GoodName(good));
            return true;
        }

        return false;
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
            if (good == GoodId.Water || good == GoodId.Rations || good == GoodId.SeaWater)
                continue;
            if (EconomyCatalog.IsContraband(session.Dock, good))
                continue;
            if (!session.CanSell(good))
                continue;
            if (boughtHere[(int)good] && !CargoTight(session) && !KitShort(session))
                continue;
            int here = session.SellValue(session.Dock, good);
            int known = KnownSale(session, good);
            bool dump = style == Style.Reckless || known < 0 || here >= known || CargoTight(session);
            if (!dump && style == Style.Sarn && session.OwnedMapPieces < 5)
                dump = here > 0;
            if (!dump)
                continue;
            if (MaybeHaggle(session, record, here))
                return true;
            int before = session.Coin;
            if (!session.TrySell(good))
                continue;
            record.MarketSellCoin += session.Coin - before;
            record.Goods.Add(CaravanSession.GoodName(good));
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
            int before = session.Coin;
            if (!session.TryTavernSell(good))
                continue;
            record.TavernSellCoin += session.Coin - before;
            record.Goods.Add(CaravanSession.GoodName(good));
            return true;
        }

        return false;
    }

    bool BuyGoods(CaravanSession session, PlaytestRecord record)
    {
        if (style == Style.Sarn && session.OwnedMapPieces < 5 && session.Coin >= NextHeirloomReserve(session) + FillReserve(session))
            return false;

        GoodId pick = GoodId.ShimmersteelJars;
        int best = 0;
        bool found = false;
        for (int i = 0; i < WorldIds.GoodCount; i++)
        {
            GoodId good = (GoodId)i;
            if (good == GoodId.Rations || good == GoodId.Water || good == GoodId.SeaWater)
                continue;
            if (!session.CanBuy(good))
                continue;
            int score = BuyScore(session, good);
            if (score <= 0)
                continue;
            if (!found || score > best)
            {
                found = true;
                best = score;
                pick = good;
            }
        }

        if (!found)
            return false;
        int cost = session.DealBuy(pick);
        if (session.Coin - cost < FillReserve(session))
            return false;
        if (MaybeHaggle(session, record, cost))
            return true;
        int before = session.Coin;
        if (!session.TryBuy(pick))
            return false;
        record.MarketBuyCoin += before - session.Coin;
        record.Goods.Add(CaravanSession.GoodName(pick));
        boughtHere[(int)pick] = true;
        NoteHaggleSave(session, record);
        return true;
    }

    int BuyScore(CaravanSession session, GoodId good)
    {
        int buy = session.BuyCost(session.Dock, good);
        if (style == Style.Smuggler && LegalSource(session.Dock, good))
        {
            int tavern = KnownTavernPay(session, good);
            if (tavern > buy)
                return tavern - buy + 40;
        }

        int sale = KnownSale(session, good);
        if (sale < 0)
        {
            if (style == Style.Greedy || style == Style.Sarn)
                return EconomyCatalog.IsProducer(session.Dock, good) ? 4 : 0;
            return 0;
        }

        int margin = sale - buy;
        if (style == Style.Cautious && margin < 8)
            return 0;
        if (style == Style.Reckless)
            return margin > 0 ? margin + 2 : 0;
        return margin;
    }

    bool BuyHeirloom(CaravanSession session, PlaytestRecord record)
    {
        int piece = session.MapPieceAtDock();
        if (piece <= 0 || !session.MapPieceOnSale(piece))
            return false;
        int price = session.MapPieceAsk(piece);
        if (price < 0 || session.Coin < price)
            return false;
        int keep = style == Style.Sarn ? FillReserve(session) : FillReserve(session) + 80;
        if (session.Coin - price < keep)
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
        if (style == Style.Cautious || style == Style.Reckless)
            return false;
        if (session.Day < 6 || session.Coin < 700)
            return false;
        if (!EconomyCatalog.IsCity(session.Dock))
            return false;
        string[] offers = session.CityOfferIds();
        string best = null;
        int bestSpace = session.CargoSpaceCap;
        for (int i = 0; i < offers.Length; i++)
        {
            string id = offers[i];
            if (string.IsNullOrEmpty(id) || session.MountOwned(id))
                continue;
            MountCatalog.Row row = MountCatalog.Find(id);
            if (row == null || row.cargoSpace < bestSpace)
                continue;
            if (!session.CanPayForMount(id) || !session.CargoFits(id))
                continue;
            int cost = session.MountCost(id);
            if (session.Coin - cost < FillReserve(session) + 40)
                continue;
            best = id;
            bestSpace = row.cargoSpace;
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
        if (session.Coin < cost || session.Coin - cost < FillReserve(session) + session.AgentWage(role) * 6)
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
            return false;
        if (style == Style.Cautious)
            return session.ActionPoints < session.ActionPointMax;
        return session.ActionPoints < 2;
    }

    bool WantTalk(CaravanSession session)
    {
        if (style == Style.Reckless)
            return false;
        return session.ActionPoints >= 2 && rng.Next(3) == 0;
    }

    bool WantScout(CaravanSession session)
    {
        return style != Style.Reckless && session.ActionPoints >= 2;
    }

    PlaceId ScoutTarget(CaravanSession session)
    {
        IReadOnlyList<PlaceId> roads = session.RoadsOut();
        PlaceId pick = roads.Count > 0 ? roads[0] : session.Dock;
        for (int i = 0; i < roads.Count; i++)
        {
            if (!seenTown[(int)roads[i]])
                return roads[i];
        }

        return pick;
    }

    bool Depart(CaravanSession session)
    {
        if (session.MapJourneyAtGate && session.MapJourneyUnlocked)
        {
            session.ChooseRoadPace(RoadPace.Steady);
            return session.TryStartGateRoad();
        }

        PlaceId dest = PickRoad(session);
        if (dest == session.Dock)
            return false;
        if (FarSea(dest) && seenTown[(int)dest] && !CarriesSaleFor(session, dest))
        {
            dest = LandRoad(session);
            if (dest == session.Dock || FarSea(dest))
                return false;
        }
        if (session.CanFillWater())
            return session.TryFillWater();
        if (session.CanFillFood())
            return session.TryFillFood();
        SupplyForecast forecast = session.ForecastRoad(dest, RoadPace.Steady);
        if (forecast.Red && style != Style.Reckless)
        {
            if (session.CanFillWater() || session.CanFillFood())
                return false;
            dest = ShortestRoad(session);
            if (FarSea(dest) && seenTown[(int)dest] && !CarriesSaleFor(session, dest))
                dest = LandRoad(session);
            forecast = session.ForecastRoad(dest, RoadPace.Steady);
            if (forecast.Red && style == Style.Cautious && (session.CanFillWater() || session.CanFillFood()))
                return false;
        }

        session.ChooseRoadPace(RoadPace.Steady);
        return session.DepartTo(dest);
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
            if (good == GoodId.Water || good == GoodId.Rations || good == GoodId.SeaWater)
                continue;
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

    PlaceId PickRoad(CaravanSession session)
    {
        IReadOnlyList<PlaceId> roads = session.RoadsOut();
        if (roads.Count == 0)
            return session.Dock;

        PlaceId goal = Goal(session);
        if (goal != session.Dock)
        {
            PlaceId hop = NextHop(session.Dock, goal);
            if (hop != session.Dock)
                return hop;
        }

        PlaceId best = roads[0];
        float bestScore = float.NegativeInfinity;
        for (int i = 0; i < roads.Count; i++)
        {
            PlaceId road = roads[i];
            float score = RoadScore(session, road);
            if (score > bestScore)
            {
                bestScore = score;
                best = road;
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
        int days;
        GoodId cargo = BestCargo(session);
        if (cargo != GoodId.Rations && session.BestSale(cargo, out saleTown, out price, out days) && saleTown != session.Dock)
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
            record.Events.Add(session.EncounterId);
        int count = session.EncounterChoiceCount;
        if (count <= 0)
        {
            session.ContinueEncounter();
            return true;
        }

        int pick = -1;
        int best = int.MinValue;
        for (int i = 0; i < count; i++)
        {
            if (!session.CanChooseEncounter(i))
                continue;
            int score = EventScore(session, i);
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

    int EventScore(CaravanSession session, int index)
    {
        string label = session.EncounterChoiceLabel(index) ?? "";
        string hint = session.EncounterChoiceHint(index) ?? "";
        string text = (label + " " + hint).ToLowerInvariant();
        int score = 0;
        bool risky = text.Contains("may") || text.Contains("risk") || text.Contains("lose") || text.Contains("hurt")
            || text.Contains("costs");
        bool safe = text.Contains("safe") || text.Contains("wait") || text.Contains("careful") || text.Contains("slow")
            || text.Contains("only a few") || text.Contains("nothing");
        bool supplyHit = text.Contains("ration") || text.Contains("water") || text.Contains("skin");
        if (style == Style.Cautious)
        {
            score += safe ? 6 : 0;
            score -= risky ? 8 : 0;
            score -= supplyHit ? 4 : 0;
            if (text.Contains("only a few") || text.Contains("least") || text.Contains("no water") || text.Contains("no rations"))
                score += 10;
            if (text.Contains("a lot") || text.Contains("run short"))
                score -= 10;
        }
        else if (style == Style.Reckless)
        {
            score += risky ? 5 : 0;
            score += hint.StartsWith("2 AP") ? 4 : 0;
            score += text.Contains("shortcut") || text.Contains("fast") ? 3 : 0;
        }
        else
        {
            score += hint.Contains("Free with") ? 4 : 0;
            if (text.Contains("only a few") || text.Contains("least") || text.Contains("no water") || text.Contains("no rations"))
                score += 8;
            if (text.Contains("a lot") || text.Contains("run short"))
                score -= 8;
            score -= supplyHit && text.Contains("day's rations") ? 5 : 0;
            score -= risky && style == Style.Sarn ? 2 : 0;
        }

        return score;
    }

    bool MaybeHaggle(CaravanSession session, PlaytestRecord record, int coin)
    {
        if (session.HagglePending || !session.CanHaggle())
            return false;
        if (style == Style.Reckless)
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
        int days;
        if (session.BestSale(good, out town, out price, out days))
            return price;
        return -1;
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

    static int FillReserve(CaravanSession session)
    {
        int water = session.BuyCost(session.Dock, GoodId.Water);
        int food = session.BuyCost(session.Dock, GoodId.Rations);
        if (water < 1)
            water = 8;
        if (food < 1)
            food = 8;
        int waterFills = session.WaterLitres < session.KitWaterCapacity - 0.05f ? 2 : 1;
        int foodFills = session.RationKg < session.KitRationCapacity - 0.05f ? 2 : 1;
        return water * waterFills + food * foodFills;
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
