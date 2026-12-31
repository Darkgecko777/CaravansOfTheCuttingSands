#if UNITY_EDITOR
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Caravans.Play
{
    public sealed partial class CaravanSession
    {
        internal bool TrailerQuietHeld { get; private set; }

        // Five seconds of road time runs past the dusk hour, so this capture keeps the clock where the shot set it.
        internal bool TrailerHoldClock { get; private set; }

        // Zero leaves the road at the session pace. The dawn clip sets a fraction so the walk stays in the Dune Sea.
        internal float TrailerMarchScale { get; private set; }

        int trailerResumePace;

        internal int TrailerRushIndex
        {
            get { return rushCargoIndex; }
        }

        internal bool TrailerHoldPicture { get; private set; }

        internal void TrailerReleaseQuiet()
        {
            TrailerQuietHeld = false;
            TrailerHoldPicture = false;
            TrailerHoldClock = false;
            TrailerMarchScale = 0f;
            trailerResumePace = 0;
            trailerStormHeavy = false;
        }

        internal void TrailerPinClock()
        {
            TrailerHoldClock = true;
        }

        internal void TrailerPinMarch(float scale)
        {
            if (scale < 0.05f)
                scale = 0.05f;
            if (scale > 1f)
                scale = 1f;
            TrailerMarchScale = scale;
        }

        // Trailer remake, editor-only. Holds the caravan still until the recorder starts, then restores the pace.
        internal void TrailerHoldDeparture(int pace)
        {
            trailerResumePace = pace;
            SetPaused(true);
        }

        internal void TrailerReleaseHold()
        {
            if (trailerResumePace != 1 && trailerResumePace != 2 && trailerResumePace != 4)
                return;
            int pace = trailerResumePace;
            trailerResumePace = 0;
            ChoosePace(pace);
        }

        // Store capture, editor-only. Keeps the road picture up while the sky changes.
        internal void TrailerKeepPicture()
        {
            TrailerHoldPicture = true;
        }

        internal void TrailerMoveNpcs(float hours)
        {
            MoveNpcs(hours);
            Touch();
        }

        internal void TrailerEnsureDuzhuOffer()
        {
            EnsureMountStock();
            if (mountStock == null)
                return;
            for (int i = 0; i < mountStock.Length; i++)
            {
                RunSave.CityStock city = mountStock[i];
                if (city == null || city.place != (int)PlaceId.Kharun || city.ids == null || city.ids.Length == 0)
                    continue;
                for (int n = 0; n < city.ids.Length; n++)
                {
                    if (!string.IsNullOrEmpty(city.ids[n]) && city.ids[n].StartsWith("duzhu", System.StringComparison.Ordinal))
                        return;
                }

                city.ids[city.ids.Length - 1] = "duzhu_3";
                Touch();
                return;
            }
        }

        internal string TrailerDuzhuOffer()
        {
            TrailerEnsureDuzhuOffer();
            string[] ids = CityOfferIds();
            for (int i = 0; i < ids.Length; i++)
            {
                if (!string.IsNullOrEmpty(ids[i]) && ids[i].StartsWith("duzhu", System.StringComparison.Ordinal))
                    return ids[i];
            }

            return "duzhu_3";
        }

        internal bool TrailerForceWeather(WeatherKind kind, bool heavy)
        {
            if (!ShotPlaceWeather(kind, CaravanPoint, 0.12f))
                return false;
            DebugSetWeather(kind, heavy);
            TrailerPinLegWeather(kind, heavy);
            return WeatherAt(CaravanPoint) == kind && LegHeavy == (heavy && kind != WeatherKind.Clear);
        }

        // A 12 s road take can cross a weather segment. Pin the forced kind on every segment so CatchLegWeather keeps it.
        void TrailerPinLegWeather(WeatherKind kind, bool heavy)
        {
            bool on = heavy && kind != WeatherKind.Clear;
            int n = legSegments;
            if (n < 1)
                n = 1;
            if (n > MaxRoadSegments)
                n = MaxRoadSegments;
            for (int s = 0; s < n; s++)
            {
                legKinds[s] = kind;
                legHeavies[s] = on;
            }
        }

        bool trailerStormHeavy;

        internal void TrailerSetClock(int day, float hour)
        {
            Day = day;
            Hour = hour;
            Touch();
        }

        internal void TrailerQuietRoad()
        {
            if (!EncounterPending)
            {
                encounterArmed = false;
                EncounterHour = -1f;
            }

            bool held = TrailerQuietHeld;
            TrailerQuietHeld = true;
            if (!held)
                Touch();
        }

        internal void TrailerAdvanceLeg(float fraction)
        {
            if (!Traveling || edgeLength <= 0.000001f)
                return;
            float target = edgeLength * fraction;
            if (target < 0f)
                target = 0f;
            int guard = 0;
            while (TravelDistance < target - 0.000001f && guard++ < 20000)
            {
                TrailerQuietRoad();
                float before = TravelDistance;
                Tick(1f / 60f);
                if (TravelDistance <= before + 0.0000001f)
                    break;
                if (!Traveling || CampPending || EncounterPending)
                    break;
            }
        }

        internal bool TrailerPlaceWeather(WeatherKind kind, Vector2 center, float radius, Vector2 velocity)
        {
            return ShotPlaceWeather(kind, center, radius);
        }

        internal void ShotSetBasis(int index, int basis)
        {
            if (index < 0 || index >= stacks.Count)
                return;
            CargoUnit unit = stacks[index];
            unit.Basis = basis;
            stacks[index] = unit;
            Touch();
        }

        internal void TrailerGiveCargo(GoodId good, float integrity, int basis)
        {
            GiveCargo(good, integrity);
            CargoUnit unit = stacks[stacks.Count - 1];
            unit.Basis = basis;
            stacks[stacks.Count - 1] = unit;
            Touch();
        }

        internal string TrailerResolveTone(int choice, bool good)
        {
            string want = good ? "good" : "bad";
            EncounterCard card = EncounterCards.Find(EncounterId);
            if (card == null || card.choices == null || choice < 0 || choice >= card.choices.Length)
                return null;
            EncounterOutcome[] outcomes = EncounterCards.Adjust(
                card,
                card.choices[choice],
                HasTrait(card.traitTag),
                HasSkill(card.skillTag));
            for (int i = 0; i < outcomes.Length; i++)
            {
                if (!string.Equals(outcomes[i].tone, want, System.StringComparison.OrdinalIgnoreCase))
                    continue;
                ResolveOutcome(choice, outcomes[i].key);
                return EncounterResult;
            }

            if (outcomes.Length == 1 && outcomes[0] != null)
            {
                ResolveOutcome(choice, outcomes[0].key);
                return EncounterResult;
            }

            return null;
        }

        internal string TrailerFingerprint()
        {
            CultureInfo culture = CultureInfo.InvariantCulture;
            var line = new StringBuilder();
            line.Append(RunSeed);
            for (int i = 0; i < npcs.Count; i++)
            {
                line.Append('|');
                line.Append(npcs[i].Dock);
            }

            line.Append('|').Append(Day);
            line.Append('|').Append(Hour.ToString("0.00", culture));
            line.Append('|').Append(Dock);
            line.Append('|').Append(Traveling);
            line.Append('|').Append(TravelDistance.ToString("0.000", culture));
            line.Append('|').Append(Coin);
            for (int i = 0; i < stacks.Count; i++)
            {
                line.Append('|');
                line.Append(stacks[i].Good);
            }

            line.Append('|').Append(OwnedMapPieces);
            line.Append('|').Append(EncounterId ?? string.Empty);
            line.Append('|').Append(EncounterResult ?? string.Empty);
            line.Append('|').Append(RoadNoteCount);
            line.Append('|').Append(HagglerHired);
            line.Append('|').Append(GuardHired);
            line.Append('|').Append(WaterLitres.ToString("0.00", culture));
            line.Append('|').Append(RationKg.ToString("0.00", culture));
            line.Append('|').Append(((int)LegWeather).ToString(culture));
            line.Append('|').Append(LegHeavy ? "1" : "0");
            return line.ToString();
        }

        internal bool TrailerApply(string shotId)
        {
            TrailerReleaseQuiet();
            switch (shotId)
            {
                case "02_kharun_market":
                    TrailerSetClock(1, 7f);
                    return Dock == PlaceId.Kharun && CargoCount == 0;
                case "03_depart_draven":
                    TrailerSetClock(1, 8f);
                    FillKit();
                    return TrailerBuyPacks(2);
                case "04_road_day":
                    if (!TrailerOpenLeg(PlaceId.Draven, 2, 0.30f, 2, 10f))
                        return false;
                    ShotShowNpcTokens();
                    return TrailerRivalInSight();
                case "05_market_buy":
                    stacks.Clear();
                    SetCoin(600);
                    TrailerSetClock(1, EconomyRates.MorningHour);
                    ShotDockAt(PlaceId.Kharun);
                    return CargoCount == 0 && Coin == 600;
                case "06_market_sell":
                    return TrailerGiveBought(PlaceId.Draven, 3, 20);
                case "07_inn_fill":
                    ShotDockAt(PlaceId.Draven);
                    SetKit(KitWaterCapacity * 0.4f, KitRationCapacity * 0.4f);
                    SetCoin(300);
                    return StockOf(PlaceId.Draven, GoodId.Water) > 0
                        && StockOf(PlaceId.Draven, GoodId.Rations) > 0
                        && Coin >= BuyCost(PlaceId.Draven, GoodId.Water) + BuyCost(PlaceId.Draven, GoodId.Rations);
                case "08_road_dusk":
                    return TrailerOpenLeg(PlaceId.Brineford, 2, 0.25f, 3, 16.5f);
                case "09_tavern_hire":
                    ShotDockAt(PlaceId.Kharun);
                    SetCoin(Mathf.Max(400, EconomyRates.SmugglerHire));
                    return !GuardHired && !HagglerHired && Coin >= EconomyRates.SmugglerHire;
                case "10_gates_scout_rush":
                    ShotDockAt(PlaceId.Kharun);
                    FillKit();
                    SetCoin(Mathf.Max(Coin, 400));
                    return TrailerBuyPacks(2);
                case "11_encounter_good":
                    FillKit();
                    if (!ShotDepartPaused(PlaceId.Draven))
                        return false;
                    ShotEncounter("CA-11");
                    return EncounterPending && EncounterId == "CA-11" && RationKg >= 3f;
                case "12_skins_low":
                    if (!ShotDepartPaused(PlaceId.Draven))
                        return false;
                    ShotDropDrinkPacks();
                    SetKit(3.5f, 1.4f);
                    ShotOpenCritical();
                    return CriticalPending && HoldTravel;
                case "13_guard_save":
                    ShotDockAt(PlaceId.Kharun);
                    SetCoin(Mathf.Max(Coin, EconomyRates.SmugglerHire));
                    ShotOfferAgent("Guard");
                    if (!TryHireAgent("Guard"))
                        return false;
                    if (!TrailerGiveDistinct(3))
                        return false;
                    if (!ShotDepartPaused(PlaceId.Draven))
                        return false;
                    ChooseRoadPace(RoadPace.Rush);
                    ShotEncounter("CA-03");
                    return GuardHired && ChosenPace == RoadPace.Rush && EncounterId == "CA-03" && CargoCount == 3;
                case "14_sandstorm_in":
                    if (!TrailerOpenLeg(PlaceId.Draven, 2, 0.20f, 2, 11f))
                        return false;
                    return TrailerPlaceIncomingSandstorm();
                case "15_rush_cargo_loss":
                    return TrailerArmRushLoss();
                case "16_logbook_road_note":
                    if (!TrailerArmRushLoss())
                        return false;
                    string result = TrailerResolveTone(0, false);
                    if (string.IsNullOrEmpty(result) || result.IndexOf("The rush cost you one", System.StringComparison.Ordinal) < 0)
                        return false;
                    if (RoadNoteCount < 1)
                        return false;
                    ShotDockAt(PlaceId.Draven);
                    return !Traveling && RoadNoteCount >= 1;
                case "18_rank_up":
                    return TrailerArmRank();
                case "19_tavern_map_piece":
                    ShotDockAt(PlaceId.Kharun);
                    SetCoin(2000);
                    return MapPieceOnSale(1) && !MapPieceOwned(1);
                case "20_westmark_gate":
                    return TrailerArmWestmark();
                case "21_sarn_road":
                    return TrailerArmWestmark();
                case "22_embarked":
                    ShotOwnPieces(5, true);
                    ShotShowEnd();
                    return EndScreenUp;
                case "23_camp_card":
                    if (!ShotDepartPaused(PlaceId.Draven))
                        return false;
                    ShotCamp();
                    return Traveling && AwaitingPace && !CampPending;
                case "24_departure_short":
                    ShotDockAt(PlaceId.Kharun);
                    ShotDropDrinkPacks();
                    SetKit(1f, 0.5f);
                    return Dock == PlaceId.Kharun && CanTakeRoad();
                case "25_rescue_dry":
                    if (!ShotDepartPaused(PlaceId.Draven))
                        return false;
                    ShotOpenDeath();
                    return DeathPending;
                case "26_sarns_rest":
                    ShotOwnPieces(5, true);
                    ShotDockAt(PlaceId.Westmark);
                    if (!TryStartGateRoad())
                        return false;
                    CompleteMapLeg();
                    return RestPending;
                case "27_ridgewatch_market":
                    ShotDockAt(PlaceId.Ridgewatch);
                    TrailerSetClock(1, EconomyRates.MorningHour);
                    return Dock == PlaceId.Ridgewatch && CargoCount == 0;
                case "28_road_night_4x":
                    return TrailerOpenLeg(PlaceId.Draven, 4, 0.40f, 2, 22f);
                // Store capture, editor-only.
                case "01_market":
                    return TrailerStoreMarket();
                case "02_gates":
                    return TrailerStoreGates();
                case "03_road_day":
                    return TrailerStoreRoad(13.5f, 1, 0.40f);
                case "04_road_dusk_to_night":
                    return TrailerStoreRoad(17.2f, 1, 0.40f);
                case "05_event":
                    return TrailerStoreEvent();
                case "06_rival_pass":
                    return TrailerStoreRoad(13.5f, 1, 0.40f);
                case "07_tavern":
                    return TrailerStoreTavern();
                case "08_lore_book":
                    return TrailerStoreLore();
                // Trailer remake, editor-only.
                case "01_dawn_crossing":
                    SuppressEncounters = true;
                    if (!TrailerDuzhu() || !TrailerHoldRoad(PlaceId.Kaleth, 1, 0.40f, 1, 5.5f, 2))
                        return false;
                    // The Dune Sea lasts about seven seconds at Steady on the duzhu. This capture walks it more slowly so eight seconds stay inside it.
                    TrailerPinMarch(0.80f);
                    TrailerPinClock();
                    TrailerKeepPicture();
                    ClearPasses();
                    return Traveling && Pace == 0 && LegDestination == PlaceId.Kaleth && MerchantMountTier == 2 && RoadBiome(LegProgress) == "Dune Sea";
                case "02_leave_kharun_gates":
                    TrailerSetClock(1, 8f);
                    FillKit();
                    return TrailerBuyPacks(2);
                case "03_market_ledger_max_buy":
                    stacks.Clear();
                    SetCoin(600);
                    TrailerSetClock(1, EconomyRates.MorningHour);
                    ShotDockAt(PlaceId.Kharun);
                    return CargoCount == 0 && Coin == 600 && Dock == PlaceId.Kharun;
                case "04_road_day_rival_pass":
                    if (!TrailerDuzhu() || !TrailerHoldRoad(PlaceId.Kaleth, 1, 0.40f, 1, 13.5f, 2))
                        return false;
                    ClearPasses();
                    TrailerKeepPicture();
                    return Traveling && Pace == 0 && LegDestination == PlaceId.Kaleth && MerchantMountTier == 2 && RoadBiome(LegProgress) == "Dune Sea";
                case "05_sell_profit":
                    return TrailerGiveBought(PlaceId.Draven, 3, 20);
                case "06_tavern_hire":
                    ShotDockAt(PlaceId.Kharun);
                    SetCoin(Mathf.Max(400, EconomyRates.SmugglerHire));
                    return !GuardHired && !HagglerHired && Coin >= EconomyRates.SmugglerHire;
                case "07_gates_scout_report":
                    ShotDockAt(PlaceId.Kharun);
                    FillKit();
                    ShotEnsureScoutPoints();
                    SetCoin(Mathf.Max(Coin, 200));
                    return !Traveling && Dock == PlaceId.Kharun && CanTakeRoad();
                case "08_event_card_choice_result":
                    return TrailerDuzhu() && TrailerPauseOnRoad(PlaceId.Draven, 0.45f, 11f);
                case "09_manifest_condition":
                    return TrailerGiveSpoiled();
                case "10_sandstorm_in":
                    if (!TrailerDuzhu() || !TrailerOpenLeg(PlaceId.Draven, 1, 0.20f, 2, 11f))
                        return false;
                    if (!TrailerPlaceIncomingSandstorm())
                        return false;
                    TrailerHoldDeparture(1);
                    TrailerKeepPicture();
                    return Traveling && Pace == 0 && MerchantMountTier == 2 && WeatherAt(CaravanPoint) == WeatherKind.Clear;
                case "11_night_road":
                    return TrailerDuzhu() && TrailerHoldRoad(PlaceId.Kaleth, 1, 0.42f, 2, 22f);
                case "12_cargo_loss_result":
                    return TrailerDuzhu() && TrailerArmRushLoss(false);
                case "13_living_lumber":
                    ShotDockAt(PlaceId.Zamath);
                    TrailerSetClock(1, EconomyRates.MorningHour);
                    return !Traveling && Dock == PlaceId.Zamath;
                case "14_rank_up_toast":
                    return TrailerArmRank();
                case "16_stables_mounts":
                    ShotDockAt(PlaceId.Kharun);
                    SetCoin(2000);
                    TrailerSetClock(1, EconomyRates.MorningHour);
                    return !Traveling && Dock == PlaceId.Kharun && Coin >= 800 && !MountOwned("duzhu_3");
                case "17_tavern_sarn_heirloom":
                    ShotDockAt(PlaceId.Kharun);
                    SetCoin(2000);
                    return MapPieceOnSale(1) && !MapPieceOwned(1);
                case "18_sarn_road_embark":
                    return TrailerArmWestmark();
                case "19_city_market":
                    ShotDockAt(PlaceId.Thalor);
                    TrailerSetClock(1, EconomyRates.MorningHour);
                    return !Traveling && Dock == PlaceId.Thalor;
                case "20_dusk_road":
                    if (!TrailerDuzhu() || !TrailerHoldRoad(PlaceId.Kaleth, 1, 0.41f, 1, 17.5f, 2))
                        return false;
                    TrailerPinClock();
                    TrailerKeepPicture();
                    ClearPasses();
                    return Traveling && Pace == 0 && LegDestination == PlaceId.Kaleth && MerchantMountTier == 2;
                case "21_map_route_dotted":
                    ShotDockAt(PlaceId.Kharun);
                    TrailerDuzhu();
                    FillKit();
                    ShotShowNpcTokens();
                    TrailerSetClock(1, EconomyRates.MorningHour);
                    return !Traveling && Dock == PlaceId.Kharun && MerchantMountTier == 2 && CanTakeRoad();
                // Trailer mount montage, editor-only.
                case "m1_mount_thrask_dawn":
                    return TrailerThrask() && TrailerHoldRoad(PlaceId.Kaleth, 1, 0.41f, 1, 5.5f, 1);
                case "m2_mount_duzhu_midday":
                    return TrailerDuzhu() && TrailerHoldRoad(PlaceId.Kaleth, 1, 0.41f, 1, 12f);
                case "m3_mount_pincer_dusk":
                    if (!TrailerPincer() || !TrailerHoldRoad(PlaceId.Kaleth, 1, 0.41f, 1, 17.5f, 3))
                        return false;
                    TrailerPinClock();
                    return true;
                // Launch trailer, editor-only.
                case "01_sandstorm":
                    SuppressEncounters = true;
                    if (!TrailerHoldRoad(PlaceId.Draven, 1, 0.28f, 1, 11f, 1))
                        return false;
                    if (!TrailerForceWeather(WeatherKind.Sandstorm, true))
                        return false;
                    TrailerKeepPicture();
                    ClearPasses();
                    return Traveling && LegDestination == PlaceId.Draven && WeatherAt(CaravanPoint) == WeatherKind.Sandstorm && LegHeavy;
                case "03_buy_kharun":
                    stacks.Clear();
                    SetCoin(600);
                    if (!TrailerNearArrival(PlaceId.Draven, PlaceId.Kharun, 1, EconomyRates.MorningHour, 1))
                        return false;
                    return Traveling && LegDestination == PlaceId.Kharun && CargoCount == 0 && Coin == 600;
                case "04_road_rival":
                    SuppressEncounters = true;
                    if (!TrailerHoldRoad(PlaceId.Draven, 1, 0.32f, 1, 13.5f, 1))
                        return false;
                    ClearPasses();
                    TrailerKeepPicture();
                    return Traveling && LegDestination == PlaceId.Draven && WeatherAt(CaravanPoint) == WeatherKind.Clear;
                case "05_sell_draven":
                    if (!TrailerNearArrival(PlaceId.Kharun, PlaceId.Draven, 1, EconomyRates.MorningHour, 1))
                        return false;
                    return TrailerGiveBoughtKeepRoad(4, 20);
                case "06_heat":
                    SuppressEncounters = true;
                    if (!TrailerHoldRoad(PlaceId.Draven, 1, 0.30f, 1, 13.5f, 1))
                        return false;
                    if (!TrailerForceWeather(WeatherKind.Heat, true))
                        return false;
                    SetKit(22f, KitRationCapacity);
                    TrailerKeepPicture();
                    ClearPasses();
                    return Traveling && LegDestination == PlaceId.Draven && WeatherAt(CaravanPoint) == WeatherKind.Heat && LegHeavy && WaterLitres > 8f;
                case "07_storm_stretch":
                    SuppressEncounters = true;
                    if (!TrailerDuzhu() || !TrailerHoldRoad(PlaceId.Draven, 1, 0.22f, 2, 11f, 2))
                        return false;
                    if (!TrailerForceWeather(WeatherKind.Sandstorm, true))
                        return false;
                    TrailerKeepPicture();
                    ClearPasses();
                    return Traveling && Pace == 0 && MerchantMountTier == 2 && WeatherAt(CaravanPoint) == WeatherKind.Sandstorm && LegHeavy;
                case "08_event_choice":
                    if (!TrailerPauseOnRoad(PlaceId.Draven, 0.45f, 11f))
                        return false;
                    ShotEncounter("TE-BL-02");
                    return EncounterPending && EncounterId == "TE-BL-02" && EncounterChoiceCount >= 1;
                case "09_buy_contraband":
                    stacks.Clear();
                    SetCoin(800);
                    if (!TrailerNearArrival(PlaceId.Moraq, PlaceId.Ghorath, 1, EconomyRates.MorningHour, 1))
                        return false;
                    return Traveling && LegDestination == PlaceId.Ghorath && StockOf(PlaceId.Ghorath, GoodId.DreamLotusNectar) > 0 && Coin >= BuyCost(PlaceId.Ghorath, GoodId.DreamLotusNectar);
                case "10_tavern_sale":
                    stacks.Clear();
                    GiveCargo(GoodId.DreamLotusNectar, 1f);
                    SetCoin(400);
                    ForceInspection(InspectionForce.Pass);
                    if (!TrailerNearArrival(PlaceId.Draven, PlaceId.Kharun, 1, EconomyRates.MorningHour, 1))
                        return false;
                    return Traveling && LegDestination == PlaceId.Kharun && CargoOf(GoodId.DreamLotusNectar) > 0;
                case "11_gate_inspection":
                    stacks.Clear();
                    GiveCargo(GoodId.DreamLotusNectar, 1f);
                    SetCoin(800);
                    ForceInspection(InspectionForce.Fine);
                    if (!TrailerNearArrival(PlaceId.Draven, PlaceId.Kharun, 1, EconomyRates.MorningHour, 1))
                        return false;
                    return Traveling && LegDestination == PlaceId.Kharun && CargoOf(GoodId.DreamLotusNectar) > 0;
                case "12_stables":
                    TrailerThrask();
                    TrailerEnsureDuzhuOffer();
                    SetCoin(2000);
                    FillKit();
                    if (!TrailerNearArrival(PlaceId.Draven, PlaceId.Kharun, 1, EconomyRates.MorningHour, 1))
                        return false;
                    return Traveling && LegDestination == PlaceId.Kharun && Coin >= 800 && MerchantMountTier == 1;
                case "13_duzhu_road":
                    SuppressEncounters = true;
                    if (!TrailerDuzhu() || !TrailerHoldRoad(PlaceId.Kaleth, 1, 0.40f, 1, 13.5f, 2))
                        return false;
                    ClearPasses();
                    TrailerKeepPicture();
                    return Traveling && LegDestination == PlaceId.Kaleth && MerchantMountTier == 2 && WeatherAt(CaravanPoint) == WeatherKind.Clear;
                case "14_hire_agent":
                    ShotClearAgents();
                    ShotOfferAgent("Haggler");
                    SetCoin(Mathf.Max(800, AgentHireCost("Haggler") + 200));
                    if (!TrailerNearArrival(PlaceId.Draven, PlaceId.Kharun, 1, EconomyRates.MorningHour, 1))
                        return false;
                    return Traveling && LegDestination == PlaceId.Kharun && !AgentHired("Haggler") && Coin >= AgentHireCost("Haggler");
                case "15_map_rivals":
                    FillKit();
                    ShotShowNpcTokens();
                    if (!TrailerNearArrival(PlaceId.Draven, PlaceId.Kharun, 1, EconomyRates.MorningHour, 1))
                        return false;
                    return Traveling && LegDestination == PlaceId.Kharun;
                case "16_living_lumber":
                    if (!TrailerNearArrival(PlaceId.Kaleth, PlaceId.Zamath, 1, EconomyRates.MorningHour, 1))
                        return false;
                    return Traveling && LegDestination == PlaceId.Zamath;
                case "17_lore_book":
                    ShotDressLore();
                    if (!TrailerNearArrival(PlaceId.Draven, PlaceId.Kharun, 1, EconomyRates.MorningHour, 1))
                        return false;
                    return Traveling && LegDestination == PlaceId.Kharun && LoreGoodOpen(GoodId.LivingLumber) && LoreGoodOpen(GoodId.ShimmersteelJars);
                case "18_fog_night":
                    SuppressEncounters = true;
                    if (!TrailerHoldRoad(PlaceId.Draven, 1, 0.30f, 1, 22f, 1))
                        return false;
                    if (!TrailerForceWeather(WeatherKind.Fog, true))
                        return false;
                    TrailerPinClock();
                    TrailerKeepPicture();
                    ClearPasses();
                    return Traveling && LegDestination == PlaceId.Draven && WeatherAt(CaravanPoint) == WeatherKind.Fog && LegHeavy;
                case "19_sarn_heirloom":
                    SuppressEncounters = true;
                    ShotDockAt(PlaceId.Kharun);
                    stacks.Clear();
                    GiveCargo(GoodId.DreamLotusNectar, 1f);
                    SetCoin(2000);
                    TrailerSetClock(1, EconomyRates.MorningHour);
                    return !Traveling && Dock == PlaceId.Kharun && Coin >= 600 && MapPieceOnSale(1) && !MapPieceOwned(1) && CargoOf(GoodId.DreamLotusNectar) > 0;
                case "20_profit_sales":
                    SuppressEncounters = true;
                    if (!TrailerDuzhu())
                        return false;
                    ShotDockAt(PlaceId.Zamath);
                    TrailerSetClock(1, EconomyRates.MorningHour);
                    FillKit();
                    return !Traveling && Dock == PlaceId.Zamath && TrailerGiveBoughtHere(8, 20);
                default:
                    return false;
            }
        }

        // Store capture, editor-only.
        bool TrailerStoreMarket()
        {
            ShotArmStoreCapture();
            ShotDockAt(PlaceId.Kharun);
            ForgetCharacterSeen("kharun.market.sadek");
            TrailerSetClock(1, EconomyRates.MorningHour);
            return !Traveling && Dock == PlaceId.Kharun && CargoCount >= 5 && MerchantMountTier == 2;
        }

        bool TrailerStoreGates()
        {
            ShotArmStoreCapture();
            ShotDockAt(PlaceId.Kharun);
            FillKit();
            ForgetCharacterSeen("kharun.gates.navi");
            return !Traveling && CanTakeRoad() && CargoCount >= 5 && MapPieceOwned(1);
        }

        bool TrailerStoreRoad(float hour, int pace, float fraction)
        {
            ShotArmStoreCapture();
            // The Dune Sea is the middle fifth of this leg, 0.40 to 0.60. At Steady on the duzhu that is about seven seconds, so a store clip starts at the opening and stays inside it.
            if (!TrailerOpenLeg(PlaceId.Kaleth, pace, fraction, 1, hour))
                return false;
            ClearPasses();
            return Traveling && LegDestination == PlaceId.Kaleth && MerchantMountTier == 2 && CargoCount >= 5 && WeatherAt(CaravanPoint) == WeatherKind.Clear;
        }

        bool TrailerStoreEvent()
        {
            ShotArmStoreCapture();
            if (!TrailerOpenLeg(PlaceId.Draven, 2, 0.50f, 1, 13.5f))
                return false;
            SetPaused(true);
            ShotEncounter("TE-BL-02");
            return EncounterPending && EncounterId == "TE-BL-02" && EncounterTitle == "Dagh Counts Packs" && EncounterChoiceCount >= 3;
        }

        bool TrailerStoreTavern()
        {
            ShotArmStoreCapture();
            ShotDockAt(PlaceId.Kharun);
            MarkCharacterSeen(CharacterLines.TamsaId);
            return !Traveling && Dock == PlaceId.Kharun && MapPieceOwned(1);
        }

        bool TrailerStoreLore()
        {
            ShotArmStoreCapture();
            ShotDockAt(PlaceId.Kharun);
            ShotDressLore();
            return !Traveling && LoreGoodOpen(GoodId.ShimmersteelJars);
        }

        internal bool TrailerRivalInSight()
        {
            if (NpcCount < 3 || !Traveling)
                return false;
            float vision = VisionRadius();
            Vector2 point = CaravanPoint;
            for (int i = 0; i < 3; i++)
            {
                NpcMark mark = NpcMarkAt(i);
                if (!mark.Traveling)
                    continue;
                if (RoadPath.MapDistance(point, mark.Point) <= vision + 0.0001f)
                    return true;
            }

            return false;
        }

        bool TrailerOpenLeg(PlaceId dest, int pace, float fraction, int day, float hour)
        {
            if (Traveling)
                return false;
            if (Dock != PlaceId.Kharun)
                ShotDockAt(PlaceId.Kharun);
            FillKit();
            if (!TrailerParkClear())
                return false;
            ChooseRoadPace(RoadPace.Steady);
            if (!DepartTo(dest))
                return false;
            ChoosePace(pace);
            if (LegWeather != WeatherKind.Clear)
                return false;
            if (fraction > 0f)
                TrailerAdvanceLeg(fraction);
            if (!Traveling || CampPending || EncounterPending)
                return false;
            TrailerSetClock(day, hour);
            if (!TrailerParkClear())
                return false;
            TrailerQuietRoad();
            return TrailerSkyClear();
        }

        bool TrailerParkClear()
        {
            PinClearOutlooks();
            if (Traveling)
                ApplyLegWeather(WeatherKind.Clear, false);
            trailerStormHour = -1f;
            Touch();
            return true;
        }

        bool TrailerSkyClear()
        {
            return WeatherAt(CaravanPoint) == WeatherKind.Clear;
        }

        bool TrailerPlaceIncomingSandstorm()
        {
            if (!Traveling || WeatherAt(CaravanPoint) != WeatherKind.Clear)
                return false;
            trailerStormHour = LegTravelHours + HoursForTicks(144);
            Touch();
            return true;
        }

        bool ScoreStorm(float distance, Vector2 center, Vector2 velocity, float radius, float vision, out int entry, out bool held)
        {
            entry = -1;
            held = false;
            float cursor = distance;
            Vector2 storm = center;
            float opened = RoadPath.MapDistance(RoadGraph.PointAlong(travelFrom, travelTo, cursor), storm);
            if (opened <= radius + 0.002f || opened >= vision - 0.004f)
                return false;
            bool inside = false;
            for (int tick = 0; tick < 420; tick++)
            {
                StepStorm(ref cursor, ref storm, velocity);
                float gap = RoadPath.MapDistance(RoadGraph.PointAlong(travelFrom, travelTo, cursor), storm);
                if (gap <= radius)
                {
                    if (entry < 0)
                        entry = tick;
                    inside = true;
                }
                else if (entry >= 0)
                {
                    inside = false;
                }
            }

            held = entry >= 0 && inside;
            return entry >= 0 && entry < 300;
        }

        void StepStorm(ref float distance, ref Vector2 center, Vector2 velocity)
        {
            float speed = Mathf.Max(0.01f, MoveSpeed(ChosenPace));
            float scale = Mathf.Max(0.01f, LegScale);
            float duration = TravelScale.RealSeconds * (edgeLength / RoadPath.Length) * scale / speed;
            float step = edgeLength / duration * Pace * (1f / 60f);
            float next = distance + step;
            if (next > edgeLength)
                next = edgeLength;
            float moved = next - distance;
            float hours = 0f;
            if (moved > 0f)
                hours = moved / RoadPath.Length * TravelScale.BaseLegHours * scale / speed;
            distance = next;
            center += velocity * hours;
            center.x = Mathf.Repeat(center.x, 1f);
            center.y = Mathf.Repeat(center.y, 1f);
        }

        Vector2 RoadPointAfter(float distance, int ticks)
        {
            float cursor = distance;
            Vector2 unused = Vector2.zero;
            for (int i = 0; i < ticks; i++)
                StepStorm(ref cursor, ref unused, Vector2.zero);
            return RoadGraph.PointAlong(travelFrom, travelTo, cursor);
        }

        float HoursForTicks(int ticks)
        {
            float speed = Mathf.Max(0.01f, MoveSpeed(ChosenPace));
            float scale = Mathf.Max(0.01f, LegScale);
            float duration = TravelScale.RealSeconds * (edgeLength / RoadPath.Length) * scale / speed;
            float step = edgeLength / duration * Pace * (1f / 60f);
            if (step <= 0f)
                return 0f;
            float hours = step / RoadPath.Length * TravelScale.BaseLegHours * scale / speed;
            return hours * ticks;
        }

        static Vector2 MapOffset(float angle, float mapDist)
        {
            float aspect = RoadPath.Aspect;
            return new Vector2(Mathf.Cos(angle) * mapDist / aspect, Mathf.Sin(angle) * mapDist);
        }

        bool TrailerArmRushLoss(bool openCard = true)
        {
            ShotDockAt(PlaceId.Kharun);
            if (!TrailerGiveDistinct(4))
                return false;
            if (!ShotDepartPaused(PlaceId.Draven))
                return false;
            ChooseRoadPace(RoadPace.Rush);
            int best = 0;
            int value = -1;
            for (int i = 0; i < CargoCount; i++)
            {
                int sell = SellValueAt(i);
                if (sell <= value)
                    continue;
                value = sell;
                best = i;
            }

            ForceRushCargoLossChance(1f);
            ForceRushCargoIndex(best);
            if (openCard)
                ShotEncounter("CA-04");
            bool card = !openCard || EncounterId == "CA-04";
            return ChosenPace == RoadPace.Rush && !GuardHired && card && CargoCount == 4 && rushCargoIndex == best && EncounterPending == openCard;
        }

        // Trailer remake, editor-only.
        bool TrailerDuzhu()
        {
            RememberStable("duzhu_3");
            SetCaravan(2, 0);
            return MerchantMountTier == 2;
        }

        bool TrailerThrask()
        {
            RememberStable("thrask_1");
            SetCaravan(1, 0);
            return MerchantMountTier == 1 && MountOwned("thrask_1");
        }

        bool TrailerPincer()
        {
            RememberStable("pincer_3");
            SetCaravan(3, 0);
            return MerchantMountTier == 3 && MountOwned("pincer_3");
        }

        bool TrailerHoldRoad(PlaceId dest, int pace, float fraction, int day, float hour, int tier = 2)
        {
            if (!TrailerOpenLeg(dest, pace, fraction, day, hour))
                return false;
            TrailerHoldDeparture(pace);
            return Traveling && Pace == 0 && LegDestination == dest && MerchantMountTier == tier;
        }

        bool TrailerNearArrival(PlaceId origin, PlaceId dest, int day, float hour, int tier)
        {
            SuppressEncounters = true;
            ShotDockAt(origin);
            if (tier >= 2)
            {
                if (!TrailerDuzhu())
                    return false;
            }
            else if (!TrailerThrask())
                return false;
            FillKit();
            TrailerSetClock(day, hour);
            ChooseRoadPace(RoadPace.Steady);
            if (!DepartTo(dest))
                return false;
            ChoosePace(1);
            TrailerParkClear();
            int guard = 0;
            while (Traveling && TrailerRemainSeconds() > 2.05f && guard++ < 20000)
            {
                TrailerQuietRoad();
                float before = TravelDistance;
                Tick(1f / 60f);
                if (TravelDistance <= before + 0.0000001f)
                    break;
                if (!Traveling || CampPending || EncounterPending)
                    break;
            }

            if (!Traveling || CampPending || EncounterPending)
                return false;
            TrailerSetClock(day, hour);
            TrailerParkClear();
            TrailerHoldDeparture(1);
            TrailerKeepPicture();
            ClearPasses();
            return Traveling && Pace == 0 && LegDestination == dest && MerchantMountTier == tier && TrailerRemainSeconds() <= 2.2f;
        }

        float TrailerRemainSeconds()
        {
            if (!Traveling || edgeLength <= 0.000001f)
                return 0f;
            float room = edgeLength - TravelDistance;
            if (room < 0f)
                room = 0f;
            float hours = HoursForDistance(room);
            float pace = Pace <= 0 ? 1f : Pace;
            return hours / TravelScale.BaseLegHours * TravelScale.RealSeconds / pace;
        }

        bool TrailerGiveBoughtKeepRoad(int count, int profit)
        {
            stacks.Clear();
            int given = 0;
            PlaceId place = LegDestination;
            for (int i = 0; i < WorldIds.GoodCount && given < count; i++)
            {
                GoodId good = (GoodId)i;
                if (!Sells(place, good))
                    continue;
                TrailerGiveCargo(good, 1f, 0);
                int index = CargoCount - 1;
                int worth = SellValueAt(index);
                if (worth <= profit)
                {
                    stacks.RemoveAt(index);
                    continue;
                }

                CargoUnit unit = stacks[index];
                unit.Basis = worth - profit;
                stacks[index] = unit;
                given++;
            }

            Touch();
            return Traveling && given == count;
        }

        bool TrailerGiveBoughtHere(int count, int profit)
        {
            stacks.Clear();
            int given = 0;
            PlaceId place = Dock;
            for (int i = 0; i < WorldIds.GoodCount && given < count; i++)
            {
                GoodId good = (GoodId)i;
                if (!Sells(place, good))
                    continue;
                if (CargoSpace() + EconomyCatalog.Space(good) > CargoSpaceCap)
                    continue;
                TrailerGiveCargo(good, 1f, 0);
                int index = CargoCount - 1;
                int worth = SellValueAt(index);
                if (worth <= profit)
                {
                    stacks.RemoveAt(index);
                    continue;
                }

                CargoUnit unit = stacks[index];
                unit.Basis = worth - profit;
                stacks[index] = unit;
                given++;
            }

            Touch();
            return !Traveling && given == count;
        }

        bool TrailerPauseOnRoad(PlaceId dest, float fraction, float hour)
        {
            if (!TrailerOpenLeg(dest, 1, fraction, 1, hour))
                return false;
            SetPaused(true);
            return Traveling && Pace == 0 && !EncounterPending && LegDestination == dest;
        }

        bool TrailerGiveSpoiled()
        {
            if (!TrailerOpenLeg(PlaceId.Draven, 1, 0.20f, 1, 10f))
                return false;
            ShotDockAt(PlaceId.Draven);
            stacks.Clear();
            float[] integrity = { 0.32f, 0.44f, 0.56f, 0.96f, 1f };
            int given = 0;
            for (int i = 0; i < WorldIds.GoodCount && given < integrity.Length; i++)
            {
                GoodId good = (GoodId)i;
                if (!Sells(PlaceId.Draven, good))
                    continue;
                TrailerGiveCargo(good, integrity[given], 0);
                given++;
            }

            return !Traveling && Dock == PlaceId.Draven && given >= 4;
        }

        bool TrailerArmRank()
        {
            ShotDockAt(PlaceId.Kharun);
            stacks.Clear();
            for (int i = 0; i < WorldIds.GoodCount; i++)
            {
                GoodId good = (GoodId)i;
                if (!Sells(PlaceId.Kharun, good))
                    continue;
                TrailerGiveCargo(good, 1f, 0);
                int worth = SellValueAt(CargoCount - 1);
                if (worth < 70)
                {
                    stacks.RemoveAt(CargoCount - 1);
                    continue;
                }

                CargoUnit unit = stacks[0];
                unit.Basis = worth - 60;
                stacks[0] = unit;
                Touch();
                return CargoCount == 1;
            }

            return false;
        }

        bool TrailerArmWestmark()
        {
            ShotOwnPieces(5, true);
            FillKit();
            ShotDockAt(PlaceId.Westmark);
            return Dock == PlaceId.Westmark && MapJourneyUnlocked && MapJourneyAtGate && CanTakeRoad();
        }

        bool TrailerGiveBought(PlaceId place, int count, int profit)
        {
            ShotDockAt(place);
            stacks.Clear();
            int given = 0;
            for (int i = 0; i < WorldIds.GoodCount && given < count; i++)
            {
                GoodId good = (GoodId)i;
                if (!Sells(place, good))
                    continue;
                TrailerGiveCargo(good, 1f, 0);
                int index = CargoCount - 1;
                int worth = SellValueAt(index);
                if (worth <= profit)
                {
                    stacks.RemoveAt(index);
                    continue;
                }

                CargoUnit unit = stacks[index];
                unit.Basis = worth - profit;
                stacks[index] = unit;
                given++;
            }

            Touch();
            return given == count;
        }

        bool TrailerGiveDistinct(int count)
        {
            stacks.Clear();
            int given = 0;
            for (int i = 0; i < WorldIds.GoodCount && given < count; i++)
            {
                GoodId good = (GoodId)i;
                if (good == GoodId.Water || good == GoodId.Rations || good == GoodId.SeaWater)
                    continue;
                TrailerGiveCargo(good, 1f, 0);
                given++;
            }

            Touch();
            return given == count;
        }

        bool TrailerBuyPacks(int count)
        {
            int bought = 0;
            int guard = 0;
            while (bought < count && guard++ < WorldIds.GoodCount)
            {
                GoodId pick = GoodId.ShimmersteelJars;
                int cost = int.MaxValue;
                bool found = false;
                for (int i = 0; i < WorldIds.GoodCount; i++)
                {
                    GoodId good = (GoodId)i;
                    if (good == GoodId.Rations || good == GoodId.Water || good == GoodId.SeaWater)
                        continue;
                    if (!CanBuy(good))
                        continue;
                    int price = BuyCost(Dock, good);
                    if (price >= cost)
                        continue;
                    cost = price;
                    pick = good;
                    found = true;
                }

                if (!found || !TryBuy(pick))
                    return false;
                bought++;
            }

            return bought == count;
        }

        void FillKit()
        {
            SetKit(KitWaterCapacity, KitRationCapacity);
        }

        static bool Sells(PlaceId place, GoodId good)
        {
            if (good == GoodId.Water || good == GoodId.Rations || good == GoodId.SeaWater)
                return false;
            return EconomyCatalog.Buys(place, good);
        }
    }
}
#endif
