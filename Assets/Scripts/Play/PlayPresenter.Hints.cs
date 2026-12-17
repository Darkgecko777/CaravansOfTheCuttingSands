using Caravans.FrontDoor;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Caravans.Play
{
    public sealed partial class PlayPresenter
    {
        const int HintBackdropSort = 52;
        const int HintMarkSort = 53;
        const int HintPanelSort = 55;
        const float HintLineWidth = 716f;

        bool hintOpen;
        bool hintClosedThisFrame;
        bool suppressAutoHints;
        bool resumedRun;
        bool hintCameIn;
        bool arriveDockDismissed;
        bool hintStandingDue;
        bool hintPointsReady;
        bool encounterHintLatched;
        float hintPoints;
        string hintId = "";
        bool hintShownIntro;
        bool geshDecay;
        bool geshTown;
        bool geshNight;
        bool geshWeather;
        bool geshStables;
        bool geshTariff;
        bool geshRank;
        bool geshTavern;
        bool geshContraband;
        bool geshHaggle;
        bool geshActions;
        bool geshSwift;
        bool geshPush;
        bool geshForage;
        bool geshSteady;
        bool geshHire;
        bool geshSarnFirst;
        bool geshSarnAll;
        RectTransform hintRoot;
        RectTransform hintMarksRoot;
        RectTransform hintPanel;
        Image hintFace;
        TextMeshProUGUI hintHeaderLabel;
        TextMeshProUGUI hintBodyLabel;
        MenuRow hintSkip;
        TextMeshProUGUI encounterHint;
        Sprite geshPortrait;
        Sprite geshLetter;

        void PrepareHints(bool continued)
        {
            resumedRun = continued;
            hintPoints = session != null ? session.KharunPoints : 0f;
            hintPointsReady = true;
            if (!continued && !HintsHeld())
                SessionSettings.ArmHintReplay();
        }

        void BuildHint(RectTransform root)
        {
            hintRoot = Child(root, "FactorHint");
            Stretch(hintRoot);

            var backdrop = Child(hintRoot, "Backdrop");
            Stretch(backdrop);
            RaiseCanvas(backdrop.gameObject, HintBackdropSort);
            ImageOn(backdrop, UiType.Backdrop, true);

            hintMarksRoot = Child(hintRoot, "Marks");
            Stretch(hintMarksRoot);
            RaiseCanvas(hintMarksRoot.gameObject, HintMarkSort);
            var marksPlate = hintMarksRoot.gameObject.AddComponent<Image>();
            marksPlate.color = Color.clear;
            marksPlate.raycastTarget = false;

            var sheetHost = Child(hintRoot, "Sheet");
            Stretch(sheetHost);
            RaiseCanvas(sheetHost.gameObject, HintPanelSort);

            hintPanel = Child(sheetHost, "Panel");
            hintPanel.anchorMin = hintPanel.anchorMax = new Vector2(0.5f, 0.5f);
            hintPanel.pivot = new Vector2(0.5f, 0.5f);
            hintPanel.anchoredPosition = new Vector2(0f, 160f);
            hintPanel.sizeDelta = new Vector2(820f, 280f);
            FrameSheet(hintPanel, true);
            var layout = hintPanel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(48, 48, 36, 36);
            layout.spacing = 16f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            geshPortrait = Resources.Load<Sprite>("Portraits/kharun_house_gesh");
            geshLetter = Resources.Load<Sprite>("Ui/Gesh/gesh_letter");
            var faceHost = Child(hintPanel, "Face");
            var faceFit = faceHost.gameObject.AddComponent<LayoutElement>();
            faceFit.preferredWidth = 168f;
            faceFit.preferredHeight = 168f;
            faceFit.minWidth = 168f;
            faceFit.minHeight = 168f;
            hintFace = faceHost.gameObject.AddComponent<Image>();
            hintFace.preserveAspect = true;
            hintFace.raycastTarget = false;
            hintFace.color = Color.white;

            hintHeaderLabel = IntroLine(hintPanel, FactorHintCopy.HeaderSpoken, UiType.Header, FrontArt.Display(), FontStyles.Normal, HintLineWidth);
            hintBodyLabel = IntroLine(hintPanel, FactorHintCopy.BuyGatesBody, UiType.Body, FrontArt.Regular(), FontStyles.Normal, HintLineWidth);
            FrontUi.MenuItem(hintPanel, FactorHintCopy.Continue, true, ContinueHint, HintLineWidth, 52f);
            hintSkip = FrontUi.MenuItem(hintPanel, FactorHintCopy.Skip, true, SkipHintsPressed, HintLineWidth, 52f);
            FitHintPanel();
            LayoutRebuilder.ForceRebuildLayoutImmediate(hintPanel);
            hintRoot.gameObject.SetActive(false);
        }

        void BuildEncounterHint(RectTransform panel)
        {
            encounterHint = Body(panel, UiType.Small, TextAlignmentOptions.Center);
            encounterHint.font = FrontArt.Regular();
            encounterHint.color = Ink;
            encounterHint.text = FactorHintCopy.EncounterBody;
            encounterHint.textWrappingMode = TextWrappingModes.Normal;
            var rect = encounterHint.rectTransform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(-96f, 32f);
            rect.anchoredPosition = new Vector2(0f, -8f);
            encounterHint.gameObject.SetActive(false);
        }

        void ReadHintKeys()
        {
            if (!hintOpen || introOpen)
                return;
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
                return;
            bool dismiss = keyboard.enterKey.wasPressedThisFrame
                || keyboard.numpadEnterKey.wasPressedThisFrame
                || keyboard.spaceKey.wasPressedThisFrame
                || keyboard.escapeKey.wasPressedThisFrame;
            if (dismiss)
                ContinueHint();
        }

        void ContinueHint()
        {
            if (!hintOpen)
                return;
            if (hintId == FactorHintCopy.Arrive && !arriveDockDismissed)
            {
                arriveDockDismissed = true;
                CloseHint();
                return;
            }

            if (hintShownIntro)
                SessionSettings.MarkHintSeen(FactorHintCopy.Intro);
            SessionSettings.MarkHintSeen(hintId);
            CloseHint();
        }

        void SkipHintsPressed()
        {
            if (!hintOpen)
                return;
            SessionSettings.SkipHints();
            CloseHint();
        }

        void CloseHint()
        {
            if (!hintOpen && hintRoot != null && !hintRoot.gameObject.activeSelf)
            {
                ClearHintMarks();
                return;
            }

            hintOpen = false;
            hintClosedThisFrame = true;
            if (hintRoot != null)
                hintRoot.gameObject.SetActive(false);
            ClearHintMarks();
            Redraw();
        }

        void ShowHint(string id)
        {
            hintId = id;
            hintOpen = true;
            bool present = GeshPresent();
            hintShownIntro = id != FactorHintCopy.Intro && !SessionSettings.HintMarked(FactorHintCopy.Intro);
            string body = FactorHintCopy.BodyFor(id, present);
            if (hintShownIntro)
            {
                string intro = FactorHintCopy.BodyFor(FactorHintCopy.Intro, present);
                body = string.IsNullOrEmpty(body) ? intro : intro + "\n\n" + body;
            }

            SetLineText(hintHeaderLabel, FactorHintCopy.HeaderFor(present));
            SetHintFace(present);
            SetHintBody(body);
            if (hintSkip != null)
                hintSkip.gameObject.SetActive(id == FactorHintCopy.BuyGates);
            FitHintPanel();
            if (hintPanel != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(hintPanel);
            Redraw();
        }

        void SetLineText(TextMeshProUGUI label, string copy)
        {
            if (label == null)
                return;
            var host = label.transform.parent as RectTransform;
            if (host == null)
            {
                label.text = copy;
                return;
            }

            TextMeshProUGUI[] texts = host.GetComponentsInChildren<TextMeshProUGUI>(true);
            for (int i = 0; i < texts.Length; i++)
                texts[i].text = copy;
        }

        void SetHintFace(bool present)
        {
            if (hintFace == null)
                return;
            Sprite face = present ? geshPortrait : geshLetter;
            hintFace.sprite = face;
            hintFace.enabled = face != null;
            var element = hintFace.GetComponent<LayoutElement>();
            if (element == null)
                return;
            float size = face != null ? 168f : 0f;
            element.preferredWidth = size;
            element.preferredHeight = size;
            element.minWidth = size;
            element.minHeight = size;
        }

        bool GeshPresent()
        {
            return session != null && !session.Traveling && session.Dock == PlaceId.Kharun;
        }

        void SetHintBody(string copy)
        {
            if (hintBodyLabel == null)
                return;
            SetLineText(hintBodyLabel, copy);
            var host = hintBodyLabel.transform.parent as RectTransform;
            if (host == null)
                return;
            float height = hintBodyLabel.GetPreferredValues(copy, HintLineWidth, 0f).y;
            float line = UiType.Body * 1.35f;
            float guess = Mathf.Max(line, Mathf.Ceil(Mathf.Max(copy.Length, 1) / 46f) * line);
            if (height < guess * 0.6f)
                height = guess;
            var element = host.GetComponent<LayoutElement>();
            if (element != null)
            {
                element.preferredHeight = height + 4f;
                element.minHeight = element.preferredHeight;
            }

            FitHintPanel();
        }

        // The hide image reports a preferred height large enough to swallow the slip.
        // Size the sheet from the rows, which already carry their own heights.
        void FitHintPanel()
        {
            if (hintPanel == null)
                return;
            float height = 72f;
            int shown = 0;
            for (int i = 0; i < hintPanel.childCount; i++)
            {
                var child = hintPanel.GetChild(i) as RectTransform;
                if (child == null || !child.gameObject.activeSelf)
                    continue;
                var element = child.GetComponent<LayoutElement>();
                if (element == null || element.ignoreLayout || element.preferredHeight < 0f)
                    continue;
                height += element.preferredHeight;
                shown++;
            }

            if (shown > 1)
                height += 16f * (shown - 1);
            hintPanel.sizeDelta = new Vector2(820f, height);
            float lift = height > 560f ? 40f : 160f;
            hintPanel.anchoredPosition = new Vector2(0f, lift);
        }

        void NoteArrivalForHints(bool arrived)
        {
            if (!arrived || session == null || resumedRun)
                return;
            if (session.Dock != session.LegOrigin)
                hintCameIn = true;
        }

        void ConsiderHints()
        {
            LatchStanding();
            if (resumedRun || session == null)
                return;
            if (!HintsHeld())
                UpdateEncounterLine();
            LatchGeshContacts();
            if (hintOpen || introOpen || swiftOpen || GateNoticeUp() || HintsHeld())
                return;
            if (!SessionSettings.ShouldShowHints())
                return;
            if (optionsOpen || logbookOpen || loreOpen || departureOpen || swiftOpen || GateNoticeUp() || session.EndScreenUp || WantTavernEntry() || ShowMapLeaf())
                return;
            if (session.DeathPending || session.RestPending || session.CriticalPending)
                return;
            if (!string.IsNullOrEmpty(session.RankUpNotice) || StandingToastVisible())
                return;
            if (session.EncounterPending)
            {
                if (session.EncounterWritten && !session.EncounterResolved && HintDue(FactorHintCopy.Steady) && geshSteady)
                    ShowHint(FactorHintCopy.Steady);
                return;
            }

            string id = PickHint();
            if (string.IsNullOrEmpty(id))
                return;
            ShowHint(id);
        }

        void LatchStanding()
        {
            if (session == null)
                return;
            if (!hintPointsReady)
            {
                hintPoints = session.KharunPoints;
                hintPointsReady = true;
                return;
            }

            if (session.KharunPoints > hintPoints + 0.0001f)
                hintStandingDue = true;
            hintPoints = session.KharunPoints;
        }

        void UpdateEncounterLine()
        {
            bool card = session.EncounterPending && session.EncounterWritten && !session.EncounterResolved;
            if (!card)
            {
                encounterHintLatched = false;
                return;
            }

            if (introOpen || hintOpen || !SessionSettings.ShouldShowHints())
                return;
            if (encounterHintLatched || !HintDue(FactorHintCopy.Encounter))
                return;
            encounterHintLatched = true;
            SessionSettings.MarkHintSeen(FactorHintCopy.Encounter);
        }

        bool HintDue(string id)
        {
            return !SessionSettings.HintMarked(id);
        }

        string PickHint()
        {
            if (HintDue(FactorHintCopy.BuyGates) && BuyGatesMoment())
                return FactorHintCopy.BuyGates;
            if (HintDue(FactorHintCopy.BuyMarket) && BuyMarketMoment())
                return FactorHintCopy.BuyMarket;
            if (HintDue(FactorHintCopy.Route) && RouteMoment())
                return FactorHintCopy.Route;
            if (HintDue(FactorHintCopy.Depart) && DepartMoment())
                return FactorHintCopy.Depart;
            if (HintDue(FactorHintCopy.Pace) && PaceMoment())
                return FactorHintCopy.Pace;
            if (HintDue(FactorHintCopy.Supplies) && SuppliesMoment())
                return FactorHintCopy.Supplies;
            if (HintDue(FactorHintCopy.Camp) && CampMoment())
                return FactorHintCopy.Camp;
            if (HintDue(FactorHintCopy.Arrive) && ArriveMoment())
                return FactorHintCopy.Arrive;
            if (HintDue(FactorHintCopy.Standing) && StandingMoment())
                return FactorHintCopy.Standing;
            string latched = LatchedGeshHint();
            if (!string.IsNullOrEmpty(latched))
                return latched;
            if (HintDue(FactorHintCopy.Intro) && page == Page.House && GeshPresent())
                return FactorHintCopy.Intro;
            return null;
        }

        void LatchGeshContacts()
        {
            if (session.GeshSawPerishableBuy)
                geshDecay = true;
            if (session.GeshSawTownGoods)
                geshTown = true;
            if (!session.Traveling && session.CargoCount > 0 && page == Page.Market)
                geshTown = true;
            if (session.Traveling)
            {
                if (!TravelScale.IsDayHour(session.Hour))
                    geshNight = true;
                WeatherKind sky = session.WeatherAt(session.CaravanPoint);
                if (sky == WeatherKind.Heat || sky == WeatherKind.Wind || sky == WeatherKind.Sandstorm)
                    geshWeather = true;
            }

            if (page == Page.Plaza && plazaSpot == PlazaSpot.Stables && GeshPresent())
                geshStables = true;
            if (session.GeshSawTariff)
                geshTariff = true;
            if (session.GetKharunRank() >= 1)
                geshRank = true;
            if (session.GeshSawTavern)
                geshTavern = true;
            if (!session.Traveling && page == Page.Plaza && plazaSpot == PlazaSpot.Tavern)
                geshTavern = true;
            if (!session.Traveling && page == Page.Plaza && plazaSpot == PlazaSpot.Tavern && TavernListsContraband())
                geshContraband = true;
            if (page == Page.Market && (shopSelected || wagonPick >= 0) && haggleButton != null && haggleButton.gameObject.activeInHierarchy)
                geshHaggle = true;
            if (session.SpentActionPoint)
                geshActions = true;
            if (!session.Traveling && page == Page.Plaza && plazaSpot == PlazaSpot.Gates && roadLit && !sarnRoadLit)
                geshSwift = true;
            if (session.GeshSawPush)
                geshPush = true;
            if (session.CanForage())
                geshForage = true;
            if (SteadyOnCard())
                geshSteady = true;
            if (HireBoardOpen())
                geshHire = true;
            if (session.OwnedMapPieces >= 1)
                geshSarnFirst = true;
            if (session.MapJourneyUnlocked)
                geshSarnAll = true;
        }

        bool SteadyOnCard()
        {
            if (!session.EncounterPending || session.EncounterResolved || !session.EncounterWritten)
                return false;
            int count = session.EncounterChoiceCount;
            for (int i = 0; i < count; i++)
            {
                if (session.SteadyVisible(i))
                    return true;
            }

            return false;
        }

        bool HireBoardOpen()
        {
            if (session.Traveling || session.Dock != PlaceId.Kharun || page != Page.Plaza || plazaSpot != PlazaSpot.Tavern)
                return false;
            if (WantTavernEntry())
                return false;
            return session.CanHireAgent("Haggler") || session.CanHireAgent("Guard")
                || session.AgentHired("Haggler") || session.AgentHired("Guard");
        }

        string LatchedGeshHint()
        {
            if (GeshSlipReady(FactorHintCopy.Decay, geshDecay))
                return FactorHintCopy.Decay;
            if (GeshSlipReady(FactorHintCopy.TownGoods, geshTown))
                return FactorHintCopy.TownGoods;
            if (GeshSlipReady(FactorHintCopy.Night, geshNight))
                return FactorHintCopy.Night;
            if (GeshSlipReady(FactorHintCopy.Weather, geshWeather))
                return FactorHintCopy.Weather;
            if (GeshSlipReady(FactorHintCopy.Stables, geshStables))
                return FactorHintCopy.Stables;
            if (GeshSlipReady(FactorHintCopy.Tariff, geshTariff))
                return FactorHintCopy.Tariff;
            if (GeshSlipReady(FactorHintCopy.Rank, geshRank))
                return FactorHintCopy.Rank;
            if (GeshSlipReady(FactorHintCopy.Tavern, geshTavern))
                return FactorHintCopy.Tavern;
            if (GeshSlipReady(FactorHintCopy.Contraband, geshContraband))
                return FactorHintCopy.Contraband;
            if (GeshSlipReady(FactorHintCopy.Haggle, geshHaggle))
                return FactorHintCopy.Haggle;
            if (GeshSlipReady(FactorHintCopy.Actions, geshActions))
                return FactorHintCopy.Actions;
            if (GeshSlipReady(FactorHintCopy.Swift, geshSwift))
                return FactorHintCopy.Swift;
            if (GeshSlipReady(FactorHintCopy.Push, geshPush))
                return FactorHintCopy.Push;
            if (GeshSlipReady(FactorHintCopy.Forage, geshForage))
                return FactorHintCopy.Forage;
            if (GeshSlipReady(FactorHintCopy.Steady, geshSteady))
                return FactorHintCopy.Steady;
            if (GeshSlipReady(FactorHintCopy.Hire, geshHire))
                return FactorHintCopy.Hire;
            if (GeshSlipReady(FactorHintCopy.SarnFirst, geshSarnFirst))
                return FactorHintCopy.SarnFirst;
            if (GeshSlipReady(FactorHintCopy.SarnAll, geshSarnAll))
                return FactorHintCopy.SarnAll;
            return null;
        }

        bool GeshSlipReady(string id, bool latched)
        {
            if (!latched || !HintDue(id))
                return false;
            if (session.HasPurchased || !HeldUntilPurchase(id))
                return true;
            return false;
        }

        bool HeldUntilPurchase(string id)
        {
            return id == FactorHintCopy.Haggle
                || id == FactorHintCopy.Swift
                || id == FactorHintCopy.Actions
                || id == FactorHintCopy.Tavern
                || id == FactorHintCopy.Contraband
                || id == FactorHintCopy.Stables;
        }

        bool BuyGatesMoment()
        {
            return !session.Traveling
                && session.CargoCount == 0
                && (page == Page.House || (page == Page.Plaza && plazaSpot == PlazaSpot.Gates));
        }

        bool BuyMarketMoment()
        {
            return !session.Traveling && page == Page.Market && session.CargoCount == 0;
        }

        bool RouteMoment()
        {
            return !session.Traveling
                && session.CargoCount > 0
                && page == Page.Plaza
                && plazaSpot == PlazaSpot.Gates;
        }

        bool DepartMoment()
        {
            return !session.Traveling && (roadLit || sarnRoadLit);
        }

        bool PaceMoment()
        {
            if (!session.Traveling || session.HoldTravel)
                return false;
            if (session.LegTravelHours <= 0.001f && session.TravelHours >= TravelScale.WindowHours - 0.001f)
                return false;
            if (WantSideScroller())
                return travelDemo != null;
            return true;
        }

        bool SuppliesMoment()
        {
            return session.Traveling && SessionSettings.HintMarked(FactorHintCopy.Pace);
        }

        bool CampMoment()
        {
            if (!session.Traveling || session.EncounterPending)
                return false;
            if (!SessionSettings.HintMarked(FactorHintCopy.Pace) || !SessionSettings.HintMarked(FactorHintCopy.Supplies))
                return false;
            if (session.TravelHours < TravelScale.WindowHours - 0.001f)
                return true;
            float day;
            float night;
            session.SplitUntilStop(session.LegDestination, session.ChosenPace, out day, out night);
            return session.TravelHours - (day + night) <= TravelScale.ReserveHours + 0.001f;
        }

        bool ArriveMoment()
        {
            if (session.Traveling || !hintCameIn)
                return false;
            if (arriveDockDismissed)
                return page == Page.Market;
            return page == Page.Plaza && plazaSpot == PlazaSpot.Gates;
        }

        bool StandingMoment()
        {
            if (!hintStandingDue || session.Traveling)
                return false;
            if (!string.IsNullOrEmpty(session.RankUpNotice))
                return false;
            return !StandingToastVisible();
        }

        void ApplyHintChrome()
        {
            ClearHintMarks();
            bool line = encounterHintLatched
                && session != null
                && session.EncounterPending
                && session.EncounterWritten
                && !session.EncounterResolved;
            if (encounterHint != null)
                encounterHint.gameObject.SetActive(line);
            if (hintRoot != null)
                hintRoot.gameObject.SetActive(hintOpen && !introOpen);
            if (!hintOpen || introOpen)
                return;
            Canvas.ForceUpdateCanvases();
            if (hintSkip != null)
                hintSkip.gameObject.SetActive(hintId == FactorHintCopy.BuyGates);
            if (hintId == FactorHintCopy.BuyGates)
                MarkHint(marketTab);
            else if (hintId == FactorHintCopy.BuyMarket)
            {
                MarkHint(shopHost);
                MarkHint(cargoText);
            }
            else if (hintId == FactorHintCopy.Route)
            {
                for (int i = 0; i < neighborRoads.Count; i++)
                    MarkHint(neighborRoads[i]);
                MarkHint(nextCampText);
            }
            else if (hintId == FactorHintCopy.Depart)
            {
                MarkHint(waterButton);
                MarkHint(foodButton);
                MarkHint(embarkButton);
            }
            else if (hintId == FactorHintCopy.Pace)
                MarkPace();
            else if (hintId == FactorHintCopy.Supplies)
            {
                MarkHint(waterText);
                MarkHint(rationText);
            }
            else if (hintId == FactorHintCopy.Camp)
                MarkCamp();
            else if (hintId == FactorHintCopy.Arrive)
            {
                if (arriveDockDismissed)
                    MarkPackCells();
                else
                    MarkHint(marketTab);
            }
            else if (hintId == FactorHintCopy.Standing)
                MarkHint(standingText);
            FitHintPanel();
            if (hintPanel != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(hintPanel);
            Canvas.ForceUpdateCanvases();
        }

        void MarkPace()
        {
            if (WantSideScroller() && travelDemo != null)
            {
                MarkHint(travelDemo.PacePlate(1));
                MarkHint(travelDemo.PacePlate(2));
                return;
            }

            MarkHint(steadyButton);
            MarkHint(rushButton);
        }

        void MarkCamp()
        {
            if (WantSideScroller() && travelDemo != null)
            {
                MarkHint(travelDemo.PacePlate(0));
                return;
            }

            MarkHint(campButton);
        }

        void MarkPackCells()
        {
            if (wagonHost == null)
                return;
            int marked = 0;
            for (int i = 0; i < wagonHost.childCount; i++)
            {
                Transform child = wagonHost.GetChild(i);
                if (child == null || !child.name.StartsWith("Slot"))
                    continue;
                MarkHint(child);
                marked++;
            }

            if (marked == 0)
                MarkHint(wagonHost);
        }

        void MarkHint(Component target)
        {
            if (target == null || hintMarksRoot == null)
                return;
            var rect = target.GetComponent<RectTransform>();
            if (rect == null || !rect.gameObject.activeInHierarchy)
                return;
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            Vector2 bl = hintMarksRoot.InverseTransformPoint(corners[0]);
            Vector2 tr = hintMarksRoot.InverseTransformPoint(corners[2]);
            var edgeGo = new GameObject("HintMark", typeof(RectTransform));
            edgeGo.transform.SetParent(hintMarksRoot, false);
            var mark = edgeGo.GetComponent<RectTransform>();
            mark.anchorMin = mark.anchorMax = new Vector2(0.5f, 0.5f);
            mark.pivot = new Vector2(0.5f, 0.5f);
            Vector2 size = tr - bl;
            mark.sizeDelta = new Vector2(Mathf.Abs(size.x) + 12f, Mathf.Abs(size.y) + 12f);
            mark.anchoredPosition = (bl + tr) * 0.5f;
            var edge = edgeGo.AddComponent<Image>();
            Sprite line = Resources.Load<Sprite>("Ui/Locked/ui_shimmer_edge_line");
            edge.sprite = line;
            edge.type = line != null ? Image.Type.Sliced : Image.Type.Simple;
            edge.fillCenter = false;
            edge.raycastTarget = false;
            edge.color = Color.white;
        }

        void ClearHintMarks()
        {
            if (hintMarksRoot == null)
                return;
            for (int i = hintMarksRoot.childCount - 1; i >= 0; i--)
                DestroyImmediate(hintMarksRoot.GetChild(i).gameObject);
        }

        void DismissHintForShot()
        {
            suppressAutoHints = true;
            hintOpen = false;
            hintClosedThisFrame = false;
            encounterHintLatched = false;
            if (hintRoot != null)
                hintRoot.gameObject.SetActive(false);
            if (encounterHint != null)
                encounterHint.gameObject.SetActive(false);
            ClearHintMarks();
        }

        bool HintsHeld()
        {
            if (suppressAutoHints)
                return true;
#if UNITY_EDITOR
            string key = UnityEditor.SessionState.GetString("Caravans.UiShots", "");
            if (key == "enter" || key == "walk")
                return true;
#endif
            return false;
        }

#if UNITY_EDITOR
        bool ShotFactorHint()
        {
            ShotClearOverlays();
            if (session.Traveling || session.Dock != PlaceId.Kharun)
                session.ShotDockAt(PlaceId.Kharun);
            page = Page.House;
            introOpen = false;
            ShowHint(FactorHintCopy.BuyGates);
            FinishShot();
            return hintOpen
                && hintId == FactorHintCopy.BuyGates
                && !introOpen
                && page == Page.House
                && session.CargoCount == 0
                && hintRoot != null
                && hintRoot.gameObject.activeSelf
                && hintSkip != null
                && hintSkip.gameObject.activeSelf
                && hintFace != null
                && hintFace.enabled
                && hintFace.sprite == geshPortrait
                && hintHeaderLabel != null
                && hintHeaderLabel.text == FactorHintCopy.HeaderSpoken
                && hintBodyLabel != null
                && hintBodyLabel.text.Contains(FactorHintCopy.BuyGatesBody);
        }
#endif
    }
}
