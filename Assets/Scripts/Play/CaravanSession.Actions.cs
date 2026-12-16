using System;
using System.Collections.Generic;
using System.Text;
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
        public bool GeshSawTariff { get; private set; }
        public bool GeshSawPush { get; private set; }
        public bool GeshSawTavern { get; private set; }
        bool rumourActive;
        int rumourGood;
        int rumourTown;
        int rumourBuy;
        int rumourSell;
        int rumourExpiry;
        readonly List<RumourNote> rumourNotes = new List<RumourNote>();
        readonly List<string> messengerReports = new List<string>();
        readonly List<string> rumoursHeard = new List<string>();
        string swiftHeader = string.Empty;
        string swiftDemand = string.Empty;
        string swiftSupply = string.Empty;
        bool hagglePending;
        int haggleDock;
        string haggleSavedNotice = string.Empty;
        float pushHours;
        bool foragedThisCamp;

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

        public bool HagglePending
        {
            get { return HaggleLive(); }
        }

        public float PushHours
        {
            get { return pushHours; }
        }

        public string RumourLine()
        {
            PruneRumours();
            if (rumourNotes.Count == 0)
                return string.Empty;
            RumourNote note = rumourNotes[rumourNotes.Count - 1];
            if (!RumourFits(note))
                return string.Empty;
            return "Rumour: in " + PlaceName((PlaceId)note.Town)
                + ", " + GoodName((GoodId)note.Good)
                + " costs " + CoinSide(note.Buy)
                + " to buy and sells for " + CoinSide(note.Sell) + ".";
        }

        public int ActiveRumourCount()
        {
            PruneRumours();
            return rumourNotes.Count;
        }

        public string RumourBoardLine(int newestFirst)
        {
            PruneRumours();
            int index = rumourNotes.Count - 1 - newestFirst;
            if (index < 0 || index >= rumourNotes.Count)
                return string.Empty;
            RumourNote note = rumourNotes[index];
            if (!RumourFits(note))
                return string.Empty;
            int left = note.Expiry - Day;
            if (left < 0)
                left = 0;
            return "In " + PlaceName((PlaceId)note.Town)
                + ", " + GoodName((GoodId)note.Good)
                + " costs " + CoinSide(note.Buy)
                + " to buy and sells for " + CoinSide(note.Sell)
                + ". This holds for " + left + " more days.";
        }

        public bool CanSocialize()
        {
            return !Traveling && actionPoints >= GameConfig.Actions.socialize && HasSocialTarget();
        }

        public bool TrySocialize()
        {
            if (!CanSocialize())
                return false;
            var picks = new List<SocialPick>();
            CollectSocial(picks);
            if (picks.Count == 0)
                return false;
            int seed = runSeed;
            seed = unchecked(seed * 31 + Day);
            seed = unchecked(seed * 31 + Mathf.FloorToInt(Hour * 10f));
            seed = unchecked(seed * 31 + socializeDraw);
            socializeDraw++;
            var rng = new System.Random(seed);
            SocialPick pick = picks[rng.Next(picks.Count)];
            if (!TrySpend(GameConfig.Actions.socialize))
                return false;
            var town = (PlaceId)pick.Town;
            var good = (GoodId)pick.Good;
            RememberRumourGood(town, good);
            int rumourBuyPrice = QuoteBuy(town, good);
            int rumourSellPrice = QuoteSell(town, good);
            AddRumour(town, good, rumourBuyPrice, rumourSellPrice);
            HearRumour(town, good, rumourBuyPrice, rumourSellPrice);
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

        public string SwiftDemand
        {
            get { return swiftDemand ?? string.Empty; }
        }

        public string SwiftSupply
        {
            get { return swiftSupply ?? string.Empty; }
        }

        public string MessengerReportsBlock()
        {
            return NoteBlock("Messenger reports", messengerReports);
        }

        public string RumoursHeardBlock()
        {
            return NoteBlock("Rumours heard", rumoursHeard);
        }

        public bool TryScoutMarket(PlaceId place)
        {
            if (!CanScoutMarket(place))
                return false;
            SwiftPick pick;
            if (!RankSwift(place, out pick))
                return false;
            if (!TrySpend(GameConfig.Actions.scout))
                return false;
            CommitSwift(place, pick);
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

        public bool CanPush()
        {
            if (!Traveling || EncounterPending || DeathPending)
                return false;
            if (pushHours > 0.00001f)
                return false;
            return actionPoints >= PushCost();
        }

        public bool TryPush()
        {
            if (!CanPush())
                return false;
            if (!TrySpend(PushCost()))
                return false;
            pushHours = GameConfig.Travel.pushHours;
            GeshSawPush = true;
            if (pushHours < 0f)
                pushHours = 0f;
            ChosenPace = RoadPace.Steady;
            AwaitingPace = false;
            CampPending = false;
            HoldTravel = false;
            if (Pace <= 0)
                Pace = 1;
            Touch();
            NoteSpend();
            return true;
        }

        public bool SteadyVisible(int choice)
        {
            if (actionPoints < GameConfig.Actions.steady)
                return false;
            if (!EncounterPending || EncounterResolved || RestPending)
                return false;
            return Guarantee(choice) != null;
        }

        public bool TrySteady(int choice)
        {
            if (!SteadyVisible(choice))
                return false;
            EncounterOutcome target = Guarantee(choice);
            if (target == null || !TrySpend(GameConfig.Actions.steady))
                return false;
            CommitOutcome(target);
            NoteSpend();
            return true;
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
            return NetAt(Dock, unit.Good, unit.Integrity, TariffPercent(Dock), DealSpread());
        }

        internal int PricedBuy(PlaceId place, GoodId good)
        {
            if (HaggleLive() && place == Dock)
                return BuyPaidAt(place, good, TariffPercent(place), DealSpread());
            return BuyCost(place, good);
        }

        void ResetActions()
        {
            actionPoints = ActionMax();
            rumourNotes.Clear();
            MirrorNewestRumour();
            hagglePending = false;
            haggleDock = 0;
            haggleSavedNotice = string.Empty;
            pushHours = 0f;
            foragedThisCamp = false;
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

        void ClearPush()
        {
            pushHours = 0f;
        }

        string PaceForOdds()
        {
            if (pushHours > 0.00001f)
                return "Steady";
            if (ChosenPace == RoadPace.Rush)
                return "Rush";
            return ChosenPace.ToString();
        }

        float PushMoveSpeed()
        {
            float speed = GameConfig.Travel.pushSpeed;
            if (speed <= 0f)
                speed = TravelScale.Speed(RoadPace.Rush);
            return speed * MountPace();
        }

        static int PushCost()
        {
            int cost = GameConfig.Travel.pushCost;
            if (cost < 1)
                cost = 1;
            return cost;
        }

        void NoteSpend()
        {
            if (SaveNow != null)
                SaveNow(this);
        }

        void CaptureActions(RunSave save)
        {
            PruneRumours();
            MirrorNewestRumour();
            save.actionPointsKnown = true;
            save.actionPoints = actionPoints;
            save.rumourActive = rumourActive;
            save.rumourGood = rumourGood;
            save.rumourTown = rumourTown;
            save.rumourBuy = rumourBuy;
            save.rumourSell = rumourSell;
            save.rumourExpiry = rumourExpiry;
            save.rumours = RumourRows();
            save.hagglePending = hagglePending;
            save.haggleDock = haggleDock;
            save.pushHours = pushHours;
            save.foragedThisCamp = foragedThisCamp;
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

            rumourNotes.Clear();
            if (save != null && save.rumours != null)
            {
                for (int i = 0; i < save.rumours.Length; i++)
                {
                    RunSave.RumourRow row = save.rumours[i];
                    if (row == null)
                        continue;
                    var note = new RumourNote
                    {
                        Good = row.good,
                        Town = row.town,
                        Buy = row.buy,
                        Sell = row.sell,
                        Expiry = row.expiry
                    };
                    if (RumourKept(note))
                        rumourNotes.Add(note);
                }
            }
            else if (save != null && save.rumourActive)
            {
                var note = new RumourNote
                {
                    Good = save.rumourGood,
                    Town = save.rumourTown,
                    Buy = save.rumourBuy,
                    Sell = save.rumourSell,
                    Expiry = save.rumourExpiry
                };
                if (RumourKept(note) && Day < note.Expiry)
                    rumourNotes.Add(note);
            }

            MirrorNewestRumour();

            hagglePending = save != null && save.hagglePending;
            haggleDock = save == null ? 0 : save.haggleDock;
            if (haggleDock < 0 || haggleDock >= WorldIds.PlaceCount)
                hagglePending = false;

            pushHours = save == null ? 0f : save.pushHours;
            if (float.IsNaN(pushHours) || float.IsInfinity(pushHours) || pushHours < 0f)
                pushHours = 0f;
            float cap = GameConfig.Travel.pushHours;
            if (cap > 0f && pushHours > cap)
                pushHours = cap;
            foragedThisCamp = save != null && save.foragedThisCamp;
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
            if (hagglerHired && !hagglerParked)
                return GameConfig.Actions.haggleTravellingSpread;
            return GameConfig.Actions.haggleSpread;
        }

        bool HasSocialTarget()
        {
            int hops = GameConfig.Actions.rumourHops;
            if (hops < 1)
                return false;
            for (int place = 0; place < WorldIds.PlaceCount; place++)
            {
                int hop = RoadGraph.Hops(Dock, (PlaceId)place);
                if (hop < 1 || hop > hops)
                    continue;
                for (int good = 0; good < WorldIds.GoodCount; good++)
                {
                    if (SocialGood((PlaceId)place, (GoodId)good))
                        return true;
                }
            }

            return false;
        }

        void CollectSocial(List<SocialPick> picks)
        {
            int hops = GameConfig.Actions.rumourHops;
            for (int place = 0; place < WorldIds.PlaceCount; place++)
            {
                int hop = RoadGraph.Hops(Dock, (PlaceId)place);
                if (hop < 1 || hop > hops)
                    continue;
                for (int good = 0; good < WorldIds.GoodCount; good++)
                {
                    if (!SocialGood((PlaceId)place, (GoodId)good))
                        continue;
                    picks.Add(new SocialPick { Town = place, Good = good });
                }
            }
        }

        bool SocialGood(PlaceId place, GoodId good)
        {
            if (good == GoodId.Rations)
                return false;
            if (EconomyCatalog.IsContraband(place, good))
                return false;
            int buy = QuoteBuy(place, good);
            int sell = QuoteSell(place, good);
            return buy >= 0 || sell >= 0;
        }

        void RememberRumourGood(PlaceId place, GoodId good)
        {
            int index = (int)place;
            if (index < 0 || index >= townQuotes.Length)
                return;
            int goodIndex = (int)good;
            if (goodIndex < 0 || goodIndex >= WorldIds.GoodCount)
                return;
            TownQuote row = townQuotes[index];
            if (!row.Known)
            {
                row.Known = true;
                row.Day = Day;
                for (int i = 0; i < WorldIds.GoodCount; i++)
                {
                    row.Buy[i] = -1;
                    row.Sell[i] = -1;
                }
            }

            row.Buy[goodIndex] = QuoteBuy(place, good);
            row.Sell[goodIndex] = QuoteSell(place, good);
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

        EncounterOutcome Guarantee(int choice)
        {
            EncounterCard card = EncounterCards.Find(EncounterId);
            if (card == null || card.choices == null || choice < 0 || choice >= card.choices.Length)
                return null;
            EncounterOutcome[] outcomes = card.choices[choice].outcomes;
            if (outcomes == null)
                return null;
            int live = 0;
            for (int i = 0; i < outcomes.Length; i++)
            {
                if (LiveWeight(outcomes[i]))
                    live++;
            }

            if (live <= 1)
                return null;
            if (HasSkill("Guard") && BanditCard(card))
            {
                EncounterOutcome milderGood = null;
                EncounterOutcome firstGood = null;
                for (int i = 0; i < outcomes.Length; i++)
                {
                    EncounterOutcome outcome = outcomes[i];
                    if (!LiveWeight(outcome) || !GoodTone(outcome))
                        continue;
                    if (firstGood == null)
                        firstGood = outcome;
                    if (outcome.milder && milderGood == null)
                        milderGood = outcome;
                }

                return milderGood != null ? milderGood : firstGood;
            }

            EncounterOutcome milder = null;
            EncounterOutcome onlyGood = null;
            int goods = 0;
            bool flagged = false;
            for (int i = 0; i < outcomes.Length; i++)
            {
                EncounterOutcome outcome = outcomes[i];
                if (!LiveWeight(outcome))
                    continue;
                if (outcome.milder)
                {
                    flagged = true;
                    if (milder == null)
                        milder = outcome;
                }

                if (!GoodTone(outcome))
                    continue;
                goods++;
                if (onlyGood == null)
                    onlyGood = outcome;
            }

            if (milder != null)
                return milder;
            if (!flagged && goods == 1)
                return onlyGood;
            return null;
        }

        static bool LiveWeight(EncounterOutcome outcome)
        {
            return outcome != null && outcome.weight > 0;
        }

        static bool GoodTone(EncounterOutcome outcome)
        {
            return outcome != null && string.Equals(outcome.tone, "good", StringComparison.OrdinalIgnoreCase);
        }

        static bool BanditCard(EncounterCard card)
        {
            if (card == null)
                return false;
            if (string.Equals(card.kind, "bandits", StringComparison.OrdinalIgnoreCase))
                return true;
            if (string.Equals(card.category, "Bandits", StringComparison.OrdinalIgnoreCase))
                return true;
            if (card.requireRoadTags == null)
                return false;
            for (int i = 0; i < card.requireRoadTags.Length; i++)
            {
                if (string.Equals(card.requireRoadTags[i], "bandits", StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        struct SwiftPick
        {
            public GoodId Demand;
            public int Sell;
            public GoodId Supply;
            public int Buy;
        }

        bool RankSwift(PlaceId place, out SwiftPick pick)
        {
            pick = new SwiftPick();
            bool demand = false;
            bool supply = false;
            float demandCover = 0f;
            float supplyCover = 0f;
            for (int i = 0; i < WorldIds.GoodCount; i++)
            {
                GoodId good = (GoodId)i;
                if (good == GoodId.Rations)
                    continue;
                int stock = StockOf(place, good);
                float unit = EconomyCatalog.DayUnit(place, good);
                if (unit <= 0f)
                    unit = 1f;
                float cover = stock <= 0 ? 0f : stock / unit;
                if (EconomyCatalog.Buys(place, good))
                {
                    int price = QuoteSell(place, good);
                    if (price >= 0 && (!demand || cover < demandCover - 0.0001f || (SameCover(cover, demandCover) && price > pick.Sell)))
                    {
                        demand = true;
                        demandCover = cover;
                        pick.Demand = good;
                        pick.Sell = price;
                    }
                }

                if (stock <= 0 || EconomyCatalog.IsContraband(place, good))
                    continue;
                int buy = QuoteBuy(place, good);
                if (buy >= 0 && (!supply || cover > supplyCover + 0.0001f || (SameCover(cover, supplyCover) && buy < pick.Buy)))
                {
                    supply = true;
                    supplyCover = cover;
                    pick.Supply = good;
                    pick.Buy = buy;
                }
            }

            return demand && supply;
        }

        static bool SameCover(float cover, float other)
        {
            return Mathf.Abs(cover - other) <= 0.0001f;
        }

        void CommitSwift(PlaceId place, SwiftPick pick)
        {
            RememberTown(place);
            RememberSale(pick.Demand, pick.Sell, place);
            RememberBuy(pick.Supply, pick.Buy, place);
            string town = PlaceName(place);
            string demandName = GoodName(pick.Demand);
            string supplyName = GoodName(pick.Supply);
            swiftHeader = "Sand swift from " + town;
            swiftDemand = "Highest demand: " + demandName + ", sells for " + pick.Sell + " coin";
            swiftSupply = "Highest supply: " + supplyName + ", costs " + pick.Buy + " coin";
            messengerReports.Insert(0, WorldClock.Date(Day)
                + " · Sand swift from " + town
                + ": highest demand " + demandName + " (sells " + pick.Sell
                + "), highest supply " + supplyName + " (costs " + pick.Buy + ").");
        }

        void HearRumour(PlaceId town, GoodId good, int buy, int sell)
        {
            rumoursHeard.Insert(0, WorldClock.Date(Day)
                + ": in " + PlaceName(town)
                + ", " + GoodName(good)
                + " costs " + CoinSide(buy)
                + " to buy and sells for " + CoinSide(sell) + ".");
        }

        static string NoteBlock(string title, List<string> lines)
        {
            if (lines == null || lines.Count == 0)
                return string.Empty;
            var builder = new StringBuilder();
            builder.Append(title);
            for (int i = 0; i < lines.Count; i++)
            {
                builder.Append('\n');
                builder.Append(lines[i]);
            }

            return builder.ToString();
        }

        struct RumourNote
        {
            public int Good;
            public int Town;
            public int Buy;
            public int Sell;
            public int Expiry;
        }

        void AddRumour(PlaceId town, GoodId good, int buy, int sell)
        {
            int expiry = Day + GameConfig.Actions.rumourDays;
            int goodIndex = (int)good;
            int townIndex = (int)town;
            for (int i = 0; i < rumourNotes.Count; i++)
            {
                RumourNote held = rumourNotes[i];
                if (held.Good != goodIndex || held.Town != townIndex)
                    continue;
                held.Buy = buy;
                held.Sell = sell;
                held.Expiry = expiry;
                rumourNotes[i] = held;
                MirrorNewestRumour();
                return;
            }

            rumourNotes.Add(new RumourNote
            {
                Good = goodIndex,
                Town = townIndex,
                Buy = buy,
                Sell = sell,
                Expiry = expiry
            });
            MirrorNewestRumour();
        }

        internal void PlantShotRumour(PlaceId town, GoodId good)
        {
            RememberRumourGood(town, good);
            AddRumour(town, good, QuoteBuy(town, good), QuoteSell(town, good));
        }

#if UNITY_EDITOR
        internal void ShotPlantStoreRumours()
        {
            rumourNotes.Clear();
            PlantShotRumour(PlaceId.Zamath, GoodId.ShimmersteelJars);
            PlantShotRumour(PlaceId.Thalor, GoodId.GiantDuzhuHide);
        }

        internal void ShotPlantLogNotes()
        {
            messengerReports.Clear();
            rumoursHeard.Clear();
            HearRumour(PlaceId.Zamath, GoodId.ShimmersteelJars, QuoteBuy(PlaceId.Zamath, GoodId.ShimmersteelJars), QuoteSell(PlaceId.Zamath, GoodId.ShimmersteelJars));
            SwiftPick pick;
            if (!RankSwift(PlaceId.Draven, out pick))
                return;
            string town = PlaceName(PlaceId.Draven);
            messengerReports.Insert(0, WorldClock.Date(Day)
                + " · Sand swift from " + town
                + ": highest demand " + GoodName(pick.Demand) + " (sells " + pick.Sell
                + "), highest supply " + GoodName(pick.Supply) + " (costs " + pick.Buy + ").");
        }

        internal void ShotEnsureScoutPoints()
        {
            int cost = GameConfig.Actions.scout;
            if (cost < 1)
                cost = 2;
            if (actionPoints < cost)
                actionPoints = cost;
        }
#endif

        void PruneRumours()
        {
            for (int i = rumourNotes.Count - 1; i >= 0; i--)
            {
                if (!RumourFits(rumourNotes[i]) || Day >= rumourNotes[i].Expiry)
                    rumourNotes.RemoveAt(i);
            }
        }

        static bool RumourFits(RumourNote note)
        {
            if (note.Good < 0 || note.Good >= WorldIds.GoodCount)
                return false;
            if (note.Town < 0 || note.Town >= WorldIds.PlaceCount)
                return false;
            return true;
        }

        static bool RumourKept(RumourNote note)
        {
            if (!RumourFits(note))
                return false;
            return !EconomyCatalog.IsContraband((PlaceId)note.Town, (GoodId)note.Good);
        }

        void MirrorNewestRumour()
        {
            if (rumourNotes.Count == 0)
            {
                rumourActive = false;
                rumourGood = 0;
                rumourTown = 0;
                rumourBuy = -1;
                rumourSell = -1;
                rumourExpiry = 0;
                return;
            }

            RumourNote note = rumourNotes[rumourNotes.Count - 1];
            rumourActive = true;
            rumourGood = note.Good;
            rumourTown = note.Town;
            rumourBuy = note.Buy;
            rumourSell = note.Sell;
            rumourExpiry = note.Expiry;
        }

        RunSave.RumourRow[] RumourRows()
        {
            var rows = new RunSave.RumourRow[rumourNotes.Count];
            for (int i = 0; i < rumourNotes.Count; i++)
            {
                RumourNote note = rumourNotes[i];
                rows[i] = new RunSave.RumourRow
                {
                    good = note.Good,
                    town = note.Town,
                    buy = note.Buy,
                    sell = note.Sell,
                    expiry = note.Expiry
                };
            }

            return rows;
        }

        static string CoinSide(int coin)
        {
            return coin < 0 ? "—" : coin.ToString();
        }

        static string Amount(float value)
        {
            return value.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
        }

        struct SocialPick
        {
            public int Town;
            public int Good;
        }
    }
}
