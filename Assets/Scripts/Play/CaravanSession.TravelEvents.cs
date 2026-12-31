using System.Collections.Generic;
using UnityEngine;

namespace Caravans.Play
{
    public sealed partial class CaravanSession
    {
        bool cargoNoRoom;
        readonly HashSet<string> drawnThisLeg = new HashSet<string>();
        readonly HashSet<int> crossedBounds = new HashSet<int>();
        readonly Queue<string> roadLineQueue = new Queue<string>();
        readonly Queue<string> cardQueue = new Queue<string>();
        readonly List<PriceTip> priceTips = new List<PriceTip>();
        readonly Dictionary<string, int> eventCooldownLeg = new Dictionary<string, int>();
        readonly Dictionary<GoodId, string> pendingGate = new Dictionary<GoodId, string>();
        bool rumourPicks;
        PlaceId rumourPlace;
        GoodId rumourPickGood;
        GoodId rumourPickGood2;
        GoodId cargoMost;
        readonly HashSet<int> passedRivalsThisLeg = new HashSet<int>();
        readonly float[] legDecayGuard = new float[5];
        bool triggerLive;
        bool midpointFired;
        bool scriptedThisLeg;
        bool scriptedFired;
        bool skipLegEvents;
        WeatherKind lastWeather;
        bool eventDestKnown;
        PlaceId eventDest;
        int pendingMapJump;

        struct PriceTip
        {
            public PlaceId Place;
            public GoodId Good;
            public float Pct;
            public int ExpiryDay;
        }

        public string RoadBiome(float fraction)
        {
            return TravelEvents.Biome(travelFrom, travelTo, fraction);
        }

        public string[] RoadNear(float fraction)
        {
            return TravelEvents.NearPlaces(travelFrom, travelTo, fraction);
        }

        public string TakeRoadLine()
        {
            if (roadLineQueue.Count == 0)
                return null;
            return roadLineQueue.Dequeue();
        }

        public string EncounterChoiceHint(int index)
        {
            EncounterCard card = EncounterCards.Find(EncounterId);
            if (card == null || card.choices == null || index < 0 || index >= card.choices.Length)
                return "";
            EncounterChoice choice = card.choices[index];
            string cost = EncounterChoiceCostLine(choice);
            string hint = choice == null ? "" : choice.hint;
            if (!string.IsNullOrEmpty(hint))
                hint = FillTravelText(hint);
            if (string.IsNullOrEmpty(cost))
                return hint ?? "";
            if (string.IsNullOrEmpty(hint))
                return cost;
            return cost + " · " + hint;
        }

        string EncounterChoiceCostLine(EncounterChoice choice)
        {
            if (choice == null)
                return "";
            int cost = EncounterApCost(choice);
            string line = choice.apCost + " AP";
            if (choice.apCost > 0 && cost == 0)
            {
                string agent = CardAgentName();
                if (agent == "haggler")
                    line += " · Free with your haggler";
                else if (agent == "survivalist")
                    line += " · Free with your survivalist";
                else
                    line += " · Free with your smuggler";
            }
            else if (cost > 0 && ActionPoints < cost)
                line += ". Need " + cost + (cost == 1 ? " action point." : " action points.");

            if (choice.apCost > 0 && PaidChoiceShortOnRations(choice))
            {
                if (line.Length > 0)
                    line += " · ";
                line += "Need more rations.";
            }

            int coin = EncounterCoinCost(choice);
            if (coin > 0 && Coin < coin)
            {
                if (line.Length > 0)
                    line += " · ";
                line += "Need " + coin + " coin.";
            }

            if (string.Equals(EncounterId, "TE-RU-01", System.StringComparison.Ordinal)
                && ChoiceTurnsBack(choice)
                && !RumourQuickerViaOrigin())
            {
                if (line.Length > 0)
                    line += " · ";
                line += "Turn back only when the origin is the quicker road to the rumour.";
            }

            return line;
        }

        string CardAgentName()
        {
            EncounterCard card = EncounterCards.Find(EncounterId);
            if (card == null || string.IsNullOrEmpty(card.agent))
                return "";
            return card.agent.ToLowerInvariant();
        }

        public string FillTravelText(string text)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf('{') < 0)
                return text;
            string mount = MountName();
            string filled = text.Replace("{mount}", mount)
                .Replace("{dest}", PlaceName(travelTo))
                .Replace("{origin}", PlaceName(travelFrom));
            if (!rumourPicks)
                return filled;
            string cardId = EncounterId;
            bool flooded = string.Equals(cardId, "TE-RU-02", System.StringComparison.Ordinal);
            filled = filled.Replace("{place}", PlaceName(rumourPlace))
                .Replace("{good}", GoodName(flooded ? cargoMost : rumourPickGood));
            if (flooded)
                filled = filled.Replace("{good2}", GoodName(rumourPickGood2));
            return filled;
        }

        HashSet<string> BeatSkip()
        {
            var skip = new HashSet<string>(drawnThisLeg);
            foreach (KeyValuePair<string, int> pair in eventCooldownLeg)
            {
                EncounterCard card = EncounterCards.Find(pair.Key);
                int cool = card != null && card.draw != null ? card.draw.cooldownLegs : 0;
                if (cool > 0 && legsTravelled < pair.Value + cool)
                    skip.Add(pair.Key);
            }

            if (!CanPickRumour("TE-RU-02"))
                skip.Add("TE-RU-02");
            if (!CanPickRumour("TE-SF-02"))
                skip.Add("TE-SF-02");
            if (!CanPickRumour("TE-RU-01"))
                skip.Add("TE-RU-01");
            if (!CanPickRumour("TE-RU-03"))
                skip.Add("TE-RU-03");
            return skip;
        }

        void NoteCooldownDraw(EncounterCard card)
        {
            if (card == null || card.draw == null || card.draw.cooldownLegs <= 0 || string.IsNullOrEmpty(card.id))
                return;
            eventCooldownLeg[card.id] = legsTravelled;
        }

        bool CanPickRumour(string id)
        {
            if (string.Equals(id, "TE-RU-02", System.StringComparison.Ordinal))
            {
                GoodId most;
                if (!TryCargoMost(out most))
                    return false;
                for (int p = 0; p < WorldIds.PlaceCount; p++)
                {
                    PlaceId place = (PlaceId)p;
                    if (place == travelFrom || place == travelTo)
                        continue;
                    if (HasCargoGood2(place, most))
                        return true;
                }

                return false;
            }

            if (!string.Equals(id, "TE-SF-02", System.StringComparison.Ordinal)
                && !string.Equals(id, "TE-RU-01", System.StringComparison.Ordinal)
                && !string.Equals(id, "TE-RU-03", System.StringComparison.Ordinal))
                return true;

            for (int p = 0; p < WorldIds.PlaceCount; p++)
            {
                PlaceId place = (PlaceId)p;
                if (place == travelFrom || place == travelTo)
                    continue;
                if (HasTownGood(place))
                    return true;
            }

            return false;
        }

        void PickRumour(EncounterCard card)
        {
            rumourPicks = false;
            if (card == null || string.IsNullOrEmpty(card.id))
                return;
            if (!string.Equals(card.id, "TE-SF-02", System.StringComparison.Ordinal)
                && !string.Equals(card.id, "TE-RU-01", System.StringComparison.Ordinal)
                && !string.Equals(card.id, "TE-RU-02", System.StringComparison.Ordinal)
                && !string.Equals(card.id, "TE-RU-03", System.StringComparison.Ordinal))
                return;

            if (string.Equals(card.id, "TE-RU-02", System.StringComparison.Ordinal))
            {
                GoodId most;
                if (!TryCargoMost(out most))
                    return;
                var places = new List<PlaceId>();
                for (int p = 0; p < WorldIds.PlaceCount; p++)
                {
                    PlaceId place = (PlaceId)p;
                    if (place == travelFrom || place == travelTo)
                        continue;
                    if (HasCargoGood2(place, most))
                        places.Add(place);
                }

                if (places.Count == 0)
                    return;
                rumourPlace = places[encounterRandom.Next(places.Count)];
                cargoMost = most;
                GoodId picked;
                if (!TryCargoGood2(rumourPlace, most, out picked))
                    return;
                rumourPickGood2 = picked;
                rumourPickGood = most;
                rumourPicks = true;
                return;
            }

            var towns = new List<PlaceId>();
            for (int p = 0; p < WorldIds.PlaceCount; p++)
            {
                PlaceId place = (PlaceId)p;
                if (place == travelFrom || place == travelTo)
                    continue;
                if (HasTownGood(place))
                    towns.Add(place);
            }

            if (towns.Count == 0)
                return;
            rumourPlace = towns[encounterRandom.Next(towns.Count)];
            GoodId rumour;
            if (!TryTownGood(rumourPlace, out rumour))
                return;
            rumourPickGood = rumour;
            rumourPicks = true;
        }

        bool HasTownGood(PlaceId place)
        {
            for (int g = 0; g < WorldIds.GoodCount; g++)
            {
                GoodId id = (GoodId)g;
                if (id == GoodId.Rations || EconomyCatalog.IsContraband(place, id) || !EconomyCatalog.Buys(place, id))
                    continue;
                return true;
            }

            return false;
        }

        bool TryTownGood(PlaceId place, out GoodId good)
        {
            good = GoodId.Water;
            var goods = new List<GoodId>();
            for (int g = 0; g < WorldIds.GoodCount; g++)
            {
                GoodId id = (GoodId)g;
                if (id == GoodId.Rations || EconomyCatalog.IsContraband(place, id) || !EconomyCatalog.Buys(place, id))
                    continue;
                goods.Add(id);
            }

            if (goods.Count == 0)
                return false;
            good = goods[encounterRandom.Next(goods.Count)];
            return true;
        }

        bool TryCargoMost(out GoodId good)
        {
            good = GoodId.Water;
            int best = 0;
            bool found = false;
            for (int g = 0; g < WorldIds.GoodCount; g++)
            {
                GoodId id = (GoodId)g;
                if (!EconomyCatalog.Buys(travelTo, id))
                    continue;
                int count = CountCargo(id);
                if (count <= best)
                    continue;
                best = count;
                good = id;
                found = true;
            }

            return found;
        }

        bool HasCargoGood2(PlaceId place, GoodId most)
        {
            for (int g = 0; g < WorldIds.GoodCount; g++)
            {
                GoodId id = (GoodId)g;
                if (id == most || CountCargo(id) <= 0 || !EconomyCatalog.Buys(place, id))
                    continue;
                return true;
            }

            return false;
        }

        bool TryCargoGood2(PlaceId place, GoodId most, out GoodId good)
        {
            good = GoodId.Water;
            var goods = new List<GoodId>();
            for (int g = 0; g < WorldIds.GoodCount; g++)
            {
                GoodId id = (GoodId)g;
                if (id == most || CountCargo(id) <= 0 || !EconomyCatalog.Buys(place, id))
                    continue;
                goods.Add(id);
            }

            if (goods.Count == 0)
                return false;
            good = goods[encounterRandom.Next(goods.Count)];
            return true;
        }

        int CountCargo(GoodId good)
        {
            int count = 0;
            for (int i = 0; i < stacks.Count; i++)
            {
                if (stacks[i].Good == good)
                    count++;
            }

            return count;
        }

        void ApplyPriceMods(TravelPriceMod[] mods)
        {
            if (mods == null)
                return;
            DropExpiredTips();
            for (int i = 0; i < mods.Length; i++)
            {
                TravelPriceMod mod = mods[i];
                if (mod == null)
                    continue;
                PlaceId place;
                GoodId good;
                if (!ResolveTipPlace(mod.place, out place) || !ResolveTipGood(mod.good, out good))
                    continue;
                good = ShelfGood(good);
                int days = mod.days < 0f ? 0 : (int)mod.days;
                bool more = mod.pct >= 0f;
                string note = "Price tip: " + PlaceName(place) + " is said to be paying " + (more ? "more" : "less")
                    + " for " + GoodName(good) + " for " + days + " days.";
                roadNotes.Insert(0, WorldClock.Date(Day) + ": " + note);
                if (encounterRandom.NextDouble() >= mod.truth)
                    continue;
                ReplaceTip(place, good, mod.pct, Day + days);
            }
        }

        bool ResolveTipPlace(string token, out PlaceId place)
        {
            place = PlaceId.Kharun;
            if (string.Equals(token, "rumourPlace", System.StringComparison.Ordinal))
            {
                if (!rumourPicks)
                    return false;
                place = rumourPlace;
                return true;
            }

            if (string.Equals(token, "destination", System.StringComparison.Ordinal))
            {
                place = travelTo;
                return true;
            }

            return TryPlaceToken(token, out place);
        }

        bool ResolveTipGood(string token, out GoodId good)
        {
            good = GoodId.Water;
            if (string.Equals(token, "rumourGood", System.StringComparison.Ordinal))
            {
                if (!rumourPicks)
                    return false;
                string cardId = EncounterId;
                good = string.Equals(cardId, "TE-RU-02", System.StringComparison.Ordinal) ? rumourPickGood2 : rumourPickGood;
                return true;
            }

            if (string.Equals(token, "cargoMost", System.StringComparison.Ordinal))
            {
                if (rumourPicks)
                {
                    good = cargoMost;
                    return true;
                }

                return TryCargoMost(out good);
            }

            return TryGoodToken(token, out good);
        }

        static bool TryPlaceToken(string token, out PlaceId place)
        {
            place = PlaceId.Kharun;
            if (string.IsNullOrEmpty(token))
                return false;
            if (System.Enum.TryParse(token, false, out place))
                return true;
            for (int i = 0; i < WorldIds.PlaceCount; i++)
            {
                if (string.Equals(EconomyCatalog.PlaceName((PlaceId)i), token, System.StringComparison.OrdinalIgnoreCase))
                {
                    place = (PlaceId)i;
                    return true;
                }
            }

            return false;
        }

        static bool TryGoodToken(string token, out GoodId good)
        {
            good = GoodId.Water;
            if (string.IsNullOrEmpty(token))
                return false;
            if (System.Enum.TryParse(token, false, out good))
                return true;
            for (int i = 0; i < WorldIds.GoodCount; i++)
            {
                if (string.Equals(EconomyCatalog.GoodName((GoodId)i), token, System.StringComparison.OrdinalIgnoreCase))
                {
                    good = (GoodId)i;
                    return true;
                }
            }

            return false;
        }

        void ReplaceTip(PlaceId place, GoodId good, float pct, int expiryDay)
        {
            for (int i = 0; i < priceTips.Count; i++)
            {
                if (priceTips[i].Place != place || priceTips[i].Good != good)
                    continue;
                priceTips[i] = new PriceTip { Place = place, Good = good, Pct = pct, ExpiryDay = expiryDay };
                return;
            }

            priceTips.Add(new PriceTip { Place = place, Good = good, Pct = pct, ExpiryDay = expiryDay });
        }

        void DropExpiredTips()
        {
            for (int i = priceTips.Count - 1; i >= 0; i--)
            {
                if (Day >= priceTips[i].ExpiryDay)
                    priceTips.RemoveAt(i);
            }
        }

        float TipFactor(PlaceId place, GoodId good)
        {
            DropExpiredTips();
            good = ShelfGood(good);
            for (int i = 0; i < priceTips.Count; i++)
            {
                if (priceTips[i].Place == place && priceTips[i].Good == good)
                    return 1f + priceTips[i].Pct / 100f;
            }

            return 1f;
        }

        void TurnBack()
        {
            if (!Traveling)
                return;
            PlaceId wasFrom = travelFrom;
            travelFrom = travelTo;
            travelTo = wasFrom;
            TravelDistance = edgeLength - TravelDistance;
            if (TravelDistance < 0f)
                TravelDistance = 0f;
            if (edgeLength > 0f && TravelDistance > edgeLength)
                TravelDistance = edgeLength;
            crossedBounds.Clear();
            eventDest = travelTo;
            eventDestKnown = true;
        }

        bool ChoiceTurnsBack(EncounterChoice choice)
        {
            if (choice == null)
                return false;
            if (OutcomeTurnsBack(choice.traitOutcome))
                return true;
            if (choice.outcomes == null)
                return false;
            for (int i = 0; i < choice.outcomes.Length; i++)
            {
                if (OutcomeTurnsBack(choice.outcomes[i]))
                    return true;
            }

            return false;
        }

        static bool OutcomeTurnsBack(EncounterOutcome outcome)
        {
            return outcome != null && outcome.effects != null && outcome.effects.turnBack;
        }

        bool RumourQuickerViaOrigin()
        {
            if (!rumourPicks)
                return false;
            float back = TravelDistance + ShortestRoad(travelFrom, rumourPlace);
            float on = (edgeLength - TravelDistance) + ShortestRoad(travelTo, rumourPlace);
            return back < on;
        }

        static float ShortestRoad(PlaceId from, PlaceId to)
        {
            if (from == to)
                return 0f;
            List<PlaceId> path = RoadGraph.Path(from, to, WorldIds.PlaceCount);
            if (path == null || path.Count < 2)
                return float.PositiveInfinity;
            float sum = 0f;
            for (int i = 0; i < path.Count - 1; i++)
                sum += RoadGraph.Length(path[i], path[i + 1]);
            return sum;
        }

        void ClearDeadEvents()
        {
            priceTips.Clear();
            eventCooldownLeg.Clear();
            rumourPicks = false;
            pendingGate.Clear();
            ResetDecayGuard();
            passedRivalsThisLeg.Clear();
        }

        internal void QueueRoadLine(string line)
        {
            if (!string.IsNullOrEmpty(line))
                roadLineQueue.Enqueue(line);
        }

        int BadShiftNow()
        {
            string weather = WeatherAt(CaravanPoint).ToString().ToLowerInvariant();
            return TravelEvents.BadShift(weather);
        }

        void ResetDecayGuard()
        {
            for (int i = 0; i < legDecayGuard.Length; i++)
                legDecayGuard[i] = 1f;
        }

        float DecayGuardFactor(GoodId good)
        {
            int index = (int)EconomyCatalog.DecayTypeOf(good);
            if (index < 0 || index >= legDecayGuard.Length)
                return 1f;
            return legDecayGuard[index];
        }

        void ApplyDecayGuard(DecayGuard guard)
        {
            if (guard == null || guard.types == null)
                return;
            float factor = guard.factor;
            if (factor < 0f)
                factor = 0f;
            if (factor > 1f)
                factor = 1f;
            for (int i = 0; i < guard.types.Length; i++)
            {
                DecayKind kind;
                if (!System.Enum.TryParse(guard.types[i], true, out kind))
                    continue;
                int index = (int)kind;
                if (index < 0 || index >= legDecayGuard.Length)
                    continue;
                if (factor < legDecayGuard[index])
                    legDecayGuard[index] = factor;
            }
        }

        void HitSpoils(float loss)
        {
            if (loss <= 0f)
                return;
            for (int i = stacks.Count - 1; i >= 0; i--)
            {
                if (EconomyCatalog.DecayTypeOf(stacks[i].Good) != DecayKind.Spoils)
                    continue;
                HitIntegrity(i, loss);
            }
        }

        void BeginTriggers()
        {
            drawnThisLeg.Clear();
            crossedBounds.Clear();
            cardQueue.Clear();
            passedRivalsThisLeg.Clear();
            ResetDecayGuard();
            triggerLive = true;
            midpointFired = false;
            scriptedFired = false;
            skipLegEvents = false;
            string scripted;
            scriptedThisLeg = TravelEvents.ScriptedReplacement(travelFrom, travelTo, HasRunFlag, out scripted);
            lastWeather = WeatherAt(CaravanPoint);
            EncounterHour = -1f;
            encounterArmed = false;
            NoteEventDestination();
        }

        void NoteEventDestination()
        {
            if (mapLeg == MapLegKind.ToRest)
            {
                eventDestKnown = false;
                eventDest = PlaceId.Westmark;
                return;
            }

            if (mapLeg == MapLegKind.Return)
            {
                eventDestKnown = true;
                eventDest = PlaceId.Westmark;
                return;
            }

            eventDestKnown = true;
            eventDest = travelTo;
        }

        void ResetTriggers()
        {
            triggerLive = false;
            midpointFired = false;
            scriptedThisLeg = false;
            scriptedFired = false;
            skipLegEvents = false;
            drawnThisLeg.Clear();
            crossedBounds.Clear();
            cardQueue.Clear();
            passedRivalsThisLeg.Clear();
            ResetDecayGuard();
            pendingMapJump = 0;
        }

        bool TriggersOn()
        {
            if (SuppressEncounters)
                return false;
            if (!TravelConsequences && Traveling)
                return false;
            if (mapLeg == MapLegKind.Final)
                return false;
            return triggerLive;
        }

        float HoursUntilCrossing()
        {
            if (!TriggersOn())
                return float.PositiveInfinity;
            if (mapLeg != MapLegKind.None || !TravelEvents.HasChart(travelFrom, travelTo))
                return float.PositiveInfinity;
            int index;
            float boundary;
            string fromTerrain;
            string toTerrain;
            if (!TravelEvents.NextCrossing(travelFrom, travelTo, LegProgress, crossedBounds, out index, out boundary, out fromTerrain, out toTerrain))
                return float.PositiveInfinity;
            if (LegProgress + 0.0000001f >= boundary)
                return 0f;
            float distance = (boundary - LegProgress) * edgeLength;
            return HoursForDistance(distance);
        }

        float HoursUntilWeatherChange()
        {
            if (!Traveling || edgeLength <= 0.000001f)
                return float.PositiveInfinity;
            float until = HoursUntilLegWeather();
            float trailer = HoursUntilTrailerStorm();
            return trailer < until ? trailer : until;
        }

        Vector2 PointAtDistance(float distance)
        {
            Vector2 landmark;
            if (mapLeg != MapLegKind.None && edgeLength > 0.000001f)
            {
                float along = distance / edgeLength;
                if (along < 0f)
                    along = 0f;
                if (along > 1f)
                    along = 1f;
                return Vector2.Lerp(mapFrom, mapTo, along);
            }

            if (TryLandmarkPoint(out landmark))
                return landmark;
            return RoadGraph.PointAlong(travelFrom, travelTo, distance);
        }

        bool RoadStaysInOneBiome()
        {
            if (mapLeg == MapLegKind.ToRest || mapLeg == MapLegKind.Return)
                return true;
            return TravelEvents.StaysInOneBiome(travelFrom, travelTo);
        }

        string EventBiome()
        {
            string biome = RoadBiome(LegProgress);
            if (!string.IsNullOrEmpty(biome))
                return biome;
            if (mapLeg == MapLegKind.ToRest || mapLeg == MapLegKind.Return)
                return "Badlands";
            return "";
        }

        bool CargoTypeOk(string type)
        {
            if (string.IsNullOrEmpty(type))
                return false;
            if (string.Equals(type, "Spoils", System.StringComparison.OrdinalIgnoreCase)
                || string.Equals(type, "Cracks", System.StringComparison.OrdinalIgnoreCase)
                || string.Equals(type, "Fouls", System.StringComparison.OrdinalIgnoreCase)
                || string.Equals(type, "Damp", System.StringComparison.OrdinalIgnoreCase))
            {
                DecayKind want;
                if (!System.Enum.TryParse(type, true, out want))
                    return false;
                for (int g = 0; g < WorldIds.GoodCount; g++)
                {
                    GoodId id = (GoodId)g;
                    if (CargoOf(id) > 0 && EconomyCatalog.DecayTypeOf(id) == want)
                        return true;
                }

                return false;
            }

            const string prefix = "Contraband:";
            if (type.StartsWith(prefix, System.StringComparison.OrdinalIgnoreCase))
            {
                if (!eventDestKnown)
                    return false;
                GoodId good;
                if (!TryGoodToken(type.Substring(prefix.Length), out good))
                    return false;
                return CargoOf(good) > 0 && EconomyCatalog.IsContraband(eventDest, good);
            }

            return false;
        }

        void CatchTriggers()
        {
            if (!TriggersOn())
                return;
            CatchCrossings();
            CatchLegWeather();
            CatchTrailerStorm();
            CatchWeather();
        }

        void CatchCrossings()
        {
            if (mapLeg != MapLegKind.None || !TravelEvents.HasChart(travelFrom, travelTo))
                return;
            int guard = 0;
            while (guard < 16)
            {
                guard++;
                int index;
                float boundary;
                string fromTerrain;
                string toTerrain;
                if (!TravelEvents.NextCrossing(travelFrom, travelTo, LegProgress, crossedBounds, out index, out boundary, out fromTerrain, out toTerrain))
                    return;
                if (LegProgress + 0.0002f < boundary)
                    return;
                crossedBounds.Add(index);
                if (encounterRandom.NextDouble() < TravelEvents.BiomeChangeOdds)
                    FireBiome(fromTerrain, toTerrain);
                if (HoldTravel || deathPending)
                    return;
            }
        }

        void CatchWeather()
        {
            WeatherKind now = WeatherAt(CaravanPoint);
            if (now == lastWeather)
                return;
            lastWeather = now;
            if (SuppressEncounters)
                return;
            if (encounterRandom.NextDouble() >= TravelEvents.WeatherFlipOdds)
                return;
            FireWeather(now);
        }

        void FireRival(int rivalIndex)
        {
            if (!TriggersOn())
                return;
            if (passedRivalsThisLeg.Contains(rivalIndex))
                return;
            passedRivalsThisLeg.Add(rivalIndex);
            if (TakeScripted())
                return;
            if (skipLegEvents)
                return;
            if (encounterRandom.NextDouble() >= TravelEvents.RivalMeetingOdds)
                return;
            EncounterCard card = TravelEvents.DrawRival(
                travelFrom,
                travelTo,
                EventBiome(),
                RoadNear(LegProgress),
                HasRunFlag,
                CargoTypeOk,
                BeatSkip(),
                encounterRandom,
                MerchantMountTier);
            TakeDrawn(card);
        }

        void FireBiome(string fromTerrain, string toTerrain)
        {
            if (TakeScripted())
                return;
            if (skipLegEvents)
                return;
            string biome = toTerrain;
            if (string.IsNullOrEmpty(biome))
                biome = EventBiome();
            EncounterCard card = TravelEvents.DrawBiome(
                travelFrom,
                travelTo,
                biome,
                fromTerrain,
                toTerrain,
                RoadNear(LegProgress),
                HasRunFlag,
                CargoTypeOk,
                BeatSkip(),
                encounterRandom,
                MerchantMountTier);
            TakeDrawn(card);
        }

        void FireWeather(WeatherKind weather)
        {
            if (TakeScripted())
                return;
            if (skipLegEvents)
                return;
            EncounterCard card = TravelEvents.DrawWeather(
                travelFrom,
                travelTo,
                weather,
                EventBiome(),
                RoadNear(LegProgress),
                HasRunFlag,
                CargoTypeOk,
                BeatSkip(),
                encounterRandom,
                MerchantMountTier);
            TakeDrawn(card);
        }

        bool TakeScripted()
        {
            if (!scriptedThisLeg || scriptedFired)
                return skipLegEvents;
            scriptedFired = true;
            skipLegEvents = true;
            string id;
            if (!TravelEvents.ScriptedReplacement(travelFrom, travelTo, HasRunFlag, out id))
                return true;
            EncounterCard card = TravelEvents.Find(id);
            if (card != null)
                QueueCard(card);
            return true;
        }

        void TakeDrawn(EncounterCard card)
        {
            if (card == null)
                return;
            drawnThisLeg.Add(card.id);
            NoteCooldownDraw(card);
            PickRumour(card);
            QueueCard(card);
        }

        void QueueCard(EncounterCard card)
        {
            if (card == null)
                return;
            if (EncounterPending)
            {
                cardQueue.Enqueue(card.id);
                return;
            }

            PresentCard(card);
        }

        void PresentNextQueued()
        {
            while (cardQueue.Count > 0 && !EncounterPending)
            {
                string id = cardQueue.Dequeue();
                EncounterCard card = EncounterCards.Find(id);
                if (card != null)
                    PresentCard(card);
            }
        }

        public bool TryComingRoadFlag(out float progress)
        {
            progress = 0f;
            return false;
        }

        void PresentCard(EncounterCard card)
        {
            if (card == null)
                return;
            bool fast = Pace == 4 && card.severity == 1;
            if (fast)
            {
                PlayQuiet(card);
                return;
            }

            if (Pace == 4 && card.severity > 1)
                Pace = 1;
            OpenEncounter(card.id);
        }

        void PlayQuiet(EncounterCard card)
        {
            string savedId = EncounterId;
            bool savedArmed = encounterArmed;
            EncounterId = card.id;
            int choice = 0;
            if (card.choices != null && card.ffDefault >= 0 && card.ffDefault < card.choices.Length)
                choice = card.ffDefault;
            string result = "";
            if (card.choices != null && choice >= 0 && choice < card.choices.Length && card.choices[choice].outcomes != null)
            {
                EncounterOutcome[] outcomes = EncounterCards.Adjust(
                    card,
                    card.choices[choice],
                    HasTrait(card.traitTag),
                    HasSkill(card.skillTag),
                    BadShiftNow());
                EncounterOutcome picked = EncounterCards.Roll(outcomes, encounterRandom);
                if (picked != null)
                    CommitOutcome(picked);
                result = EncounterResult ?? "";
            }

            string title = FillTravelText(card.title);
            QueueRoadLine(string.IsNullOrEmpty(result) ? title : title + ": " + result);
            EncounterPending = false;
            EncounterResolved = false;
            EncounterResult = null;
            ReleaseAfterCard();
            EncounterId = savedArmed ? savedId : null;
            PresentNextQueued();
        }

        void StoreGateCheck(EncounterEffects effects)
        {
            if (effects == null || effects.gateCheck == null || string.IsNullOrEmpty(effects.gateCheck.good))
                return;
            GoodId good;
            if (!TryGoodToken(effects.gateCheck.good, out good))
                return;
            string result = effects.gateCheck.result ?? "";
            if (string.IsNullOrEmpty(result))
                return;
            pendingGate[good] = result;
        }

        bool PaidChoiceShortOnRations(EncounterChoice choice)
        {
            if (choice == null || choice.apCost <= 0)
                return false;
            float available = RationKg + PourableKg(GoodId.Rations) - KitReserve(DailyRations);
            if (available < 0f)
                available = 0f;
            if (ChoiceRationLoss(choice.traitOutcome, available))
                return true;
            if (choice.outcomes == null)
                return false;
            for (int i = 0; i < choice.outcomes.Length; i++)
            {
                if (ChoiceRationLoss(choice.outcomes[i], available))
                    return true;
            }

            return false;
        }

        bool ChoiceRationLoss(EncounterOutcome outcome, float available)
        {
            if (outcome == null || outcome.effects == null || outcome.effects.rationDays >= 0f)
                return false;
            float loss = -outcome.effects.rationDays * DailyRations;
            return loss > available + 0.0001f;
        }

    }
}
