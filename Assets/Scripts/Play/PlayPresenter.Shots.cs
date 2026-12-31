#if UNITY_EDITOR
using UnityEngine;

namespace Caravans.Play
{
    public sealed partial class PlayPresenter
    {
        bool travelRoadShot;
        bool roadPushed;
        bool rivalPassHeld;
        bool eventCardShot;
        bool eventCardPushed;
        bool shotKeepsTavernEntry;

        public void ShotCloseOpeningCards()
        {
            introOpen = false;
            DismissHintForShot();
            DismissSwiftForShot();
            DismissInspectionForShot();
            departureOpen = false;
            if (session != null && page == Page.Plaza && plazaSpot == PlazaSpot.Tavern)
                session.NoteTavernEntry();
            FinishShot();
        }

        public bool ShotCardsClear
        {
            get
            {
                if (introOpen || hintOpen || swiftOpen || departureOpen)
                    return false;
                if (WantTavernEntry() && !shotKeepsTavernEntry)
                    return false;
                if (travelDemo != null && session != null && session.Traveling && WantSideScroller())
                    return travelDemo.PictureShown;
                return true;
            }
        }

        public void ShotPauseCapture()
        {
            if (session != null)
            {
                session.TrailerPinClock();
                if (session.Traveling)
                    session.SetPaused(true);
            }

            Time.timeScale = 0f;
        }

        public void ShotReleaseCapture()
        {
            Time.timeScale = 1f;
            if (session != null)
                session.TrailerReleaseQuiet();
        }

        public bool Shot(string id)
        {
            shotHidesHover = true;
            shotStore = id != null && id.StartsWith("store-");
            shotKeepsTavernEntry = false;
            HoverTooltip.SuppressPointer = true;
            HideHover();
            switch (id)
            {
                case "lore-market-tip":
                    return ShotLoreMarketTip();
                case "lore-stables-tip":
                    return ShotLoreStablesTip();
                case "lore-tavern-sarn":
                    return ShotLoreTavernSarn();
                case "market":
                    return ShotCleanMarket();
                case "market-top":
                    return ShotMarketScroll(false);
                case "market-bottom":
                    return ShotMarketScroll(true);
                case "tavern-zamath":
                    return ShotCityTavern(PlaceId.Zamath);
                case "gates":
                    return ShotCleanGates();
                case "gates-rations":
                    return ShotGatesRations();
                case "stables":
                    return ShotCleanStables();
                case "road-day":
                    ShotFillRoadHold(false);
                    return ShotCleanRoad(13.5f, false, false);
                case "road-fog":
                    ShotFillRoadHold(false);
                    return ShotFogRoad();
                case "road-wind":
                    ShotFillRoadHold(false);
                    return ShotWindRoad();
                case "road-storm":
                    ShotFillRoadHold(true);
                    return ShotCleanRoad(13.5f, true, false);
                case "road-night":
                    return ShotCleanRoad(21f, false, false);
                case "event-card":
                    return ShotCleanRoad(13.5f, false, true);
                case "event-card-long":
                    return ShotLongEventCard();
                case "event-card-agent":
                    return ShotAgentEventCard(true);
                case "event-card-agent-open":
                    return ShotAgentEventCard(false);
                case "tavern-agent-hire":
                    return ShotTavernAgentHire();
                case "store-market-buy":
                    return ShotStoreMarketBuy();
                case "store-market-sell":
                    return ShotStoreMarketSell();
                case "store-living-lumber":
                    return ShotStoreLivingLumber();
                case "store-tavern-agents":
                    return ShotStoreTavernAgents();
                case "store-tavern-rumours":
                    return ShotStoreTavernRumours();
                case "price-logbook":
                    return ShotPriceLogbook();
                case "book-road-logbook":
                    return ShotBookRoad(false);
                case "book-road-lore":
                    return ShotBookRoad(true);
                case "book-market-logbook":
                    return ShotBookMarketLogbook();
                case "price-swift":
                    return ShotPriceSwift();
                case "price-rumour":
                    return ShotPriceRumour();
                case "store-gates-route":
                    return ShotStoreGatesRoute();
                case "store-road-day-riders":
                    return ShotStoreRoadDayRiders();
                case "store-rival-pass":
                    return ShotStoreRivalPass();
                case "store-stables":
                    return ShotStoreStables();
                case "store-01-market":
                    return ShotStoreMarketBuy();
                case "store-02-sandstorm-road":
                    return ShotStoreSandstormRoad();
                case "store-03-event-card":
                    return ShotStoreEventCard();
                case "store-04-tavern-smuggling":
                    return ShotStoreTavernSmuggling();
                case "store-05-map":
                    return ShotStoreMap();
                case "store-06-lore-book":
                    return ShotStoreLoreBook();
                default:
                    return false;
            }
        }

        void ShotFillRoadHold(bool storm)
        {
            if (session == null || session.Traveling)
                return;
            if (storm)
            {
                if (!session.MountOwned("pincer_6"))
                    session.RememberStable("pincer_6");
                if (session.CargoCount > 0)
                    return;
                session.GiveCargo(GoodId.MorRoot, 0.68f);
                session.GiveCargo(GoodId.KelkrisFeathers, 0.42f);
                session.GiveCargo(GoodId.ClackFiendMoltSkin, 0.22f);
                session.GiveCargo(GoodId.Numbspindle, 0.77f);
                session.GiveCargo(GoodId.HulvBone, 1f);
                session.GiveCargo(GoodId.ShimmersteelJars, 0.92f);
                session.GiveCargo(GoodId.LivingLumber, 0.81f);
                session.GiveCargo(GoodId.ScrubcastResin, 0.48f);
                session.GiveCargo(GoodId.PalestoneBricks, 1f);
                session.GiveCargo(GoodId.FingerFungus, 0.36f);
                session.GiveCargo(GoodId.SweetBliss, 0.18f);
                session.GiveCargo(GoodId.WaterWitchingRods, 0.88f);
                session.GiveCargo(GoodId.DuneMolluskPearls, 0.74f);
                session.GiveCargo(GoodId.FireSalt, 0.55f);
                session.GiveCargo(GoodId.Sweetrock, 0.63f);
                session.GiveCargo(GoodId.VekKilnedPottery, 1f);
                session.GiveCargo(GoodId.TerrorshriekTalons, 0.91f);
                session.GiveCargo(GoodId.ZarKunSinew, 0.29f);
                return;
            }

            if (session.CargoCount > 0)
                return;
            session.GiveCargo(GoodId.ShimmersteelJars, 0.92f);
            session.GiveCargo(GoodId.LivingLumber, 0.81f);
            session.GiveCargo(GoodId.HulvBone, 1f);
            session.GiveCargo(GoodId.ScrubcastResin, 0.88f);
        }

        void ShotCloseCards()
        {
            sortMenuOpen = false;
            shopSelected = false;
            wagonPick = -1;
            optionsOpen = false;
            optionsPage = false;
            introOpen = false;
            DismissHintForShot();
            DismissSwiftForShot();
            DismissInspectionForShot();
            CloseBooks();
            choosingRoad = false;
            lookingAtMap = false;
            departureOpen = false;
            HideLoreNotice();
            leafOpen = false;
            tavernFocusMap = false;
            tavernFocusRumours = false;
            rumourOpen = false;
            if (rumourRoot != null)
                rumourRoot.gameObject.SetActive(false);
            ClearJuice();
            HideAgentToast();
        }

        bool ShotLoreMarketTip()
        {
            if (!ShotCleanMarket())
                return false;
            SelectShop(GoodId.ShimmersteelJars);
            FinishShot();
            if (shopLeft == null)
                return false;
            Transform row = shopLeft.Find(GoodId.ShimmersteelJars.ToString());
            if (row == null)
                return false;
            HoverTooltip tip = row.GetComponent<HoverTooltip>();
            if (tip == null)
                return false;
            tip.ShowPinned(true);
            return page == Page.Market && !session.Traveling && session.Dock == PlaceId.Kharun;
        }

        bool ShotLoreStablesTip()
        {
            if (!ShotCleanStables())
                return false;
            if (stablesRows == null || stablesRows.childCount < 2)
                return false;
            HoverTooltip tip = stablesRows.GetChild(1).GetComponent<HoverTooltip>();
            if (tip == null)
                return false;
            tip.ShowPinned(true);
            return plazaSpot == PlazaSpot.Stables && !session.Traveling && session.Dock == PlaceId.Kharun;
        }

        bool ShotLoreTavernSarn()
        {
            ShotCloseCards();
            if (session.Traveling || session.Dock != PlaceId.Kharun)
                session.ShotDockAt(PlaceId.Kharun);
            page = Page.Plaza;
            plazaSpot = PlazaSpot.Tavern;
            shotKeepsTavernEntry = true;
            FinishShot();
            return plazaSpot == PlazaSpot.Tavern
                && !session.Traveling
                && session.Dock == PlaceId.Kharun
                && WantTavernEntry()
                && session.TavernEntryBody != null
                && session.TavernEntryBody.IndexOf(CaravanSession.SarnHookLine, System.StringComparison.Ordinal) >= 0
                && tavernEntryRoot != null
                && tavernEntryRoot.gameObject.activeSelf;
        }

        bool ShotCleanMarket()
        {
            ShotCloseCards();
            if (session.Traveling || session.Dock != PlaceId.Kharun)
                session.ShotDockAt(PlaceId.Kharun);
            page = Page.Market;
            FinishShot();
            return page == Page.Market && !session.Traveling && session.Dock == PlaceId.Kharun && ShotCardsClear;
        }

        void QuietMarketButtonsShot()
        {
            shotHidesHover = true;
            HoverTooltip.SuppressPointer = true;
            HideHover();
            HideLoreNotice();
            ClearJuice();
        }

        public bool ShotMarketButtonsSelected()
        {
            QuietMarketButtonsShot();
            if (!ShotCleanMarket())
                return false;
            SelectShop(GoodId.ShimmersteelJars);
            QuietMarketButtonsShot();
            FinishShot();
            return shopSelected
                && pickedGood == GoodId.ShimmersteelJars
                && session.CargoCount == 0
                && !session.HagglePending;
        }

        public bool ShotMarketButtonsHaggle()
        {
            QuietMarketButtonsShot();
            if (session.CargoCount == 0 && session.HagglePending && shopSelected && pickedGood == GoodId.ShimmersteelJars)
            {
                FinishShot();
                QuietMarketButtonsShot();
                return page == Page.Market && session.HagglePending;
            }

            if (!ShotMarketButtonsSelected())
                return false;
            if (!session.TryHaggle())
                return false;
            QuietMarketButtonsShot();
            FinishShot();
            return session.HagglePending
                && shopSelected
                && pickedGood == GoodId.ShimmersteelJars
                && session.CargoCount == 0;
        }

        public bool ShotMarketButtonsBought()
        {
            QuietMarketButtonsShot();
            if (session.CargoCount == 1
                && !session.HagglePending
                && session.HaggleNotice().StartsWith("Haggle saved"))
            {
                SelectShop(GoodId.ShimmersteelJars);
                QuietMarketButtonsShot();
                FinishShot();
                return page == Page.Market && session.CargoCount == 1;
            }

            if (!ShotMarketButtonsHaggle())
                return false;
            PressBuy();
            QuietMarketButtonsShot();
            FinishShot();
            QuietMarketButtonsShot();
            return !session.HagglePending
                && session.CargoCount == 1
                && session.HaggleNotice().StartsWith("Haggle saved");
        }

        bool ShotMarketScroll(bool bottom)
        {
            if (!ShotCleanMarket())
                return false;
            ShotScrollShop(bottom);
            return true;
        }

        bool ShotCleanGates()
        {
            ShotCloseCards();
            if (session.Traveling || session.Dock != PlaceId.Kharun)
                session.ShotDockAt(PlaceId.Kharun);
            page = Page.Plaza;
            plazaSpot = PlazaSpot.Gates;
            if (!session.CanTakeRoad())
                return false;
            pendingDest = PlaceId.Draven;
            roadLit = true;
            draftPace = RoadPace.Steady;
            choosingRoad = false;
            FinishShot();
            return roadLit && pendingDest == PlaceId.Draven && !session.Traveling && ShotMapReady;
        }

        bool ShotGatesRations()
        {
            if (!ShotCleanGates())
                return false;
            if (travelTimeTip == null)
                return false;
            travelTimeTip.SetBeside(gatesInfo);
            travelTimeTip.ShowPinned(true);
            return true;
        }

        bool ShotCleanStables()
        {
            ShotCloseCards();
            if (session.Traveling || session.Dock != PlaceId.Kharun)
                session.ShotDockAt(PlaceId.Kharun);
            page = Page.Plaza;
            plazaSpot = PlazaSpot.Stables;
            FinishShot();
            return plazaSpot == PlazaSpot.Stables
                && !session.Traveling
                && session.Dock == PlaceId.Kharun
                && session.MountOwned(MountCatalog.StarterId)
                && ShotCardsClear;
        }

        bool ShotCleanRoad(float hour, bool storm, bool eventCard)
        {
            if (!travelRoadShot || !session.Traveling || session.LegDestination != PlaceId.Kaleth)
            {
                ShotCloseCards();
                if (session.Dock != PlaceId.Kharun || session.Traveling)
                    session.ShotDockAt(PlaceId.Kharun);
                session.SuppressEncounters = true;
                session.ChooseRoadPace(RoadPace.Steady);
                if (!session.DepartTo(PlaceId.Kaleth))
                    return false;
                session.ChoosePace(1);
                page = Page.Plaza;
                travelRoadShot = true;
                roadPushed = false;
                rivalPassHeld = false;
                eventCardShot = false;
                eventCardPushed = false;
                FinishShot();
                return false;
            }

            if (travelDemo == null || !travelDemo.OpeningShown)
                return false;
            if (!roadPushed)
            {
                int guard = 0;
                while (session.Traveling && !session.HoldTravel && session.LegProgress < 0.5f && guard < 8000)
                {
                    session.Tick(0.5f);
                    guard++;
                }

                session.SetPaused(true);
                session.ClearPasses();
                if (travelDemo != null)
                    travelDemo.DismissPass();
                roadPushed = true;
                FinishShot();
            }

            int day = session.Day < 1 ? 1 : session.Day;
            session.TrailerSetClock(day, hour);
            if (storm)
            {
                if (!session.ShotPlaceWeather(WeatherKind.Sandstorm, session.CaravanPoint, 0.12f))
                    return false;
            }
            else
                session.ShotEnsureClear();

            SnapWeatherLook();
            PaintRoadWeather();
            session.SetPaused(true);

            if (travelDemo == null || !travelDemo.SecondLegShown)
                return false;

            if (eventCard)
            {
                if (!eventCardPushed)
                {
                    session.ShotEncounter("TE-DS-01");
                    eventCardPushed = true;
                    FinishShot();
                }

                return session.EncounterPending
                    && !session.EncounterResolved
                    && session.EncounterId == "TE-DS-01"
                    && travelDemo.PictureShown;
            }

            return session.Traveling
                && (!storm || session.WeatherAt(session.CaravanPoint) == WeatherKind.Sandstorm)
                && (storm || session.WeatherAt(session.CaravanPoint) == WeatherKind.Clear);
        }

        bool ShotFogRoad()
        {
            if (!travelRoadShot || !session.Traveling || session.LegDestination != PlaceId.Kaleth)
            {
                ShotCloseCards();
                if (session.Dock != PlaceId.Kharun || session.Traveling)
                    session.ShotDockAt(PlaceId.Kharun);
                session.SuppressEncounters = true;
                session.ChooseRoadPace(RoadPace.Steady);
                if (!session.DepartTo(PlaceId.Kaleth))
                    return false;
                session.ChoosePace(1);
                page = Page.Plaza;
                travelRoadShot = true;
                roadPushed = false;
                rivalPassHeld = false;
                eventCardShot = false;
                eventCardPushed = false;
                FinishShot();
                return false;
            }

            if (travelDemo == null || !travelDemo.OpeningShown)
                return false;
            if (!roadPushed)
            {
                int guard = 0;
                while (session.Traveling && !session.HoldTravel && session.LegProgress < 0.5f && guard < 8000)
                {
                    session.Tick(0.5f);
                    guard++;
                }

                session.SetPaused(true);
                session.ClearPasses();
                if (travelDemo != null)
                    travelDemo.DismissPass();
                roadPushed = true;
                FinishShot();
            }

            int day = session.Day < 1 ? 1 : session.Day;
            session.TrailerSetClock(day, 13.5f);
            session.DebugSetWeather(WeatherKind.Fog, true);
            SnapWeatherLook();
            PaintRoadWeather();
            if (travelDemo != null)
                travelDemo.RefreshAmbient();
            session.SetPaused(true);
            if (travelDemo == null || !travelDemo.SecondLegShown)
                return false;
            if (WeatherLook.FogPulse(Time.unscaledTime) < 0.90f)
                return false;
            return session.Traveling
                && session.WeatherAt(session.CaravanPoint) == WeatherKind.Fog
                && !session.EncounterPending;
        }

        bool ShotWindRoad()
        {
            if (!travelRoadShot || !session.Traveling || session.LegDestination != PlaceId.Kaleth)
            {
                ShotCloseCards();
                if (session.Dock != PlaceId.Kharun || session.Traveling)
                    session.ShotDockAt(PlaceId.Kharun);
                session.SuppressEncounters = true;
                session.ChooseRoadPace(RoadPace.Steady);
                if (!session.DepartTo(PlaceId.Kaleth))
                    return false;
                session.ChoosePace(1);
                page = Page.Plaza;
                travelRoadShot = true;
                roadPushed = false;
                rivalPassHeld = false;
                eventCardShot = false;
                eventCardPushed = false;
                FinishShot();
                return false;
            }

            if (travelDemo == null || !travelDemo.OpeningShown)
                return false;
            if (!roadPushed)
            {
                int guard = 0;
                while (session.Traveling && !session.HoldTravel && session.LegProgress < 0.5f && guard < 8000)
                {
                    session.Tick(0.5f);
                    guard++;
                }

                session.SetPaused(true);
                session.ClearPasses();
                if (travelDemo != null)
                    travelDemo.DismissPass();
                roadPushed = true;
                FinishShot();
            }

            int day = session.Day < 1 ? 1 : session.Day;
            session.TrailerSetClock(day, 13.5f);
            session.DebugSetWeather(WeatherKind.Wind, true);
            SnapWeatherLook();
            PaintRoadWeather();
            if (travelDemo != null)
                travelDemo.RefreshAmbient();
            session.SetPaused(true);
            if (travelDemo == null || !travelDemo.SecondLegShown)
                return false;
            return session.Traveling
                && session.WeatherAt(session.CaravanPoint) == WeatherKind.Wind
                && !session.EncounterPending;
        }

        bool ShotLongEventCard()
        {
            if (session != null && session.CargoOf(GoodId.CrimsonEyedMelonJuice) < 1 && !session.Traveling)
                session.GiveCargo(GoodId.CrimsonEyedMelonJuice, 1f);
            if (!travelRoadShot || !session.Traveling || session.LegDestination != PlaceId.Kaleth)
            {
                ShotCloseCards();
                if (session.Dock != PlaceId.Kharun || session.Traveling)
                    session.ShotDockAt(PlaceId.Kharun);
                if (session.CargoOf(GoodId.CrimsonEyedMelonJuice) < 1)
                    session.GiveCargo(GoodId.CrimsonEyedMelonJuice, 1f);
                session.SuppressEncounters = true;
                session.ChooseRoadPace(RoadPace.Steady);
                if (!session.DepartTo(PlaceId.Kaleth))
                    return false;
                session.ChoosePace(1);
                page = Page.Plaza;
                travelRoadShot = true;
                roadPushed = false;
                rivalPassHeld = false;
                eventCardShot = false;
                eventCardPushed = false;
                FinishShot();
                return false;
            }

            if (travelDemo == null || !travelDemo.OpeningShown)
                return false;
            if (!roadPushed)
            {
                int guard = 0;
                while (session.Traveling && !session.HoldTravel && session.LegProgress < 0.5f && guard < 8000)
                {
                    session.Tick(0.5f);
                    guard++;
                }

                session.SetPaused(true);
                session.ClearPasses();
                if (travelDemo != null)
                    travelDemo.DismissPass();
                roadPushed = true;
                FinishShot();
            }

            int day = session.Day < 1 ? 1 : session.Day;
            session.TrailerSetClock(day, 13.5f);
            session.ShotEnsureClear();
            SnapWeatherLook();
            PaintRoadWeather();
            session.SetPaused(true);
            if (travelDemo == null || !travelDemo.SecondLegShown)
                return false;
            if (!eventCardPushed)
            {
                session.ShotEncounter("TE-CB-06");
                eventCardPushed = true;
                FinishShot();
            }

            return session.EncounterPending
                && !session.EncounterResolved
                && session.EncounterId == "TE-CB-06"
                && travelDemo.PictureShown;
        }

        static int CountCopies(string text, string needle)
        {
            if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(needle))
                return 0;
            int count = 0;
            int at = 0;
            while (true)
            {
                int found = text.IndexOf(needle, at, System.StringComparison.Ordinal);
                if (found < 0)
                    return count;
                count++;
                at = found + needle.Length;
            }
        }

        bool ShotAgentEventCard(bool hired)
        {
            if (travelRoadShot && session != null && session.SmugglerHired != hired)
            {
                travelRoadShot = false;
                roadPushed = false;
                eventCardPushed = false;
            }

            if (!travelRoadShot || !session.Traveling || session.LegDestination != PlaceId.Kaleth)
            {
                ShotCloseCards();
                if (session.Dock != PlaceId.Kharun || session.Traveling)
                    session.ShotDockAt(PlaceId.Kharun);
                session.SuppressEncounters = true;
                session.ShotClearAgents();
                session.ShotOfferAgent("Smuggler");
                session.SetCoin(Mathf.Max(session.Coin, session.AgentHireCost("Smuggler")));
                if (hired)
                    session.TryHireAgent("Smuggler");
                session.ChooseRoadPace(RoadPace.Steady);
                if (!session.DepartTo(PlaceId.Kaleth))
                    return false;
                session.ChoosePace(1);
                page = Page.Plaza;
                travelRoadShot = true;
                roadPushed = false;
                rivalPassHeld = false;
                eventCardShot = false;
                eventCardPushed = false;
                FinishShot();
                return false;
            }

            if (travelDemo == null || !travelDemo.OpeningShown)
                return false;
            if (!roadPushed)
            {
                int guard = 0;
                while (session.Traveling && !session.HoldTravel && session.LegProgress < 0.5f && guard < 8000)
                {
                    session.Tick(0.5f);
                    guard++;
                }

                session.SetPaused(true);
                session.ClearPasses();
                if (travelDemo != null)
                    travelDemo.DismissPass();
                roadPushed = true;
                FinishShot();
            }

            int day = session.Day < 1 ? 1 : session.Day;
            session.TrailerSetClock(day, 13.5f);
            session.ShotEnsureClear();
            SnapWeatherLook();
            PaintRoadWeather();
            session.SetPaused(true);
            if (travelDemo == null || !travelDemo.SecondLegShown)
                return false;
            if (!eventCardPushed)
            {
                session.ShotEncounter("BA-01");
                eventCardPushed = true;
                FinishShot();
            }

            return session.EncounterPending
                && !session.EncounterResolved
                && session.EncounterId == "BA-01"
                && session.SmugglerHired == hired
                && travelDemo.PictureShown;
        }

        bool ShotTavernAgentHire()
        {
            ShotCloseCards();
            if (session.Traveling || session.Dock != PlaceId.Kharun)
                session.ShotDockAt(PlaceId.Kharun);
            session.ShotClearAgents();
            session.ShotOfferAgent("Haggler");
            session.SetCoin(Mathf.Max(session.Coin, session.AgentHireCost("Haggler")));
            page = Page.Plaza;
            plazaSpot = PlazaSpot.Tavern;
            session.NoteTavernEntry();
            FinishShot();
            return session.Dock == PlaceId.Kharun && !session.Traveling && plazaSpot == PlazaSpot.Tavern
                && tavernCopy.Contains("HIRE ·")
                && tavernCopy.Contains("Haggler");
        }

        bool ShotCityTavern(PlaceId place)
        {
            ShotCloseCards();
            if (session.Traveling || session.Dock != place)
                session.ShotDockAt(place);
            page = Page.Plaza;
            plazaSpot = PlazaSpot.Tavern;
            session.NoteTavernEntry();
            FinishShot();
            int piece = session.MapPieceAtDock();
            string seller = piece > 0 ? session.MapPieceSeller(piece) : string.Empty;
            int price = piece > 0 ? session.MapPieceListPrice(piece) : 0;
            return session.Dock == place && !session.Traveling && plazaSpot == PlazaSpot.Tavern && !roadLit
                && piece > 0
                && tavernCopy.Contains("Sarn Heirlooms")
                && tavernCopy.Contains(seller)
                && tavernCopy.Contains(price + " coin")
                && CountCopies(tavernCopy, "Sarn Heirloom  ·") == 1
                && !tavernCopy.Contains("fragment 1 of")
                && !tavernCopy.Contains("Needs Kharûn rank")
                && !tavernCopy.Contains("Hire ·");
        }

        void ShotClearOverlays()
        {
            sortMenuOpen = false;
            shopSelected = false;
            wagonPick = -1;
            optionsOpen = false;
            optionsPage = false;
            introOpen = false;
            DismissHintForShot();
            DismissSwiftForShot();
            DismissInspectionForShot();
            CloseBooks();
            choosingRoad = false;
            lookingAtMap = false;
            roadLit = false;
            sarnRoadLit = false;
            landmarkDepart = LandmarkDepart.None;
            departureOpen = false;
            HideLoreNotice();
            leafOpen = false;
            tavernFocusMap = false;
            tavernFocusRumours = false;
            ClearJuice();
            if (session != null)
            {
                session.ShotResetWeather();
                SnapWeatherLook();
                session.ShotClearSupply();
                session.ClearLoreAdded();
                session.ShotClearMapState();
                session.ShotClearAgents();
                session.ShotClearNpcTokens();
                if (session.ShotStoreDressed)
                    session.ShotHoldStore();
                else
                    session.SetCaravan(1, 0);
                session.TravelConsequences = false;
            }

            caravanFacing = 1f;
            for (int i = 0; i < npcFacing.Length; i++)
                npcFacing[i] = 1f;

            draftPace = RoadPace.Steady;
            HideAgentToast();
        }

        GoodId ShotStocked()
        {
            for (int i = 0; i < WorldIds.GoodCount; i++)
            {
                GoodId good = (GoodId)i;
                if (good == GoodId.Rations)
                    continue;
                if (session.StockOf(session.Dock, good) > 0)
                    return good;
            }

            return GoodId.ShimmersteelJars;
        }

        void FinishShot()
        {
            wasTraveling = session != null && session.Traveling;
            Canvas.ForceUpdateCanvases();
            Redraw();
            Canvas.ForceUpdateCanvases();
            ApplyRemakeRowTip();
            if (shotStore)
                HideHover();
        }

        // Store capture, editor-only. Tooltips stay down after the state paints.
        void QuietStoreTips()
        {
            shotStore = true;
            shotHidesHover = true;
            HoverTooltip.SuppressPointer = true;
            if (detailTip != null)
                detailTip.ShowPinned(false);
            if (haggleTip != null)
                haggleTip.ShowPinned(false);
            if (scoutTip != null)
                scoutTip.ShowPinned(false);
            HideHover();
        }

        bool ShotStoreMarketBuy()
        {
            ShotCloseCards();
            if (session.Traveling || session.Dock != PlaceId.Kharun)
                session.ShotDockAt(PlaceId.Kharun);
            ShotFillStoreCargo();
            page = Page.Market;
            SelectShop(ShotStocked());
            FinishShot();
            QuietStoreTips();
            return !session.Traveling
                && session.Dock == PlaceId.Kharun
                && page == Page.Market
                && shopSelected
                && session.CargoCount > 0
                && session.CargoCount < session.CargoSpaceCap
                && session.MountOwned(MountCatalog.StarterId);
        }

        bool ShotStoreMarketSell()
        {
            ShotCloseCards();
            if (session.CargoCount < 1)
            {
                if (session.Traveling || session.Dock != PlaceId.Kharun)
                    session.ShotDockAt(PlaceId.Kharun);
                ShotFillStoreCargo();
            }

            int pick = session.ShotStoreSellReady();
            if (pick < 0)
                return false;
            page = Page.Market;
            SelectWagon(pick);
            FinishShot();
            QuietStoreTips();
            return !session.Traveling
                && session.Dock == PlaceId.Draven
                && page == Page.Market
                && wagonPick == pick
                && session.SellValueAt(pick) > 0;
        }

        void ShotFillStoreCargo()
        {
            for (int i = 0; i < WorldIds.GoodCount && session.CargoCount < 2 && session.CargoCount < session.CargoSpaceCap; i++)
            {
                GoodId good = (GoodId)i;
                if (good == GoodId.Rations || good == GoodId.Water || good == GoodId.SeaWater)
                    continue;
                if (session.StockOf(session.Dock, good) < 1)
                    continue;
                if (!EconomyCatalog.Buys(PlaceId.Draven, good))
                    continue;
                session.TryBuy(good);
            }
        }

        bool ShotStoreLivingLumber()
        {
            ShotCloseCards();
            if (session.Traveling || session.Dock != PlaceId.Zamath)
                session.ShotDockAt(PlaceId.Zamath);
            session.TrailerSetClock(session.Day < 1 ? 1 : session.Day, EconomyRates.MorningHour);
            page = Page.Market;
            SelectShop(GoodId.LivingLumber);
            FinishShot();
            QuietStoreTips();
            return !session.Traveling
                && session.Dock == PlaceId.Zamath
                && page == Page.Market
                && shopSelected
                && pickedGood == GoodId.LivingLumber;
        }

        bool ShotStoreTavernAgents()
        {
            ShotCloseCards();
            if (session.Traveling || session.Dock != PlaceId.Kharun)
                session.ShotDockAt(PlaceId.Kharun);
            session.ShotClearAgents();
            page = Page.Plaza;
            plazaSpot = PlazaSpot.Tavern;
            session.NoteTavernEntry();
            FinishShot();
            QuietStoreTips();
            if (speakerRoot != null)
                speakerRoot.gameObject.SetActive(false);
            return plazaSpot == PlazaSpot.Tavern
                && !session.Traveling
                && session.Dock == PlaceId.Kharun
                && (tavernEntryRoot == null || !tavernEntryRoot.gameObject.activeSelf);
        }

        bool ShotStoreTavernRumours()
        {
            ShotCloseCards();
            if (session.Traveling || session.Dock != PlaceId.Kharun)
                session.ShotDockAt(PlaceId.Kharun);
            session.ShotPlantStoreRumours();
            page = Page.Plaza;
            plazaSpot = PlazaSpot.Tavern;
            session.NoteTavernEntry();
            tavernFocusRumours = false;
            FinishShot();
            RebuildTavernRows();
            OpenRumourPopup();
            QuietStoreTips();
            return plazaSpot == PlazaSpot.Tavern
                && !session.Traveling
                && session.Dock == PlaceId.Kharun
                && !string.IsNullOrEmpty(session.RumourPopupLine())
                && rumourOpen
                && rumourBody != null
                && rumourBody.text.Contains(session.RumourPopupLine())
                && !tavernCopy.Contains("Rumours")
                && (tavernEntryRoot == null || !tavernEntryRoot.gameObject.activeSelf);
        }

        bool ShotPriceLogbook()
        {
            ShotCloseCards();
            if (session.Traveling || session.Dock != PlaceId.Kharun)
                session.ShotDockAt(PlaceId.Kharun);
            session.ShotPlantPriceInfo();
            page = Page.Plaza;
            plazaSpot = PlazaSpot.Gates;
            OpenLogbook();
            FinishShot();
            RebuildLogbook();
            return logbookOpen
                && !session.Traveling
                && session.Dock == PlaceId.Kharun
                && logbookRoot != null
                && logbookRoot.gameObject.activeSelf;
        }

        bool ShotBookRoad(bool lore)
        {
            if (!ShotCleanRoad(13.5f, false, false))
                return false;
            if (lore)
            {
                session.ShotDressLore();
                logbookOpen = false;
                loreOpen = true;
                loreTab = 0;
                lorePick = (int)GoodId.ShimmersteelJars;
                loreRowsFor = -1;
                HoldBookPause();
            }
            else
                OpenLogbook();
            FinishShot();
            if (lore)
                RebuildLore();
            else
                RebuildLogbook();
            return session.Traveling
                && session.Pace == 0
                && (lore ? loreOpen && loreRoot != null && loreRoot.gameObject.activeSelf
                    : logbookOpen && logbookRoot != null && logbookRoot.gameObject.activeSelf);
        }

        bool ShotBookMarketLogbook()
        {
            if (!ShotCleanMarket())
                return false;
            session.RecordMarket(PlaceId.Kharun);
            OpenLogbook();
            FinishShot();
            RebuildLogbook();
            return logbookOpen
                && page == Page.Market
                && !session.Traveling
                && session.Dock == PlaceId.Kharun
                && logbookRoot != null
                && logbookRoot.gameObject.activeSelf;
        }

        bool ShotPriceSwift()
        {
            ShotCloseCards();
            if (session.Traveling || session.Dock != PlaceId.Kharun)
                session.ShotDockAt(PlaceId.Kharun);
            session.ShotEnsureScoutPoints();
            page = Page.Plaza;
            plazaSpot = PlazaSpot.Gates;
            pendingDest = PlaceId.Draven;
            roadLit = true;
            if (!session.TryScoutMarket(PlaceId.Draven))
                return false;
            OpenSwift();
            FinishShot();
            OpenSwift();
            return swiftOpen
                && session.SwiftHeader.Contains("Draven")
                && session.SwiftAllPrices.Contains("All prices in Draven");
        }

        bool ShotPriceRumour()
        {
            ShotCloseCards();
            if (session.Traveling || session.Dock != PlaceId.Kharun)
                session.ShotDockAt(PlaceId.Kharun);
            session.ShotPlantStoreRumours();
            page = Page.Plaza;
            plazaSpot = PlazaSpot.Tavern;
            session.NoteTavernEntry();
            FinishShot();
            OpenRumourPopup();
            return rumourOpen
                && rumourBody != null
                && !string.IsNullOrEmpty(session.RumourPopupLine())
                && rumourBody.text.Contains(session.RumourPopupLine());
        }

        bool ShotStoreGatesRoute()
        {
            if (!ShotCleanGates())
                return false;
            QuietStoreTips();
            return roadLit
                && pendingDest == PlaceId.Draven
                && !session.Traveling
                && session.Dock == PlaceId.Kharun
                && session.MountOwned(MountCatalog.StarterId);
        }

        bool ShotStoreRoadDayRiders()
        {
            if (!session.Traveling || session.LegDestination != PlaceId.Kaleth)
                travelRoadShot = false;
            if (!ShotCleanRoad(13.5f, false, false))
                return false;
            QuietStoreTips();
            return session.Traveling
                && session.LegDestination == PlaceId.Kaleth
                && session.MountOwned(MountCatalog.StarterId)
                && travelDemo != null
                && travelDemo.SecondLegShown;
        }

        bool ShotStoreRivalPass()
        {
            if (!session.Traveling || session.LegDestination != PlaceId.Kaleth)
                travelRoadShot = false;
            if (!ShotCleanRoad(13.5f, false, false))
                return false;
            if (travelDemo == null)
                return false;
            if (!rivalPassHeld)
            {
                travelDemo.HoldRivalPass(session.ShotRivalLine(), 0, true);
                rivalPassHeld = true;
                return false;
            }

            QuietStoreTips();
            return session.MountOwned(MountCatalog.StarterId)
                && travelDemo.RivalPassShown
                && travelDemo.PasserFullyInView;
        }

        bool ShotStoreStables()
        {
            if (!ShotCleanStables())
                return false;
            QuietStoreTips();
            return plazaSpot == PlazaSpot.Stables
                && !session.Traveling
                && session.Dock == PlaceId.Kharun
                && session.MountOwned(MountCatalog.StarterId);
        }

        bool ShotStoreSandstormRoad()
        {
            if (!session.Traveling || session.LegDestination != PlaceId.Kaleth)
                travelRoadShot = false;
            if (!ShotCleanRoad(13.5f, true, false))
                return false;
            session.DebugSetWeather(WeatherKind.Sandstorm, true);
            SnapWeatherLook();
            PaintRoadWeather();
            if (travelDemo != null)
                travelDemo.RefreshAmbient();
            session.SetPaused(true);
            QuietStoreTips();
            return session.Traveling
                && session.WeatherAt(session.CaravanPoint) == WeatherKind.Sandstorm
                && session.LegHeavy
                && travelDemo != null
                && travelDemo.PictureShown;
        }

        bool ShotStoreEventCard()
        {
            if (!session.Traveling || session.LegDestination != PlaceId.Kaleth)
                travelRoadShot = false;
            if (!ShotCleanRoad(13.5f, false, false))
                return false;
            if (!eventCardPushed)
            {
                session.ShotEncounter("TE-BL-02");
                eventCardPushed = true;
                FinishShot();
            }

            QuietStoreTips();
            return session.EncounterPending
                && !session.EncounterResolved
                && session.EncounterId == "TE-BL-02"
                && session.EncounterChoiceCount >= 1
                && travelDemo != null
                && travelDemo.PictureShown;
        }

        bool ShotStoreTavernSmuggling()
        {
            ShotCloseCards();
            if (session.Traveling || session.Dock != PlaceId.Kharun)
                session.ShotDockAt(PlaceId.Kharun);
            if (session.CargoOf(GoodId.DreamLotusNectar) < 1)
                session.GiveCargo(GoodId.DreamLotusNectar, 1f);
            page = Page.Plaza;
            plazaSpot = PlazaSpot.Tavern;
            session.NoteTavernEntry();
            FinishShot();
            QuietStoreTips();
            if (speakerRoot != null)
                speakerRoot.gameObject.SetActive(false);
            return plazaSpot == PlazaSpot.Tavern
                && !session.Traveling
                && session.Dock == PlaceId.Kharun
                && session.CanTavernSell(GoodId.DreamLotusNectar)
                && (tavernEntryRoot == null || !tavernEntryRoot.gameObject.activeSelf);
        }

        bool ShotStoreMap()
        {
            if (!ShotCleanGates())
                return false;
            session.ShotShowNpcTokens();
            FinishShot();
            QuietStoreTips();
            return roadLit
                && pendingDest == PlaceId.Draven
                && !session.Traveling
                && session.Dock == PlaceId.Kharun
                && session.NpcCount >= 3;
        }

        bool ShotStoreLoreBook()
        {
            ShotCloseCards();
            if (session.Traveling || session.Dock != PlaceId.Kharun)
                session.ShotDockAt(PlaceId.Kharun);
            session.ShotDressLore();
            page = Page.Market;
            logbookOpen = false;
            loreOpen = true;
            loreTab = 0;
            lorePick = (int)GoodId.LivingLumber;
            loreRowsFor = -1;
            FinishShot();
            RebuildLore();
            QuietStoreTips();
            return loreOpen
                && loreRoot != null
                && loreRoot.gameObject.activeSelf
                && session.LoreGoodOpen(GoodId.LivingLumber)
                && !session.Traveling
                && session.Dock == PlaceId.Kharun;
        }
    }
}
#endif
