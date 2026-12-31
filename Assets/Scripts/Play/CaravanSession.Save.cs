using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Caravans.Play
{
    public sealed partial class CaravanSession
    {
        bool saveDue;

        internal bool SaveDue
        {
            get { return saveDue; }
        }

        public bool AtSafePoint
        {
            get
            {
                return !Traveling
                    && !EncounterPending
                    && !EncounterResolved
                    && !CampPending
                    && !AwaitingPace
                    && !CriticalPending
                    && !DeathPending
                    && !RestPending
                    && mapLeg == MapLegKind.None
                    && !EndScreenUp;
            }
        }

        public bool CanWriteSave
        {
            get
            {
                if (EndScreenUp || DeathPending || RestPending)
                    return false;
                if (Traveling)
                    return true;
                return AtSafePoint;
            }
        }

        internal void ClearSaveDue()
        {
            saveDue = false;
        }

        void MarkSaveDue()
        {
            saveDue = true;
        }

        internal void SetPackBeasts(params int[] tiers)
        {
            packBeasts = tiers == null || tiers.Length == 0 ? new int[0] : (int[])tiers.Clone();
        }

        internal RunSave CaptureSave()
        {
            var save = new RunSave();
            save.saveVersion = RunSave.CurrentVersion;
            save.savedAtUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
            save.buildVersion = Application.version ?? "";
            save.coin = Coin;
            save.waterLitres = WaterLitres;
            save.rationKg = RationKg;
            save.day = Day;
            save.hour = Hour;
            save.dock = (int)Dock;
            save.travelFrom = (int)travelFrom;
            save.travelTo = (int)travelTo;
            save.chosenPace = (int)ChosenPace;
            save.stretchChecks = StretchChecks;
            save.packs = new RunSave.PackRow[stacks.Count];
            for (int i = 0; i < stacks.Count; i++)
            {
                CargoUnit unit = stacks[i];
                save.packs[i] = new RunSave.PackRow
                {
                    good = (int)unit.Good,
                    integrity = unit.Integrity,
                    decayedOnDay = unit.DecayedOnDay,
                    basis = unit.Basis
                };
            }

            save.merchantMountTier = merchantMountTier;
            save.stableId = stableId ?? "";
            CaptureMountStock(save);
            save.tavernStockWeek = tavernStockWeek;
            save.seenCharacters = ExportSeenCharacters();
            save.packBeasts = packBeasts == null ? new int[0] : (int[])packBeasts.Clone();
            save.hagglerHired = hagglerHired;
            save.guardHired = smugglerHired;
            save.smugglerHired = smugglerHired;
            save.survivalistHired = survivalistHired;
            save.hagglerParked = false;
            save.hagglerPark = 0;
            save.guardParked = false;
            save.guardPark = 0;
            save.agentCap = AgentSlots;
            CaptureTavernOffers(save);
            save.roadNotes = roadNotes.ToArray();
            save.messengerReports = messengerReports.ToArray();
            save.rumoursHeard = rumoursHeard.ToArray();

            int places = WorldIds.PlaceCount;
            int goods = WorldIds.GoodCount;
            save.shelfStock = new int[places * goods];
            save.eatAcc = new float[places * goods];
            save.makeAcc = new float[places * goods];
            save.boughtHere = (int[])boughtHere.Clone();
            save.loreGoods = (bool[])loreGoods.Clone();
            save.loreMounts = (bool[])loreMounts.Clone();
            save.tavernVisits = (int[])tavernVisits.Clone();
            save.sarnHookShown = sarnHookShown;
            for (int place = 0; place < places; place++)
            {
                for (int good = 0; good < goods; good++)
                {
                    int index = place * goods + good;
                    save.shelfStock[index] = shelves[place, good].Stock;
                    save.eatAcc[index] = eatAcc[place, good];
                    save.makeAcc[index] = makeAcc[place, good];
                }
            }

            EnsureWorkshopState();
            save.trickleAccA = (float[])trickleAccA.Clone();
            save.trickleAccB = (float[])trickleAccB.Clone();

            save.loggedBuy = Prices(loggedBuy);
            save.loggedSale = Prices(loggedSale);
            save.townPrices = TownPrices();
            save.trades = TradeRows();

            save.npcs = new RunSave.NpcRow[npcs.Count];
            for (int i = 0; i < npcs.Count; i++)
                save.npcs[i] = CaptureNpc(npcs[i]);
            save.weather = new RunSave.WeatherRow[0];

            var flags = new System.Collections.Generic.List<string>(runFlags);
            flags.Sort(StringComparer.Ordinal);
            save.runFlags = flags.ToArray();
            save.friendOfBandits = friendOfBandits;
            save.rescueCount = rescueCount;
            save.lastRescueText = lastRescueText ?? "";

            EnsureHeld();
            save.held = new RunSave.HeldRow[held.Length];
            for (int i = 0; i < held.Length; i++)
            {
                save.held[i] = new RunSave.HeldRow
                {
                    owned = held[i].Owned,
                    day = held[i].Day,
                    listPrice = held[i].ListPrice,
                    paid = held[i].Paid
                };
            }

            save.mapCoin = mapCoin;
            save.legsTravelled = legsTravelled;
            save.encountersResolved = encountersResolved;
            save.buyCoin = buyCoin;
            save.saleCoin = saleCoin;
            save.unitsSold = unitsSold;
            save.bestSaleSeen = bestSaleSeen;
            save.bestSaleCoin = bestSaleCoin;
            save.bestSaleGood = (int)bestSaleGood;
            save.bestSalePlace = (int)bestSalePlace;
            save.banditUnits = banditUnits;
            save.banditCoin = banditCoin;
            save.embarkedDay = embarkedDay < 1 ? 1 : embarkedDay;
            achievements.Export(out save.achievementIds, out save.achievementFires);
            save.visitedPlaces = CaptureVisitedPlaces();
            save.runSeed = runSeed;
            save.encounterRngState = encounterRandom.State;
            save.rescueRngState = rescueRandom.State;
            save.npcRngState = npcRandom.State;
            save.npcWeatherRngState = npcWeatherRandom != null ? npcWeatherRandom.State : 0;
            save.shockRngState = shockRandom != null ? shockRandom.State : 0;
            CaptureShocks(save);
            CaptureActions(save);
            CaptureRoad(save);
            return save;
        }

        internal static bool TryRestore(RunSave save, out CaravanSession session)
        {
            session = null;
            if (!RunSaveStore.Accept(save))
                return false;
            var restored = new CaravanSession();
            restored.ApplySave(save);
            session = restored;
            return true;
        }

        void ApplySave(RunSave save)
        {
            Coin = save.coin;
            WaterLitres = save.waterLitres;
            RationKg = save.rationKg;
            Day = save.day;
            Hour = save.hour;
            Dock = (PlaceId)save.dock;
            travelFrom = (PlaceId)save.travelFrom;
            travelTo = (PlaceId)save.travelTo;
            ChosenPace = RoadPace.Steady;
            StretchChecks = save.stretchChecks;
            stacks.Clear();
            for (int i = 0; i < save.packs.Length; i++)
            {
                RunSave.PackRow pack = save.packs[i];
                stacks.Add(new CargoUnit
                {
                    Good = (GoodId)pack.good,
                    Integrity = pack.integrity,
                    DecayedOnDay = pack.decayedOnDay,
                    Basis = pack.basis
                });
            }

            merchantMountTier = save.merchantMountTier;
            stableId = save.stableId ?? "";
            ImportSeenCharacters(save.seenCharacters);
            packBeasts = (int[])save.packBeasts.Clone();
            hagglerHired = save.hagglerHired || save.hagglerParked;
            smugglerHired = save.smugglerHired || save.guardHired || save.guardParked;
            survivalistHired = save.survivalistHired;
            roadNotes.Clear();
            for (int i = 0; i < save.roadNotes.Length; i++)
                roadNotes.Add(save.roadNotes[i]);
            messengerReports.Clear();
            rumoursHeard.Clear();

            int places = WorldIds.PlaceCount;
            int goods = WorldIds.GoodCount;
            for (int place = 0; place < places; place++)
            {
                for (int good = 0; good < goods; good++)
                {
                    int index = place * goods + good;
                    Shelf shelf = shelves[place, good];
                    shelf.Stock = save.shelfStock[index];
                    shelves[place, good] = shelf;
                    eatAcc[place, good] = save.eatAcc[index];
                    makeAcc[place, good] = save.makeAcc[index];
                }
            }

            EnsureWorkshopState();
            for (int i = 0; i < trickleAccA.Length; i++)
            {
                trickleAccA[i] = 0f;
                trickleAccB[i] = 0f;
            }

            if (save.trickleAccA != null)
            {
                int n = save.trickleAccA.Length < trickleAccA.Length ? save.trickleAccA.Length : trickleAccA.Length;
                for (int i = 0; i < n; i++)
                    trickleAccA[i] = save.trickleAccA[i];
            }

            if (save.trickleAccB != null)
            {
                int n = save.trickleAccB.Length < trickleAccB.Length ? save.trickleAccB.Length : trickleAccB.Length;
                for (int i = 0; i < n; i++)
                    trickleAccB[i] = save.trickleAccB[i];
            }

            for (int i = 0; i < boughtHere.Length && i < save.boughtHere.Length; i++)
                boughtHere[i] = save.boughtHere[i];
            for (int i = 0; i < loreGoods.Length; i++)
                loreGoods[i] = false;
            if (save.loreGoods != null)
            {
                for (int i = 0; i < loreGoods.Length && i < save.loreGoods.Length; i++)
                    loreGoods[i] = save.loreGoods[i];
            }

            for (int i = 0; i < loreMounts.Length; i++)
                loreMounts[i] = false;
            if (save.loreMounts != null)
            {
                for (int i = 0; i < loreMounts.Length && i < save.loreMounts.Length; i++)
                    loreMounts[i] = save.loreMounts[i];
            }

            UnlockLoreMount(MountCatalog.StarterId);
            UnlockLoreMount(stableId);

            for (int i = 0; i < tavernVisits.Length; i++)
                tavernVisits[i] = 0;
            if (save.tavernVisits != null)
            {
                for (int i = 0; i < tavernVisits.Length && i < save.tavernVisits.Length; i++)
                    tavernVisits[i] = save.tavernVisits[i] < 0 ? 0 : save.tavernVisits[i];
            }

            sarnHookShown = save.sarnHookShown;
            CopyPrices(loggedBuy, save.loggedBuy);
            CopyPrices(loggedSale, save.loggedSale);
            CopyTownPrices(save.townPrices);
            CopyTrades(save.trades);

            npcs.Clear();
            for (int i = 0; i < save.npcs.Length; i++)
                npcs.Add(RestoreNpc(save.npcs[i]));
            StampNpcMasters();

            runFlags.Clear();
            for (int i = 0; i < save.runFlags.Length; i++)
                runFlags.Add(save.runFlags[i]);
            friendOfBandits = save.friendOfBandits;
            rescueCount = save.rescueCount;
            lastRescueText = string.IsNullOrEmpty(save.lastRescueText) ? "" : save.lastRescueText;

            held = new HeldPiece[save.held.Length];
            for (int i = 0; i < save.held.Length; i++)
            {
                RunSave.HeldRow row = save.held[i];
                held[i] = new HeldPiece
                {
                    Owned = row.owned,
                    Day = row.day,
                    ListPrice = row.listPrice,
                    Paid = row.paid
                };
            }

            mapCoin = save.mapCoin;
            legsTravelled = save.legsTravelled;
            encountersResolved = save.encountersResolved;
            buyCoin = save.buyCoin;
            saleCoin = save.saleCoin;
            unitsSold = save.unitsSold;
            bestSaleSeen = save.bestSaleSeen;
            bestSaleCoin = save.bestSaleCoin;
            bestSaleGood = (GoodId)save.bestSaleGood;
            bestSalePlace = (PlaceId)save.bestSalePlace;
            banditUnits = save.banditUnits;
            banditCoin = save.banditCoin;
            embarkedDay = save.embarkedDay;
            achievements.Import(save.achievementIds, save.achievementFires);
            ApplyVisitedPlaces(save);
            NoteOwnedHeirloom();
            NoteHoard();

            House = HouseId.Kharun;
            Traveling = false;
            TravelDistance = 0f;
            HoldTravel = false;
            Pace = 1;
            edgeLength = RoadGraph.Length(travelFrom, travelTo);
            ClearEncounter();
            ClearMapTravel();
            ClearSupplyFlags();
            lastNotice = string.Empty;
            SyncHiredCount();
            if (save.runSeed == 0)
                BindStreams(RunRandom.FreshSeed());
            else
            {
                BindStreams(save.runSeed);
                encounterRandom.State = save.encounterRngState;
                rescueRandom.State = save.rescueRngState;
                npcRandom.State = save.npcRngState;
                if (save.npcWeatherRngState != 0 && npcWeatherRandom != null)
                    npcWeatherRandom.State = save.npcWeatherRngState;
                if (save.shockRngState != 0 && shockRandom != null)
                    shockRandom.State = save.shockRngState;
            }

            RestoreShocks(save);

            ApplyMountStock(save);
            tavernStockWeek = save.tavernStockWeek;
            EnsureTavernStock();
            ApplyTavernOffers(save);

            ApplyActions(save);
            ApplyDeadEvents(save);
            ApplyGates(save);
            if (save.onRoad)
                ApplyRoad(save);
            else
            {
                RollDockWeather();
                if (save.legWeatherSet)
                    ApplyLegWeather(ClampWeather(save.legWeather), save.legHeavy);
            }
            Touch();
        }

        void CaptureRoad(RunSave save)
        {
            save.onRoad = Traveling;
            save.roadEdge = edgeLength;
            save.travelDistance = TravelDistance;
            save.legTravelHours = LegTravelHours;
            save.legWeather = (int)LegWeather;
            save.legHeavy = LegHeavy;
            save.legWeatherSet = true;
            save.legScale = LegScale;
            save.weatherSegment = weatherSegment;
            save.legSegments = legSegments;
            save.legKind0 = (int)legKinds[0];
            save.legKind1 = (int)legKinds[1];
            save.legKind2 = (int)legKinds[2];
            save.legHeavy0 = legHeavies[0];
            save.legHeavy1 = legHeavies[1];
            save.legHeavy2 = legHeavies[2];
            save.trailerStormHour = trailerStormHour;
            save.awaitingPace = AwaitingPace;
            save.campPending = CampPending;
            save.playbackPace = Pace;
            save.holdTravel = HoldTravel;
            save.encounterArmed = encounterArmed;
            save.encounterHour = EncounterHour;
            save.encounterId = EncounterId ?? "";
            save.encounterPending = EncounterPending;
            save.encounterResolved = EncounterResolved;
            save.encounterResult = EncounterResult ?? "";
            save.beatSchedule = triggerLive;
            save.beatRolling = false;
            save.beatIndex = 0;
            save.pendingBeatId = "";
            save.heldArmId = "";
            save.drawnThisLeg = new string[drawnThisLeg.Count];
            drawnThisLeg.CopyTo(save.drawnThisLeg);
            save.crossedBounds = new int[crossedBounds.Count];
            crossedBounds.CopyTo(save.crossedBounds);
            save.triggerLive = triggerLive;
            save.midpointFired = midpointFired;
            save.scriptedThisLeg = scriptedThisLeg;
            save.scriptedFired = scriptedFired;
            save.skipLegEvents = skipLegEvents;
            save.lastWeather = (int)lastWeather;
            save.eventDestKnown = eventDestKnown;
            save.eventDest = (int)eventDest;
            save.pendingMapJump = pendingMapJump;
            save.queuedCards = cardQueue.ToArray();
            save.pendingGates = CaptureGates();
            save.mapLeg = (int)mapLeg;
            save.mapFromX = mapFrom.x;
            save.mapFromY = mapFrom.y;
            save.mapToX = mapTo.x;
            save.mapToY = mapTo.y;
            save.mapSteadyHours = mapSteadyHours;
            save.atRest = atRest;
            save.scriptCard = scriptCard;
            save.scriptTitle = scriptTitle ?? "";
            save.scriptBody = scriptBody ?? "";
            save.cardIndex = cardIndex;
            save.previewSteady = previewSteady;
            save.previewScale = previewScale;
            save.priceTips = CaptureTips();
            save.eventCooldowns = CaptureCooldowns();
            save.rumourPicks = rumourPicks;
            save.rumourPickPlace = (int)rumourPlace;
            save.rumourPickGood = (int)rumourPickGood;
            save.rumourPickGood2 = (int)rumourPickGood2;
            save.cargoMostGood = (int)cargoMost;
            save.campCardThisLeg = false;
        }

        RunSave.PriceTipRow[] CaptureTips()
        {
            DropExpiredTips();
            var rows = new RunSave.PriceTipRow[priceTips.Count];
            for (int i = 0; i < priceTips.Count; i++)
            {
                rows[i] = new RunSave.PriceTipRow
                {
                    place = (int)priceTips[i].Place,
                    good = (int)priceTips[i].Good,
                    pct = priceTips[i].Pct,
                    expiryDay = priceTips[i].ExpiryDay
                };
            }

            return rows;
        }

        RunSave.CooldownRow[] CaptureCooldowns()
        {
            var rows = new RunSave.CooldownRow[eventCooldownLeg.Count];
            int n = 0;
            foreach (KeyValuePair<string, int> pair in eventCooldownLeg)
            {
                rows[n] = new RunSave.CooldownRow { id = pair.Key, leg = pair.Value };
                n++;
            }

            return rows;
        }

        RunSave.GateCheckRow[] CaptureGates()
        {
            var rows = new RunSave.GateCheckRow[pendingGate.Count];
            int n = 0;
            foreach (KeyValuePair<GoodId, string> pair in pendingGate)
            {
                rows[n] = new RunSave.GateCheckRow { good = (int)pair.Key, result = pair.Value ?? "" };
                n++;
            }

            return rows;
        }

        void ApplyGates(RunSave save)
        {
            pendingGate.Clear();
            if (save.pendingGates == null)
                return;
            for (int i = 0; i < save.pendingGates.Length; i++)
            {
                RunSave.GateCheckRow row = save.pendingGates[i];
                if (row == null || string.IsNullOrEmpty(row.result))
                    continue;
                if (row.good < 0 || row.good >= WorldIds.GoodCount)
                    continue;
                pendingGate[(GoodId)row.good] = row.result;
            }
        }

        void ApplyDeadEvents(RunSave save)
        {
            priceTips.Clear();
            if (save.priceTips != null)
            {
                for (int i = 0; i < save.priceTips.Length; i++)
                {
                    RunSave.PriceTipRow row = save.priceTips[i];
                    if (row == null)
                        continue;
                    if (row.place < 0 || row.place >= WorldIds.PlaceCount || row.good < 0 || row.good >= WorldIds.GoodCount)
                        continue;
                    priceTips.Add(new PriceTip
                    {
                        Place = (PlaceId)row.place,
                        Good = (GoodId)row.good,
                        Pct = row.pct,
                        ExpiryDay = row.expiryDay
                    });
                }
            }

            eventCooldownLeg.Clear();
            if (save.eventCooldowns != null)
            {
                for (int i = 0; i < save.eventCooldowns.Length; i++)
                {
                    RunSave.CooldownRow row = save.eventCooldowns[i];
                    if (row == null || string.IsNullOrEmpty(row.id))
                        continue;
                    eventCooldownLeg[row.id] = row.leg < 0 ? 0 : row.leg;
                }
            }

            rumourPicks = save.rumourPicks;
            if (save.rumourPickPlace >= 0 && save.rumourPickPlace < WorldIds.PlaceCount)
                rumourPlace = (PlaceId)save.rumourPickPlace;
            if (save.rumourPickGood >= 0 && save.rumourPickGood < WorldIds.GoodCount)
                rumourPickGood = (GoodId)save.rumourPickGood;
            if (save.rumourPickGood2 >= 0 && save.rumourPickGood2 < WorldIds.GoodCount)
                rumourPickGood2 = (GoodId)save.rumourPickGood2;
            if (save.cargoMostGood >= 0 && save.cargoMostGood < WorldIds.GoodCount)
                cargoMost = (GoodId)save.cargoMostGood;
        }

        static void CopyNotes(List<string> into, string[] source)
        {
            into.Clear();
            if (source == null)
                return;
            for (int i = 0; i < source.Length; i++)
            {
                if (!string.IsNullOrEmpty(source[i]))
                    into.Add(source[i]);
            }
        }

        void ApplyRoad(RunSave save)
        {
            Traveling = true;
            edgeLength = save.roadEdge;
            if (edgeLength <= 0.000001f)
                edgeLength = RoadGraph.Length(travelFrom, travelTo);
            TravelDistance = save.travelDistance;
            if (TravelDistance < 0f)
                TravelDistance = 0f;
            if (edgeLength > 0f && TravelDistance > edgeLength)
                TravelDistance = edgeLength;
            LegTravelHours = save.legTravelHours < 0f ? 0f : save.legTravelHours;
            RestoreSavedLegWeather(save);
            AwaitingPace = save.awaitingPace;
            CampPending = save.campPending;
            Pace = save.playbackPace;
            if (Pace != 0 && Pace != 1 && Pace != 2 && Pace != 4)
                Pace = 1;
            HoldTravel = save.holdTravel;
            encounterArmed = save.encounterArmed;
            EncounterHour = save.encounterHour;
            EncounterId = string.IsNullOrEmpty(save.encounterId) ? null : save.encounterId;
            EncounterPending = save.encounterPending;
            EncounterResolved = save.encounterResolved;
            EncounterResult = string.IsNullOrEmpty(save.encounterResult) ? null : save.encounterResult;
            if (EncounterPending && string.IsNullOrEmpty(EncounterId))
            {
                EncounterPending = false;
                EncounterResolved = false;
                HoldTravel = false;
            }

            triggerLive = save.triggerLive || save.beatSchedule;
            midpointFired = save.midpointFired;
            scriptedThisLeg = save.scriptedThisLeg;
            scriptedFired = save.scriptedFired;
            skipLegEvents = save.skipLegEvents;
            int weatherNow = save.lastWeather;
            if (weatherNow < 0 || weatherNow > (int)WeatherKind.Fog)
                weatherNow = 0;
            lastWeather = (WeatherKind)weatherNow;
            eventDestKnown = save.eventDestKnown;
            if (save.eventDest >= 0 && save.eventDest < WorldIds.PlaceCount)
                eventDest = (PlaceId)save.eventDest;
            pendingMapJump = save.pendingMapJump;
            cardQueue.Clear();
            if (save.queuedCards != null)
            {
                for (int i = 0; i < save.queuedCards.Length; i++)
                {
                    if (!string.IsNullOrEmpty(save.queuedCards[i]))
                        cardQueue.Enqueue(save.queuedCards[i]);
                }
            }

            ApplyGates(save);
            drawnThisLeg.Clear();
            if (save.drawnThisLeg != null)
            {
                for (int i = 0; i < save.drawnThisLeg.Length; i++)
                {
                    if (!string.IsNullOrEmpty(save.drawnThisLeg[i]))
                        drawnThisLeg.Add(save.drawnThisLeg[i]);
                }
            }

            crossedBounds.Clear();
            if (save.crossedBounds != null)
            {
                for (int i = 0; i < save.crossedBounds.Length; i++)
                    crossedBounds.Add(save.crossedBounds[i]);
            }

            int leg = save.mapLeg;
            if (leg < 0 || leg > (int)MapLegKind.Final)
                leg = 0;
            mapLeg = (MapLegKind)leg;
            mapFrom = new Vector2(save.mapFromX, save.mapFromY);
            mapTo = new Vector2(save.mapToX, save.mapToY);
            mapSteadyHours = save.mapSteadyHours < 0f ? 0f : save.mapSteadyHours;
            atRest = save.atRest;
            scriptCard = save.scriptCard;
            scriptTitle = string.IsNullOrEmpty(save.scriptTitle) ? null : save.scriptTitle;
            scriptBody = string.IsNullOrEmpty(save.scriptBody) ? null : save.scriptBody;
            cardIndex = save.cardIndex < 0 ? 0 : save.cardIndex;
            previewSteady = save.previewSteady;
            previewScale = save.previewScale <= 0f ? 1f : save.previewScale;
            if (HoldTravel && !EncounterPending && !AwaitingPace && !CampPending)
                HoldTravel = false;
            ClampKitToCapacity();
        }

        void ClampKitToCapacity()
        {
            float waterCap = KitWaterCapacity;
            float rationCap = KitRationCapacity;
            if (WaterLitres > waterCap)
                WaterLitres = waterCap;
            if (RationKg > rationCap)
                RationKg = rationCap;
        }

        RunSave.TownPriceRow[] TownPrices()
        {
            var rows = new RunSave.TownPriceRow[townQuotes.Length];
            for (int i = 0; i < townQuotes.Length; i++)
            {
                TownQuote quote = townQuotes[i];
                rows[i] = new RunSave.TownPriceRow
                {
                    known = quote.Known,
                    day = quote.Day,
                    buy = (int[])quote.Buy.Clone(),
                    sell = (int[])quote.Sell.Clone(),
                    buyDay = (int[])quote.BuyDay.Clone(),
                    sellDay = (int[])quote.SellDay.Clone()
                };
            }

            return rows;
        }

        void CopyTownPrices(RunSave.TownPriceRow[] source)
        {
            ClearTownQuotes();
            if (source == null)
                return;
            int count = source.Length < townQuotes.Length ? source.Length : townQuotes.Length;
            for (int i = 0; i < count; i++)
            {
                RunSave.TownPriceRow row = source[i];
                if (row == null || !row.known || row.buy == null || row.sell == null)
                    continue;
                if (row.buy.Length < WorldIds.GoodCount || row.sell.Length < WorldIds.GoodCount)
                    continue;
                TownQuote quote = townQuotes[i];
                quote.Known = true;
                quote.Day = row.day;
                bool buyDays = row.buyDay != null && row.buyDay.Length >= WorldIds.GoodCount;
                bool sellDays = row.sellDay != null && row.sellDay.Length >= WorldIds.GoodCount;
                for (int good = 0; good < WorldIds.GoodCount; good++)
                {
                    quote.Buy[good] = row.buy[good];
                    quote.Sell[good] = row.sell[good];
                    if (buyDays)
                        quote.BuyDay[good] = row.buyDay[good];
                    else
                        quote.BuyDay[good] = row.buy[good] >= 0 ? row.day : 0;
                    if (sellDays)
                        quote.SellDay[good] = row.sellDay[good];
                    else
                        quote.SellDay[good] = row.sell[good] >= 0 ? row.day : 0;
                }
            }
        }

        static RunSave.PriceRow[] Prices(LoggedPrice[] source)
        {
            var rows = new RunSave.PriceRow[source.Length];
            for (int i = 0; i < source.Length; i++)
            {
                rows[i] = new RunSave.PriceRow
                {
                    seen = source[i].Seen,
                    coin = source[i].Coin,
                    place = (int)source[i].Place
                };
            }

            return rows;
        }

        static void CopyPrices(LoggedPrice[] destination, RunSave.PriceRow[] source)
        {
            int count = destination.Length < source.Length ? destination.Length : source.Length;
            for (int i = 0; i < count; i++)
            {
                destination[i] = new LoggedPrice
                {
                    Seen = source[i].seen,
                    Coin = source[i].coin,
                    Place = (PlaceId)source[i].place
                };
            }
        }

        static RunSave.NpcRow CaptureNpc(NpcCaravan npc)
        {
            var row = new RunSave.NpcRow();
            row.house = (int)npc.House;
            row.dock = (int)npc.Dock;
            row.traveling = npc.Traveling;
            row.from = (int)npc.From;
            row.to = (int)npc.To;
            row.distance = npc.Distance;
            row.edgeLength = npc.EdgeLength;
            row.path = new int[npc.Path.Count];
            for (int i = 0; i < npc.Path.Count; i++)
                row.path[i] = (int)npc.Path[i];
            row.cargo = (int[])npc.Cargo.Clone();
            row.weatherSet = npc.WeatherSet;
            row.weatherSeg = npc.WeatherSeg;
            row.weatherSegs = npc.WeatherSegs;
            row.weatherKind0 = (int)npc.WeatherKinds[0];
            row.weatherKind1 = (int)npc.WeatherKinds[1];
            row.weatherKind2 = (int)npc.WeatherKinds[2];
            row.weatherHeavy0 = npc.WeatherHeavies[0];
            row.weatherHeavy1 = npc.WeatherHeavies[1];
            row.weatherHeavy2 = npc.WeatherHeavies[2];
            row.restHours = npc.RestHours;
            row.masterIndex = npc.MasterIndex;
            return row;
        }

        static NpcCaravan RestoreNpc(RunSave.NpcRow row)
        {
            var npc = new NpcCaravan();
            npc.House = (HouseId)row.house;
            npc.Dock = (PlaceId)row.dock;
            npc.Traveling = row.traveling;
            npc.From = (PlaceId)row.from;
            npc.To = (PlaceId)row.to;
            npc.Distance = row.distance;
            npc.EdgeLength = row.edgeLength;
            for (int i = 0; i < row.path.Length; i++)
                npc.Path.Add((PlaceId)row.path[i]);
            int count = row.cargo.Length < npc.Cargo.Length ? row.cargo.Length : npc.Cargo.Length;
            for (int i = 0; i < count; i++)
                npc.Cargo[i] = row.cargo[i];
            npc.WeatherSet = row.weatherSet;
            npc.WeatherSeg = row.weatherSeg;
            npc.WeatherSegs = row.weatherSegs;
            npc.WeatherKinds[0] = ClampWeather(row.weatherKind0);
            npc.WeatherKinds[1] = ClampWeather(row.weatherKind1);
            npc.WeatherKinds[2] = ClampWeather(row.weatherKind2);
            npc.WeatherHeavies[0] = row.weatherHeavy0;
            npc.WeatherHeavies[1] = row.weatherHeavy1;
            npc.WeatherHeavies[2] = row.weatherHeavy2;
            npc.RestHours = row.restHours;
            npc.MasterIndex = row.masterIndex;
            return npc;
        }
    }
}
