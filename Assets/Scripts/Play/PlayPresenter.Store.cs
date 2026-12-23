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
            session.ShotArmStoreCapture();
            ShotClearOverlays();
            if (session.Traveling || session.Dock != PlaceId.Kharun)
                session.ShotDockAt(PlaceId.Kharun);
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
                && session.MerchantMountTier == 2;
        }

        bool ShotStoreMarketSell()
        {
            session.ShotArmStoreCapture();
            ShotClearOverlays();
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
            session.ShotArmStoreCapture();
            ShotClearOverlays();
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
            session.ShotArmStoreCapture();
            ShotClearOverlays();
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
            session.ShotArmStoreCapture();
            ShotClearOverlays();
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
            session.ShotArmStoreCapture();
            if (!ShotPlaza(PlazaSpot.Gates, true, false))
                return false;
            session.ShotShowNpcTokens();
            FinishShot();
            session.ShotShowNpcTokens();
            QuietStoreTips();
            return roadLit
                && pendingDest == PlaceId.Draven
                && !session.Traveling
                && session.Dock == PlaceId.Kharun
                && session.MerchantMountTier == 2;
        }

        bool ShotStoreRoadDayRiders()
        {
            session.ShotArmStoreCapture();
            if (!session.Traveling || session.LegDestination != PlaceId.Kaleth)
                travelRoadShot = false;
            if (!ShotTravelAt(13.5f))
                return false;
            QuietStoreTips();
            return session.Traveling
                && session.LegDestination == PlaceId.Kaleth
                && session.MerchantMountTier == 2
                && travelDemo != null
                && travelDemo.SecondLegShown;
        }

        bool ShotStoreRivalPass()
        {
            session.ShotArmStoreCapture();
            if (!session.Traveling || session.LegDestination != PlaceId.Kaleth)
                travelRoadShot = false;
            if (!ShotRivalPass())
                return false;
            QuietStoreTips();
            return session.MerchantMountTier == 2
                && travelDemo != null
                && travelDemo.RivalPassShown
                && travelDemo.PasserFullyInView;
        }

        bool ShotStoreStables()
        {
            session.ShotArmStoreCapture();
            ShotClearOverlays();
            if (session.Traveling || session.Dock != PlaceId.Kharun)
                session.ShotDockAt(PlaceId.Kharun);
            page = Page.Plaza;
            plazaSpot = PlazaSpot.Stables;
            FinishShot();
            QuietStoreTips();
            return plazaSpot == PlazaSpot.Stables
                && !session.Traveling
                && session.Dock == PlaceId.Kharun
                && session.MountOwned("duzhu_3")
                && session.MerchantMountTier == 2;
        }

        bool ShotStoreHouseApartment()
        {
            session.ShotArmStoreCapture();
            ShotClearOverlays();
            if (session.Dock != PlaceId.Kharun || session.Traveling)
                session.ShotDockAt(PlaceId.Kharun);
            session.TrailerSetClock(1, EconomyRates.MorningHour);
            session.SetKharunPoints(6f * EconomyRates.StandingPointsPerRank);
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
