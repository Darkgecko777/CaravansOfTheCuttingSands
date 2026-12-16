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

        bool StoreStocked()
        {
            return session != null
                && session.CargoCount >= 5
                && session.MerchantMountTier == 2
                && session.GetKharunRank() >= 3
                && session.MapPieceOwned(1)
                && session.LoreGoodOpen(GoodId.ShimmersteelJars);
        }

        bool ShotStoreMarket()
        {
            session.ShotArmStoreCapture();
            session.ForgetCharacterSeen("kharun.market.sadek");
            ShotClearOverlays();
            if (session.Traveling || session.Dock != PlaceId.Kharun)
                session.ShotDockAt(PlaceId.Kharun);
            page = Page.Market;
            speakerVisit = "";
            FinishShot();
            QuietStoreTips();
            return StoreStocked()
                && !session.Traveling
                && page == Page.Market
                && speakerRoot != null
                && speakerRoot.gameObject.activeSelf
                && speakerName != null
                && speakerName.text == "Sadek"
                && speakerRole != null
                && speakerRole.gameObject.activeSelf
                && speakerRole.text == "Market clerk";
        }

        bool ShotStoreGates()
        {
            session.ShotArmStoreCapture();
            if (!ShotPlaza(PlazaSpot.Gates, false, false))
                return false;
            // The plaza paint marks Navi seen. Forget her after that so the still keeps the intro.
            session.ForgetCharacterSeen("kharun.gates.navi");
            speakerVisit = "";
            AskRoad(PlaceId.Draven);
            FinishShot();
            QuietStoreTips();
            return StoreStocked()
                && roadLit
                && pendingDest == PlaceId.Draven
                && !lookingAtMap
                && speakerRoot != null
                && speakerRoot.gameObject.activeSelf
                && speakerName != null
                && speakerName.text == "Navi"
                && speakerRole != null
                && speakerRole.gameObject.activeSelf
                && speakerRole.text == "Gate warden";
        }

        bool ShotStoreRoad(float hour)
        {
            session.ShotArmStoreCapture();
            if (!session.Traveling || session.LegDestination != PlaceId.Kaleth)
                travelRoadShot = false;
            if (!ShotTravelAt(hour))
                return false;
            QuietStoreTips();
            return StoreStocked()
                && session.Traveling
                && session.LegDestination == PlaceId.Kaleth
                && travelDemo != null
                && travelDemo.SecondLegShown;
        }

        bool ShotStoreEvent()
        {
            session.ShotArmStoreCapture();
            if (!ShotEventCard())
                return false;
            QuietStoreTips();
            return StoreStocked() && session.EncounterTitle == "Dagh Counts Packs";
        }

        bool ShotStoreRival()
        {
            session.ShotArmStoreCapture();
            if (!session.Traveling || session.LegDestination != PlaceId.Kaleth)
                travelRoadShot = false;
            if (!ShotRivalPass())
                return false;
            QuietStoreTips();
            return StoreStocked() && travelDemo != null && travelDemo.RivalPassShown;
        }

        bool ShotStoreSwift()
        {
            session.ShotArmStoreCapture();
            if (!ShotSandSwift())
                return false;
            QuietStoreTips();
            return StoreStocked()
                && swiftRoot != null
                && swiftRoot.gameObject.activeSelf;
        }

        bool ShotStoreTavern()
        {
            session.ShotArmStoreCapture();
            ShotClearOverlays();
            tavernFocusMap = true;
            if (session.Traveling || session.Dock != PlaceId.Kharun)
                session.ShotDockAt(PlaceId.Kharun);
            session.MarkCharacterSeen(CharacterLines.TamsaId);
            session.ForgetCharacterSeen(CharacterLines.TolmId);
            page = Page.Plaza;
            plazaSpot = PlazaSpot.Tavern;
            session.NoteTavernEntry();
            speakerVisit = "";
            FinishShot();
            QuietStoreTips();
            return StoreStocked()
                && plazaSpot == PlazaSpot.Tavern
                && session.MapPieceOwned(1)
                && tavernCopy != null
                && tavernCopy.Contains("Owned")
                && speakerRoot != null
                && speakerRoot.gameObject.activeSelf
                && speakerName != null
                && speakerName.text == "Tolm"
                && speakerRole != null
                && speakerRole.gameObject.activeSelf
                && speakerRole.text == "Guard for hire";
        }

        bool ShotStoreLore()
        {
            session.ShotArmStoreCapture();
            if (!ShotLoreBook(false))
                return false;
            QuietStoreTips();
            return StoreStocked() && loreTitle != null && loreTitle.text == "Living Lumber";
        }

        bool ShotStoreThalor()
        {
            session.ShotArmStoreCapture();
            if (!ShotSpeakerKeeper())
                return false;
            QuietStoreTips();
            return StoreStocked()
                && session.Dock == PlaceId.Thalor
                && speakerName != null
                && speakerName.text == "Thalor tavern keeper";
        }
    }
}
#endif
