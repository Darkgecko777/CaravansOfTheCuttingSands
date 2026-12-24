#if UNITY_EDITOR
namespace Caravans.Play
{
    public sealed partial class PlayPresenter
    {
        // Store capture, editor-only. Tooltips stay down after the state paints.
        void QuietStoreTips()
        {
            shotStore = true;
            shotGoodTip = false;
            shotHaggleTip = false;
            shotPatronTip = false;
            shotScoutTip = false;
            shotNpcTip = -1;
            shotHidesHover = true;
            HoverTooltip.SuppressPointer = true;
            if (detailTip != null)
                detailTip.ShowPinned(false);
            if (haggleTip != null)
                haggleTip.ShowPinned(false);
            if (patronTip != null)
                patronTip.ShowPinned(false);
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

        void RestoreJuiceStore()
        {
            ClearJuice();
            if (session.ShotStoreDressed)
                session.ShotHoldStore();
            session.ShotPinRun();
            session.ShotArmStoreCapture();
        }

        bool ShotJuiceBuyStack()
        {
            RestoreJuiceStore();
            if (!ShotStoreMarketBuy())
                return false;
            tradeQty = 1;
            int bought = 0;
            for (int i = 0; i < 3; i++)
            {
                int before = session.CargoCount;
                PressBuy();
                if (session.CargoCount > before)
                    bought++;
            }

            FinishShot();
            HoldJuice(0.25f);
            QuietStoreTips();
            return bought >= 2
                && JuicePopCount >= 2
                && page == Page.Market
                && session.Dock == PlaceId.Kharun;
        }

        bool ShotJuiceSaleProfit()
        {
            return ShotJuiceSale(false);
        }

        bool ShotJuiceSaleLoss()
        {
            return ShotJuiceSale(true);
        }

        bool ShotJuiceSale(bool loss)
        {
            RestoreJuiceStore();
            if (!ShotStoreMarketSell())
                return false;
            int pick = wagonPick;
            if (pick < 0)
                return false;
            int worth = session.SellValueAt(pick);
            session.ShotSetBasis(pick, loss ? worth + 12 : worth - 8);
            FinishShot();
            int before = session.Coin;
            PressSell();
            FinishShot();
            HoldJuice(0.25f);
            QuietStoreTips();
            bool gained = session.Coin > before;
            if (loss)
                return gained && JuicePopCount >= 1 && ProfitLineUp && session.Dock == PlaceId.Draven;
            return gained && JuicePopCount >= 1 && ProfitLineUp && session.Dock == PlaceId.Draven;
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
            tavernFocusRumours = true;
            FinishShot();
            RebuildTavernRows();
            PlaceTavernScroll();
            QuietStoreTips();
            if (speakerRoot != null)
                speakerRoot.gameObject.SetActive(false);
            return plazaSpot == PlazaSpot.Tavern
                && !session.Traveling
                && session.Dock == PlaceId.Kharun
                && session.ActiveRumourCount() > 0
                && tavernCopy.Contains("Rumours")
                && tavernCopy.Contains(session.RumourBoardLine(0))
                && tavernCopy.Contains(session.RumourBoardLine(1))
                && !tavernCopy.Contains("Hire")
                && RumourHeaderOpen()
                && (tavernEntryRoot == null || !tavernEntryRoot.gameObject.activeSelf);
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

        bool ShotStoreHouseApartment()
        {
            ShotCloseCards();
            if (session.Dock != PlaceId.Kharun || session.Traveling)
                session.ShotDockAt(PlaceId.Kharun);
            session.TrailerSetClock(session.Day < 1 ? 1 : session.Day, EconomyRates.MorningHour);
            page = Page.House;
            introOpen = false;
            DismissHintForShot();
            FinishShot();
            DismissHintForShot();
            QuietStoreTips();
            return page == Page.House
                && session.Dock == PlaceId.Kharun
                && !session.Traveling
                && !hintOpen
                && session.Hour < EconomyRates.NightHour;
        }
    }
}
#endif
