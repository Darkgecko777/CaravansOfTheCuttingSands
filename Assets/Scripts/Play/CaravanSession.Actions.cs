using System;
using System.Collections.Generic;
using UnityEngine;

namespace Caravans.Play
{
    public sealed partial class CaravanSession
    {
        int actionPoints;
        bool rumourActive;
        int rumourGood;
        int rumourTown;
        int rumourBuy;
        int rumourSell;
        int rumourExpiry;
        bool hagglePending;
        int haggleDock;
        float hardMarchHours;
        bool foragedThisCamp;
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

        public float HardMarchHours
        {
            get { return hardMarchHours; }
        }

        public string RumourLine()
        {
            if (!rumourActive || Day >= rumourExpiry)
                return string.Empty;
            if (rumourGood < 0 || rumourGood >= WorldIds.GoodCount)
                return string.Empty;
            if (rumourTown < 0 || rumourTown >= WorldIds.PlaceCount)
                return string.Empty;
            return "Rumours · " + GoodName((GoodId)rumourGood)
                + " in " + PlaceName((PlaceId)rumourTown)
                + ", buy " + CoinSide(rumourBuy)
                + ", sell " + CoinSide(rumourSell);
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
            rumourActive = true;
            rumourGood = pick.Good;
            rumourTown = pick.Town;
            rumourBuy = QuoteBuy(town, good);
            rumourSell = QuoteSell(town, good);
            rumourExpiry = Day + GameConfig.Actions.rumourDays;
            Touch();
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
            hagglePending = true;
            haggleDock = (int)Dock;
            Touch();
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

        public bool TryScoutMarket(PlaceId place)
        {
            if (!CanScoutMarket(place))
                return false;
            if (!TrySpend(GameConfig.Actions.scout))
                return false;
            RememberTown(place);
            Touch();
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
                ? "The forage found nothing."
                : "Forage added " + Amount(water) + " L of water and " + Amount(food) + " kg of food.";
            lastNotice = line;
            Touch();
            return line;
        }

        public bool CanHardMarch()
        {
            if (!Traveling || Spent || EncounterPending || HoldTravel)
                return false;
            if (hardMarchHours > 0.00001f)
                return false;
            if (ChosenPace == RoadPace.Rush)
                return false;
            return actionPoints >= GameConfig.Actions.hardMarch;
        }

        public bool TryHardMarch()
        {
            if (!CanHardMarch())
                return false;
            if (!TrySpend(GameConfig.Actions.hardMarch))
                return false;
            hardMarchHours = GameConfig.Actions.hardMarchHours;
            if (hardMarchHours < 0f)
                hardMarchHours = 0f;
            Touch();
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
            rumourActive = false;
            rumourGood = 0;
            rumourTown = 0;
            rumourBuy = -1;
            rumourSell = -1;
            rumourExpiry = 0;
            hagglePending = false;
            haggleDock = 0;
            hardMarchHours = 0f;
            foragedThisCamp = false;
            socializeDraw = 0;
        }

        void RefillActions()
        {
            actionPoints = ActionMax();
        }

        void ClearHaggle()
        {
            hagglePending = false;
        }

        void ClearHardMarch()
        {
            hardMarchHours = 0f;
        }

        string PaceForOdds()
        {
            if (hardMarchHours > 0.00001f)
                return "Steady";
            if (ChosenPace == RoadPace.Rush)
                return "Rush";
            return ChosenPace.ToString();
        }

        bool Marching()
        {
            return hardMarchHours > 0.00001f;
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
            save.hagglePending = hagglePending;
            save.haggleDock = haggleDock;
            save.hardMarchHours = hardMarchHours;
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

            rumourActive = save != null && save.rumourActive;
            rumourGood = save == null ? 0 : save.rumourGood;
            rumourTown = save == null ? 0 : save.rumourTown;
            rumourBuy = save == null ? -1 : save.rumourBuy;
            rumourSell = save == null ? -1 : save.rumourSell;
            rumourExpiry = save == null ? 0 : save.rumourExpiry;
            if (rumourGood < 0 || rumourGood >= WorldIds.GoodCount || rumourTown < 0 || rumourTown >= WorldIds.PlaceCount)
                rumourActive = false;

            hagglePending = save != null && save.hagglePending;
            haggleDock = save == null ? 0 : save.haggleDock;
            if (haggleDock < 0 || haggleDock >= WorldIds.PlaceCount)
                hagglePending = false;

            hardMarchHours = save == null ? 0f : save.hardMarchHours;
            if (float.IsNaN(hardMarchHours) || float.IsInfinity(hardMarchHours) || hardMarchHours < 0f)
                hardMarchHours = 0f;
            float cap = GameConfig.Actions.hardMarchHours;
            if (cap > 0f && hardMarchHours > cap)
                hardMarchHours = cap;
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
