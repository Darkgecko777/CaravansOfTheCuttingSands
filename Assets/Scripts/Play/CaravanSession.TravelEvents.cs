using System.Collections.Generic;

namespace Caravans.Play
{
    public sealed partial class CaravanSession
    {
        bool beatSchedule;
        bool beatRolling;
        int beatIndex;
        string pendingBeatId;
        string heldArmId;
        bool cargoNoRoom;
        readonly HashSet<string> drawnThisLeg = new HashSet<string>();
        readonly HashSet<int> crossedBounds = new HashSet<int>();
        readonly Queue<string> roadLineQueue = new Queue<string>();
        readonly List<PriceTip> priceTips = new List<PriceTip>();
        readonly Dictionary<string, int> eventCooldownLeg = new Dictionary<string, int>();
        bool rumourPicks;
        PlaceId rumourPlace;
        GoodId rumourPickGood;
        GoodId rumourPickGood2;
        GoodId cargoMost;
        bool campCardThisLeg;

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
            string line = "";
            if (choice.apCost > 0)
            {
                bool waived = !string.IsNullOrEmpty(choice.waivedBy) && HasSkill(choice.waivedBy);
                if (waived)
                    line = string.Equals(choice.waivedBy, "Haggler", System.StringComparison.Ordinal)
                        ? "Free with your haggler"
                        : "Free with your guard";
                else if (ActionPoints > 0)
                    line = "1 action point";
                else
                    line = "1 action point. You have none.";
            }

            int coin = EncounterCoinCost(choice);
            if (coin > 0 && Coin < coin)
            {
                if (line.Length > 0)
                    line += " · ";
                line += "You don't have enough coin.";
            }

            return line;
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
            string cardId = EncounterPending && !string.IsNullOrEmpty(EncounterId) ? EncounterId : pendingBeatId;
            if (string.IsNullOrEmpty(cardId))
                cardId = EncounterId;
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
                string cardId = !string.IsNullOrEmpty(EncounterId) ? EncounterId : pendingBeatId;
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

        void TryCampCard()
        {
            if (TravelScale.IsDayHour(Hour))
                return;
            if (mapLeg != MapLegKind.None || !TravelEvents.HasChart(travelFrom, travelTo))
                return;
            if (campCardThisLeg)
                return;
            if (encounterRandom.NextDouble() >= TravelEvents.CampOdds)
                return;
            EncounterCard card = TravelEvents.Find("TE-NT-01");
            if (card == null)
                return;
            campCardThisLeg = true;
            Pace = 1;
            PresentCard(card, true);
        }

        void ClearDeadEvents()
        {
            priceTips.Clear();
            eventCooldownLeg.Clear();
            rumourPicks = false;
            campCardThisLeg = false;
        }

        internal void QueueRoadLine(string line)
        {
            if (!string.IsNullOrEmpty(line))
                roadLineQueue.Enqueue(line);
        }

        int BadShiftNow()
        {
            string pace = PaceForOdds();
            string time = TravelScale.IsDayHour(Hour) ? "day" : "night";
            string weather = WeatherAt(CaravanPoint).ToString().ToLowerInvariant();
            return TravelEvents.BadShift(pace, time, weather, Spent);
        }

        void BeginBeats()
        {
            drawnThisLeg.Clear();
            crossedBounds.Clear();
            beatSchedule = true;
            beatIndex = 0;
            beatRolling = true;
            pendingBeatId = null;
            heldArmId = null;
            ArmBeatRoll();
        }

        void ArmBeatRoll()
        {
            while (beatIndex < 40)
            {
                float beat = TravelEvents.BeatHour(beatIndex);
                if (beat > TravelEvents.BeatCap)
                {
                    encounterArmed = false;
                    return;
                }

                if (beat <= LegTravelHours + 0.0001f)
                {
                    beatIndex++;
                    continue;
                }

                float rollAt = beat - TravelEvents.TellLeadHours;
                if (rollAt < LegTravelHours)
                    rollAt = LegTravelHours;
                EncounterHour = rollAt;
                encounterArmed = true;
                beatRolling = true;
                pendingBeatId = null;
                return;
            }

            encounterArmed = false;
        }

        void ResetBeatArm()
        {
            beatSchedule = false;
            beatRolling = false;
            beatIndex = 0;
            pendingBeatId = null;
            heldArmId = null;
            drawnThisLeg.Clear();
            crossedBounds.Clear();
        }

        float HoursUntilCrossing()
        {
            if (SuppressEncounters || (!TravelConsequences && Traveling))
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

        void RollCrossing()
        {
            int index;
            float boundary;
            string fromTerrain;
            string toTerrain;
            if (!TravelEvents.NextCrossing(travelFrom, travelTo, LegProgress, crossedBounds, out index, out boundary, out fromTerrain, out toTerrain))
                return;
            if (LegProgress + 0.0002f < boundary)
                return;
            crossedBounds.Add(index);
            if (encounterRandom.NextDouble() >= TravelEvents.TransitionOdds)
                return;
            EncounterCard card = TravelEvents.DrawCrossing(fromTerrain, toTerrain, encounterRandom);
            if (card == null)
                return;
            drawnThisLeg.Add(card.id);
            PresentCard(card, true);
        }

        void StepBeat()
        {
            if (beatRolling)
            {
                RollBeat();
                return;
            }

            OpenPendingBeat();
        }

        void RollBeat()
        {
            string pace = PaceForOdds();
            string time = TravelScale.IsDayHour(Hour) ? "day" : "night";
            WeatherKind weather = WeatherAt(CaravanPoint);
            string biome = RoadBiome(LegProgress);
            float odds = TravelEvents.Odds(pace, time, weather.ToString().ToLowerInvariant(), biome, Spent);
            bool hit = encounterRandom.NextDouble() < odds;
            EncounterCard card = null;
            if (hit)
            {
                card = TravelEvents.DrawBeat(
                    travelFrom,
                    travelTo,
                    Hour,
                    biome,
                    RoadNear(LegProgress),
                    weather,
                    HasRunFlag,
                    BeatSkip(),
                    encounterRandom);
            }

            if (card == null)
            {
                beatIndex++;
                ArmBeatRoll();
                return;
            }

            drawnThisLeg.Add(card.id);
            NoteCooldownDraw(card);
            PickRumour(card);
            pendingBeatId = card.id;
            float beat = TravelEvents.BeatHour(beatIndex);
            if (beat < LegTravelHours)
                beat = LegTravelHours;
            EncounterHour = beat;
            if (card.see == "coming" && !string.IsNullOrEmpty(card.tell) && TellReachesBeat())
                QueueRoadLine(FillTravelText(card.tell));
            beatRolling = false;
            encounterArmed = true;
        }

        public bool TryComingRoadFlag(out float progress)
        {
            progress = 0f;
            if (!Traveling)
                return false;
            string id = ComingFlagId();
            EncounterCard card = EncounterCards.Find(id);
            if (card == null || card.see != "coming" || string.IsNullOrEmpty(card.tell))
                return false;
            bool open = EncounterPending && EncounterId == id;
            float hours = 0f;
            if (!open)
            {
                hours = EncounterHour - LegTravelHours;
                if (hours < 0f)
                    hours = 0f;
                if (!TellReachesBeat())
                    return false;
            }

            progress = LegProgress;
            if (edgeLength > 0.000001f)
                progress += DistanceAt(hours, MoveSpeed(ChosenPace)) / edgeLength;
            if (progress > 1f)
                progress = 1f;
            return true;
        }

        string ComingFlagId()
        {
            if (!string.IsNullOrEmpty(pendingBeatId))
                return pendingBeatId;
            if (!string.IsNullOrEmpty(heldArmId))
                return heldArmId;
            if (EncounterPending && !string.IsNullOrEmpty(EncounterId))
                return EncounterId;
            return null;
        }

        bool TellReachesBeat()
        {
            float hoursToBeat = EncounterHour - LegTravelHours;
            if (hoursToBeat < 0f)
                hoursToBeat = 0f;
            float room = edgeLength - TravelDistance;
            if (room < 0f)
                room = 0f;
            return HoursForDistance(room) + 0.00001f >= hoursToBeat;
        }

        void OpenPendingBeat()
        {
            string id = pendingBeatId;
            pendingBeatId = null;
            EncounterCard card = EncounterCards.Find(id);
            if (card == null)
            {
                beatIndex++;
                ArmBeatRoll();
                return;
            }

            bool crossing = card.draw != null && card.draw.trigger == "crossing";
            PresentCard(card, crossing);
            if (!crossing)
            {
                beatIndex++;
                ArmBeatRoll();
            }
        }

        void PresentCard(EncounterCard card, bool crossing)
        {
            if (card == null)
                return;
            bool fast = Pace == 4 && (card.severity == 1 || crossing);
            if (fast)
            {
                PlayQuiet(card);
                return;
            }

            if (Pace == 4 && card.severity > 1)
                Pace = 1;
            if (!crossing)
            {
                OpenEncounter(card.id);
                return;
            }

            bool armed = encounterArmed;
            float hour = EncounterHour;
            bool rolling = beatRolling;
            int index = beatIndex;
            string pending = pendingBeatId;
            bool schedule = beatSchedule;
            string savedId = EncounterId;
            OpenEncounter(card.id);
            encounterArmed = armed;
            EncounterHour = hour;
            beatRolling = rolling;
            beatIndex = index;
            pendingBeatId = pending;
            beatSchedule = schedule;
            if (armed && !string.IsNullOrEmpty(savedId) && savedId != card.id)
                heldArmId = savedId;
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
        }

        void AgePerishables(float days, string[] ageTypes)
        {
            if (days <= 0f)
                return;
            for (int i = stacks.Count - 1; i >= 0; i--)
            {
                GoodId good = stacks[i].Good;
                if (!EconomyCatalog.EventAges(good, ageTypes))
                    continue;
                float loss = EconomyCatalog.EventLoss(good, days);
                if (loss <= 0f)
                    continue;
                CargoUnit unit = stacks[i];
                unit.Integrity -= loss;
                if (unit.Integrity <= 0.001f)
                    stacks.RemoveAt(i);
                else
                    stacks[i] = unit;
            }
        }

#if UNITY_EDITOR
        internal void ShotPlantComingTell()
        {
            EncounterCard card = EncounterCards.Find("TE-DS-01");
            if (card == null || string.IsNullOrEmpty(card.tell))
                return;
            pendingBeatId = card.id;
            beatRolling = false;
            beatSchedule = true;
            encounterArmed = true;
            EncounterHour = LegTravelHours + TravelEvents.TellLeadHours;
            QueueRoadLine(FillTravelText(card.tell));
        }

        internal void ShotClearComingTell()
        {
            pendingBeatId = null;
            encounterArmed = false;
            beatRolling = false;
            roadLineQueue.Clear();
        }
#endif
    }
}
