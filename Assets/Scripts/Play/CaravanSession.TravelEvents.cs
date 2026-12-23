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
            return text.Replace("{mount}", mount)
                .Replace("{dest}", PlaceName(travelTo))
                .Replace("{origin}", PlaceName(travelFrom));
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
                    drawnThisLeg,
                    encounterRandom);
            }

            if (card == null)
            {
                beatIndex++;
                ArmBeatRoll();
                return;
            }

            drawnThisLeg.Add(card.id);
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
