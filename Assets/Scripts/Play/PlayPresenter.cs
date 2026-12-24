using System.Collections.Generic;
using System.Globalization;
using Caravans.FrontDoor;
using Caravans.Steam;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Caravans.Play
{
    public sealed partial class PlayPresenter : MonoBehaviour
    {
        const float TopBarHeight = UiType.Bar;
        const float DockSealRow = 120f;
        const float GroundOverscan = 8f;
        // The hide bar's lower edge does not fill its rect. Scene art overlaps that edge; anything still beside it is dark ink.
        const float SceneTuck = 8f;
        // The dock grows so the seals stay 120 tall inside the hide-bar frame.
        static float DockHeight
        {
            get
            {
                FrontUi.HideBarContent(TopBarHeight, out _, out _, out float top, out float bottom);
                return top + DockSealRow + bottom;
            }
        }

        // Canvas y where sub-location sheets stop. The speaker band sits on the dock, and the gap above it is the settlement ground.
        static float ContentBottom => BandBottom + BandHeight + 12f;
        const float FrameGap = UiType.Gap;
        const float RoadPanelWidth = 540f;
        const float GatesPanelRight = UiType.Gap + RoadPanelWidth;
        const float LogGoodW = 520f;
        const float LogPriceW = 340f;

        // Off hides the stables and the house room. The tavern, with the kit actions, is on at every dock. Options stays on the top bar.
        public static bool ShowUnfinishedFeatures;
        const int LedgerRows = 20;

        static readonly Color Ink = UiType.Cream;
        static readonly Color Quiet = new Color(0.78f, 0.7f, 0.58f, 1f);
        static readonly Color Panel = new Color(0.2f, 0.15f, 0.11f, 0.94f);
        static readonly Color Bar = new Color(0.12f, 0.09f, 0.07f, 0.96f);
        static readonly Color ButtonFace = new Color(0.45f, 0.32f, 0.22f, 1f);
        static readonly Color ButtonHot = new Color(0.66f, 0.46f, 0.28f, 1f);
        static readonly Color ButtonDown = new Color(0.3f, 0.2f, 0.14f, 1f);
        static readonly Color ButtonOff = new Color(0.24f, 0.19f, 0.16f, 0.85f);
        static readonly Color Field = new Color(0.28f, 0.21f, 0.16f, 1f);
        static readonly Color FaceDim = new Color(0.18f, 0.14f, 0.11f, 1f);
        static readonly Color WagonGround = new Color(0.32f, 0.23f, 0.16f, 1f);
        const string InkHex = "#EADCC0";
        const string DayHex = "#C5BED6";
        const string NightHex = "#C5BED6";

        readonly List<Button> buttons = new List<Button>();
        readonly List<GameObject> raised = new List<GameObject>();
        readonly List<Button> neighborRoads = new List<Button>();
        readonly List<PlaceId> neighborDests = new List<PlaceId>();
        readonly List<Button> sortChoices = new List<Button>();
        readonly List<ShopSort> sortChoiceKinds = new List<ShopSort>();
        readonly List<Image> npcTokens = new List<Image>();
        readonly Dictionary<string, Sprite> tokenSprites = new Dictionary<string, Sprite>();
        readonly float[] npcFacing = new float[9];
        float caravanFacing = 1f;

        CaravanSession session;
        bool endSlotCleared;
        TMP_FontAsset font;
        Sprite quad;
        Sprite disc;
        int drawn = -1;

        enum Page { None, Market, Plaza, House }
        enum PlazaSpot { Gates, Tavern, Stables }
        enum ShopSort { Catalog, Name, PriceHigh, PriceLow, Demand }

        Page page = Page.None;
        PlazaSpot plazaSpot = PlazaSpot.Gates;
        bool wasTraveling;
        ShopSort shopSort = ShopSort.Catalog;
        bool sortMenuOpen;
        bool shopSelected;
        GoodId pickedGood;
        int wagonPick = -1;
        bool optionsOpen;
        bool optionsPage;
        bool introOpen;
        bool introClosedThisFrame;
        RectTransform introRoot;
        bool lookingAtMap;
        bool logbookOpen;
        bool choosingRoad;
        bool roadLit;
        PlaceId pendingDest;
        RoadPace draftPace = RoadPace.Steady;
        RectTransform dock;
        RectTransform travel;
        RectTransform mapFrame;
        RectTransform mapRoot;
        RectTransform mapSheet;
        RectTransform mapRoads;
        RectTransform routeRoot;
        Image routeMark;
        readonly List<Image> routeSegments = new List<Image>();
        readonly List<Image> routeEdges = new List<Image>();
        RectTransform placeLabelRoot;
        readonly List<Image> placeLabelBacks = new List<Image>();
        readonly List<TextMeshProUGUI> placeLabels = new List<TextMeshProUGUI>();
        readonly List<TextMeshProUGUI> placeLabelGlows = new List<TextMeshProUGUI>();
        Sprite ring;
        RawImage mapImage;
        RawImage fogImage;
        Material fogMaterial;
        RectTransform token;
        Image dimmer;
        RectTransform cardRoot;
        RectTransform cardPanel;
        TextMeshProUGUI cardTitle;
        TextMeshProUGUI cardBody;
        Button steadyButton;
        Button carefulButton;
        Button confirmPaceButton;
        Button dawnButton;
        Button duskButton;
        Button campButton;
        Button continueButton;
        Button encounterChoiceA;
        Button encounterChoiceB;
        Button encounterChoiceC;
        Button backPaceButton;
        Canvas topBarCanvas;
        RectTransform topBar;
        Image topBarImage;
        RectTransform barContent;
        bool roadBarOn;
        RectTransform optionsRoot;
        RectTransform pauseList;
        RectTransform pauseOptionsFrame;
        OptionsSheet optionsControls;
        TextMeshProUGUI placeText;
        TextMeshProUGUI clockText;
        TextMeshProUGUI coinText;
        TextMeshProUGUI cargoText;
        TextMeshProUGUI outlookText;
        LayoutElement outlookFit;
        TextMeshProUGUI legText;
        TextMeshProUGUI housePageText;
        GameObject houseStanding;
        RawImage housePlate;
        RawImage houseRoom;
        RawImage houseRoomNext;
        HoverTooltip[] houseFurnishingTips;
        int houseArtRank = -1;
        bool houseArtNight;
        float houseFadeLeft;
        TextMeshProUGUI standingText;
        TextMeshProUGUI patronText;
        HoverTooltip patronTip;
        TextMeshProUGUI standingToast;
        float standingToastLeft;
        bool standingToastHold;
        RectTransform shopHost;
        RectTransform shopLeft;
        RectTransform shopRight;
        RectTransform wagonHost;
        RectTransform wagonColumn;
        TextMeshProUGUI wagonTitle;
        RectTransform sortMenu;
        RectTransform hoverChip;
        RectTransform hoverSource;
        TextMeshProUGUI hoverLabel;
        bool shotHidesHover;
        bool shotGoodTip;
        bool shotHaggleTip;
        bool shotPatronTip;
        bool shotScoutTip;
        bool shotStore;
        int shotNpcTip = -1;
        HoverTooltip detailTip;
        HoverTooltip haggleTip;
        HoverTooltip scoutTip;
        TextMeshProUGUI haggleNote;
        TextMeshProUGUI detailName;
        TextMeshProUGUI tradeBuyText;
        TextMeshProUGUI tradeSellText;
        TextMeshProUGUI tradeQtyText;
        TextMeshProUGUI lastTradeLine;
        TextMeshProUGUI weightValue;
        TextMeshProUGUI packsValue;
        TextMeshProUGUI packsFreeText;
        TextMeshProUGUI coinStrip;
        RawImage tradeIcon;
        Image[] packPips;
        Image[] weightPips;
        int packPipsBuilt = -1;
        int weightPipsBuilt = -1;
        RectTransform packPipHost;
        RectTransform weightPipHost;
        RectTransform weightLine;
        LayoutElement tradeStripFit;
        int tradeQty = 1;
        int tradeForId = -1;
        bool tradeFromShop;
        RawImage groundImage;
        bool cityGroundsLoaded;
        Texture2D zamathGround;
        Texture2D thalorGround;
        Texture2D veytharGround;
        Texture2D ghorathGround;
        RectTransform gatesColumn;
        RectTransform tavernKit;
        GameObject gatesSpot;
        GameObject tavernSpot;
        RectTransform tavernEntryRoot;
        RectTransform tavernEntryPanel;
        TextMeshProUGUI tavernEntryTitle;
        TextMeshProUGUI tavernEntryTitleShade;
        TextMeshProUGUI tavernEntryBody;
        TextMeshProUGUI tavernEntryBodyShade;
        LayoutElement tavernEntryTitleFit;
        TextMeshProUGUI tavernEntryLine;
        TextMeshProUGUI tavernEntryLineShade;
        LayoutElement tavernEntryLineFit;
        LayoutElement tavernEntryBodyFit;
        GameObject stablesSpot;
        PlaceId roadsDock;
        bool roadsReady;
        Button marketTab;
        Button houseTab;
        Button buyButton;
        Button sellButton;
        Button sortButton;
        Button qtyMinus;
        Button qtyPlus;
        Button maxBuyButton;
        Button sellAllButton;
        Button gatesTab;
        Button tavernTab;
        Button stablesTab;
        Button innWaitButton;
        Button innDawnButton;
        Button innDuskButton;
        Button restButton;
        Button socializeButton;
        Button haggleButton;
        Button scoutMarketButton;
        Button foragePaceButton;
        Image[] actionPips;
        RectTransform resourceCluster;
        Vector2 placeRestMin;
        Vector2 placeRestMax;
        Vector2 clockRestMin;
        Vector2 clockRestMax;
        Vector2 clusterRestMin;
        Vector2 clusterRestMax;
        float barFitWidth = -1f;
        float barFitHeight = -1f;
        float barFitScale = -1f;
        Sprite actionPipFull;
        Sprite actionPipSpent;
        bool actionPipArt;
        Sprite weightPipFull;
        Sprite weightPipEmpty;
        Sprite packPipFull;
        Sprite packPipEmpty;
        bool cargoPipsLoaded;
        Button waterButton;
        Button foodButton;
        Button embarkButton;
        TextMeshProUGUI nextCampText;
        RectTransform awayAgents;
        TextMeshProUGUI scoutPaceText;
        TextMeshProUGUI paceHoursText;
        TextMeshProUGUI agentToast;
        float agentToastLeft;
        Button backButton;
        Button gearButton;
        Button logbookButton;
        RectTransform logbookRoot;
        RectTransform logbookNotes;
        RectTransform logbookHeader;
        RectTransform logbookScroll;
        RectTransform logbookRows;
        TextMeshProUGUI logbookDate;
        Button pauseButton;
        Button pace1;
        Button pace2;
        Button pace4;
        GameObject marketPage;
        GameObject plazaPage;
        GameObject housePage;
        GameObject paceBar;
        GameObject groundRoot;
        GameObject legStrip;
        TravelDemoChart travelChart;
        TravelRoad travelDemo;
        bool sideScrollerUp;
        bool travelLoadPending;

        void Awake()
        {
            bool resume = Gate.ResumeRequested;
            Gate.ClearResumeRequest();
            CaravanSession loaded = null;
            bool continued = resume && RunSaveStore.TryLoad(out loaded);
            if (continued)
                session = loaded;
            else
            {
                if (resume)
                    Debug.LogWarning("Caravans save could not be continued. Starting a new run.");
                session = new CaravanSession();
            }

            session.TravelConsequences = true;
            CaravanSession.SaveNow = PersistNow;
            SteamAchievements.StatsReceived += PushSteamAchievements;
            PushSteamAchievements();

            EnsureEventSystem();
            quad = MakeSprite(false);
            disc = MakeSprite(true);
            ring = MakeRing();
            font = FrontArt.Regular();
            var camera = Camera.main;
            if (camera != null)
            {
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = LoreEdgeInk;
            }
            GameMusic.Ensure().Bind(session);
            MarketSounds.Bind(gameObject);
            Build();
            if (!session.Traveling)
            {
                if (continued)
                {
                    page = Page.Plaza;
                    plazaSpot = PlazaSpot.Gates;
                }
                else
                    page = Page.House;
            }

            if (!continued && SessionSettings.ShowIntroAgain)
                introOpen = true;
            PrepareHints(continued);
            wasTraveling = session.Traveling;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            PlayDebugPanel.Spawn(this, session);
#endif
            session.EnableLoreNotices();
            Redraw();
        }

        void PushSteamAchievements()
        {
            if (session != null)
                session.PushAchievementsToSteam();
        }

        void ReleaseSteamSync()
        {
            SteamAchievements.StatsReceived -= PushSteamAchievements;
        }

        void Update()
        {
#if UNITY_EDITOR
            TrailerUpdate();
#endif
            if (TickJumpFade())
                return;
            EnsureMap();
            bool tavernEntryOpen = WantTavernEntry();
            bool leafShowing = ShowMapLeaf();
            bool gateNotice = GateNoticeUp();
            bool blockPause = introOpen || hintOpen || swiftOpen || gateNotice || departureOpen || tavernEntryOpen || leafShowing || session.EndScreenUp || session.RestPending || session.DeathPending || session.CriticalPending;
            bool readIntro;
            bool readPause;
            bool closedFrame = introClosedThisFrame || hintClosedThisFrame || swiftClosedThisFrame || inspectionClosedThisFrame;
            MenuReads(blockPause, closedFrame, out readIntro, out readPause);
            if (readIntro && introOpen)
                ReadIntroKeys();
            if (tavernEntryOpen && !introOpen)
                ReadTavernEntryKeys();
            else if (leafShowing && !introOpen)
                ReadMapLeafKeys();
            if (hintOpen && !introOpen)
                ReadHintKeys();
            if (swiftOpen && !introOpen)
                ReadSwiftKeys();
            if (gateNotice && !introOpen)
                ReadInspectionKeys();
            if (readPause && !introClosedThisFrame && !hintClosedThisFrame && !swiftClosedThisFrame && !inspectionClosedThisFrame)
                ReadEscape();
            introClosedThisFrame = false;
            hintClosedThisFrame = false;
            swiftClosedThisFrame = false;
            inspectionClosedThisFrame = false;
            if (!introOpen && !hintOpen && !swiftOpen && !departureOpen && session.Traveling && !session.HoldTravel && !optionsOpen && !lookingAtMap)
            {
                float step = Time.unscaledDeltaTime;
#if UNITY_EDITOR
                step = Caravans.FrontDoor.TrailerClock.Delta(step);
#endif
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                step *= PlayDebugPanel.TickScale;
#endif
                session.Tick(step);
            }
            SyncTravelScene();
            bool arrived = wasTraveling && !session.Traveling;
#if UNITY_EDITOR
            if (Caravans.FrontDoor.TrailerClock.Active)
                arrived = false;
#endif
            if (arrived)
            {
                page = Page.Plaza;
                plazaSpot = PlazaSpot.Gates;
            }

            NoteArrivalForHints(arrived);
            wasTraveling = session.Traveling;
            bool side = travelDemo != null || WantSideScroller();
            if (session.Revision != drawn || side != sideScrollerUp)
            {
                sideScrollerUp = side;
                Redraw();
            }
#if UNITY_EDITOR
            StepWeatherLook(Caravans.FrontDoor.TrailerClock.Delta(Time.unscaledDeltaTime));
#else
            StepWeatherLook(Time.unscaledDeltaTime);
#endif
            PaintRoadWeather();
            ConsiderHints();
            UpdateLive();
            FitTopBar();
            FitLoreColumn();
            FitLoreFacts();
            FitLoreList();
            FlushAutosave();
#if UNITY_EDITOR
            TrailerSample();
#endif
        }

        void LateUpdate()
        {
            TickJuice();
        }

        void FlushAutosave()
        {
            if (session == null)
                return;
            if (session.EndScreenUp)
            {
                if (!endSlotCleared)
                {
                    endSlotCleared = true;
                    ClearIfEnded(session);
                }

                return;
            }

            if (!session.SaveDue || !RunSaveStore.TryWrite(session))
                return;
            session.ClearSaveDue();
        }

        void PersistNow(CaravanSession target)
        {
            if (target == null || target != session || !target.CanWriteSave)
                return;
            if (RunSaveStore.TryWrite(target))
                target.ClearSaveDue();
        }

        internal static void SaveOnLeave(CaravanSession leaving)
        {
            if (leaving == null || leaving.EndScreenUp)
                return;
            if (leaving.DeathPending)
                leaving.ContinueDeath();
            if (!leaving.CanWriteSave)
                return;
            RunSaveStore.TryWrite(leaving);
            leaving.ClearSaveDue();
        }

        internal static void ClearIfEnded(CaravanSession leaving)
        {
            if (leaving == null || !leaving.EndScreenUp)
                return;
            RunSaveStore.Clear();
        }

        void OnApplicationQuit()
        {
            SaveOnLeave(session);
        }

        void OnApplicationPause(bool paused)
        {
            if (paused)
                SaveOnLeave(session);
        }

        void QuitGame()
        {
            SaveOnLeave(session);
            TitleScreen.Quit();
        }

        // Escape, Enter, and Space dismiss the intro. The same frame must not also open the pause menu.
        public static void MenuReads(bool introIsOpen, bool closedThisFrame, out bool readIntro, out bool readPause)
        {
            readIntro = introIsOpen;
            readPause = !introIsOpen && !closedThisFrame;
        }

        void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var go = new GameObject("EventSystem");
                go.AddComponent<EventSystem>();
                var module = go.AddComponent<InputSystemUIInputModule>();
                module.AssignDefaultActions();
            }

            ShimmerCursor.Install();
        }

        void Build()
        {
            var canvasGo = new GameObject("PlayCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 0;
            canvas.additionalShaderChannels = ExtraChannels();
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            var root = canvasGo.GetComponent<RectTransform>();
            playRoot = root;
            Stretch(root);

            var ground = Child(root, "Ground");
            groundRoot = ground.gameObject;
            Stretch(ground);
            var plate = Child(ground, "Plate");
            groundImage = plate.gameObject.AddComponent<RawImage>();
            groundImage.raycastTarget = false;
            FitGroundCover(plate);
            ApplyGround(session.Dock);

            dock = Child(root, "Dock");
            FillBelowBar(dock);
            travel = Child(root, "Travel");
            FillBelowBar(travel);

            BuildDock();
            BuildTravel();
            BuildTopBar(root);
            BuildLogbook(root);
            BuildLore(root);
            BuildLoreNotice(root);
            dimmer = ImageOn(Child(root, "Dimmer"), new Color(0.05f, 0.04f, 0.03f, 0.72f), true);
            Stretch(dimmer.rectTransform);
            RaiseCanvas(dimmer.gameObject, 12);
            BuildRoadChoice(root);
            BuildOptions(root);
            BuildIntro(root);
            BuildHint(root);
            BuildSwift(root);
            BuildInspection(root);
            BuildEndScreen(root);
            BuildMapLeaf(root);
            BuildSpeaker(root);
            BuildJumpFade(root);
        }

        void BuildDock()
        {
            var body = Child(dock, "Body");
            body.anchorMin = Vector2.zero;
            body.anchorMax = Vector2.one;
            body.offsetMin = new Vector2(0f, ContentBottom - FrameGap);
            body.offsetMax = Vector2.zero;

            marketPage = BuildMarket(body);
            plazaPage = BuildPlaza(body);
            housePage = BuildHousePage(body);

            var agentBar = Child(body, "AgentToast");
            agentBar.anchorMin = new Vector2(0.5f, 1f);
            agentBar.anchorMax = new Vector2(0.5f, 1f);
            agentBar.pivot = new Vector2(0.5f, 1f);
            agentBar.anchoredPosition = new Vector2(0f, -8f);
            agentBar.sizeDelta = new Vector2(1100f, 48f);
            FrameSheet(agentBar, false);
            RaiseCanvas(agentBar.gameObject, 40);
            agentToast = Body(agentBar, UiType.Small, TextAlignmentOptions.Center);
            agentToast.color = Ink;
            Stretch(agentToast.rectTransform);
            agentToast.textWrappingMode = TextWrappingModes.NoWrap;
            agentToast.overflowMode = TextOverflowModes.Overflow;
            agentBar.gameObject.SetActive(false);

            var tabs = Child(dock, "Tabs");
            BottomStrip(tabs, DockHeight);
            var tabsImage = tabs.gameObject.AddComponent<Image>();
            FrontUi.HideBar(tabsImage, TopBarHeight);
            tabsImage.raycastTarget = true;
            var row = tabs.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = UiType.Gap;
            FrontUi.HideBarContent(TopBarHeight, out float dockLeft, out float dockRight, out float dockTop, out float dockBottom);
            row.padding = new RectOffset(
                Mathf.RoundToInt(dockLeft),
                Mathf.RoundToInt(dockRight),
                Mathf.RoundToInt(dockTop),
                Mathf.RoundToInt(dockBottom));
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;
            marketTab = DockSeal(tabs, "Market", "seal_market", OpenMarket);
            tavernTab = DockSeal(tabs, "Tavern", "seal_tavern", OpenTavern);
            gatesTab = DockSeal(tabs, "Gates", "seal_gates", OpenGates);
            stablesTab = DockSeal(tabs, "Stables", "seal_stables", OpenStables);
            houseTab = DockSeal(tabs, "House", "seal_house", OpenHouse);
        }

        GameObject BuildMarket(RectTransform body)
        {
            var page = Child(body, "Market");
            Stretch(page);

            var panel = FrameSheet(Child(page, "MarketPanel"), false);
            Sprite hideFill = FrontArt.HideFill();
            if (hideFill != null)
            {
                panel.sprite = hideFill;
                panel.type = Image.Type.Sliced;
                panel.pixelsPerUnitMultiplier = 1f;
            }

            Stretch(panel.rectTransform, FrameGap);

            var standingBand = Child(panel.rectTransform, "Standing");
            standingBand.anchorMin = new Vector2(0f, 1f);
            standingBand.anchorMax = new Vector2(1f, 1f);
            standingBand.pivot = new Vector2(0f, 1f);
            standingBand.anchoredPosition = new Vector2(36f, -6f);
            standingBand.sizeDelta = new Vector2(-72f, 26f);
            var standingRow = standingBand.gameObject.AddComponent<HorizontalLayoutGroup>();
            standingRow.spacing = 16f;
            standingRow.childAlignment = TextAnchor.MiddleCenter;
            standingRow.childControlWidth = true;
            standingRow.childControlHeight = true;
            standingRow.childForceExpandWidth = false;
            standingRow.childForceExpandHeight = true;
            standingText = Body(standingBand, UiType.Small, TextAlignmentOptions.MidlineLeft);
            standingText.color = Ink;
            standingText.textWrappingMode = TextWrappingModes.NoWrap;
            standingText.overflowMode = TextOverflowModes.Overflow;
            var standingFit = standingText.gameObject.AddComponent<LayoutElement>();
            standingFit.flexibleWidth = 1f;
            standingFit.minWidth = 0f;
            patronText = Body(standingBand, UiType.Small, TextAlignmentOptions.MidlineRight);
            patronText.color = Ink;
            patronText.textWrappingMode = TextWrappingModes.NoWrap;
            patronText.overflowMode = TextOverflowModes.Overflow;
            patronText.raycastTarget = true;
            var patronFit = patronText.gameObject.AddComponent<LayoutElement>();
            patronFit.flexibleWidth = 1f;
            patronFit.minWidth = 0f;
            patronTip = patronText.gameObject.AddComponent<HoverTooltip>();

            var toastBar = Child(panel.rectTransform, "RankToast");
            toastBar.anchorMin = new Vector2(0.5f, 1f);
            toastBar.anchorMax = new Vector2(0.5f, 1f);
            toastBar.pivot = new Vector2(0.5f, 1f);
            toastBar.anchoredPosition = new Vector2(0f, -48f);
            toastBar.sizeDelta = new Vector2(980f, 44f);
            FrameSheet(toastBar, false);
            standingToast = Body(toastBar, UiType.Small, TextAlignmentOptions.Center);
            standingToast.color = Ink;
            Stretch(standingToast.rectTransform);
            standingToast.textWrappingMode = TextWrappingModes.NoWrap;
            standingToast.overflowMode = TextOverflowModes.Overflow;
            toastBar.gameObject.SetActive(false);

            var columns = Child(panel.rectTransform, "Columns");
            Stretch(columns);
            columns.offsetMin = new Vector2(16f, 4f);
            columns.offsetMax = new Vector2(-16f, -34f);
            var row = columns.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 0f;
            row.padding = new RectOffset(4, 4, 2, 2);
            row.childAlignment = TextAnchor.UpperCenter;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = true;

            var shop = Child(columns, "Shop");
            var shopFit = shop.gameObject.AddComponent<LayoutElement>();
            shopFit.minWidth = 0f;
            shopFit.preferredWidth = 0f;
            shopFit.flexibleWidth = 1f;
            var shopCol = shop.gameObject.AddComponent<VerticalLayoutGroup>();
            shopCol.spacing = 2f;
            shopCol.padding = new RectOffset(4, 8, 0, 0);
            shopCol.childAlignment = TextAnchor.UpperLeft;
            shopCol.childControlWidth = true;
            shopCol.childControlHeight = true;
            shopCol.childForceExpandWidth = true;
            shopCol.childForceExpandHeight = false;

            var shopHead = Child(shop, "Head");
            var headFit = shopHead.gameObject.AddComponent<LayoutElement>();
            headFit.preferredHeight = 32f;
            headFit.minHeight = 32f;
            headFit.flexibleHeight = 0f;
            var shopRow = shopHead.gameObject.AddComponent<HorizontalLayoutGroup>();
            shopRow.spacing = 8f;
            shopRow.padding = new RectOffset(2, 0, 0, 0);
            shopRow.childAlignment = TextAnchor.MiddleLeft;
            shopRow.childControlWidth = true;
            shopRow.childControlHeight = true;
            shopRow.childForceExpandWidth = false;
            shopRow.childForceExpandHeight = true;
            var shopTitle = Body(shopHead, UiType.Hud, TextAlignmentOptions.MidlineLeft);
            shopTitle.color = FrontUi.Gold;
            shopTitle.text = "For sale here";
            shopTitle.textWrappingMode = TextWrappingModes.NoWrap;
            shopTitle.overflowMode = TextOverflowModes.Overflow;
            var titleFit = shopTitle.gameObject.AddComponent<LayoutElement>();
            titleFit.preferredWidth = 270f;
            titleFit.minWidth = 200f;
            titleFit.flexibleWidth = 0f;
            RoleLegend(shopHead);
            sortButton = Tab(shopHead, "Sort", ToggleSortMenu, true);
            ResizePlate(sortButton, 96f, 32f);
            var sortLabel = sortButton.GetComponentInChildren<TextMeshProUGUI>();
            if (sortLabel != null)
            {
                sortLabel.fontSize = UiType.Small;
                sortLabel.textWrappingMode = TextWrappingModes.NoWrap;
                sortLabel.overflowMode = TextOverflowModes.Overflow;
                sortLabel.rectTransform.offsetMin = new Vector2(4f, 0f);
                sortLabel.rectTransform.offsetMax = new Vector2(-4f, 0f);
            }

            shopHost = Child(shop, "Cells");
            var shopHostFit = shopHost.gameObject.AddComponent<LayoutElement>();
            shopHostFit.minWidth = 0f;
            shopHostFit.preferredWidth = 0f;
            shopHostFit.minHeight = 0f;
            shopHostFit.flexibleHeight = 1f;
            shopHostFit.flexibleWidth = 1f;
            var split = shopHost.gameObject.AddComponent<HorizontalLayoutGroup>();
            split.spacing = 12f;
            split.childAlignment = TextAnchor.UpperLeft;
            split.childControlWidth = true;
            split.childControlHeight = true;
            split.childForceExpandWidth = true;
            split.childForceExpandHeight = true;
            shopLeft = LedgerColumn(shopHost, "Left");
            shopRight = LedgerColumn(shopHost, "Right");

            ColumnRule(columns);

            var wagon = Child(columns, "Caravan");
            wagonColumn = wagon;
            var wagonFit = wagon.gameObject.AddComponent<LayoutElement>();
            wagonFit.minWidth = 520f;
            wagonFit.preferredWidth = 560f;
            wagonFit.flexibleWidth = 0f;
            var wagonCol = wagon.gameObject.AddComponent<VerticalLayoutGroup>();
            wagonCol.spacing = 4f;
            wagonCol.padding = new RectOffset(8, 4, 0, 0);
            wagonCol.childAlignment = TextAnchor.UpperLeft;
            wagonCol.childControlWidth = true;
            wagonCol.childControlHeight = true;
            wagonCol.childForceExpandWidth = true;
            wagonCol.childForceExpandHeight = false;
            wagonTitle = Body(wagon, UiType.Hud, TextAlignmentOptions.MidlineRight);
            wagonTitle.color = FrontUi.Gold;
            wagonTitle.text = "Your Caravan";
            wagonTitle.textWrappingMode = TextWrappingModes.NoWrap;
            var wagonTitleFit = wagonTitle.gameObject.AddComponent<LayoutElement>();
            wagonTitleFit.preferredHeight = 32f;
            wagonTitleFit.minHeight = 32f;
            wagonTitleFit.flexibleWidth = 1f;
            ManifestHeader(wagon);

            wagonHost = Child(wagon, "Rows");
            var wagonHostFit = wagonHost.gameObject.AddComponent<LayoutElement>();
            wagonHostFit.minWidth = 0f;
            wagonHostFit.preferredWidth = 0f;
            wagonHostFit.preferredHeight = 0f;
            wagonHostFit.flexibleHeight = 0f;
            wagonHostFit.flexibleWidth = 1f;
            var wagonRows = wagonHost.gameObject.AddComponent<VerticalLayoutGroup>();
            wagonRows.spacing = 0f;
            wagonRows.childAlignment = TextAnchor.UpperLeft;
            wagonRows.childControlWidth = true;
            wagonRows.childControlHeight = true;
            wagonRows.childForceExpandWidth = true;
            wagonRows.childForceExpandHeight = false;

            BuildCargoTotals(wagon);
            BuildTradeStrip(wagon);
            var manifestSpacer = Child(wagon, "Spacer");
            manifestSpacer.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;

            sortMenu = Child(shopHead, "SortMenu");
            sortMenu.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            FrameSheet(sortMenu, true);
            sortMenu.anchorMin = new Vector2(1f, 0f);
            sortMenu.anchorMax = new Vector2(1f, 0f);
            sortMenu.pivot = new Vector2(1f, 1f);
            sortMenu.anchoredPosition = new Vector2(0f, -4f);
            sortMenu.sizeDelta = new Vector2(420f, 248f);
            var menuColumn = sortMenu.gameObject.AddComponent<VerticalLayoutGroup>();
            menuColumn.spacing = 4f;
            menuColumn.padding = new RectOffset(12, 12, 12, 12);
            menuColumn.childAlignment = TextAnchor.UpperCenter;
            menuColumn.childControlWidth = true;
            menuColumn.childControlHeight = true;
            menuColumn.childForceExpandWidth = true;
            menuColumn.childForceExpandHeight = false;
            AddSortChoice(sortMenu, "Name", ShopSort.Name);
            AddSortChoice(sortMenu, "Price, high to low", ShopSort.PriceHigh);
            AddSortChoice(sortMenu, "Price, low to high", ShopSort.PriceLow);
            AddSortChoice(sortMenu, "Demand", ShopSort.Demand);
            RaiseCanvas(sortMenu.gameObject, 8);
            sortMenu.gameObject.SetActive(false);

            hoverChip = Child(panel.rectTransform, "Hover");
            FrameSheet(hoverChip, false);
            hoverChip.anchorMin = new Vector2(0.5f, 0.5f);
            hoverChip.anchorMax = new Vector2(0.5f, 0.5f);
            hoverChip.pivot = new Vector2(0.5f, 0f);
            hoverChip.sizeDelta = new Vector2(220f, 40f);
            hoverLabel = Body(hoverChip, UiType.Small, TextAlignmentOptions.Center);
            hoverLabel.color = Ink;
            Stretch(hoverLabel.rectTransform, 8f);
            RaiseCanvas(hoverChip.gameObject, 9);
            hoverChip.gameObject.SetActive(false);
            return page.gameObject;
        }

        void ColumnRule(RectTransform row)
        {
            var rule = Child(row, "Rule");
            var image = rule.gameObject.AddComponent<Image>();
            Sprite sprite = Resources.Load<Sprite>("Ui/Locked/ui_shimmer_divider_v");
            image.sprite = sprite != null ? sprite : quad;
            image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            image.color = sprite != null ? Color.white : FrontUi.SteelLine;
            image.raycastTarget = false;
            image.pixelsPerUnitMultiplier = 1f;
            var fit = rule.gameObject.AddComponent<LayoutElement>();
            fit.preferredWidth = sprite != null ? 12f : 2f;
            fit.flexibleWidth = 0f;
            fit.flexibleHeight = 1f;
        }

        void AddSortChoice(RectTransform menu, string label, ShopSort sort)
        {
            ShopSort captured = sort;
            Button button = MenuLine(menu, label, () => ChooseSort(captured));
            button.GetComponent<LayoutElement>().preferredHeight = 52f;
            sortChoices.Add(button);
            sortChoiceKinds.Add(sort);
        }

        GameObject BuildPlaza(RectTransform body)
        {
            var page = Child(body, "Plaza");
            Stretch(page);

            var gates = Spot(page, "Gates");
            gatesSpot = gates.gameObject;
            gatesColumn = Child(gates, "Column");
            gatesColumn.anchorMin = new Vector2(0f, 0f);
            gatesColumn.anchorMax = new Vector2(0f, 1f);
            gatesColumn.pivot = new Vector2(0f, 0.5f);
            gatesColumn.offsetMin = new Vector2(FrameGap, FrameGap);
            gatesColumn.offsetMax = new Vector2(GatesPanelRight, -8f);
            FrameSheet(gatesColumn, true);
            var gatesLayout = gatesColumn.gameObject.AddComponent<VerticalLayoutGroup>();
            gatesLayout.spacing = 1f;
            gatesLayout.padding = new RectOffset(16, 16, 2, 2);
            gatesLayout.childAlignment = TextAnchor.UpperCenter;
            gatesLayout.childControlWidth = true;
            gatesLayout.childControlHeight = true;
            gatesLayout.childForceExpandWidth = true;
            gatesLayout.childForceExpandHeight = false;
            outlookText = Body(gatesColumn, UiType.Body, TextAlignmentOptions.Center);
            outlookText.color = Ink;
            outlookFit = outlookText.gameObject.AddComponent<LayoutElement>();
            outlookFit.preferredHeight = 36f;
            outlookFit.minHeight = 32f;
            var spacer = Child(gatesColumn, "Spacer");
            spacer.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            nextCampText = Body(gatesColumn, UiType.Body, TextAlignmentOptions.Center);
            nextCampText.color = Ink;
            nextCampText.richText = true;
            var campFit = nextCampText.gameObject.AddComponent<LayoutElement>();
            campFit.preferredHeight = 68f;
            campFit.minHeight = 66f;
            scoutMarketButton = StackButton(gatesColumn, "Send a sand swift", PressScout);
            scoutTip = scoutMarketButton.gameObject.AddComponent<HoverTooltip>();
            scoutTip.SetText("Send a sand swift for 2 action points. It comes back with what this town wants most and has the most of, and the report goes in your logbook.");
            waterButton = StackButton(gatesColumn, "Fill water", () => session.TryFillWater());
            foodButton = StackButton(gatesColumn, "Fill food", () => session.TryFillFood());
            embarkButton = StackButton(gatesColumn, "Embark", Embark);
            ResizePlate(embarkButton, 300f, 68f);

            var tavern = Spot(page, "Tavern");
            tavernSpot = tavern.gameObject;
            tavernKit = Child(tavern, "Kit");
            FrameSheet(tavernKit, true);
            var kitLayout = tavernKit.gameObject.AddComponent<VerticalLayoutGroup>();
            kitLayout.spacing = UiType.Space;
            kitLayout.padding = new RectOffset(32, 32, 32, 32);
            kitLayout.childAlignment = TextAnchor.MiddleCenter;
            kitLayout.childControlWidth = true;
            kitLayout.childControlHeight = true;
            kitLayout.childForceExpandWidth = true;
            kitLayout.childForceExpandHeight = false;
            var restRow = Child(tavernKit, "RestRow");
            var restLayout = restRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            restLayout.spacing = UiType.Gap;
            restLayout.childAlignment = TextAnchor.MiddleCenter;
            restLayout.childControlWidth = true;
            restLayout.childControlHeight = true;
            restLayout.childForceExpandWidth = true;
            restLayout.childForceExpandHeight = false;
            restRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 56f;
            restButton = StackButton(restRow, "Rest", () => session.TryRest());
            socializeButton = StackButton(restRow, "Socialise", PressSocialize);
            restButton.GetComponent<LayoutElement>().flexibleWidth = 1f;
            socializeButton.GetComponent<LayoutElement>().flexibleWidth = 1f;
            innWaitButton = StackButton(tavernKit, "Wait an hour", () => session.WaitOneHour());
            innDawnButton = StackButton(tavernKit, "Wait until dawn", () => session.WaitUntilDawn());
            innDuskButton = StackButton(tavernKit, "Wait until dusk", () => session.WaitUntilDusk());
            awayAgents = Child(tavernKit, "AwayAgents");
            var awayLayout = awayAgents.gameObject.AddComponent<VerticalLayoutGroup>();
            awayLayout.spacing = 4f;
            awayLayout.childAlignment = TextAnchor.UpperCenter;
            awayLayout.childControlWidth = true;
            awayLayout.childControlHeight = true;
            awayLayout.childForceExpandWidth = true;
            awayLayout.childForceExpandHeight = false;
            var awayFit = awayAgents.gameObject.AddComponent<LayoutElement>();
            awayFit.preferredHeight = 0f;
            awayFit.minHeight = 0f;
            awayAgents.gameObject.SetActive(false);
            BuildTavernBoard(tavern);
            BuildQuietTrade(tavern);
            BuildTavernEntry(tavern);

            var stables = Spot(page, "Stables");
            stablesSpot = stables.gameObject;
            BuildStables(stables);
            return page.gameObject;
        }

        RectTransform Spot(RectTransform page, string name)
        {
            var spot = Child(page, name);
            Stretch(spot);
            return spot;
        }

        RectTransform CompactCard(RectTransform spot, float height)
        {
            var card = Child(spot, "Card");
            card.anchorMin = new Vector2(0.5f, 0.5f);
            card.anchorMax = new Vector2(0.5f, 0.5f);
            card.pivot = new Vector2(0.5f, 0.5f);
            card.sizeDelta = new Vector2(UiType.CardMinW, Mathf.Max(height, UiType.CardMinH));
            card.anchoredPosition = Vector2.zero;
            FrameSheet(card, false);
            var layout = card.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = UiType.Space;
            layout.padding = new RectOffset(32, 32, 32, 32);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return card;
        }

        internal void OpenGates()
        {
            page = Page.Plaza;
            plazaSpot = PlazaSpot.Gates;
            wasTraveling = session != null && session.Traveling;
            Redraw();
        }

        void OpenTavern()
        {
            page = Page.Plaza;
            plazaSpot = PlazaSpot.Tavern;
            Redraw();
        }

        void OpenStables()
        {
            page = Page.Plaza;
            plazaSpot = PlazaSpot.Stables;
            Redraw();
        }

        GameObject BuildHousePage(RectTransform body)
        {
            var page = Child(body, "House");
            Stretch(page);
            var plate = Child(page, "City");
            housePlate = plate.gameObject.AddComponent<RawImage>();
            housePlate.raycastTarget = false;
            plate.gameObject.SetActive(false);
            var room = Child(page, "Room");
            PlaceHouseFullscreen(room);
            houseRoom = room.gameObject.AddComponent<RawImage>();
            houseRoom.raycastTarget = false;
            houseRoom.uvRect = new Rect(0f, 0f, 1f, 1f);
            var next = Child(page, "RoomNext");
            PlaceHouseFullscreen(next);
            houseRoomNext = next.gameObject.AddComponent<RawImage>();
            houseRoomNext.raycastTarget = false;
            houseRoomNext.uvRect = new Rect(0f, 0f, 1f, 1f);
            houseRoomNext.color = new Color(1f, 1f, 1f, 0f);
            houseRoomNext.enabled = false;
            BuildHouseFurnishings(room);
            PaintHouseRoom();
            return page.gameObject;
        }

        void BuildTravel()
        {
            mapFrame = Child(travel, "MapFrame");
            Stretch(mapFrame, 12f);
            var rim = mapFrame.gameObject.AddComponent<Image>();
            Sprite rod = Resources.Load<Sprite>("Ui/shimmersteel-rod");
            rim.sprite = rod != null ? rod : quad;
            rim.type = Image.Type.Simple;
            rim.color = Color.white;
            rim.raycastTarget = false;
            mapRoot = Child(mapFrame, "Map");
            Stretch(mapRoot);
            var fit = mapRoot.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = RoadPath.Aspect;
            mapRoot.gameObject.AddComponent<RectMask2D>();

            mapSheet = Child(mapRoot, "Sheet");
            mapSheet.anchorMin = new Vector2(0.5f, 0.5f);
            mapSheet.anchorMax = new Vector2(0.5f, 0.5f);
            mapSheet.pivot = new Vector2(0.5f, 0.5f);
            mapSheet.anchoredPosition = Vector2.zero;

            mapImage = mapSheet.gameObject.AddComponent<RawImage>();
            mapImage.color = new Color(0.72f, 0.61f, 0.42f, 1f);
            mapImage.raycastTarget = true;

            var fogGo = Child(mapSheet, "Fog");
            Stretch(fogGo);
            fogImage = fogGo.gameObject.AddComponent<RawImage>();
            fogImage.texture = quad.texture;
            fogImage.raycastTarget = false;
            fogImage.color = Color.white;
            var shader = Shader.Find("Caravans/VisionFog");
            if (shader != null)
            {
                fogMaterial = new Material(shader);
                fogImage.material = fogMaterial;
            }
            else
            {
                fogImage.color = new Color(1f, 1f, 1f, 0f);
                Debug.LogWarning("Vision fog shader was not found. The map stays unshaded.");
            }

            routeRoot = Child(mapSheet, "Route");
            Stretch(routeRoot);
            routeRoot.SetSiblingIndex(fogGo.GetSiblingIndex());
            routeMark = ImageOn(Child(routeRoot, "Destination"), new Color(FrontUi.Hours.r, FrontUi.Hours.g, FrontUi.Hours.b, 0.95f), false);
            routeMark.sprite = ring;
            routeMark.rectTransform.sizeDelta = new Vector2(72f, 72f);
            routeMark.gameObject.SetActive(false);
            routeRoot.gameObject.SetActive(false);

            var tokenImage = ImageOn(Child(mapSheet, "Caravan"), Color.white, false);
            tokenImage.sprite = disc;
            tokenImage.type = Image.Type.Simple;
            tokenImage.preserveAspect = true;
            token = tokenImage.rectTransform;
            token.sizeDelta = new Vector2(MapTokens.PixelSize, MapTokens.PixelSize);
            token.pivot = MapTokens.Pivot;

            for (int i = 0; i < 9; i++)
            {
                var npcImage = ImageOn(Child(mapSheet, "Npc" + i), Color.white, false);
                npcImage.sprite = disc;
                npcImage.type = Image.Type.Simple;
                npcImage.preserveAspect = true;
                npcImage.rectTransform.sizeDelta = new Vector2(MapTokens.PixelSize, MapTokens.PixelSize);
                npcImage.rectTransform.pivot = MapTokens.Pivot;
                npcImage.gameObject.AddComponent<HoverTooltip>();
                npcTokens.Add(npcImage);
            }

            mapRoads = Child(travel, "MapRoads");
            FrameSheet(mapRoads, false);
            mapRoads.anchorMin = new Vector2(0f, 0f);
            mapRoads.anchorMax = new Vector2(0f, 1f);
            mapRoads.pivot = new Vector2(0f, 0.5f);
            mapRoads.offsetMin = new Vector2(24f, DockHeight);
            mapRoads.offsetMax = new Vector2(444f, -52f);
            var roadLayout = mapRoads.gameObject.AddComponent<VerticalLayoutGroup>();
            roadLayout.spacing = 12f;
            roadLayout.padding = new RectOffset(0, 0, 8, 8);
            roadLayout.childAlignment = TextAnchor.UpperCenter;
            roadLayout.childControlWidth = true;
            roadLayout.childControlHeight = true;
            roadLayout.childForceExpandWidth = true;
            roadLayout.childForceExpandHeight = false;
            mapRoads.gameObject.SetActive(false);

            var legBar = FrameSheet(Child(travel, "Leg"), false);
            legStrip = legBar.gameObject;
            TopStrip(legBar.rectTransform, 48f);
            legText = Body(legBar.rectTransform, UiType.Body, TextAlignmentOptions.Center);
            legText.color = Ink;
            Stretch(legText.rectTransform, 4f);

            paceBar = new GameObject("Pace", typeof(RectTransform));
            paceBar.transform.SetParent(travel, false);
            var paceRt = paceBar.GetComponent<RectTransform>();
            BottomStrip(paceRt, UiType.Bar);
            FrameSheet(paceRt, false);
            var paceLayout = paceBar.AddComponent<HorizontalLayoutGroup>();
            paceLayout.spacing = 12f;
            paceLayout.childAlignment = TextAnchor.MiddleCenter;
            paceLayout.childControlWidth = true;
            paceLayout.childControlHeight = true;
            paceLayout.childForceExpandWidth = false;
            paceLayout.childForceExpandHeight = false;
            paceLayout.padding = new RectOffset(0, 0, 10, 10);
            pauseButton = Tab(paceRt, "Pause", () => session.SetPaused(true));
            pace1 = Tab(paceRt, "1×", () => session.ChoosePace(1));
            pace2 = Tab(paceRt, "2×", () => session.ChoosePace(2));
            pace4 = Tab(paceRt, "4×", () => session.ChoosePace(4));
            FitSeal(pauseButton, 120f, 60f);
            FitSeal(pace1, 96f, 60f);
            FitSeal(pace2, 96f, 60f);
            FitSeal(pace4, 96f, 60f);

            backButton = Tab(travel, "Back to the plaza", () =>
            {
                lookingAtMap = false;
                Redraw();
            });
            var backRt = backButton.GetComponent<RectTransform>();
            backRt.anchorMin = new Vector2(0.5f, 0f);
            backRt.anchorMax = new Vector2(0.5f, 0f);
            backRt.pivot = new Vector2(0.5f, 0f);
            backRt.anchoredPosition = new Vector2(0f, 24f);
            backRt.sizeDelta = new Vector2(280f, 52f);
            BuildWeatherLook();
            BuildMapLabels();
        }

        void BuildTopBar(RectTransform root)
        {
            topBar = Child(root, "TopBar");
            var bar = topBar;
            TopStrip(bar, TopBarHeight);
            topBarCanvas = RaiseCanvas(bar.gameObject, 20);
            var ink = Child(bar, "Ink");
            Stretch(ink);
            var inkImage = ink.gameObject.AddComponent<Image>();
            inkImage.sprite = quad;
            inkImage.color = LoreEdgeInk;
            inkImage.raycastTarget = false;
            var hide = Child(bar, "Hide");
            Stretch(hide);
            topBarImage = hide.gameObject.AddComponent<Image>();
            FrontUi.HideBar(topBarImage, TopBarHeight);

            barContent = Child(bar, "Content");
            FrontUi.HideBarContent(TopBarHeight, out float contentLeft, out float contentRight, out float contentTop, out float contentBottom);
            barContent.anchorMin = Vector2.zero;
            barContent.anchorMax = Vector2.one;
            barContent.offsetMin = new Vector2(contentLeft, contentBottom);
            barContent.offsetMax = new Vector2(-contentRight, -contentTop);

            placeText = Body(barContent, UiType.Header, TextAlignmentOptions.MidlineLeft);
            placeText.color = FrontUi.Gold;
            FitLine(placeText, UiType.Header);
            placeText.overflowMode = TextOverflowModes.Ellipsis;
            var placeRt = placeText.rectTransform;
            placeRt.anchorMin = Vector2.zero;
            placeRt.anchorMax = new Vector2(0.22f, 1f);
            placeRt.offsetMin = Vector2.zero;
            placeRt.offsetMax = Vector2.zero;

            clockText = Body(barContent, UiType.Hud, TextAlignmentOptions.Center);
            clockText.color = Ink;
            FitLine(clockText, UiType.Hud);
            var clockRt = clockText.rectTransform;
            clockRt.anchorMin = new Vector2(0.22f, 0f);
            clockRt.anchorMax = new Vector2(0.42f, 1f);
            clockText.overflowMode = TextOverflowModes.Ellipsis;
            clockRt.offsetMin = Vector2.zero;
            clockRt.offsetMax = Vector2.zero;

            var cluster = Child(barContent, "Resources");
            cluster.anchorMin = new Vector2(0.42f, 0f);
            cluster.anchorMax = Vector2.one;
            cluster.offsetMin = Vector2.zero;
            cluster.offsetMax = Vector2.zero;
            var row = cluster.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 2f;
            row.childAlignment = TextAnchor.MiddleRight;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childScaleWidth = true;
            row.childScaleHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;
            ApprovedArt art = ApprovedArt.Load();
            BuildActionPips(cluster);
            HudIcon(cluster, art != null ? art.iconScrubstone : null, 40f);
            coinText = HudText(cluster, 80f, TextAlignmentOptions.MidlineLeft);
            coinText.color = Ink;
            coinText.fontSize = UiType.Hud;
            coinText.textWrappingMode = TextWrappingModes.NoWrap;
            coinText.overflowMode = TextOverflowModes.Ellipsis;
            var coinFit = coinText.GetComponent<LayoutElement>();
            coinFit.minWidth = 80f;
            coinFit.flexibleWidth = 0f;
            var kitColumn = Child(cluster, "Kit");
            var kitFit = kitColumn.gameObject.AddComponent<LayoutElement>();
            kitFit.minWidth = 330f;
            kitFit.preferredWidth = 360f;
            kitFit.preferredHeight = 40f;
            kitFit.flexibleWidth = 0f;
            var kitLayout = kitColumn.gameObject.AddComponent<HorizontalLayoutGroup>();
            kitLayout.spacing = 12f;
            kitLayout.childAlignment = TextAnchor.MiddleRight;
            kitLayout.childControlWidth = true;
            kitLayout.childControlHeight = true;
            kitLayout.childForceExpandWidth = false;
            kitLayout.childForceExpandHeight = false;
            waterText = KitReadout(kitColumn, "Water", Resources.Load<Sprite>("Goods/Water"), true);
            rationText = KitReadout(kitColumn, "Rations", Resources.Load<Sprite>("Goods/Rations"), false);
            var cargoGap = Child(cluster, "CargoGap");
            var cargoGapFit = cargoGap.gameObject.AddComponent<LayoutElement>();
            cargoGapFit.preferredWidth = 8f;
            cargoGapFit.minWidth = 8f;
            cargoGapFit.preferredHeight = 40f;
            cargoGapFit.flexibleWidth = 0f;
            HudIcon(cluster, art != null ? art.iconCapacity : null, 40f);
            cargoText = HudText(cluster, 70f, TextAlignmentOptions.MidlineLeft);
            cargoText.color = Ink;
            cargoText.fontSize = UiType.Hud;
            cargoText.textWrappingMode = TextWrappingModes.NoWrap;
            cargoText.overflowMode = TextOverflowModes.Ellipsis;
            var cargoFit = cargoText.GetComponent<LayoutElement>();
            cargoFit.minWidth = 70f;
            cargoFit.flexibleWidth = 0f;
            logbookButton = BarSeal(cluster, "Logbook", ToggleLogbook, UiType.Small);
            ResizePlate(logbookButton, 120f, 40f);
            PadHit(logbookButton);
            loreButton = BarSeal(cluster, "Lore Book", ToggleLore, UiType.Small);
            ResizePlate(loreButton, 147f, 40f);
            PadHit(loreButton);
            var optionsGap = Child(cluster, "OptionsGap");
            var gapFit = optionsGap.gameObject.AddComponent<LayoutElement>();
            gapFit.preferredWidth = 4f;
            gapFit.minWidth = 4f;
            gapFit.preferredHeight = 40f;
            gapFit.flexibleWidth = 0f;
            var optionsRule = Child(cluster, "OptionsRule");
            var ruleImage = optionsRule.gameObject.AddComponent<Image>();
            ruleImage.color = FrontUi.SteelLine;
            ruleImage.raycastTarget = false;
            var ruleFit = optionsRule.gameObject.AddComponent<LayoutElement>();
            ruleFit.preferredWidth = 2f;
            ruleFit.minWidth = 2f;
            ruleFit.preferredHeight = 40f;
            ruleFit.flexibleWidth = 0f;
            var optionsGroup = Child(cluster, "OptionsGroup");
            var optionsLayout = optionsGroup.gameObject.AddComponent<HorizontalLayoutGroup>();
            optionsLayout.padding = new RectOffset(8, 0, 0, 0);
            optionsLayout.childAlignment = TextAnchor.MiddleRight;
            optionsLayout.childControlWidth = true;
            optionsLayout.childControlHeight = true;
            optionsLayout.childForceExpandWidth = false;
            optionsLayout.childForceExpandHeight = false;
            gearButton = BarSeal(optionsGroup, "Options", TogglePause, UiType.Small);
            ResizePlate(gearButton, 120f, 40f);
            PadHit(gearButton);
            resourceCluster = cluster;
            placeRestMin = placeText.rectTransform.offsetMin;
            placeRestMax = placeText.rectTransform.offsetMax;
            clockRestMin = clockText.rectTransform.offsetMin;
            clockRestMax = clockText.rectTransform.offsetMax;
            clusterRestMin = cluster.offsetMin;
            clusterRestMax = cluster.offsetMax;
            BuildKitTip(bar);
        }

        TextMeshProUGUI KitReadout(RectTransform column, string name, Sprite icon, bool water)
        {
            var row = Child(column, name);
            var hit = row.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            hit.raycastTarget = true;
            var fit = row.gameObject.AddComponent<LayoutElement>();
            fit.minWidth = 160f;
            fit.preferredWidth = 174f;
            fit.preferredHeight = 40f;
            fit.flexibleWidth = 0f;
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 6f;
            layout.childAlignment = TextAnchor.MiddleRight;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            var iconRt = Child(row, "Icon");
            var iconImage = iconRt.gameObject.AddComponent<Image>();
            iconImage.sprite = icon != null ? icon : quad;
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;
            iconImage.color = icon != null ? Color.white : Color.clear;
            var iconFit = iconRt.gameObject.AddComponent<LayoutElement>();
            iconFit.preferredWidth = 28f;
            iconFit.minWidth = 28f;
            iconFit.preferredHeight = 28f;
            iconFit.flexibleWidth = 0f;
            TextMeshProUGUI text = Body(row, UiType.Small, TextAlignmentOptions.MidlineLeft);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            var textFit = text.gameObject.AddComponent<LayoutElement>();
            textFit.preferredHeight = 28f;
            textFit.flexibleWidth = 1f;
            var tip = row.gameObject.AddComponent<KitTip>();
            tip.Bind(this, water);
            return text;
        }

        void BuildKitTip(RectTransform bar)
        {
            kitTip = Child(bar, "KitTip");
            FrameSheet(kitTip, false);
            kitTip.anchorMin = new Vector2(0.5f, 0f);
            kitTip.anchorMax = new Vector2(0.5f, 0f);
            kitTip.pivot = new Vector2(0.5f, 1f);
            kitTip.sizeDelta = new Vector2(180f, 36f);
            kitTipLabel = Body(kitTip, UiType.Small, TextAlignmentOptions.Center);
            kitTipLabel.color = Ink;
            kitTipLabel.textWrappingMode = TextWrappingModes.NoWrap;
            Stretch(kitTipLabel.rectTransform, 8f);
            kitTip.gameObject.SetActive(false);
        }

        public void ShowSupplyTip(bool water, RectTransform slot)
        {
            if (shotHidesHover || kitTip == null || slot == null || session == null)
            {
                HideSupplyTip(slot);
                return;
            }

            int packs = session.CargoOf(water ? GoodId.Water : GoodId.Rations);
            if (packs <= 0)
            {
                HideSupplyTip(slot);
                return;
            }

            string text = "+" + packs + " in packs";
            kitTipSource = slot;
            kitTipLabel.text = text;
            float width = Mathf.Clamp(text.Length * UiType.Small * 0.58f + 28f, 148f, 280f);
            kitTip.sizeDelta = new Vector2(width, 36f);
            Vector3 bottom = slot.TransformPoint(new Vector3(slot.rect.center.x, slot.rect.yMin, 0f));
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, bottom);
            Vector2 local;
            var bar = (RectTransform)kitTip.parent;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(bar, screen, null, out local))
                return;
            kitTip.anchoredPosition = local + new Vector2(0f, -4f);
            kitTip.gameObject.SetActive(true);
            kitTip.SetAsLastSibling();
        }

        public void HideSupplyTip(RectTransform slot)
        {
            if (kitTipSource != null && slot != null && kitTipSource != slot)
                return;
            kitTipSource = null;
            if (kitTip != null)
                kitTip.gameObject.SetActive(false);
        }

        void BuildLogbook(RectTransform root)
        {
            logbookRoot = Child(root, "Logbook");
            logbookRoot.anchorMin = Vector2.zero;
            logbookRoot.anchorMax = Vector2.one;
            logbookRoot.offsetMin = new Vector2(UiType.Gap, DockHeight + UiType.Gap);
            logbookRoot.offsetMax = new Vector2(-UiType.Gap, -(TopBarHeight + UiType.Gap));
            DocumentOn(logbookRoot, true);
            RaiseCanvas(logbookRoot.gameObject, 18);

            var dateBand = Child(logbookRoot, "Date");
            logbookDate = Body(dateBand, UiType.Body, TextAlignmentOptions.Center);
            logbookDate.color = FrontUi.LogHeader;
            Stretch(logbookDate.rectTransform, 4f);

            logbookNotes = Child(logbookRoot, "Notes");
            logbookNotes.anchorMin = new Vector2(0f, 1f);
            logbookNotes.anchorMax = Vector2.one;
            logbookNotes.pivot = new Vector2(0.5f, 1f);
            var notesLayout = logbookNotes.gameObject.AddComponent<VerticalLayoutGroup>();
            notesLayout.spacing = 2f;
            notesLayout.padding = new RectOffset(16, 16, 4, 4);
            notesLayout.childAlignment = TextAnchor.UpperLeft;
            notesLayout.childControlWidth = true;
            notesLayout.childControlHeight = true;
            notesLayout.childForceExpandWidth = true;
            notesLayout.childForceExpandHeight = false;

            var header = Child(logbookRoot, "Header");
            logbookHeader = header;
            header.anchorMin = new Vector2(0f, 1f);
            header.anchorMax = Vector2.one;
            header.pivot = new Vector2(0.5f, 1f);
            header.sizeDelta = new Vector2(0f, 52f);
            var headerRow = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            headerRow.padding = new RectOffset(16, 16, 8, 8);
            headerRow.spacing = 12f;
            headerRow.childAlignment = TextAnchor.MiddleCenter;
            headerRow.childControlWidth = true;
            headerRow.childControlHeight = true;
            headerRow.childForceExpandWidth = false;
            headerRow.childForceExpandHeight = true;
            var iconGap = Child(header, "IconGap");
            iconGap.gameObject.AddComponent<LayoutElement>().preferredWidth = 48f;
            ChartLabel(header, "Good", LogGoodW).color = FrontUi.LogHeader;
            ChartLabel(header, "Lowest buy", LogPriceW).color = FrontUi.LogHeader;
            ChartLabel(header, "Highest sale", LogPriceW).color = FrontUi.LogHeader;

            var scrollRt = Child(logbookRoot, "Scroll");
            logbookScroll = scrollRt;
            scrollRt.anchorMin = Vector2.zero;
            scrollRt.anchorMax = Vector2.one;
            PlaceLogbookTable(96f);
            var scroll = scrollRt.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 28f;

            var viewport = Child(scrollRt, "Viewport");
            Stretch(viewport);
            var viewportImage = viewport.gameObject.AddComponent<Image>();
            viewportImage.sprite = quad;
            viewportImage.color = new Color(0f, 0f, 0f, 0.01f);
            viewportImage.raycastTarget = true;
            viewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            scroll.viewport = viewport;

            logbookRows = Child(viewport, "Rows");
            logbookRows.anchorMin = new Vector2(0f, 1f);
            logbookRows.anchorMax = new Vector2(1f, 1f);
            logbookRows.pivot = new Vector2(0.5f, 1f);
            logbookRows.anchoredPosition = Vector2.zero;
            logbookRows.sizeDelta = new Vector2(0f, 0f);
            var rows = logbookRows.gameObject.AddComponent<VerticalLayoutGroup>();
            rows.spacing = 4f;
            rows.padding = new RectOffset(8, 8, 4, 8);
            rows.childControlWidth = true;
            rows.childControlHeight = true;
            rows.childForceExpandWidth = true;
            rows.childForceExpandHeight = false;
            var fitter = logbookRows.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = logbookRows;
            logbookRoot.gameObject.SetActive(false);
        }

        void BuildRoadChoice(RectTransform root)
        {
            cardRoot = Child(root, "RoadChoice");
            Stretch(cardRoot);
            RaiseCanvas(cardRoot.gameObject, 36);
            ImageOn(cardRoot, UiType.Backdrop, true);
            var panel = Child(cardRoot, "Panel");
            cardPanel = panel;
            Center(panel, new Vector2(860f, 520f));
            FrameSheet(panel, true);
            cardTitle = Body(panel, UiType.Header, TextAlignmentOptions.Center);
            cardTitle.color = FrontUi.Gold;
            cardTitle.text = "The road";
            var titleRt = cardTitle.rectTransform;
            titleRt.anchorMin = new Vector2(0f, 1f);
            titleRt.anchorMax = Vector2.one;
            titleRt.pivot = new Vector2(0.5f, 1f);
            titleRt.sizeDelta = new Vector2(-96f, 56f);
            titleRt.anchoredPosition = new Vector2(0f, -48f);
            cardBody = Body(panel, UiType.Body, TextAlignmentOptions.Center);
            cardBody.color = Ink;
            var bodyRt = cardBody.rectTransform;
            bodyRt.anchorMin = new Vector2(0f, 1f);
            bodyRt.anchorMax = Vector2.one;
            bodyRt.pivot = new Vector2(0.5f, 1f);
            bodyRt.sizeDelta = new Vector2(-96f, 72f);
            bodyRt.anchoredPosition = new Vector2(0f, -112f);
            scoutPaceText = Body(panel, UiType.Small, TextAlignmentOptions.Center);
            scoutPaceText.color = Ink;
            scoutPaceText.raycastTarget = false;
            var scoutPaceRt = scoutPaceText.rectTransform;
            scoutPaceRt.anchorMin = new Vector2(0f, 1f);
            scoutPaceRt.anchorMax = Vector2.one;
            scoutPaceRt.pivot = new Vector2(0.5f, 1f);
            scoutPaceRt.sizeDelta = new Vector2(-96f, 34f);
            scoutPaceRt.anchoredPosition = new Vector2(0f, -186f);
            scoutPaceText.gameObject.SetActive(false);
            paceHoursText = Body(panel, UiType.Small, TextAlignmentOptions.Center);
            paceHoursText.richText = true;
            paceHoursText.color = Color.white;
            paceHoursText.raycastTarget = false;
            var paceHoursRt = paceHoursText.rectTransform;
            paceHoursRt.anchorMin = paceHoursRt.anchorMax = new Vector2(0.5f, 0.5f);
            paceHoursRt.pivot = new Vector2(0.5f, 0.5f);
            paceHoursRt.sizeDelta = new Vector2(720f, 40f);
            paceHoursRt.anchoredPosition = new Vector2(0f, -108f);
            paceHoursText.gameObject.SetActive(false);
            carefulButton = ChoiceButton(panel, "Careful", new Vector2(-240f, 10f), () => PickPace(RoadPace.Careful));
            carefulButton.gameObject.SetActive(false);
            steadyButton = ChoiceButton(panel, "Steady", new Vector2(0f, 10f), () => PickPace(RoadPace.Steady));
            dawnButton = ChoiceButton(panel, "Wait until dawn", new Vector2(-200f, -70f), () => session.WaitUntilDawn());
            duskButton = ChoiceButton(panel, "Wait until dusk", new Vector2(200f, -70f), () => session.WaitUntilDusk());
            confirmPaceButton = ChoiceButton(panel, "Take the road", new Vector2(0f, -165f), ConfirmPace);
            campButton = ChoiceButton(panel, "Make camp", new Vector2(0f, -20f), () => session.MakeCamp());
            continueButton = ChoiceButton(panel, "Continue", new Vector2(0f, -20f), ContinueCard);
            backPaceButton = ChoiceButton(panel, "Back", new Vector2(300f, -120f), CloseRoadChoice);
            ResizePlate(carefulButton, 164f, 60f);
            ResizePlate(steadyButton, 164f, 60f);
            ResizePlate(campButton, 164f, 60f);
            ResizePlate(dawnButton, 360f, 56f);
            ResizePlate(duskButton, 360f, 56f);
            ResizePlate(confirmPaceButton, 472f, 64f);
            ResizePlate(continueButton, 472f, 56f);
            backPaceButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -236f);
            ResizePlate(backPaceButton, 200f, 56f);
            BuildEncounterHint(panel);
            encounterChoiceA = ChoiceButton(panel, "ChoiceA", new Vector2(0f, -180f), () => PressRoadChoice(0));
            encounterChoiceB = ChoiceButton(panel, "ChoiceB", new Vector2(0f, -250f), () => PressRoadChoice(1));
            encounterChoiceC = ChoiceButton(panel, "ChoiceC", new Vector2(0f, -320f), () => PressRoadChoice(2));
            foragePaceButton = ChoiceButton(panel, "Forage", new Vector2(-240f, 10f), PressForage);
            ResizePlate(foragePaceButton, 164f, 60f);
            encounterChoiceA.gameObject.SetActive(false);
            encounterChoiceB.gameObject.SetActive(false);
            encounterChoiceC.gameObject.SetActive(false);
            foragePaceButton.gameObject.SetActive(false);
            supplyGoButton = ChoiceButton(panel, "Take the road anyway", new Vector2(0f, -200f), ConfirmDeparture);
            supplyGoButton.gameObject.SetActive(false);
            var confirmLabel = confirmPaceButton.GetComponentInChildren<TextMeshProUGUI>();
            confirmLabel.richText = true;
            confirmLabel.alignment = TextAlignmentOptions.Center;
            confirmLabel.textWrappingMode = TextWrappingModes.Normal;
            var labelRt = confirmLabel.rectTransform;
            labelRt.anchorMin = Vector2.zero;
            labelRt.anchorMax = Vector2.one;
            labelRt.offsetMin = new Vector2(16f, 4f);
            labelRt.offsetMax = new Vector2(-16f, -4f);
        }

        void CloseRoadChoice()
        {
            if (departureOpen)
            {
                departureOpen = false;
                shotDeparture = false;
                landmarkDepart = LandmarkDepart.None;
                Redraw();
                return;
            }

            choosingRoad = false;
            Redraw();
        }

        void PickPace(RoadPace pace)
        {
            if (pace == RoadPace.Careful)
                pace = RoadPace.Steady;
            draftPace = pace;
            Redraw();
        }

        Button ChoiceButton(RectTransform panel, string label, Vector2 position, UnityEngine.Events.UnityAction action)
        {
            Button button = CardButton(panel, label, position, action);
            ResizePlate(button, 472f, 56f);
            return button;
        }

        void ConfirmPace()
        {
            if (session.AwaitingPace)
            {
                SupplyForecast forecast = session.ForecastRoad(session.LegDestination, draftPace);
                if (!forecast.Sea && (forecast.Red || forecast.Amber))
                {
                    OpenDeparture(forecast, true);
                    return;
                }
            }

            session.ChooseRoadPace(draftPace);
            if (!choosingRoad)
                return;
            PlaceId dest = pendingDest;
            choosingRoad = false;
            roadLit = false;
            lookingAtMap = false;
            session.DepartTo(dest);
            HideMapForRoad();
        }

        void HideMapForRoad()
        {
            if (!WantSideScroller())
                return;
            if (groundRoot != null)
                groundRoot.SetActive(false);
            if (mapFrame != null)
                mapFrame.gameObject.SetActive(false);
        }

        void BuildOptions(RectTransform root)
        {
            optionsRoot = Child(root, "Pause");
            Stretch(optionsRoot);
            RaiseCanvas(optionsRoot.gameObject, 50);
            var backdropRt = Child(optionsRoot, "Backdrop");
            Stretch(backdropRt);
            var backdrop = ImageOn(backdropRt, UiType.Backdrop, true);
            var backdropButton = backdrop.gameObject.AddComponent<Button>();
            backdropButton.targetGraphic = backdrop;
            backdropButton.transition = Selectable.Transition.None;
            var backdropNav = backdropButton.navigation;
            backdropNav.mode = Navigation.Mode.None;
            backdropButton.navigation = backdropNav;
            backdropButton.onClick.AddListener(ClosePause);

            pauseList = Child(optionsRoot, "PauseList");
            Center(pauseList, new Vector2(600f, 520f));
            FrontUi.WoodSheet(pauseList);
            var listLayout = pauseList.gameObject.AddComponent<VerticalLayoutGroup>();
            int wood = (int)UiType.WoodEdge;
            listLayout.padding = new RectOffset(wood, wood, wood, wood);
            listLayout.spacing = 12f;
            listLayout.childAlignment = TextAnchor.MiddleCenter;
            listLayout.childControlWidth = true;
            listLayout.childControlHeight = true;
            listLayout.childForceExpandWidth = false;
            listLayout.childForceExpandHeight = false;
            FrontUi.MenuItem(pauseList, "RESUME", true, ClosePause, 440f, 64f);
            FrontUi.MenuItem(pauseList, "OPTIONS", true, OpenPauseOptions, 440f, 64f);
            FrontUi.MenuItem(pauseList, "MAIN MENU", true, MainMenu, 440f, 64f);
            FrontUi.MenuItem(pauseList, "EXIT", true, QuitGame, 440f, 64f);

            pauseOptionsFrame = Child(optionsRoot, "Options");
            Center(pauseOptionsFrame, new Vector2(680f, 800f));
            FrontUi.WoodSheet(pauseOptionsFrame);
            optionsControls = new OptionsSheet();
            optionsControls.Build(pauseOptionsFrame, ClosePauseOptions);
            pauseOptionsFrame.gameObject.SetActive(false);
            optionsRoot.gameObject.SetActive(false);
        }

        void BuildIntro(RectTransform root)
        {
            introRoot = Child(root, "Intro");
            Stretch(introRoot);
            RaiseCanvas(introRoot.gameObject, 56);
            ImageOn(introRoot, UiType.Backdrop, true);

            var panel = Child(introRoot, "Panel");
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.pivot = new Vector2(0.5f, 0.5f);
            panel.anchoredPosition = Vector2.zero;
            panel.sizeDelta = new Vector2(860f, 480f);
            FrontUi.WoodSheet(panel);
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            int wood = (int)UiType.WoodEdge;
            layout.padding = new RectOffset(wood, wood, wood, wood);
            layout.spacing = 20f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            var fitter = panel.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            const float lineW = 700f;
            IntroLine(panel, IntroCardCopy.Header, UiType.Header, FrontArt.Display(), FontStyles.Normal, lineW);
            IntroLine(panel, IntroCardCopy.Body, UiType.Body, FrontArt.Regular(), FontStyles.Normal, lineW);
            IntroLine(panel, IntroCardCopy.Tagline, UiType.Small, FrontArt.Regular(), FontStyles.Italic, lineW);
            IntroBegin(panel, lineW);
            LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
            introRoot.gameObject.SetActive(false);
        }

        TextMeshProUGUI IntroLine(RectTransform parent, string copy, float size, TMP_FontAsset face, FontStyles style, float width)
        {
            var host = Child(parent, "Line");
            var element = host.gameObject.AddComponent<LayoutElement>();
            var shadow = AddIntroText(host, copy, size, face, style, FrontUi.Shadow);
            var label = AddIntroText(host, copy, size, face, style, UiType.Cream);
            Pin(shadow.rectTransform, new Vector2(2f, -2f));
            Pin(label.rectTransform, Vector2.zero);
            float height = label.GetPreferredValues(copy, width, 0f).y;
            float line = size * 1.35f;
            float guess = Mathf.Max(line, Mathf.Ceil(Mathf.Max(copy.Length, 1) / 46f) * line);
            if (height < guess * 0.6f)
                height = guess;
            element.preferredWidth = width;
            element.preferredHeight = height + 4f;
            element.minHeight = element.preferredHeight;
            return label;
        }

        void IntroBegin(RectTransform parent, float width)
        {
            FrontUi.MenuItem(parent, IntroCardCopy.Begin, true, CloseIntro, width, 52f);
        }

        static TextMeshProUGUI AddIntroText(RectTransform parent, string copy, float size, TMP_FontAsset face, FontStyles style, Color color)
        {
            var rect = Child(parent, "Text");
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = face;
            label.fontSize = size;
            label.fontStyle = style;
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.overflowMode = TextOverflowModes.Overflow;
            label.richText = false;
            label.raycastTarget = false;
            label.text = copy;
            return label;
        }

        static void Pin(RectTransform rect, Vector2 shift)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = shift;
            rect.offsetMax = shift;
        }

        void ReadIntroKeys()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
                return;
            bool dismiss = keyboard.enterKey.wasPressedThisFrame
                || keyboard.numpadEnterKey.wasPressedThisFrame
                || keyboard.spaceKey.wasPressedThisFrame
                || keyboard.escapeKey.wasPressedThisFrame;
            if (dismiss)
                CloseIntro();
        }

        void BuildTavernEntry(RectTransform tavern)
        {
            tavernEntryRoot = Child(tavern, "Entry");
            Stretch(tavernEntryRoot);
            ImageOn(tavernEntryRoot, UiType.Backdrop, true);

            tavernEntryPanel = Child(tavernEntryRoot, "Panel");
            tavernEntryPanel.anchorMin = tavernEntryPanel.anchorMax = new Vector2(0.5f, 0.5f);
            tavernEntryPanel.pivot = new Vector2(0.5f, 0.5f);
            tavernEntryPanel.anchoredPosition = Vector2.zero;
            tavernEntryPanel.sizeDelta = new Vector2(980f, 480f);
            FrontUi.WoodSheet(tavernEntryPanel);
            var layout = tavernEntryPanel.gameObject.AddComponent<VerticalLayoutGroup>();
            int wood = (int)UiType.WoodEdge;
            layout.padding = new RectOffset(wood, wood, wood, wood);
            layout.spacing = 16f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            var fitter = tavernEntryPanel.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            const float lineW = 820f;
            EntryLine(tavernEntryPanel, out tavernEntryTitle, out tavernEntryTitleShade, out tavernEntryTitleFit, "Tavern", UiType.Header, FrontArt.Display(), lineW);
            EntryLine(tavernEntryPanel, out tavernEntryLine, out tavernEntryLineShade, out tavernEntryLineFit, " ", UiType.Body, FrontArt.Regular(), lineW);
            EntryLine(tavernEntryPanel, out tavernEntryBody, out tavernEntryBodyShade, out tavernEntryBodyFit, " ", UiType.Body, FrontArt.Regular(), lineW);
            FrontUi.MenuItem(tavernEntryPanel, "Continue", true, CloseTavernEntry, lineW, 52f);
            tavernEntryRoot.gameObject.SetActive(false);
        }

        void EntryLine(RectTransform parent, out TextMeshProUGUI label, out TextMeshProUGUI shade, out LayoutElement fit, string copy, float size, TMP_FontAsset face, float width)
        {
            var host = Child(parent, "Line");
            fit = host.gameObject.AddComponent<LayoutElement>();
            shade = AddIntroText(host, copy, size, face, FontStyles.Normal, FrontUi.Shadow);
            label = AddIntroText(host, copy, size, face, FontStyles.Normal, UiType.Cream);
            Pin(shade.rectTransform, new Vector2(2f, -2f));
            Pin(label.rectTransform, Vector2.zero);
            SetEntryLine(label, shade, fit, copy, size, width);
        }

        static void SetEntryLine(TextMeshProUGUI label, TextMeshProUGUI shade, LayoutElement fit, string copy, float size, float width)
        {
            if (copy == null)
                copy = string.Empty;
            if (label != null)
                label.text = copy;
            if (shade != null)
                shade.text = copy;
            if (fit == null || label == null)
                return;
            float height = label.GetPreferredValues(copy, width, 0f).y;
            float line = size * 1.35f;
            float guess = Mathf.Max(line, Mathf.Ceil(Mathf.Max(copy.Length, 1) / 62f) * line);
            if (height < guess * 0.6f)
                height = guess;
            fit.preferredWidth = width;
            fit.preferredHeight = height + 4f;
            fit.minHeight = fit.preferredHeight;
        }

        void PaintTavernEntry()
        {
            if (session == null)
                return;
            const float lineW = 820f;
            SetEntryLine(tavernEntryTitle, tavernEntryTitleShade, tavernEntryTitleFit, session.TavernEntryTitle, UiType.Header, lineW);
            string placeLine = GameConfig.PlaceLine(session.Dock);
            bool hasLine = !string.IsNullOrEmpty(placeLine);
            if (tavernEntryLine != null)
                tavernEntryLine.transform.parent.gameObject.SetActive(hasLine);
            if (hasLine)
                SetEntryLine(tavernEntryLine, tavernEntryLineShade, tavernEntryLineFit, placeLine, UiType.Body, lineW);
            SetEntryLine(tavernEntryBody, tavernEntryBodyShade, tavernEntryBodyFit, session.TavernEntryBody, UiType.Body, lineW);
            if (tavernEntryPanel != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(tavernEntryPanel);
        }

        bool WantTavernEntry()
        {
            return session != null
                && !session.TavernEntrySeen
                && !session.Traveling
                && !introOpen
                && !optionsOpen
                && !logbookOpen
                && !loreOpen
                && !session.EndScreenUp
                && !session.RestPending
                && page == Page.Plaza
                && plazaSpot == PlazaSpot.Tavern;
        }

        void CloseTavernEntry()
        {
            if (session != null)
                session.NoteTavernEntry();
            Redraw();
        }

        void ReadTavernEntryKeys()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
                return;
            bool dismiss = keyboard.enterKey.wasPressedThisFrame
                || keyboard.numpadEnterKey.wasPressedThisFrame
                || keyboard.spaceKey.wasPressedThisFrame
                || keyboard.escapeKey.wasPressedThisFrame;
            if (dismiss)
                CloseTavernEntry();
        }

        void CloseIntro()
        {
            if (!introOpen)
                return;
            SessionSettings.MarkIntroSeen();
            introOpen = false;
            introClosedThisFrame = true;
            Redraw();
        }

        void ReadEscape()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame)
                return;
            if (!optionsOpen && loreOpen)
            {
                loreOpen = false;
                Redraw();
                return;
            }

            if (!optionsOpen)
            {
                OpenPause();
                return;
            }

            if (optionsPage)
                ClosePauseOptions();
            else
                ClosePause();
        }

        void TogglePause()
        {
            if (optionsOpen)
                ClosePause();
            else
                OpenPause();
        }

        void OpenPause()
        {
            optionsOpen = true;
            optionsPage = false;
            Redraw();
        }

        void ClosePause()
        {
            optionsOpen = false;
            optionsPage = false;
            Redraw();
        }

        void OpenPauseOptions()
        {
            optionsOpen = true;
            optionsPage = true;
            if (optionsControls != null)
                optionsControls.Refresh();
            Redraw();
        }

        void ClosePauseOptions()
        {
            optionsPage = false;
            Redraw();
        }

        void MainMenu()
        {
            SaveOnLeave(session);
            optionsOpen = false;
            optionsPage = false;
            GameMusic.StopForTitle();
            Gate.ReturnToTitle();
        }

        void SyncTravelScene()
        {
            if (session == null)
                return;
            if (WantSideScroller())
            {
                if (travelDemo == null)
                    OpenSideScroller();
            }
            else if (travelDemo != null)
                CloseSideScroller();
            ApplyRoadChrome(travelDemo != null || WantSideScroller());
        }

        bool WantSideScroller()
        {
            if (!session.Traveling)
                return false;
            Vector2 from;
            Vector2 to;
            if (session.OnMapRoute(out from, out to))
                return false;
            if (travelChart == null)
                travelChart = TravelDemoChart.Load();
            return travelChart != null && travelChart.TrySelectLeg(session.LegOrigin, session.LegDestination);
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal bool OnTravelSceneRoad
        {
            get { return WantSideScroller(); }
        }

        internal void CopyRouteLegs(List<TravelDemoChart.Leg> into)
        {
            if (into == null)
                return;
            if (!OnTravelSceneRoad || travelChart == null)
            {
                into.Clear();
                return;
            }

            travelChart.Legs(into);
        }
#endif

        void OpenSideScroller()
        {
            Scene loaded = SceneManager.GetSceneByName(Gate.TravelRoadScene);
            if (!loaded.isLoaded)
            {
                if (!travelLoadPending)
                {
                    TravelRoad.PrepareLive();
                    travelLoadPending = true;
                    SceneManager.LoadScene(Gate.TravelRoadScene, LoadSceneMode.Additive);
                    loaded = SceneManager.GetSceneByName(Gate.TravelRoadScene);
                }

                if (!loaded.isLoaded)
                    return;
            }

            GameObject[] roots = loaded.GetRootGameObjects();
            if (roots == null || roots.Length == 0)
                return;

            TravelRoad demo = null;
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i] == null)
                    continue;
                demo = roots[i].GetComponentInChildren<TravelRoad>(true);
                if (demo != null)
                    break;
            }

            if (demo == null)
            {
                TravelRoad.CancelLive();
                travelLoadPending = false;
                return;
            }

            travelLoadPending = false;
            travelDemo = demo;
            demo.BindSession(session, travelChart);
        }

        void CloseSideScroller()
        {
            travelDemo = null;
            travelLoadPending = false;
            TravelRoad.CancelLive();
            Scene loaded = SceneManager.GetSceneByName(Gate.TravelRoadScene);
            if (loaded.IsValid() && loaded.isLoaded)
                SceneManager.UnloadSceneAsync(loaded);
        }

        void Redraw()
        {
            drawn = session.Revision;
            ClearRaised();
            HideUnfinished();
            bool gatesMap = !session.Traveling && page == Page.Plaza && plazaSpot == PlazaSpot.Gates;
            dock.gameObject.SetActive(!session.Traveling && !lookingAtMap && !session.RestPending);
            travel.gameObject.SetActive(session.Traveling || lookingAtMap || gatesMap);
            PaintLegStrip();
            FitMapFrame();
            marketPage.SetActive(page == Page.Market);
            plazaPage.SetActive(page == Page.Plaza);
            housePage.SetActive(page == Page.House);
            ShowPlazaSpot();
            houseTab.gameObject.SetActive(session.Dock == PlaceId.Kharun
                || (ShowUnfinishedFeatures && EconomyCatalog.IsCity(session.Dock)));
            tavernTab.gameObject.SetActive(true);
            stablesTab.gameObject.SetActive(EconomyCatalog.IsCity(session.Dock));
            TintPace(marketTab, page == Page.Market);
            TintPace(houseTab, page == Page.House);
            bool side = travelDemo != null || WantSideScroller();
            ApplyRoadChrome(side);
#if UNITY_EDITOR
            if (topBar != null)
                topBar.gameObject.SetActive(!TravelRoad.BarePicture);
#endif
            if (groundRoot != null)
                groundRoot.SetActive(!side);
            if (mapFrame != null)
                mapFrame.gameObject.SetActive(!side);
            paceBar.SetActive(session.Traveling && !side && !session.CampPending && !session.AwaitingPace && !session.EncounterPending);
            backButton.gameObject.SetActive(lookingAtMap && !session.Traveling);
            bool campPaceCard = session.Traveling && !WantSideScroller() && (session.CampPending || session.AwaitingPace);
            bool roadChoice = !session.EndScreenUp && (SupplyCardUp() || session.RestPending || session.EncounterPending || campPaceCard);
            cardRoot.gameObject.SetActive(roadChoice && !introOpen);
            bool gateNotice = GateNoticeUp();
            optionsRoot.gameObject.SetActive(optionsOpen && !introOpen && !hintOpen && !swiftOpen && !gateNotice);
            if (topBarCanvas != null)
                topBarCanvas.sortingOrder = optionsOpen && !introOpen ? 60 : 20;
            if (pauseList != null)
                pauseList.gameObject.SetActive(!optionsPage);
            if (pauseOptionsFrame != null)
                pauseOptionsFrame.gameObject.SetActive(optionsPage);
            logbookRoot.gameObject.SetActive(logbookOpen && !introOpen && !hintOpen && !swiftOpen && !gateNotice);
            if (loreRoot != null)
                loreRoot.gameObject.SetActive(loreOpen && !introOpen && !hintOpen && !swiftOpen && !gateNotice);
            if (introRoot != null)
                introRoot.gameObject.SetActive(introOpen);
            bool tavernEntryOpen = WantTavernEntry();
            if (tavernEntryRoot != null)
            {
                tavernEntryRoot.gameObject.SetActive(tavernEntryOpen);
                if (tavernEntryOpen)
                {
                    PaintTavernEntry();
                    tavernEntryRoot.SetAsLastSibling();
                }
            }

            ApplyMapLeaf();
            dimmer.gameObject.SetActive(false);
            RefreshMapChrome();
            ShowRoadChoice(roadChoice);

            ApplyGround(session.Dock);
            PaintStanding();
            PaintHouseRoom();
            PollRankToast();
            if (session.Traveling)
                outlookText.text = session.OutlookLine();
            else if (sarnRoadLit)
                outlookText.text = session.OutlookSarnLine();
            else if (roadLit)
                outlookText.text = session.OutlookLine(pendingDest);
            else
                outlookText.text = string.Empty;
            string campLine = NextCampLine();
            nextCampText.text = campLine;
            nextCampText.gameObject.SetActive(!string.IsNullOrEmpty(campLine));
            FitOutlook();
            PaintScoutGates();
            waterButton.GetComponentInChildren<TextMeshProUGUI>().text = FillLabel("Fill water", GoodId.Water, session.WaterLitres, session.KitWaterCapacity);
            foodButton.GetComponentInChildren<TextMeshProUGUI>().text = FillLabel("Fill food", GoodId.Rations, session.RationKg, session.KitRationCapacity);

            RebuildMarket();
            NoteSelection();
            RebuildLogbook();
            RebuildLore();
            SyncRoads();
            PlaceRoadButtons();
            if (introOpen)
            {
                LockButtons();
                if (introRoot != null)
                    EnableUnder(introRoot);
            }
            else if (hintOpen)
            {
                LockButtons();
                if (hintRoot != null)
                    EnableUnder(hintRoot);
            }
            else if (swiftOpen)
            {
                LockButtons();
                if (swiftPanel != null)
                    EnableUnder(swiftPanel);
            }
            else if (tavernEntryOpen)
            {
                LockButtons();
                if (tavernEntryRoot != null)
                    EnableUnder(tavernEntryRoot);
            }
            else if (ShowMapLeaf())
            {
                LockButtons();
                if (leafRoot != null)
                    EnableUnder(leafRoot);
            }
            else if (session.EndScreenUp)
            {
                LockButtons();
                if (endRoot != null)
                    EnableUnder(endRoot);
            }
            else if (roadChoice && !optionsOpen)
            {
                LockButtons();
                EnableRoadChoice();
            }
            else if (optionsOpen)
            {
                LockButtons();
                EnableUnder(optionsRoot);
                gearButton.interactable = true;
            }
            else
            {
                ApplyFreeButtons();
            }

            ApplyLoreInput();
            PaintTrade(buyButton);
            PaintTrade(sellButton);
            UpdateLive();
            ApplyHintChrome();
            ApplySwiftChrome();
            ApplyInspectionChrome();
            SyncSpeaker();
            SyncHouseStanding();
        }

        void HideUnfinished()
        {
            if (!ShowUnfinishedFeatures && page == Page.House && session.Dock != PlaceId.Kharun)
                page = Page.Market;
            if (plazaSpot == PlazaSpot.Stables && (session == null || !EconomyCatalog.IsCity(session.Dock)))
                plazaSpot = PlazaSpot.Gates;
        }

        void PaintTrade(Button button)
        {
            ButtonSkin.Refresh(button);
        }

        void ShowRoadChoice(bool open)
        {
            HideActionChoices();
            if (scoutPaceText != null)
                scoutPaceText.gameObject.SetActive(false);
            bool death = session.DeathPending;
            bool critical = session.CriticalPending && !(session.EncounterPending && !session.EncounterResolved);
            if (death || critical || (departureOpen && !death && !critical))
            {
                ShowSupplyCard(death, critical);
                return;
            }

            if (session.RestPending)
            {
                ShowRestCard();
                return;
            }

            if (supplyGoButton != null)
                supplyGoButton.gameObject.SetActive(false);
            bool encounter = session.EncounterPending;
            bool camp = session.CampPending && !encounter;
            bool pace = open && !camp && !encounter;
            bool resume = pace && session.AwaitingPace;
            bool choices = encounter && session.EncounterWritten && !session.EncounterResolved && session.EncounterChoiceCount >= 2;
            if (encounter)
            {
                cardTitle.text = session.EncounterTitle;
                cardBody.text = session.EncounterBody;
            }
            else
            {
                cardTitle.text = camp ? "Make camp" : "The road";
                cardBody.text = camp ? "Camp here." : "Choose a pace.";
            }

            cardTitle.font = FrontArt.Display();
            cardBody.font = FrontArt.Regular();
            steadyButton.gameObject.SetActive(pace);
            carefulButton.gameObject.SetActive(false);
            dawnButton.gameObject.SetActive(resume);
            duskButton.gameObject.SetActive(resume);
            confirmPaceButton.gameObject.SetActive(pace);
            backPaceButton.gameObject.SetActive(choosingRoad && !session.AwaitingPace && !encounter);
            campButton.gameObject.SetActive(camp);
            if (foragePaceButton != null)
                foragePaceButton.gameObject.SetActive(resume);
            continueButton.gameObject.SetActive(encounter && !choices);
            bool third = choices && session.EncounterChoiceCount >= 3;
            if (encounterChoiceA != null)
                encounterChoiceA.gameObject.SetActive(choices);
            if (encounterChoiceB != null)
                encounterChoiceB.gameObject.SetActive(choices);
            if (encounterChoiceC != null)
                encounterChoiceC.gameObject.SetActive(third);
            if (choices)
            {
                SetChoiceLabel(encounterChoiceA, session.EncounterChoiceLabel(0), session.EncounterChoiceHint(0));
                SetChoiceLabel(encounterChoiceB, session.EncounterChoiceLabel(1), session.EncounterChoiceHint(1));
                if (third)
                    SetChoiceLabel(encounterChoiceC, session.EncounterChoiceLabel(2), session.EncounterChoiceHint(2));
                PaintEncounterChoice(encounterChoiceA, 0);
                PaintEncounterChoice(encounterChoiceB, 1);
                if (third)
                    PaintEncounterChoice(encounterChoiceC, 2);
            }

            FitEncounterCard(encounter, choices);
            ShowDeparture(pace);
            if (!pace)
                return;
            if (draftPace == RoadPace.Careful)
                draftPace = RoadPace.Steady;
            TintPace(steadyButton, draftPace == RoadPace.Steady);
            TintPace(carefulButton, false);
        }

        void FitEncounterCard(bool encounter, bool choices)
        {
            if (cardPanel == null || cardBody == null || continueButton == null)
                return;
            var bodyRt = cardBody.rectTransform;
            var continueRt = continueButton.GetComponent<RectTransform>();
            bool written = encounter && (session.EncounterWritten || session.RestPending);
            if (!written)
            {
                cardPanel.sizeDelta = new Vector2(860f, 520f);
                bodyRt.sizeDelta = new Vector2(-96f, 72f);
                bodyRt.anchoredPosition = new Vector2(0f, -112f);
                continueRt.anchorMin = continueRt.anchorMax = new Vector2(0.5f, 0.5f);
                continueRt.pivot = new Vector2(0.5f, 0.5f);
                continueRt.sizeDelta = new Vector2(280f, 56f);
                continueRt.anchoredPosition = new Vector2(0f, -20f);
                return;
            }

            const float width = 764f;
            string copy = cardBody.text ?? "";
            float textH = cardBody.GetPreferredValues(copy, width, 0f).y;
            float line = UiType.Body * 1.25f;
            float guess = Mathf.Max(line, Mathf.Ceil(Mathf.Max(copy.Length, 1) / 42f) * line);
            if (textH < guess * 0.6f)
                textH = guess;
            textH = Mathf.Max(96f, textH + 8f);
            bodyRt.sizeDelta = new Vector2(-96f, textH);
            bodyRt.anchoredPosition = new Vector2(0f, -112f);
            bool third = encounterChoiceC != null && encounterChoiceC.gameObject.activeSelf;
            int rows = third ? 3 : 2;
            bool hinted = false;
            if (choices && session != null)
            {
                int count = session.EncounterChoiceCount;
                for (int i = 0; i < count; i++)
                {
                    if (!string.IsNullOrEmpty(session.EncounterChoiceHint(i)))
                        hinted = true;
                }
            }

            float rowH = hinted ? 76f : 64f;
            float step = hinted ? 88f : 76f;
            float buttonBlock = choices ? rowH + step * (rows - 1) : 64f;
            float panelH = 112f + textH + 28f + buttonBlock + 56f;
            if (panelH < 520f)
                panelH = 520f;
            cardPanel.sizeDelta = new Vector2(860f, panelH);
            float top = -112f - textH - 24f;
            PlaceEncounterChoice(encounterChoiceA, top, rowH);
            PlaceEncounterChoice(encounterChoiceB, top - step, rowH);
            if (third)
                PlaceEncounterChoice(encounterChoiceC, top - step * 2f, rowH);
            continueRt.anchorMin = continueRt.anchorMax = new Vector2(0.5f, 1f);
            continueRt.pivot = new Vector2(0.5f, 1f);
            continueRt.sizeDelta = new Vector2(320f, 56f);
            continueRt.anchoredPosition = new Vector2(0f, top);
        }

        static void PlaceEncounterChoice(Button button, float top, float height)
        {
            if (button == null)
                return;
            var rect = button.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(640f, height);
            rect.anchoredPosition = new Vector2(0f, top);
        }

        void HideActionChoices()
        {
            if (foragePaceButton != null)
                foragePaceButton.gameObject.SetActive(false);
        }

        static void SetChoiceLabel(Button button, string label, string hint = null)
        {
            var text = button.GetComponentInChildren<TextMeshProUGUI>();
            if (text == null)
                return;
            text.font = FrontArt.Regular();
            text.fontSize = UiType.Body;
            text.overflowMode = TextOverflowModes.Overflow;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            if (string.IsNullOrEmpty(hint))
            {
                text.richText = false;
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.text = label;
                return;
            }

            text.richText = true;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.text = label + "\n<size=70%>" + hint + "</size>";
        }

        void PaintEncounterChoice(Button button, int index)
        {
            if (button == null || session == null)
                return;
            bool on = session.CanChooseEncounter(index);
            button.interactable = on;
            var text = button.GetComponentInChildren<TextMeshProUGUI>();
            if (text != null)
                text.color = on ? ButtonSkin.LabelNormal : ButtonSkin.LabelDisabled;
        }

        void ShowDeparture(bool pace)
        {
            var label = confirmPaceButton.GetComponentInChildren<TextMeshProUGUI>();
            label.richText = true;
            label.color = Color.white;
            label.text = "<color=" + InkHex + ">Take the road</color>";
            if (paceHoursText != null)
                paceHoursText.gameObject.SetActive(false);
            if (!pace)
                return;

            PlaceId dest = session.AwaitingPace ? session.LegDestination : pendingDest;
            float dayHours;
            float nightHours;
            session.SplitUntilStop(dest, draftPace, out dayHours, out nightHours);
            if (dayHours + nightHours <= 0.001f)
            {
                label.text = "<color=" + InkHex + ">Take the road</color>";
                return;
            }

            label.text = "<color=" + InkHex + ">Take the road</color>";
            if (paceHoursText == null)
                return;
            paceHoursText.gameObject.SetActive(true);
            paceHoursText.text = "<color=" + DayHex + ">"
                + Amount(dayHours) + " h day</color>  <color=" + NightHex + ">"
                + Amount(nightHours) + " h night</color>";
        }

        void EnableRoadChoice()
        {
            if (session.DeathPending || (session.CriticalPending && !(session.EncounterPending && !session.EncounterResolved)))
            {
                continueButton.interactable = true;
                return;
            }

            if (departureOpen)
            {
                if (supplyGoButton != null)
                    supplyGoButton.interactable = true;
                backPaceButton.interactable = true;
                return;
            }

            if (session.RestPending)
            {
                encounterChoiceA.interactable = session.MapJourneyUnlocked;
                encounterChoiceB.interactable = true;
                return;
            }

            if (session.EncounterPending)
            {
                bool choices = session.EncounterWritten && !session.EncounterResolved && session.EncounterChoiceCount >= 2;
                if (choices)
                {
                    PaintEncounterChoice(encounterChoiceA, 0);
                    PaintEncounterChoice(encounterChoiceB, 1);
                    if (encounterChoiceC != null && session.EncounterChoiceCount >= 3)
                        PaintEncounterChoice(encounterChoiceC, 2);
                    else if (encounterChoiceC != null)
                        encounterChoiceC.interactable = false;
                }
                else
                    continueButton.interactable = true;
                return;
            }

            if (session.CampPending)
            {
                campButton.interactable = true;
                return;
            }

            steadyButton.interactable = true;
            carefulButton.interactable = true;
            confirmPaceButton.interactable = true;
            backPaceButton.interactable = choosingRoad;
            if (session.AwaitingPace)
            {
                dawnButton.interactable = session.CanWaitUntilDawn();
                duskButton.interactable = session.CanWaitUntilDusk();
                if (foragePaceButton != null && foragePaceButton.gameObject.activeSelf)
                    foragePaceButton.interactable = session.CanForage();
            }
        }

        void RebuildMarket()
        {
            if (wagonPick >= session.CargoCount)
                wagonPick = -1;
            if (shopSelected && EconomyCatalog.IsContraband(session.Dock, pickedGood))
                shopSelected = false;
            // Preferred heights are fixed up front, so the first visible frame is the final layout.
            ClearChildren(shopLeft);
            ClearChildren(shopRight);
            ClearChildren(wagonHost);
            HideHover();
            buttons.RemoveAll(button => button == null);

            if (page != Page.Market || logbookOpen || loreOpen || optionsOpen || choosingRoad
                || session.CampPending || session.AwaitingPace || session.EncounterPending)
                sortMenuOpen = false;

            List<GoodId> goods = OrderShop();
            LedgerHeader(shopLeft);
            LedgerHeader(shopRight);
            int rows = LedgerRows;
            for (int i = 0; i < goods.Count; i++)
            {
                RectTransform host = i < rows ? shopLeft : shopRight;
                LedgerGood(host, goods[i]);
            }

            int groups = 0;
            var seen = new bool[WorldIds.GoodCount];
            for (int i = 0; i < session.CargoCount; i++)
            {
                GoodId good = session.CargoGoodAt(i);
                int id = (int)good;
                if (id < 0 || id >= seen.Length || seen[id])
                    continue;
                seen[id] = true;
                ManifestRow(good, i);
                groups++;
            }

            var hostFit = wagonHost != null ? wagonHost.GetComponent<LayoutElement>() : null;
            if (hostFit != null)
            {
                hostFit.preferredHeight = groups * 24f;
                hostFit.minHeight = hostFit.preferredHeight;
            }

            PaintTradeStrip();
#if UNITY_EDITOR
            ApplyRemakeRowTip();
#endif
            sortMenu.gameObject.SetActive(sortMenuOpen);
            for (int i = 0; i < sortChoices.Count; i++)
            {
                bool chosen = sortChoiceKinds[i] == shopSort;
                TintPace(sortChoices[i], chosen);
                MarkSortRow(sortChoices[i], chosen);
            }
        }

        List<GoodId> OrderShop()
        {
            var goods = new List<GoodId>();
            for (int i = 0; i < WorldIds.GoodCount; i++)
            {
                GoodId good = (GoodId)i;
                if (good != GoodId.Rations && !EconomyCatalog.IsContraband(session.Dock, good))
                    goods.Add(good);
            }

            if (shopSort != ShopSort.Catalog)
                goods.Sort(CompareShop);
            return goods;
        }

        int CompareShop(GoodId a, GoodId b)
        {
            int order = 0;
            if (shopSort == ShopSort.Name)
                order = string.Compare(CaravanSession.GoodName(a), CaravanSession.GoodName(b), System.StringComparison.OrdinalIgnoreCase);
            else if (shopSort == ShopSort.PriceHigh)
                order = session.BuyCost(session.Dock, b).CompareTo(session.BuyCost(session.Dock, a));
            else if (shopSort == ShopSort.PriceLow)
                order = session.BuyCost(session.Dock, a).CompareTo(session.BuyCost(session.Dock, b));
            else if (shopSort == ShopSort.Demand)
                order = DemandRank(a).CompareTo(DemandRank(b));
            if (order != 0)
                return order;
            return ((int)a).CompareTo((int)b);
        }

        int DemandRank(GoodId good)
        {
            switch (EconomyCatalog.DemandOf(session.Dock, good, session.StockOf(session.Dock, good)))
            {
                case DemandBand.High:
                    return 0;
                case DemandBand.Mid:
                    return 1;
                case DemandBand.Low:
                    return 2;
                default:
                    return 3;
            }
        }

        void ToggleSortMenu()
        {
            sortMenuOpen = !sortMenuOpen;
            drawn = -1;
        }

        void ChooseSort(ShopSort sort)
        {
            shopSort = sort;
            sortMenuOpen = false;
            drawn = -1;
        }

        void SelectShop(GoodId good)
        {
            shopSelected = true;
            pickedGood = good;
            wagonPick = -1;
            sortMenuOpen = false;
            drawn = -1;
        }

        void SelectWagon(int index)
        {
            if (index < 0 || index >= session.CargoCount)
                return;
            shopSelected = false;
            wagonPick = index;
            pickedGood = session.CargoGoodAt(index);
            sortMenuOpen = false;
            drawn = -1;
        }

        void PressBuy()
        {
            if (!SelectionLive())
                return;
            GoodId good = SelectedGood();
            int taken;
            session.QuoteBuyRun(good, tradeQty, out taken);
            if (taken < 1)
                return;
            int coinBefore = session.Coin;
            bool moved = false;
            for (int i = 0; i < taken; i++)
            {
                if (!session.TryBuy(good))
                    break;
                moved = true;
            }

            if (moved)
            {
                MarketSounds.PlayBuy(good);
                ShowBuyJuice(coinBefore - session.Coin);
            }
        }

        void PressSell()
        {
            if (!SelectionLive())
                return;
            GoodId good = SelectedGood();
            int taken;
            session.QuoteSellRun(good, tradeQty, out taken);
            SellUnits(good, taken);
        }

        void PressSellAll()
        {
            if (!SelectionLive())
                return;
            SellUnits(SelectedGood(), session.CargoOf(SelectedGood()));
        }

        void PressMaxBuy()
        {
            if (!SelectionLive())
                return;
            int taken;
            session.QuoteBuyRun(SelectedGood(), 9999, out taken);
            if (taken < 1)
                return;
            tradeQty = taken;
            drawn = -1;
        }

        void NudgeQty(int delta)
        {
            if (!SelectionLive())
                return;
            GoodId good = SelectedGood();
            int cap = QtyCap(good);
            int next = tradeQty + delta;
            if (next < 1)
                next = 1;
            if (next > cap)
                next = cap;
            if (next == tradeQty)
                return;
            tradeQty = next;
            drawn = -1;
        }

        void SellUnits(GoodId good, int count)
        {
            if (count < 1)
                return;
            int coinBefore = session.Coin;
            int profit = 0;
            bool known = true;
            bool moved = false;
            for (int i = 0; i < count; i++)
            {
                if (!session.TrySell(good))
                    break;
                moved = true;
                NoteSaleProfit(ref profit, ref known);
            }

            if (!moved)
                return;
            int gained = session.Coin - coinBefore;
            MarketSounds.PlaySale(gained);
            ShowSaleJuice(gained);
            if (known)
                ShowProfitLine(profit);
            pickedGood = good;
            if (session.CargoOf(good) <= 0 || wagonPick < 0)
            {
                shopSelected = true;
                wagonPick = -1;
                return;
            }

            for (int i = 0; i < session.CargoCount; i++)
            {
                if (session.CargoGoodAt(i) != good)
                    continue;
                wagonPick = i;
                shopSelected = false;
                return;
            }

            shopSelected = true;
            wagonPick = -1;
        }

        bool SelectionLive()
        {
            if (wagonPick >= 0)
                return wagonPick < session.CargoCount;
            return shopSelected;
        }

        GoodId SelectedGood()
        {
            if (wagonPick >= 0 && wagonPick < session.CargoCount)
                return session.CargoGoodAt(wagonPick);
            return pickedGood;
        }

        void NoteSelection()
        {
            if (!MarketInFront())
                return;
            if (wagonPick >= 0 && wagonPick < session.CargoCount)
            {
                session.NoteShownSale(wagonPick);
                return;
            }

            if (shopSelected)
                session.NoteShownBuy(pickedGood);
        }

        RectTransform LedgerColumn(RectTransform parent, string name)
        {
            var column = Child(parent, name);
            var fit = column.gameObject.AddComponent<LayoutElement>();
            fit.flexibleWidth = 1f;
            fit.flexibleHeight = 1f;
            fit.minWidth = 0f;
            var layout = column.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 0f;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return column;
        }

        void RoleLegend(RectTransform parent)
        {
            var row = Child(parent, "Legend");
            var fit = row.gameObject.AddComponent<LayoutElement>();
            fit.flexibleWidth = 1f;
            fit.minWidth = 0f;
            fit.preferredWidth = 0f;
            RowLayout(row, 14f);
            LegendItem(row, LocalRoleKind.MadeHere, "Made here");
            LegendItem(row, LocalRoleKind.NeededHere, "Needed here");
            LegendItem(row, LocalRoleKind.Contraband, "Contraband");
        }

        void LegendItem(RectTransform parent, LocalRoleKind role, string label)
        {
            var item = Child(parent, label);
            RowLayout(item, 4f);
            RoleMark(item, role);
            TextMeshProUGUI text = Body(item, UiType.Small, TextAlignmentOptions.MidlineLeft);
            text.text = label;
            text.color = Ink;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
        }

        void LedgerHeader(RectTransform host)
        {
            var row = Child(host, "Head");
            PinHeight(row, 22f, 0f);
            RowLayout(row, 4f);
            RoleMark(row, LocalRoleKind.None);
            LedgerIcon(row, null);
            LedgerName(row, "Good", Quiet);
            LedgerLine(row, "Stock", 78f, TextAlignmentOptions.MidlineRight, Quiet);
            LedgerLine(row, "Buy", 72f, TextAlignmentOptions.MidlineRight, Quiet);
            LedgerLine(row, "Demand", 112f, TextAlignmentOptions.MidlineRight, Quiet);
        }

        void LedgerGood(RectTransform host, GoodId good)
        {
            var row = Child(host, good.ToString());
            var fit = row.gameObject.AddComponent<LayoutElement>();
            fit.flexibleHeight = 1f;
            fit.minHeight = 22f;
            fit.preferredHeight = 22f;
            fit.flexibleWidth = 1f;
            var hit = row.gameObject.AddComponent<Image>();
            hit.sprite = quad;
            hit.color = new Color(1f, 1f, 1f, 0.001f);
            hit.raycastTarget = true;
            var button = row.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;
            Navigation nav = button.navigation;
            nav.mode = Navigation.Mode.None;
            button.navigation = nav;
            GoodId captured = good;
            button.onClick.AddListener(() => SelectShop(captured));
            buttons.Add(button);
            RowLayout(row, 4f);

            LocalRoleKind role = EconomyCatalog.LocalRole(session.Dock, good);
            RoleMark(row, role);
            LedgerIcon(row, good);
            LedgerName(row, CaravanSession.GoodName(good), Ink);
            int stock = session.StockOf(session.Dock, good);
            LedgerLine(row, stock.ToString(), 78f, TextAlignmentOptions.MidlineRight, Ink);
            LedgerLine(row, session.BuyCost(session.Dock, good).ToString(), 72f, TextAlignmentOptions.MidlineRight, RoleInk(role));
            DemandBand band = EconomyCatalog.DemandOf(session.Dock, good, stock);
            LedgerLine(row, DemandWord(band), 112f, TextAlignmentOptions.MidlineRight, DemandInk(band));
            var tip = row.gameObject.AddComponent<HoverTooltip>();
            tip.SetText(EconomyCatalog.GoodsTip(session.Dock, good));
            if (shopSelected && pickedGood == good)
                SelectEdges(row);
        }

        void ManifestHeader(RectTransform parent)
        {
            var row = Child(parent, "Head");
            PinHeight(row, 22f, 0f);
            RowLayout(row, 4f);
            LedgerIcon(row, null);
            LedgerName(row, "Good", Quiet);
            LedgerLine(row, "Qty", 44f, TextAlignmentOptions.MidlineRight, Quiet);
            LedgerLine(row, "Wt", 44f, TextAlignmentOptions.MidlineRight, Quiet);
            LedgerLine(row, "Sell", 56f, TextAlignmentOptions.MidlineRight, Quiet);
            var bar = Child(row, "Condition");
            var fit = bar.gameObject.AddComponent<LayoutElement>();
            float slot = ConditionSlotWidth();
            fit.preferredWidth = slot;
            fit.minWidth = slot;
            fit.flexibleWidth = 0f;
        }

        void ManifestRow(GoodId good, int firstIndex)
        {
            var row = Child(wagonHost, "Slot" + firstIndex);
            PinHeight(row, 24f, 0f);
            var hit = row.gameObject.AddComponent<Image>();
            hit.sprite = quad;
            hit.color = new Color(1f, 1f, 1f, 0.001f);
            hit.raycastTarget = true;
            var button = row.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;
            Navigation nav = button.navigation;
            nav.mode = Navigation.Mode.None;
            button.navigation = nav;
            int captured = firstIndex;
            button.onClick.AddListener(() => SelectWagon(captured));
            buttons.Add(button);
            RowLayout(row, 4f);

            LedgerIcon(row, good);
            LedgerName(row, CaravanSession.GoodName(good), Ink);
            int qty = session.CargoOf(good);
            LedgerLine(row, qty.ToString(), 44f, TextAlignmentOptions.MidlineRight, Ink);
            LedgerLine(row, (qty * EconomyCatalog.Weight(good)).ToString(), 44f, TextAlignmentOptions.MidlineRight, Ink);
            int worst = WorstHeld(good);
            bool buys = EconomyCatalog.Buys(session.Dock, good);
            string sell = buys && worst >= 0 ? session.SellValueAt(worst).ToString() : "\u2014";
            LedgerLine(row, sell, 56f, TextAlignmentOptions.MidlineRight, Ink);
            float integrity = worst >= 0 ? session.CargoIntegrityAt(worst) : 1f;
            ConditionBar(row, good, integrity);
            var tip = row.gameObject.AddComponent<HoverTooltip>();
            tip.SetText(EconomyCatalog.GoodsTip(session.Dock, good));
            if (wagonPick >= 0 && session.CargoGoodAt(wagonPick) == good)
                SelectEdges(row);
        }

        void BuildCargoTotals(RectTransform parent)
        {
            packsFreeText = Body(parent, UiType.Small, TextAlignmentOptions.Center);
            packsFreeText.color = Quiet;
            packsFreeText.textWrappingMode = TextWrappingModes.NoWrap;
            packsFreeText.overflowMode = TextOverflowModes.Overflow;
            PinHeight(packsFreeText.rectTransform, 22f, 0f);
            weightLine = PipLine(parent, "Weight", out weightPipHost, out weightValue);
            PipLine(parent, "Packs", out packPipHost, out packsValue);
            var coinRow = Child(parent, "Coin");
            PinHeight(coinRow, 24f, 0f);
            RowLayout(coinRow, 8f);
            TextMeshProUGUI caption = Body(coinRow, UiType.Small, TextAlignmentOptions.MidlineLeft);
            caption.text = "Coin";
            caption.color = Quiet;
            caption.textWrappingMode = TextWrappingModes.NoWrap;
            var captionFit = caption.gameObject.AddComponent<LayoutElement>();
            captionFit.preferredWidth = 84f;
            captionFit.flexibleWidth = 0f;
            coinStrip = Body(coinRow, UiType.Small, TextAlignmentOptions.MidlineRight);
            coinStrip.color = Ink;
            coinStrip.textWrappingMode = TextWrappingModes.NoWrap;
            var coinFit = coinStrip.gameObject.AddComponent<LayoutElement>();
            coinFit.flexibleWidth = 1f;
            coinFit.minWidth = 0f;
        }

        // 20 pips of 16 with a 2 px gap need about 358 px. Spacing 4 leaves that inside the 560 column.
        const float CargoPip = 16f;
        const float CargoPipGap = 2f;
        const int WeightPipsPerRow = 20;
        const float CargoLineHeight = 28f;
        const float CargoWeightTwoRowHeight = 36f;

        RectTransform PipLine(RectTransform parent, string label, out RectTransform host, out TextMeshProUGUI value)
        {
            var row = Child(parent, label);
            PinHeight(row, CargoLineHeight, 0f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 4f;
            layout.padding = new RectOffset(0, 0, 0, 0);
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;
            TextMeshProUGUI caption = Body(row, UiType.Small, TextAlignmentOptions.MidlineLeft);
            caption.text = label;
            caption.color = Quiet;
            caption.textWrappingMode = TextWrappingModes.NoWrap;
            var captionFit = caption.gameObject.AddComponent<LayoutElement>();
            captionFit.preferredWidth = 84f;
            captionFit.minWidth = 84f;
            captionFit.flexibleWidth = 0f;
            host = Child(row, "Pips");
            var hostFit = host.gameObject.AddComponent<LayoutElement>();
            hostFit.flexibleWidth = 1f;
            hostFit.minWidth = 40f;
            var column = host.gameObject.AddComponent<VerticalLayoutGroup>();
            column.spacing = CargoPipGap;
            column.childAlignment = TextAnchor.MiddleLeft;
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = false;
            column.childForceExpandHeight = false;
            value = Body(row, UiType.Small, TextAlignmentOptions.MidlineRight);
            value.color = Ink;
            value.textWrappingMode = TextWrappingModes.NoWrap;
            var valueFit = value.gameObject.AddComponent<LayoutElement>();
            valueFit.preferredWidth = 96f;
            valueFit.minWidth = 96f;
            valueFit.flexibleWidth = 0f;
            return row;
        }

        void SyncCargoPips()
        {
            if (session == null)
                return;
            EnsureCargoPipSprites();
            SyncPipRow(packPipHost, ref packPips, ref packPipsBuilt, session.CargoSpaceCap, int.MaxValue, null, CargoPipSprite(packPipFull, actionPipFull));
            SyncPipRow(weightPipHost, ref weightPips, ref weightPipsBuilt, session.CargoWeightCap, WeightPipsPerRow, weightLine, CargoPipSprite(weightPipFull, actionPipFull));
        }

        void EnsureCargoPipSprites()
        {
            if (cargoPipsLoaded)
                return;
            cargoPipsLoaded = true;
            weightPipFull = Resources.Load<Sprite>("Ui/ui_pip_weight");
            weightPipEmpty = Resources.Load<Sprite>("Ui/ui_pip_weight_empty");
            packPipFull = Resources.Load<Sprite>("Ui/ui_pip_pack");
            packPipEmpty = Resources.Load<Sprite>("Ui/ui_pip_pack_empty");
        }

        static Sprite CargoPipSprite(Sprite custom, Sprite fallback)
        {
            return custom != null ? custom : fallback;
        }

        void SyncPipRow(RectTransform host, ref Image[] pips, ref int built, int cap, int perRow, RectTransform line, Sprite full)
        {
            if (host == null)
                return;
            if (cap < 0)
                cap = 0;
            if (built == cap && pips != null)
                return;
            if (line != null)
                PinHeight(line, cap > perRow ? CargoWeightTwoRowHeight : CargoLineHeight, 0f);
            built = cap;
            pips = FillCargoPips(host, cap, perRow, full);
        }

        Image[] FillCargoPips(RectTransform host, int count, int perRow, Sprite full)
        {
            ClearChildren(host);
            if (count < 1)
                return System.Array.Empty<Image>();
            int across = perRow > 0 && perRow < count ? perRow : count;
            int rows = (count + across - 1) / across;
            var images = new Image[count];
            int index = 0;
            for (int r = 0; r < rows; r++)
            {
                int n = across;
                if (index + n > count)
                    n = count - index;
                var row = Child(host, "Row");
                var rowLayout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                rowLayout.spacing = CargoPipGap;
                rowLayout.childAlignment = TextAnchor.MiddleLeft;
                rowLayout.childControlWidth = true;
                rowLayout.childControlHeight = true;
                rowLayout.childForceExpandWidth = false;
                rowLayout.childForceExpandHeight = false;
                var rowFit = row.gameObject.AddComponent<LayoutElement>();
                rowFit.preferredHeight = CargoPip;
                rowFit.minHeight = CargoPip;
                rowFit.flexibleHeight = 0f;
                for (int i = 0; i < n; i++)
                    images[index++] = MakeCargoPip(row, full);
            }

            return images;
        }

        Image MakeCargoPip(RectTransform row, Sprite sprite)
        {
            var pip = Child(row, "Pip");
            var image = pip.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            var fit = pip.gameObject.AddComponent<LayoutElement>();
            fit.preferredWidth = CargoPip;
            fit.preferredHeight = CargoPip;
            fit.minWidth = CargoPip;
            fit.minHeight = CargoPip;
            fit.flexibleWidth = 0f;
            fit.flexibleHeight = 0f;
            return image;
        }

        void PaintCargoPips(Image[] pips, int used, Sprite full, Sprite empty)
        {
            if (pips == null)
                return;
            EnsureCargoPipSprites();
            Sprite filledSprite = CargoPipSprite(full, actionPipFull);
            Sprite emptySprite = CargoPipSprite(empty, actionPipSpent);
            for (int i = 0; i < pips.Length; i++)
            {
                Image pip = pips[i];
                if (pip == null)
                    continue;
                bool filled = i < used;
                bool ownArt = filled ? full != null : empty != null;
                pip.sprite = filled || emptySprite == null ? filledSprite : emptySprite;
                if (ownArt || actionPipArt)
                    pip.color = Color.white;
                else
                    pip.color = filled ? FrontUi.Gold : new Color(0.62f, 0.54f, 0.40f, 0.38f);
            }
        }

        void BuildTradeStrip(RectTransform parent)
        {
            var strip = Child(parent, "Trade");
            tradeStripFit = strip.gameObject.AddComponent<LayoutElement>();
            tradeStripFit.preferredHeight = 140f;
            tradeStripFit.minHeight = 140f;
            tradeStripFit.flexibleHeight = 0f;
            var column = strip.gameObject.AddComponent<VerticalLayoutGroup>();
            column.spacing = 4f;
            column.childAlignment = TextAnchor.UpperLeft;
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;

            var head = Child(strip, "Head");
            PinHeight(head, 32f, 0f);
            RowLayout(head, 8f);
            var iconBox = Child(head, "Icon");
            var iconFit = iconBox.gameObject.AddComponent<LayoutElement>();
            iconFit.preferredWidth = 28f;
            iconFit.minWidth = 28f;
            iconFit.preferredHeight = 28f;
            iconFit.flexibleWidth = 0f;
            tradeIcon = iconBox.gameObject.AddComponent<RawImage>();
            tradeIcon.color = Color.clear;
            tradeIcon.raycastTarget = false;
            var nameBox = Child(head, "Name");
            var nameFit = nameBox.gameObject.AddComponent<LayoutElement>();
            nameFit.flexibleWidth = 1f;
            nameFit.minWidth = 0f;
            nameFit.preferredWidth = 0f;
            nameBox.gameObject.AddComponent<RectMask2D>();
            var nameHit = nameBox.gameObject.AddComponent<Image>();
            nameHit.sprite = quad;
            nameHit.color = new Color(1f, 1f, 1f, 0.001f);
            nameHit.raycastTarget = true;
            detailName = Body(nameBox, UiType.Small, TextAlignmentOptions.MidlineLeft);
            Stretch(detailName.rectTransform);
            detailName.color = FrontUi.Gold;
            detailName.textWrappingMode = TextWrappingModes.NoWrap;
            detailName.overflowMode = TextOverflowModes.Overflow;
            detailTip = nameBox.gameObject.AddComponent<HoverTooltip>();

            var prices = Child(strip, "Prices");
            PinHeight(prices, 24f, 0f);
            RowLayout(prices, 8f);
            tradeBuyText = Body(prices, UiType.Small, TextAlignmentOptions.MidlineLeft);
            tradeBuyText.color = Ink;
            tradeBuyText.textWrappingMode = TextWrappingModes.NoWrap;
            tradeBuyText.overflowMode = TextOverflowModes.Overflow;
            var buyFit = tradeBuyText.gameObject.AddComponent<LayoutElement>();
            buyFit.flexibleWidth = 0f;
            tradeSellText = Body(prices, UiType.Small, TextAlignmentOptions.MidlineRight);
            tradeSellText.color = Ink;
            tradeSellText.textWrappingMode = TextWrappingModes.NoWrap;
            tradeSellText.overflowMode = TextOverflowModes.Overflow;
            var sellFit = tradeSellText.gameObject.AddComponent<LayoutElement>();
            sellFit.flexibleWidth = 1f;

            var step = Child(strip, "Step");
            PinHeight(step, 36f, 0f);
            RowLayout(step, 6f);
            qtyMinus = TradePlate(step, "\u2212", () => NudgeQty(-1), 44f);
            var qtyBox = Child(step, "Qty");
            var qtyFit = qtyBox.gameObject.AddComponent<LayoutElement>();
            qtyFit.preferredWidth = 52f;
            qtyFit.minWidth = 52f;
            qtyFit.preferredHeight = 36f;
            qtyFit.flexibleWidth = 0f;
            var qtyFace = qtyBox.gameObject.AddComponent<Image>();
            qtyFace.sprite = quad;
            qtyFace.color = Field;
            qtyFace.raycastTarget = false;
            tradeQtyText = Body(qtyBox, UiType.Small, TextAlignmentOptions.Center);
            Stretch(tradeQtyText.rectTransform);
            tradeQtyText.textWrappingMode = TextWrappingModes.NoWrap;
            qtyPlus = TradePlate(step, "+", () => NudgeQty(1), 44f);
            maxBuyButton = TradePlate(step, "Max buy", PressMaxBuy, 168f);
            sellAllButton = TradePlate(step, "Sell all", PressSellAll, 128f);

            var actions = Child(strip, "Actions");
            PinHeight(actions, 36f, 0f);
            RowLayout(actions, 6f);
            buyButton = TradePlate(actions, "Buy", PressBuy, 0f);
            sellButton = TradePlate(actions, "Sell", PressSell, 0f);
            haggleButton = TradePlate(actions, "Haggle", PressHaggle, 128f);
            haggleTip = haggleButton.gameObject.AddComponent<HoverTooltip>();
            haggleTip.SetText("Haggle for 1 action point. Your next trade here loses less to the spread: 10% instead of 15% each way, or 5% if a haggler travels with you. It only lasts for one trade.");

            lastTradeLine = Body(strip, UiType.Small, TextAlignmentOptions.MidlineLeft);
            lastTradeLine.color = Ink;
            lastTradeLine.textWrappingMode = TextWrappingModes.NoWrap;
            lastTradeLine.overflowMode = TextOverflowModes.Overflow;
            PinHeight(lastTradeLine.rectTransform, 22f, 0f);
            lastTradeLine.gameObject.SetActive(false);

            haggleNote = Body(strip, UiType.Small, TextAlignmentOptions.Center);
            haggleNote.color = Ink;
            haggleNote.textWrappingMode = TextWrappingModes.Normal;
            haggleNote.overflowMode = TextOverflowModes.Overflow;
            PinHeight(haggleNote.rectTransform, 28f, 0f);
            haggleNote.gameObject.SetActive(false);
        }

        Button TradePlate(RectTransform parent, string label, UnityEngine.Events.UnityAction action, float width)
        {
            Button button = Tab(parent, label, action, true);
            TextMeshProUGUI text = button.GetComponentInChildren<TextMeshProUGUI>();
            if (text != null)
            {
                text.fontSize = UiType.Small;
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.overflowMode = TextOverflowModes.Overflow;
                text.rectTransform.offsetMin = new Vector2(4f, 0f);
                text.rectTransform.offsetMax = new Vector2(-4f, 0f);
            }

            LayoutElement element = button.GetComponent<LayoutElement>();
            element.preferredHeight = 36f;
            element.minHeight = 36f;
            if (width > 0f)
            {
                element.preferredWidth = width;
                element.minWidth = width;
                element.flexibleWidth = 0f;
            }
            else
            {
                element.preferredWidth = 0f;
                element.minWidth = 80f;
                element.flexibleWidth = 1f;
            }

            ButtonSkin.Fit(button);
            return button;
        }

        static void PlateText(Button button, string label)
        {
            if (button == null)
                return;
            TextMeshProUGUI text = button.GetComponentInChildren<TextMeshProUGUI>();
            if (text != null)
                text.text = label;
        }

        void PaintTradeStrip()
        {
            if (detailName == null)
                return;
            NoteTradeQty();
            bool live = SelectionLive();
            GoodId good = SelectedGood();
            detailName.text = live ? CaravanSession.GoodName(good) : "Select a good";
            detailName.color = live ? FrontUi.Gold : Quiet;
            if (detailTip != null)
            {
                detailTip.SetText(live ? EconomyCatalog.GoodsTip(session.Dock, good) : "");
                detailTip.ShowPinned(!shotStore && shotGoodTip && live);
            }

            if (tradeIcon != null)
            {
                Texture2D texture = live ? Resources.Load<Texture2D>("Goods/" + good) : null;
                tradeIcon.texture = texture;
                tradeIcon.color = texture != null ? Color.white : Color.clear;
            }

            int buyTaken = 0;
            int buyCoin = 0;
            int sellTaken = 0;
            int sellCoin = 0;
            int maxBuy = 0;
            int oneTaken = 0;
            int oneCoin = 0;
            if (live)
            {
                buyCoin = session.QuoteBuyRun(good, tradeQty, out buyTaken);
                sellCoin = session.QuoteSellRun(good, tradeQty, out sellTaken);
                session.QuoteBuyRun(good, 9999, out maxBuy);
                oneCoin = session.QuoteSellRun(good, 1, out oneTaken);
            }

            if (tradeBuyText != null)
            {
                tradeBuyText.text = live ? "Buy " + session.DealBuy(good) : "Buy: none";
                FitTradePrice(tradeBuyText);
            }
            if (tradeSellText != null)
            {
                tradeSellText.text = live && oneTaken > 0 ? "Sell " + oneCoin : "Sell: none held";
                FitTradePrice(tradeSellText);
            }
            if (tradeQtyText != null)
                tradeQtyText.text = tradeQty.ToString();
            PlateText(maxBuyButton, "Max buy " + maxBuy);
            PlateText(buyButton, buyTaken > 0 ? "Buy " + buyTaken + " \u00b7 " + buyCoin : "Buy");
            PlateText(sellButton, sellTaken > 0 ? "Sell " + sellTaken + " \u00b7 " + sellCoin : "Sell");
            PaintLastTrade(good, live);
            FitTradeStrip();
        }

        void NoteTradeQty()
        {
            if (!SelectionLive())
            {
                tradeQty = 1;
                tradeForId = -1;
                return;
            }

            GoodId good = SelectedGood();
            bool fromShop = wagonPick < 0;
            int id = (int)good;
            if (id != tradeForId || fromShop != tradeFromShop)
            {
                tradeQty = 1;
                tradeForId = id;
                tradeFromShop = fromShop;
            }

            int cap = QtyCap(good);
            if (tradeQty > cap)
                tradeQty = cap;
            if (tradeQty < 1)
                tradeQty = 1;
        }

        int QtyCap(GoodId good)
        {
            int taken;
            session.QuoteBuyRun(good, 9999, out taken);
            int held = session.CargoOf(good);
            int cap = taken > held ? taken : held;
            return cap < 1 ? 1 : cap;
        }

        void PaintLastTrade(GoodId good, bool live)
        {
            if (lastTradeLine == null)
                return;
            bool buy;
            int count;
            int coin;
            if (!live || !session.CopyLastRun(good, out buy, out count, out coin))
            {
                lastTradeLine.gameObject.SetActive(false);
                return;
            }

            int now = session.CurrentSidePrice(good, buy);
            lastTradeLine.text = "Last: " + (buy ? "bought" : "sold") + " " + count + " at " + coin + ", now " + now;
            lastTradeLine.gameObject.SetActive(true);
        }

        void FitTradeStrip()
        {
            if (tradeStripFit == null)
                return;
            float height = 140f;
            if (lastTradeLine != null && lastTradeLine.gameObject.activeSelf)
                height += 26f;
            if (haggleNote != null && haggleNote.gameObject.activeSelf)
                height += 32f;
            tradeStripFit.preferredHeight = height;
            tradeStripFit.minHeight = height;
        }

        static void FitTradePrice(TextMeshProUGUI label)
        {
            if (label == null)
                return;
            var fit = label.GetComponent<LayoutElement>();
            if (fit == null)
                return;
            float width = label.GetPreferredValues(label.text, 480f, 0f).x;
            if (width < 48f)
                width = 48f;
            fit.preferredWidth = Mathf.Ceil(width);
            fit.minWidth = fit.preferredWidth;
        }

        static void RowLayout(RectTransform row, float spacing)
        {
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = new RectOffset(2, 2, 0, 0);
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;
        }

        static void PinHeight(RectTransform rect, float height, float flexible)
        {
            LayoutElement fit = rect.gameObject.GetComponent<LayoutElement>();
            if (fit == null)
                fit = rect.gameObject.AddComponent<LayoutElement>();
            fit.preferredHeight = height;
            fit.minHeight = height;
            fit.flexibleHeight = flexible;
        }

        void RoleMark(RectTransform parent, LocalRoleKind role)
        {
            var slot = Child(parent, "Role");
            var fit = slot.gameObject.AddComponent<LayoutElement>();
            fit.preferredWidth = 16f;
            fit.minWidth = 16f;
            fit.preferredHeight = 0f;
            fit.flexibleWidth = 0f;
            if (role == LocalRoleKind.None)
                return;
            var diamond = Child(slot, "Diamond");
            diamond.anchorMin = new Vector2(0.5f, 0.5f);
            diamond.anchorMax = new Vector2(0.5f, 0.5f);
            diamond.pivot = new Vector2(0.5f, 0.5f);
            diamond.sizeDelta = new Vector2(8f, 8f);
            diamond.localRotation = Quaternion.Euler(0f, 0f, 45f);
            var image = diamond.gameObject.AddComponent<Image>();
            image.sprite = quad;
            image.color = RoleTint(role);
            image.raycastTarget = false;
        }

        void LedgerIcon(RectTransform row, GoodId? good)
        {
            var slot = Child(row, "Icon");
            var fit = slot.gameObject.AddComponent<LayoutElement>();
            fit.preferredWidth = 28f;
            fit.minWidth = 28f;
            fit.preferredHeight = 0f;
            fit.flexibleWidth = 0f;
            if (!good.HasValue)
                return;
            Texture2D texture = Resources.Load<Texture2D>("Goods/" + good.Value);
            if (texture == null)
                return;
            var picture = Child(slot, "Picture");
            Stretch(picture);
            var raw = picture.gameObject.AddComponent<RawImage>();
            raw.texture = texture;
            raw.raycastTarget = false;
            var aspect = picture.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = texture.width / (float)Mathf.Max(texture.height, 1);
        }

        void LedgerName(RectTransform row, string value, Color color)
        {
            var box = Child(row, "Name");
            var fit = box.gameObject.AddComponent<LayoutElement>();
            fit.minWidth = 0f;
            fit.preferredWidth = 0f;
            fit.flexibleWidth = 1f;
            box.gameObject.AddComponent<RectMask2D>();
            TextMeshProUGUI text = Body(box, UiType.Small, TextAlignmentOptions.MidlineLeft);
            Stretch(text.rectTransform);
            text.text = value;
            text.color = color;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
        }

        TextMeshProUGUI LedgerLine(RectTransform row, string value, float width, TextAlignmentOptions align, Color color)
        {
            TextMeshProUGUI text = Body(row, UiType.Small, align);
            text.text = value;
            text.color = color;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            var fit = text.gameObject.AddComponent<LayoutElement>();
            fit.preferredWidth = width;
            fit.minWidth = width;
            fit.preferredHeight = 0f;
            fit.minHeight = 0f;
            fit.flexibleWidth = 0f;
            return text;
        }

        float ConditionSlotWidth()
        {
#if UNITY_EDITOR
            if (trailerShot == "09_manifest_condition")
                return 160f;
#endif
            return 72f;
        }

        float ConditionBarHeight()
        {
#if UNITY_EDITOR
            if (trailerShot == "09_manifest_condition")
                return 18f;
#endif
            return 6f;
        }

        void ConditionBar(RectTransform row, GoodId good, float integrity)
        {
            var slot = Child(row, "Condition");
            var fit = slot.gameObject.AddComponent<LayoutElement>();
            float slotWidth = ConditionSlotWidth();
            fit.preferredWidth = slotWidth;
            fit.minWidth = slotWidth;
            fit.preferredHeight = 0f;
            fit.flexibleWidth = 0f;
            var hit = slot.gameObject.AddComponent<Image>();
            hit.sprite = quad;
            hit.color = new Color(1f, 1f, 1f, 0.001f);
            hit.raycastTarget = true;
            var bar = Child(slot, "Bar");
            bar.anchorMin = new Vector2(0f, 0.5f);
            bar.anchorMax = new Vector2(1f, 0.5f);
            bar.pivot = new Vector2(0.5f, 0.5f);
            bar.sizeDelta = new Vector2(-8f, ConditionBarHeight());
            var track = bar.gameObject.AddComponent<Image>();
            track.sprite = quad;
            track.color = new Color(0.15f, 0.12f, 0.1f, 0.9f);
            track.raycastTarget = false;
            var fill = Child(bar, "Fill");
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(Mathf.Clamp01(integrity), 1f);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            var fillImage = fill.gameObject.AddComponent<Image>();
            fillImage.sprite = quad;
            fillImage.color = FrontUi.Gold;
            fillImage.raycastTarget = false;
            int percent = Mathf.RoundToInt(Mathf.Clamp01(integrity) * 100f);
            var tip = slot.gameObject.AddComponent<HoverTooltip>();
            tip.SetText(EconomyCatalog.DecayTip(good) + "\nCondition " + percent + "%");
        }

        int WorstHeld(GoodId good)
        {
            int index = -1;
            float worst = 2f;
            for (int i = 0; i < session.CargoCount; i++)
            {
                if (session.CargoGoodAt(i) != good)
                    continue;
                float integrity = session.CargoIntegrityAt(i);
                if (integrity >= worst)
                    continue;
                worst = integrity;
                index = i;
            }

            return index;
        }

        void SelectEdges(RectTransform row)
        {
            SelectEdge(row, true, true);
            SelectEdge(row, true, false);
            SelectEdge(row, false, false);
            SelectEdge(row, false, true);
        }

        void SelectEdge(RectTransform row, bool horizontal, bool end)
        {
            var go = new GameObject(horizontal ? "GoldH" : "GoldV", typeof(RectTransform));
            go.transform.SetParent(row, false);
            go.AddComponent<LayoutElement>().ignoreLayout = true;
            RectTransform bar = go.GetComponent<RectTransform>();
            if (horizontal)
            {
                bar.anchorMin = new Vector2(0f, end ? 1f : 0f);
                bar.anchorMax = new Vector2(1f, end ? 1f : 0f);
                bar.pivot = new Vector2(0.5f, end ? 1f : 0f);
                bar.sizeDelta = new Vector2(0f, 2f);
            }
            else
            {
                bar.anchorMin = new Vector2(end ? 1f : 0f, 0f);
                bar.anchorMax = new Vector2(end ? 1f : 0f, 1f);
                bar.pivot = new Vector2(end ? 1f : 0f, 0.5f);
                bar.sizeDelta = new Vector2(2f, 0f);
            }

            bar.anchoredPosition = Vector2.zero;
            var image = go.AddComponent<Image>();
            image.sprite = quad;
            image.color = FrontUi.Gold;
            image.raycastTarget = false;
        }

        static Color RoleInk(LocalRoleKind role)
        {
            if (role == LocalRoleKind.None)
                return Ink;
            Color tint = RoleTint(role);
            tint.a = 1f;
            return tint;
        }

        static string DemandWord(DemandBand band)
        {
            if (band == DemandBand.High)
                return "High";
            if (band == DemandBand.Mid)
                return "Mid";
            if (band == DemandBand.Low)
                return "Low";
            return "\u2014";
        }

        static Color DemandInk(DemandBand band)
        {
            if (band == DemandBand.High)
                return RoleInk(LocalRoleKind.NeededHere);
            if (band == DemandBand.Low)
                return RoleInk(LocalRoleKind.Contraband);
            return Ink;
        }

        public void ShowCellName(string name, RectTransform cell)
        {
            if (shotHidesHover)
            {
                HideHover();
                return;
            }

            if (hoverChip == null || string.IsNullOrEmpty(name) || cell == null)
                return;
            hoverSource = cell;
            hoverLabel.text = name;
            var panel = (RectTransform)hoverChip.parent;
            Vector3 top = cell.TransformPoint(new Vector3(cell.rect.center.x, cell.rect.yMax, 0f));
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, top);
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(panel, screen, null, out local))
                return;
            hoverChip.anchoredPosition = local + new Vector2(0f, 6f);
            float width = Mathf.Clamp(name.Length * UiType.Small * 0.58f + 28f, 140f, 520f);
            hoverChip.sizeDelta = new Vector2(width, 44f);
            hoverChip.gameObject.SetActive(true);
            hoverChip.SetAsLastSibling();
        }

        public void HideHoverFrom(RectTransform cell)
        {
            if (hoverSource != null && cell != null && hoverSource != cell)
                return;
            HideHover();
        }

        public void HideHover()
        {
            hoverSource = null;
            if (hoverChip != null)
                hoverChip.gameObject.SetActive(false);
        }

        void GoodsIcon(RectTransform parent, GoodId good)
        {
            Texture2D texture = Resources.Load<Texture2D>("Goods/" + good);
            if (texture == null)
                return;
            GoodsPicture(parent, texture);
        }

        static void ClearChildren(RectTransform host)
        {
            if (host == null)
                return;
            for (int i = host.childCount - 1; i >= 0; i--)
                DestroyImmediate(host.GetChild(i).gameObject);
        }

        void SyncRoads()
        {
            bool wantSarn = session.MapJourneyAtGate;
            bool haveSarn = sarnRoadButton != null;
            if (roadsReady && roadsDock == session.Dock && wantSarn == haveSarn)
                return;

            ClearNeighborRoads();
            IReadOnlyList<PlaceId> roads = session.RoadsOut();
            for (int i = 0; i < roads.Count; i++)
            {
                PlaceId dest = roads[i];
                string label = "Take the road to " + CaravanSession.PlaceName(dest);
                Button button = RoadRow(gatesColumn, label, () => AskRoad(dest));
                button.transform.SetSiblingIndex(i);
                neighborRoads.Add(button);
                neighborDests.Add(dest);
            }

            EnsureSarnRoad(roads.Count);

            roadsDock = session.Dock;
            roadsReady = true;
            PlaceRoadButtons();
        }

        void PlaceRoadButtons()
        {
            bool onMap = lookingAtMap && !session.Traveling;
            RectTransform host = onMap ? mapRoads : gatesColumn;
            for (int i = 0; i < neighborRoads.Count; i++)
            {
                Button button = neighborRoads[i];
                if (button == null || host == null)
                    continue;
                button.transform.SetParent(host, false);
                button.transform.SetSiblingIndex(i);
            }

            PlaceSarnRoad(host, neighborRoads.Count);
            if (mapRoads != null)
                mapRoads.gameObject.SetActive(onMap);
        }

        void ClearNeighborRoads()
        {
            for (int i = 0; i < neighborRoads.Count; i++)
            {
                Button button = neighborRoads[i];
                if (button == null)
                    continue;
                buttons.Remove(button);
                DestroyImmediate(button.gameObject);
            }

            neighborRoads.Clear();
            neighborDests.Clear();
            roadLit = false;
            roadsReady = false;
            ClearSarnRoad();
        }

        void AskRoad(PlaceId dest)
        {
            if (!session.CanTakeRoad())
                return;
            pendingDest = dest;
            roadLit = true;
            sarnRoadLit = false;
            Redraw();
        }

        void Embark()
        {
            if (sarnRoadLit)
            {
                EmbarkSarnRoad();
                return;
            }

            if (!roadLit || !session.CanTakeRoad())
                return;
            if (!RoadGraph.IsSea(session.Dock, pendingDest))
            {
                SupplyForecast forecast = session.ForecastRoad(pendingDest, draftPace);
                if (forecast.Red || forecast.Amber)
                {
                    OpenDeparture(forecast, false);
                    return;
                }
            }

            CommitEmbark();
        }

        void FitOutlook()
        {
            if (outlookText == null || outlookFit == null)
                return;
            float width = outlookText.rectTransform.rect.width;
            if (width < 200f)
                width = GatesPanelRight - FrameGap - 32f;
            float height = Mathf.Ceil(outlookText.GetPreferredValues(outlookText.text, width, 0f).y);
            outlookFit.preferredHeight = height;
            outlookFit.minHeight = height;
            if (gatesColumn != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(gatesColumn);
        }

        string NextCampLine()
        {
            if (!roadLit && !sarnRoadLit)
                return string.Empty;
            float dayHours;
            float nightHours;
            string place;
            if (sarnRoadLit)
            {
                session.SplitLandmarkHours(session.GateSteadyHours, RoadPace.Steady, out dayHours, out nightHours);
                place = "Sarn's Rest";
            }
            else
            {
                session.SplitUntilStop(pendingDest, RoadPace.Steady, out dayHours, out nightHours);
                place = CaravanSession.PlaceName(pendingDest);
            }

            if (dayHours + nightHours <= 0.001f)
                return "Travel to " + place;
            return "Travel to " + place + "\n<color=" + DayHex + ">"
                + Amount(dayHours) + " h day</color>  <color=" + NightHex + ">"
                + Amount(nightHours) + " h night</color>";
        }

        void ApplyFreeButtons()
        {
            gearButton.interactable = true;
            logbookButton.interactable = true;
            loreButton.interactable = true;
            marketTab.interactable = true;
            houseTab.interactable = EconomyCatalog.IsCity(session.Dock);
            for (int i = 0; i < neighborRoads.Count; i++)
            {
                if (neighborRoads[i] == null)
                    continue;
                neighborRoads[i].interactable = session.CanTakeRoad();
                TintPace(neighborRoads[i], roadLit && neighborDests[i] == pendingDest);
            }

            if (sarnRoadButton != null)
            {
                sarnRoadButton.interactable = session.CanTakeRoad();
                TintPace(sarnRoadButton, sarnRoadLit);
            }
            embarkButton.interactable = (roadLit || sarnRoadLit) && session.CanTakeRoad();
            bool trading = SelectionLive();
            GoodId tradeGood = SelectedGood();
            int buyTaken = 0;
            int sellTaken = 0;
            int maxBuy = 0;
            if (trading)
            {
                session.QuoteBuyRun(tradeGood, tradeQty, out buyTaken);
                session.QuoteSellRun(tradeGood, tradeQty, out sellTaken);
                session.QuoteBuyRun(tradeGood, 9999, out maxBuy);
            }

            buyButton.interactable = buyTaken > 0;
            sellButton.interactable = sellTaken > 0;
            if (qtyMinus != null)
                qtyMinus.interactable = trading && tradeQty > 1;
            if (qtyPlus != null)
                qtyPlus.interactable = trading && tradeQty < QtyCap(tradeGood);
            if (maxBuyButton != null)
                maxBuyButton.interactable = trading && maxBuy > 0;
            if (sellAllButton != null)
                sellAllButton.interactable = trading
                    && session.CargoOf(tradeGood) > 0
                    && EconomyCatalog.Buys(session.Dock, tradeGood);
            sortButton.interactable = true;
            for (int i = 0; i < sortChoices.Count; i++)
                sortChoices[i].interactable = true;
            gatesTab.interactable = true;
            tavernTab.interactable = true;
            stablesTab.interactable = true;
            innWaitButton.interactable = session.CanWait();
            innDawnButton.interactable = session.CanWaitUntilDawn();
            innDuskButton.interactable = session.CanWaitUntilDusk();
            restButton.interactable = session.CanRest();
            if (socializeButton != null)
                socializeButton.interactable = session.CanSocialize();
            if (haggleButton != null)
            {
                bool pending = session.HagglePending;
                haggleButton.interactable = pending || session.CanHaggle();
                TintPace(haggleButton, pending);
            }

            if (scoutMarketButton != null)
                scoutMarketButton.interactable = roadLit && !sarnRoadLit && session.CanScoutMarket(pendingDest);
            waterButton.interactable = session.CanFillWater();
            foodButton.interactable = session.CanFillFood();
            pauseButton.interactable = session.Traveling && !session.HoldTravel;
            pace1.interactable = session.Traveling && !session.HoldTravel;
            pace2.interactable = session.Traveling && !session.HoldTravel;
            pace4.interactable = session.Traveling && !session.HoldTravel;
            backButton.interactable = true;
        }

        void LockButtons()
        {
            for (int i = 0; i < buttons.Count; i++)
            {
                if (buttons[i] != null)
                    buttons[i].interactable = false;
            }
        }

        static void EnableUnder(RectTransform root)
        {
            var found = root.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < found.Length; i++)
                found[i].interactable = true;
        }

        void ClearRaised()
        {
            for (int i = 0; i < raised.Count; i++)
            {
                GameObject go = raised[i];
                if (go == null)
                    continue;
                var raycaster = go.GetComponent<GraphicRaycaster>();
                if (raycaster != null)
                    DestroyImmediate(raycaster);
                var canvas = go.GetComponent<Canvas>();
                if (canvas != null)
                    DestroyImmediate(canvas);
            }

            raised.Clear();
        }

        void UpdateLive()
        {
            if (placeText == null)
                return;
            TickHouseFade();
            placeText.text = session.BoundLabel();
            clockText.text = WorldClock.Format(session.Day, session.Hour);
            if (logbookDate != null)
                logbookDate.text = clockText.text;
            coinText.text = session.Coin.ToString();
            PaintActionPoints();
            int used = session.CargoSpace();
            int cap = session.CargoSpaceCap;
            cargoText.text = used + "/" + cap;
            SyncCargoPips();
            PaintCargoPips(packPips, used, packPipFull, packPipEmpty);
            if (packsValue != null)
                packsValue.text = used + " / " + cap;
            if (packsFreeText != null)
            {
                int free = cap - used;
                if (free < 0)
                    free = 0;
                packsFreeText.text = free + (free == 1 ? " PACK FREE" : " PACKS FREE");
            }

            int weight = session.CargoWeight();
            int weightCap = session.CargoWeightCap;
            PaintCargoPips(weightPips, weight, weightPipFull, weightPipEmpty);
            if (weightValue != null)
                weightValue.text = weight + " / " + weightCap;
            if (coinStrip != null)
                coinStrip.text = session.Coin.ToString();
            if (waterText != null)
            {
                waterText.text = BarSupply(session.WaterLitres, "L", session.WaterDays());
                waterText.color = KitTint(session.WaterSupplyHours);
            }

            if (rationText != null)
            {
                rationText.text = BarSupply(session.RationKg, "kg", session.FoodDays());
                rationText.color = KitTint(session.RationSupplyHours);
            }

            PaintLegStrip();
            PaintStanding();
            PollRankToast();
            PollAgentToast();
            ConsiderLoreNotice();
            if (!RankToastStays() && standingToastLeft > 0f)
            {
#if UNITY_EDITOR
                standingToastLeft -= Caravans.FrontDoor.TrailerClock.Delta(Time.unscaledDeltaTime);
#else
                standingToastLeft -= Time.unscaledDeltaTime;
#endif
                if (standingToast != null && standingToastLeft < 0.8f)
                {
                    Color ink = Ink;
                    ink.a = Mathf.Clamp01(standingToastLeft / 0.8f);
                    standingToast.color = ink;
                }

                if (standingToastLeft <= 0f)
                    HideStandingToast();
            }
            TintPace(pauseButton, session.Pace == 0 && session.Traveling);
            TintPace(pace1, session.Pace == 1);
            TintPace(pace2, session.Pace == 2);
            TintPace(pace4, session.Pace == 4);
            TintPace(logbookButton, logbookOpen);
            TintPace(loreButton, loreOpen);
            TintPace(gearButton, optionsOpen);
            UpdateMap();
        }

        void UpdateMap()
        {
            if (mapRoot == null || !mapRoot.gameObject.activeInHierarchy)
                return;
            FitMapFrame();
            EnsureMap();
            PaintWeatherLook();

            if (WantSideScroller())
                return;
            Vector2 point = session.CaravanPoint;
            bool close = session.Traveling;
            float radius = session.VisionRadius();
            PlaceSheet(point, close, radius);
            UpdateRoute();
            UpdateMapLabels();
            Image caravanImage = token.GetComponent<Image>();
            ApplyLayeredToken(caravanImage, session.StableId, "player");
            caravanFacing = MapTokens.FacingSign(session.TravelHeadingX(), caravanFacing);
            PlaceToken(token, point, caravanFacing);
            int npcCount = session.NpcCount;
            for (int i = 0; i < npcTokens.Count; i++)
            {
                bool show = i < npcCount;
                npcTokens[i].gameObject.SetActive(show);
                if (!show)
                    continue;
                NpcMark mark = session.NpcMarkAt(i);
                float angle = i * 0.9f;
                Vector2 shifted = mark.Point;
                shifted.x += Mathf.Cos(angle) * 0.008f;
                shifted.y += Mathf.Sin(angle) * 0.008f;
                ApplyLayeredToken(npcTokens[i], mark.Mount, mark.Rider);
                npcTokens[i].raycastTarget = true;
                HoverTooltip npcTip = npcTokens[i].GetComponent<HoverTooltip>();
                if (npcTip != null)
                {
                    string master = string.IsNullOrEmpty(mark.Master)
                        ? CaravanSession.HouseName(mark.House)
                        : mark.Master;
                    string line = master + ", House " + CaravanSession.HouseName(mark.House);
                    if (session.AgentEyesOn(i))
                    {
                        // Cargo is listed here once a parked or travelling agent of the player is near this caravan.
                    }

                    npcTip.SetText(line);
                    npcTip.ShowPinned(!shotStore && shotNpcTip == i);
                }

                npcFacing[i] = MapTokens.FacingSign(mark.HeadingX, npcFacing[i]);
                PlaceToken(npcTokens[i].rectTransform, shifted, npcFacing[i]);
            }

            bool shade = close && fogMaterial != null;
            if (fogImage != null)
                fogImage.gameObject.SetActive(shade);
            if (!shade)
                return;
            fogMaterial.SetVector("_Center", new Vector4(point.x, 1f - point.y, 0f, 0f));
            fogMaterial.SetFloat("_Radius", radius);
            fogMaterial.SetFloat("_Soft", radius * 0.1f);
            fogMaterial.SetFloat("_Aspect", RoadPath.Aspect);
        }

        void PaintLegStrip()
        {
            if (legStrip == null || legText == null || session == null)
                return;
            string line = string.Empty;
            if (session.Traveling)
            {
                if (!string.IsNullOrEmpty(session.LastNotice))
                    line = session.LastNotice;
                else
                    line = session.LegWeatherLine();
            }

            legText.text = line ?? string.Empty;
            bool side = travelDemo != null || WantSideScroller();
            legStrip.SetActive(!side && !string.IsNullOrEmpty(legText.text));
        }

        void FitMapFrame()
        {
            if (mapFrame == null)
                return;
            if (session.Traveling || lookingAtMap)
            {
                float bottom = session.Traveling ? UiType.Bar + UiType.Gap : UiType.Gap;
                float top = legStrip != null && legStrip.activeSelf ? 56f : UiType.Gap;
                mapFrame.anchorMin = Vector2.zero;
                mapFrame.anchorMax = Vector2.one;
                mapFrame.offsetMin = new Vector2(UiType.Gap, bottom);
                mapFrame.offsetMax = new Vector2(-UiType.Gap, -top);
                return;
            }

            float left = GatesPanelRight + UiType.Gap;
            float right = UiType.Gap;
            float areaBottom = ContentBottom;
            float areaTop = UiType.Gap;
            mapFrame.anchorMin = Vector2.zero;
            mapFrame.anchorMax = Vector2.one;
            var mapParent = mapFrame.parent as RectTransform;
            float parentW = mapParent != null ? mapParent.rect.width : 0f;
            float parentH = mapParent != null ? mapParent.rect.height : 0f;
            float areaW = parentW - left - right;
            float areaH = parentH - areaBottom - areaTop;
            float aspect = RoadPath.Aspect > 0.01f ? RoadPath.Aspect : 16f / 9f;
            if (areaW < 10f || areaH < 10f)
            {
                mapFrame.offsetMin = new Vector2(left, areaBottom);
                mapFrame.offsetMax = new Vector2(-right, -areaTop);
                return;
            }

            float frameW = areaW;
            float frameH = frameW / aspect;
            if (frameH > areaH)
            {
                frameH = areaH;
                frameW = frameH * aspect;
            }

            float padX = Mathf.Max(0f, (areaW - frameW) * 0.5f);
            float padY = Mathf.Max(0f, (areaH - frameH) * 0.5f);
            mapFrame.offsetMin = new Vector2(left + padX, areaBottom + padY);
            mapFrame.offsetMax = new Vector2(-(right + padX), -(areaTop + padY));
        }

        void UpdateRoute()
        {
            if (routeRoot == null)
                return;
            PlaceId dest = session.Dock;
            bool show = false;
            if (session.Traveling || session.CampPending || session.AwaitingPace || session.EncounterPending)
            {
                dest = session.LegDestination;
                show = true;
            }
            else if (choosingRoad || roadLit)
            {
                dest = pendingDest;
                show = true;
            }

            if (!show)
            {
                if (!TryDrawLandmarkRoute())
                    routeRoot.gameObject.SetActive(false);
                return;
            }

            if (TryDrawLandmarkRoute())
                return;

            routeRoot.gameObject.SetActive(true);
            if (routeMark != null)
                routeMark.gameObject.SetActive(false);
            int count = 0;
            if (!RoadGraph.IsSea(session.Dock, dest))
            {
                IReadOnlyList<Vector2> samples = RoadGraph.Samples(session.Dock, dest);
                count = DrawRouteTrail(samples, RouteInkAlpha());
            }

            HideRouteDotsFrom(count);
        }

        float RouteInkAlpha()
        {
            if (session != null && (session.Traveling || session.CampPending || session.AwaitingPace || session.EncounterPending))
                return 0.9f;
            if (choosingRoad || roadLit || sarnRoadLit)
                return 0.9f;
            return 0.7f;
        }

        int DrawRouteTrail(IReadOnlyList<Vector2> samples, float alpha)
        {
            if (samples == null || samples.Count < 2 || routeRoot == null)
                return 0;

            Rect space = routeRoot.rect;
            var gold = new Color(RouteGold.r, RouteGold.g, RouteGold.b, alpha);
            var edge = new Color(RouteEdge.r, RouteEdge.g, RouteEdge.b, alpha);
            const float step = 7f;
            const float size = 2.5f;
            const float edgeSize = 3.6f;
            int used = 0;
            float carry = 0f;
            for (int i = 0; i < samples.Count - 1; i++)
            {
                Vector2 from = samples[i];
                Vector2 to = samples[i + 1];
                var delta = new Vector2((to.x - from.x) * space.width, (to.y - from.y) * space.height);
                float length = delta.magnitude;
                if (length < 0.01f)
                    continue;
                float at = carry;
                while (at <= length + 0.01f)
                {
                    float t = at / length;
                    Vector2 point = Vector2.Lerp(from, to, t);
                    EnsureRouteSegments(used + 1);
                    Image rim = routeEdges[used];
                    rim.gameObject.SetActive(true);
                    rim.color = edge;
                    PlaceDot(rim.rectTransform, point, edgeSize);
                    Image dot = routeSegments[used];
                    dot.gameObject.SetActive(true);
                    dot.color = gold;
                    PlaceDot(dot.rectTransform, point, size);
                    used++;
                    at += step;
                }

                carry = at - length;
            }

            return used;
        }

        void EnsureRouteSegments(int count)
        {
            while (routeSegments.Count < count)
            {
                Image rim = ImageOn(Child(routeRoot, "DotEdge"), new Color(RouteEdge.r, RouteEdge.g, RouteEdge.b, 0.7f), false);
                Image segment = ImageOn(Child(routeRoot, "Dot"), new Color(RouteGold.r, RouteGold.g, RouteGold.b, 0.7f), false);
                routeEdges.Add(rim);
                routeSegments.Add(segment);
            }
        }

        void HideRouteDotsFrom(int count)
        {
            for (int i = count; i < routeSegments.Count; i++)
            {
                routeSegments[i].gameObject.SetActive(false);
                if (i < routeEdges.Count)
                    routeEdges[i].gameObject.SetActive(false);
            }
        }

        void PlaceDot(RectTransform rect, Vector2 fromTop, float size)
        {
            var point = new Vector2(fromTop.x, 1f - fromTop.y);
            rect.anchorMin = point;
            rect.anchorMax = point;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(size, size);
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;
        }

        void PlaceSegment(RectTransform rect, Vector2 fromTop, Vector2 toTop, float thickness)
        {
            var start = new Vector2(fromTop.x, 1f - fromTop.y);
            var end = new Vector2(toTop.x, 1f - toTop.y);
            var mid = (start + end) * 0.5f;
            rect.anchorMin = mid;
            rect.anchorMax = mid;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            Rect space = routeRoot.rect;
            var delta = new Vector2((end.x - start.x) * space.width, (end.y - start.y) * space.height);
            rect.sizeDelta = new Vector2(Mathf.Max(delta.magnitude, 1f), thickness);
            rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            rect.localScale = Vector3.one;
        }

        void PlaceSheet(Vector2 topLeft, bool close, float radius)
        {
            if (mapSheet == null)
                return;
            Rect view = mapRoot.rect;
            if (view.width < 2f || view.height < 2f)
                return;
            float inset = !close || radius < 0.0001f ? 8f : 0f;
            mapSheet.sizeDelta = new Vector2(Mathf.Max(2f, view.width - inset), Mathf.Max(2f, view.height - inset));
            if (!close || radius < 0.0001f)
            {
                mapSheet.pivot = new Vector2(0.5f, 0.5f);
                mapSheet.localScale = Vector3.one;
                mapSheet.anchoredPosition = Vector2.zero;
                return;
            }

            mapSheet.pivot = new Vector2(topLeft.x, 1f - topLeft.y);
            mapSheet.localScale = new Vector3(1f / (2f * radius), 1f / (2f * radius), 1f);
            mapSheet.anchoredPosition = Vector2.zero;
        }

        static void PlaceOnMap(RectTransform rect, Vector2 topLeft, float diameter)
        {
            var anchor = new Vector2(topLeft.x, 1f - topLeft.y);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(diameter, diameter);
        }

        void PlaceToken(RectTransform rect, Vector2 topLeft, float facing)
        {
            var anchor = new Vector2(topLeft.x, 1f - topLeft.y);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = MapTokens.Pivot;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(MapTokens.PixelSize, MapTokens.PixelSize);
            float sheet = mapSheet != null ? Mathf.Abs(mapSheet.localScale.x) : 1f;
            if (sheet < 0.0001f)
                sheet = 1f;
            float fit = 1f / sheet;
            float sign = facing < 0f ? -1f : 1f;
            rect.localScale = new Vector3(sign * fit, fit, 1f);
        }

        void ApplyLayeredToken(Image image, string mountId, string rider)
        {
            if (image == null)
                return;
            ApplyToken(image, MapTokens.BareSpriteName(mountId));
            Image riderImage = EnsureRider(image);
            ApplyToken(riderImage, MapTokens.RiderSpriteName(mountId, rider));
            riderImage.raycastTarget = false;
        }

        Image EnsureRider(Image host)
        {
            Transform existing = host.transform.Find("Rider");
            if (existing != null)
            {
                Image found = existing.GetComponent<Image>();
                if (found != null)
                    return found;
            }

            Image rider = ImageOn(Child(host.rectTransform, "Rider"), Color.white, false);
            Stretch(rider.rectTransform);
            rider.preserveAspect = true;
            rider.raycastTarget = false;
            return rider;
        }

        void ApplyToken(Image image, string spriteName)
        {
            if (image == null)
                return;
            Sprite sprite;
            if (!tokenSprites.TryGetValue(spriteName, out sprite))
            {
                sprite = Resources.Load<Sprite>(MapTokens.ResourcePath(spriteName));
                tokenSprites[spriteName] = sprite;
                if (sprite == null)
                    Debug.LogWarning("Map token missing: " + spriteName);
            }

            image.sprite = sprite != null ? sprite : disc;
            image.color = Color.white;
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
            image.raycastTarget = false;
        }

        void EnsureMap()
        {
            if (mapImage == null || mapImage.texture != null)
                return;
            var texture = Resources.Load<Texture2D>("Map/upscale_map");
            if (texture == null)
                return;
            mapImage.texture = texture;
            mapImage.color = Color.white;
        }

        void OpenMarket()
        {
            page = Page.Market;
            Redraw();
        }

        void ShowPlazaSpot()
        {
            gatesSpot.SetActive(plazaSpot == PlazaSpot.Gates);
            tavernSpot.SetActive(plazaSpot == PlazaSpot.Tavern);
            stablesSpot.SetActive(plazaSpot == PlazaSpot.Stables);
            bool plaza = page == Page.Plaza;
            TintPace(gatesTab, plaza && plazaSpot == PlazaSpot.Gates);
            TintPace(tavernTab, plaza && plazaSpot == PlazaSpot.Tavern);
            TintPace(stablesTab, plaza && plazaSpot == PlazaSpot.Stables);
            PaintStables();
            PaintQuietTrade();
        }

        void OpenHouse()
        {
            page = Page.House;
            Redraw();
        }

        void PaintHouseRoom()
        {
            if (session == null)
                return;
            if (housePageText != null)
                housePageText.text = session.StandingLine() + "\nThe hall of House Kharûn.";
            SyncHouseFurnishings();
            if (houseFadeLeft > 0f)
                return;
            ApplyHouseArt(HouseArtRank(), HouseArtNight());
        }

        int HouseArtRank()
        {
            int rank = session.GetKharunRank();
            if (rank < 1)
                rank = 1;
            if (rank > 10)
                rank = 10;
            return rank;
        }

        bool HouseArtNight()
        {
            return session.Hour >= EconomyRates.NightHour;
        }

        static string HouseArtPath(int rank, bool night)
        {
            return "Ui/Locations/House/apartment_rank" + rank.ToString("00")
                + (night ? "_dusk" : "_day")
                + "_fullscreen_1920x1080";
        }

        void ApplyHouseArt(int rank, bool night)
        {
            if (houseRoom == null)
                return;
            if (housePlate != null)
                housePlate.gameObject.SetActive(false);
            if (rank == houseArtRank && night == houseArtNight && houseRoom.texture != null)
                return;
            houseArtRank = rank;
            houseArtNight = night;
            houseRoom.texture = Resources.Load<Texture2D>(HouseArtPath(rank, night));
            houseRoom.color = Color.white;
            if (houseRoomNext != null)
            {
                houseRoomNext.color = new Color(1f, 1f, 1f, 0f);
                houseRoomNext.enabled = false;
            }
        }

        struct HouseFurnishing
        {
            public string Name;
            public int MinRank;
            public int MaxRank;
            public float X;
            public float Y;
            public float W;
            public float H;
            public string Text;

            public HouseFurnishing(string name, int minRank, int maxRank, float x, float y, float w, float h, string text)
            {
                Name = name;
                MinRank = minRank;
                MaxRank = maxRank;
                X = x;
                Y = y;
                W = w;
                H = h;
                Text = text;
            }
        }

        // Back to front. The smaller piece sits later so the pointer hits it before the larger one underneath.
        static readonly HouseFurnishing[] HouseFurnishings =
        {
            new HouseFurnishing("Pincer beast fur rug", 6, 10, 357f, 530f, 915f, 248f, "A rug of rust-brown pincer beast fur from Torvern. The pelts are only cut from pincer beasts that die in the pens."),
            new HouseFurnishing("Living Lumber chest", 5, 10, 1436f, 416f, 417f, 294f, "A chest of Living Lumber from Zamath, reddish-brown with moss along the edges. One of the knots on it is shaped like an eye."),
            new HouseFurnishing("Oiled timber desk", 2, 10, 798f, 330f, 360f, 250f, "A plain desk of oiled Living Lumber from Zamath. The account ledger and the ink pot sit on it, and you do your accounts here."),
            new HouseFurnishing("Thalor shimmersteel cookware", 8, 10, 1482f, 148f, 432f, 250f, "A set of Thalor shimmersteel cookware, made from the middle grade of shimmersteel. It heats evenly and doesn't crack over a hot fire like clay does."),
            new HouseFurnishing("Scrubstone wall-niche basin", 8, 10, 80f, 106f, 244f, 298f, "A basin of tawny scrubstone, the stone Kharûn is built from and makes its coin from, set into a niche in the wall."),
            new HouseFurnishing("Molt-skin wall hanging", 3, 10, 802f, 86f, 157f, 272f, "A hanging of woven Clack Fiend molt-skin strips in rust, ochre and tan, hung from a plain wooden rod on the back wall."),
            new HouseFurnishing("Woven mat", 2, 5, 586f, 568f, 376f, 98f, "A small mat of woven Clack Fiend molt-skin from Kethra, laid on the floor in front of the desk. Molt-skin is shed by the fiends, so nothing is killed for it."),
            new HouseFurnishing("Framed map", 9, 10, 1058f, 148f, 150f, 150f, "A map hung in a plain frame on the apartment wall. It shows the trade roads between the cities."),
            new HouseFurnishing("Bone-and-sinew bed", 7, 10, 144f, 392f, 785f, 302f, "A bed with a frame of Hulv Bone from Ghûl, lashed together with Zar'Kun Sinew. Bone doesn't rot or split, so a frame like this outlasts its owner."),
            new HouseFurnishing("Ishka drum", 9, 10, 1146f, 474f, 193f, 188f, "A drum made by the Ishka, nomads from the uncharted dunes to the north, whose goods reach the market through Thalor. They use them to signal across open dunes and keep rhythm in camp."),
            new HouseFurnishing("Wooden stool", 3, 10, 1004f, 460f, 132f, 130f, "A plain stool of oiled Living Lumber, cut to sit at the desk. It's the first thing in the room built for sitting longer than a meal."),
            new HouseFurnishing("Clay oil lamp with a molt-skin shade", 4, 10, 1095f, 310f, 56f, 96f, "A clay oil lamp with a shade of pale Clack Fiend molt-skin sewn with sinew. It throws a soft light over the desk, enough to read the ledger by."),
            new HouseFurnishing("Veythar fineware", 10, 10, 1528f, 366f, 278f, 106f, "A small set of Veythar fineware, made from the highest grade of shimmersteel: cups, a bowl and a dish, light for metal."),
        };

        void BuildHouseFurnishings(RectTransform room)
        {
            houseFurnishingTips = new HoverTooltip[HouseFurnishings.Length];
            for (int i = 0; i < HouseFurnishings.Length; i++)
            {
                HouseFurnishing item = HouseFurnishings[i];
                var hit = Child(room, item.Name);
                PlaceHouseHit(hit, item.X, item.Y, item.W, item.H);
                var image = hit.gameObject.AddComponent<Image>();
                image.sprite = quad;
                image.color = new Color(0f, 0f, 0f, 0f);
                image.raycastTarget = true;
                var tip = hit.gameObject.AddComponent<HoverTooltip>();
                tip.SetText(item.Name + "\n" + item.Text);
                houseFurnishingTips[i] = tip;
            }
        }

        static void PlaceHouseHit(RectTransform rect, float x, float y, float w, float h)
        {
            const float artW = 1920f;
            const float artH = 1080f;
            rect.anchorMin = new Vector2(x / artW, 1f - (y + h) / artH);
            rect.anchorMax = new Vector2((x + w) / artW, 1f - y / artH);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        void SyncHouseFurnishings()
        {
            if (houseFurnishingTips == null || session == null)
                return;
            bool allow = page == Page.House && !HouseTipsCovered();
            int rank = session.GetKharunRank();
            for (int i = 0; i < houseFurnishingTips.Length; i++)
            {
                HoverTooltip tip = houseFurnishingTips[i];
                if (tip == null)
                    continue;
                HouseFurnishing item = HouseFurnishings[i];
                bool present = allow && rank >= item.MinRank && rank <= item.MaxRank;
                if (tip.gameObject.activeSelf != present)
                    tip.gameObject.SetActive(present);
            }
        }

        bool HouseTipsCovered()
        {
            if (introOpen || hintOpen || swiftOpen || optionsOpen || logbookOpen || loreOpen || departureOpen)
                return true;
            if (session != null && (session.EndScreenUp || session.RestPending || session.DeathPending || session.CriticalPending))
                return true;
            if (WantTavernEntry() || ShowMapLeaf() || GateNoticeUp())
                return true;
            return cardRoot != null && cardRoot.gameObject.activeSelf;
        }

        void BeginHouseCrossfade(int rank)
        {
            if (houseRoom == null || houseRoomNext == null || session == null)
                return;
            if (rank < 1)
                rank = 1;
            if (rank > 10)
                rank = 10;
            bool night = HouseArtNight();
            Texture2D next = Resources.Load<Texture2D>(HouseArtPath(rank, night));
            if (next == null)
                return;
            houseRoomNext.texture = next;
            houseRoomNext.color = new Color(1f, 1f, 1f, 0f);
            houseRoomNext.enabled = true;
            houseFadeLeft = 0.5f;
            houseArtRank = rank;
            houseArtNight = night;
        }

        void TickHouseFade()
        {
            if (houseFadeLeft <= 0f || houseRoom == null || houseRoomNext == null)
                return;
            float step = Time.unscaledDeltaTime;
#if UNITY_EDITOR
            step = Caravans.FrontDoor.TrailerClock.Delta(step);
#endif
            houseFadeLeft -= step;
            float along = 1f - Mathf.Clamp01(houseFadeLeft / 0.5f);
            houseRoomNext.color = new Color(1f, 1f, 1f, along);
            if (houseFadeLeft > 0f)
                return;
            houseRoom.texture = houseRoomNext.texture;
            houseRoom.color = Color.white;
            houseRoomNext.color = new Color(1f, 1f, 1f, 0f);
            houseRoomNext.enabled = false;
        }

        void ToggleLogbook()
        {
            logbookOpen = !logbookOpen;
            if (logbookOpen)
                loreOpen = false;
            Redraw();
        }

        bool MarketInFront()
        {
            return page == Page.Market
                && !logbookOpen
                && !loreOpen
                && !optionsOpen
                && !lookingAtMap
                && !session.Traveling;
        }

        void RebuildLogbook()
        {
            if (!logbookOpen || logbookRows == null || logbookNotes == null)
                return;

            ClearChildren(logbookNotes);
            ClearChildren(logbookRows);
            string mapBlock = session.MapLogbookBlock();
            string messengers = session.MessengerReportsBlock();
            string heard = session.RumoursHeardBlock();
            string notes = session.RoadNotesBlock();
            float notesHeight = LogbookBlock(logbookNotes, "SarnsMap", mapBlock);
            if (!string.IsNullOrEmpty(messengers))
                notesHeight += LogbookBlock(logbookNotes, "MessengerReports", messengers);
            if (!string.IsNullOrEmpty(heard))
                notesHeight += LogbookBlock(logbookNotes, "RumoursHeard", heard);
            notesHeight += LogbookBlock(logbookNotes, "RoadNotes", notes) + 10f;
            PlaceLogbookTable(notesHeight);
            for (int i = 0; i < WorldIds.GoodCount; i++)
            {
                GoodId good = (GoodId)i;
                if (good == GoodId.Rations)
                    continue;
                var row = Child(logbookRows, good.ToString());
                row.gameObject.AddComponent<LayoutElement>().preferredHeight = 72f;
                var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                layout.spacing = 12f;
                layout.padding = new RectOffset(0, 0, 4, 4);
                layout.childAlignment = TextAnchor.MiddleCenter;
                layout.childControlWidth = true;
                layout.childControlHeight = true;
                layout.childForceExpandWidth = false;
                layout.childForceExpandHeight = true;
                LogbookIcon(row, good);
                TextMeshProUGUI goodName = ChartLabel(row, CaravanSession.GoodName(good), LogGoodW);
                goodName.raycastTarget = true;
                var goodTip = goodName.gameObject.AddComponent<HoverTooltip>();
                goodTip.SetText(EconomyCatalog.DecayTip(good));
                ChartLabel(row, LoggedBuyText(good), LogPriceW).color = LogInk(session.HasLoggedBuy(good));
                ChartLabel(row, LoggedSaleText(good), LogPriceW).color = LogInk(session.HasLoggedSale(good));
            }
        }

        float LogbookBlock(RectTransform parent, string name, string block)
        {
            int lines = LogbookLines(block);
            float height = lines * 28f + 8f;
            var row = Child(parent, name);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            TextMeshProUGUI text = Body(row, UiType.LogRow, TextAlignmentOptions.TopLeft);
            text.color = FrontUi.LogBody;
            text.text = block;
            Stretch(text.rectTransform);
            text.textWrappingMode = TextWrappingModes.Normal;
            return height;
        }

        static int LogbookLines(string block)
        {
            if (string.IsNullOrEmpty(block))
                return 1;
            const int perLine = 120;
            int lines = 1;
            int column = 0;
            for (int i = 0; i < block.Length; i++)
            {
                if (block[i] == '\n')
                {
                    lines++;
                    column = 0;
                    continue;
                }

                column++;
                if (column > perLine)
                {
                    lines++;
                    column = 1;
                }
            }

            return lines;
        }

        void PlaceLogbookTable(float notesHeight)
        {
            const float pagePad = 48f;
            const float dateH = 40f;
            const float headerH = 52f;
            if (notesHeight < 36f)
                notesHeight = 36f;
            if (logbookDate != null)
            {
                var dateBand = logbookDate.rectTransform.parent as RectTransform;
                if (dateBand != null)
                {
                    dateBand.anchorMin = new Vector2(0f, 1f);
                    dateBand.anchorMax = Vector2.one;
                    dateBand.pivot = new Vector2(0.5f, 1f);
                    dateBand.anchoredPosition = new Vector2(0f, -pagePad);
                    dateBand.sizeDelta = new Vector2(-pagePad * 2f, dateH);
                }
            }

            float belowDate = pagePad + dateH;
            if (logbookNotes != null)
            {
                logbookNotes.anchoredPosition = new Vector2(0f, -belowDate);
                logbookNotes.sizeDelta = new Vector2(-pagePad * 2f, notesHeight);
            }

            float headerY = -(belowDate + notesHeight);
            if (logbookHeader != null)
            {
                logbookHeader.anchoredPosition = new Vector2(0f, headerY);
                logbookHeader.sizeDelta = new Vector2(-pagePad * 2f, headerH);
            }

            if (logbookScroll != null)
            {
                logbookScroll.offsetMin = new Vector2(pagePad, pagePad);
                logbookScroll.offsetMax = new Vector2(-pagePad, headerY - headerH);
            }
        }

        static string BarSupply(float kit, string unit, string days)
        {
            return kit.ToString("0.#", CultureInfo.InvariantCulture) + " " + unit + " · " + days;
        }

        string LoggedBuyText(GoodId good)
        {
            if (!session.HasLoggedBuy(good))
                return "\u2014";
            return session.LoggedBuy(good) + " coin, " + CaravanSession.PlaceName(session.LoggedBuyPlace(good));
        }

        string LoggedSaleText(GoodId good)
        {
            if (!session.HasLoggedSale(good))
                return "\u2014";
            return session.LoggedSale(good) + " coin, " + CaravanSession.PlaceName(session.LoggedSalePlace(good));
        }

        static Color LogInk(bool filled)
        {
            return filled ? FrontUi.LogBody : FrontUi.LogSecondary;
        }

        TextMeshProUGUI ChartLabel(RectTransform parent, string label, float width)
        {
            var text = Body(parent, UiType.LogRow, TextAlignmentOptions.MidlineLeft);
            text.color = FrontUi.LogBody;
            text.text = label;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Overflow;
            var element = text.gameObject.AddComponent<LayoutElement>();
            element.preferredWidth = width;
            element.minWidth = width;
            return text;
        }

        string FillLabel(string verb, GoodId good, float held, float capacity)
        {
            if (held >= capacity - 0.0001f)
                return verb + " · full";
            if (session.StockOf(session.Dock, good) <= 0)
                return verb + " · none for sale";
            return verb + " · " + session.BuyCost(session.Dock, good) + " coin";
        }

        static string Amount(float value)
        {
            return value.ToString("0.#", CultureInfo.InvariantCulture);
        }

        void TintPace(Button button, bool selected)
        {
            if (button == null)
                return;
            DockMark mark = button.GetComponent<DockMark>();
            if (mark != null)
            {
                mark.SetChosen(selected);
                return;
            }

            if (button.transition == Selectable.Transition.SpriteSwap)
            {
                ButtonSkin.SetChosen(button, selected);
                return;
            }

            var label = button.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null && !label.richText)
                label.color = selected ? FrontUi.Gold : Ink;
            var colors = button.colors;
            colors.normalColor = selected ? ButtonHot : Color.white;
            button.colors = colors;
        }

        Button BarSeal(RectTransform parent, string label, UnityEngine.Events.UnityAction action, float labelSize = 0f)
        {
            var go = new GameObject(label, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.AddComponent<Image>();
            var button = go.AddComponent<Button>();
            button.onClick.AddListener(action);
            float size = labelSize > 0f ? labelSize : UiType.Body;
            float textW = Mathf.Ceil(label.Length * size * 0.62f);
            var element = go.AddComponent<LayoutElement>();
            element.preferredHeight = 64f;
            element.minWidth = 64f + textW;
            element.preferredWidth = element.minWidth;
            var row = go.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 0f;
            row.padding = new RectOffset(18, 18, 4, 4);
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;
            var text = Body(go.GetComponent<RectTransform>(), size, TextAlignmentOptions.Center);
            text.text = label;
            text.color = ButtonSkin.LabelNormal;
            Shade(text);
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            var textFit = text.gameObject.AddComponent<LayoutElement>();
            textFit.minWidth = textW;
            textFit.preferredWidth = textW;
            textFit.preferredHeight = 40f;
            ButtonSkin.ApplyWide(button);
            buttons.Add(button);
            return button;
        }

        Button TradeSeal(RectTransform parent, string label, UnityEngine.Events.UnityAction action)
        {
            var go = new GameObject(label, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.AddComponent<Image>();
            var button = go.AddComponent<Button>();
            button.onClick.AddListener(action);
            var element = go.AddComponent<LayoutElement>();
            element.preferredWidth = 130f;
            element.preferredHeight = 64f;
            var column = go.AddComponent<VerticalLayoutGroup>();
            column.padding = new RectOffset(8, 8, 8, 8);
            column.childAlignment = TextAnchor.MiddleCenter;
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = false;
            column.childForceExpandHeight = false;
            var text = Body(go.GetComponent<RectTransform>(), UiType.Trade, TextAlignmentOptions.Center);
            text.text = label;
            text.color = ButtonSkin.LabelNormal;
            Shade(text);
            text.raycastTarget = false;
            text.gameObject.AddComponent<LayoutElement>().preferredHeight = 32f;
            ButtonSkin.ApplyCompact(button);
            buttons.Add(button);
            return button;
        }

        Button MenuLine(RectTransform parent, string label, UnityEngine.Events.UnityAction action)
        {
            var go = new GameObject(label, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.sprite = quad;
            image.color = new Color(1f, 1f, 1f, 0.04f);
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = new Color(1f, 1f, 1f, 0.04f);
            colors.highlightedColor = new Color(0.88f, 0.89f, 0.94f, 0.28f);
            colors.pressedColor = new Color(0.55f, 0.54f, 0.62f, 0.45f);
            colors.selectedColor = new Color(1f, 1f, 1f, 0.04f);
            colors.disabledColor = ButtonOff;
            colors.fadeDuration = 0.05f;
            button.colors = colors;
            var nav = button.navigation;
            nav.mode = Navigation.Mode.None;
            button.navigation = nav;
            button.onClick.AddListener(action);
            var element = go.AddComponent<LayoutElement>();
            element.preferredHeight = 52f;
            var select = Child(go.GetComponent<RectTransform>(), "Select");
            Stretch(select);
            var selectImage = select.gameObject.AddComponent<Image>();
            Sprite line = Resources.Load<Sprite>("Ui/Locked/ui_shimmer_select_line");
            selectImage.sprite = line;
            selectImage.type = line != null ? Image.Type.Sliced : Image.Type.Simple;
            selectImage.pixelsPerUnitMultiplier = 1f;
            selectImage.raycastTarget = false;
            selectImage.color = new Color(1f, 1f, 1f, 0f);
            select.SetAsFirstSibling();
            var text = Body(go.GetComponent<RectTransform>(), UiType.Body, TextAlignmentOptions.MidlineLeft);
            text.text = label;
            text.color = Ink;
            text.raycastTarget = false;
            Stretch(text.rectTransform, 8f);
            buttons.Add(button);
            return button;
        }

        Button RoadRow(RectTransform parent, string label, UnityEngine.Events.UnityAction action)
        {
            Button button = BarSeal(parent, label, action);
            var element = button.GetComponent<LayoutElement>();
            element.minWidth = 0f;
            element.preferredWidth = 0f;
            element.flexibleWidth = 1f;
            element.preferredHeight = 72f;
            // A two-line outlook uses the spare. 56 still clears the one-line label.
            element.minHeight = 56f;
            var text = button.GetComponentInChildren<TextMeshProUGUI>();
            if (text != null)
            {
                text.overflowMode = TextOverflowModes.Ellipsis;
                text.textWrappingMode = TextWrappingModes.NoWrap;
                var textFit = text.GetComponent<LayoutElement>();
                if (textFit != null)
                {
                    textFit.minWidth = 0f;
                    textFit.flexibleWidth = 1f;
                }
            }

            ButtonSkin.Fit(button);
            return button;
        }

        void FitSeal(Button button, float width, float height)
        {
            SquareSeal(button, height);
            var element = button.GetComponent<LayoutElement>();
            if (element != null)
                element.preferredWidth = width;
            var rect = button.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(width, height);
            ButtonSkin.Fit(button);
        }

        Button Tab(RectTransform parent, string label, UnityEngine.Events.UnityAction action, bool compact = false)
        {
            var go = new GameObject(label, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.AddComponent<Image>();
            var button = go.AddComponent<Button>();
            button.onClick.AddListener(action);
            var element = go.AddComponent<LayoutElement>();
            element.preferredHeight = 64f;
            var text = Body(go.GetComponent<RectTransform>(), UiType.Body, TextAlignmentOptions.Center);
            text.text = label;
            text.color = ButtonSkin.LabelNormal;
            Shade(text);
            text.raycastTarget = false;
            var textRt = text.rectTransform;
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = new Vector2(16f, 2f);
            textRt.offsetMax = new Vector2(-16f, -2f);
            if (compact)
                ButtonSkin.ApplyCompact(button);
            else
                ButtonSkin.ApplyWide(button);
            buttons.Add(button);
            return button;
        }

        Button StackButton(RectTransform parent, string label, UnityEngine.Events.UnityAction action)
        {
            Button button = BarSeal(parent, label, action);
            var element = button.GetComponent<LayoutElement>();
            element.preferredHeight = 56f;
            element.minHeight = 56f;
            ButtonSkin.Fit(button);
            return button;
        }

        void ResizePlate(Button button, float width, float height)
        {
            if (button == null)
                return;
            var element = button.GetComponent<LayoutElement>();
            if (element == null)
                element = button.gameObject.AddComponent<LayoutElement>();
            element.preferredWidth = width;
            element.minWidth = width;
            element.preferredHeight = height;
            element.minHeight = height;
            element.flexibleWidth = 0f;
            var rect = button.GetComponent<RectTransform>();
            var row = button.GetComponent<HorizontalLayoutGroup>();
            if (height <= 44f && row != null)
                row.padding = new RectOffset(12, 12, 0, 0);
            TextMeshProUGUI text = button.GetComponentInChildren<TextMeshProUGUI>();
            if (text != null)
            {
                var textFit = text.GetComponent<LayoutElement>();
                if (textFit != null)
                {
                    float pad = row != null ? row.padding.horizontal : 0f;
                    if (textFit.preferredWidth + pad > width)
                        width = textFit.preferredWidth + pad;
                    textFit.preferredHeight = Mathf.Max(22f, height - 8f);
                }
            }

            element.preferredWidth = width;
            element.minWidth = width;
            rect.sizeDelta = new Vector2(width, height);

            ButtonSkin.Fit(button);
        }

        static void PadHit(Button button)
        {
            if (button == null)
                return;
            Image image = button.GetComponent<Image>();
            if (image != null)
                image.raycastPadding = new Vector4(0f, -8f, 0f, -8f);
        }

        static void MarkSortRow(Button button, bool selected)
        {
            if (button == null)
                return;
            Transform line = button.transform.Find("Select");
            if (line == null)
                return;
            Image image = line.GetComponent<Image>();
            if (image != null)
                image.color = selected ? Color.white : new Color(1f, 1f, 1f, 0f);
        }

        Button DockSeal(RectTransform parent, string label, string sealName, UnityEngine.Events.UnityAction action)
        {
            var go = new GameObject(label, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var button = go.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            var nav = button.navigation;
            nav.mode = Navigation.Mode.None;
            button.navigation = nav;
            button.onClick.AddListener(action);
            var element = go.AddComponent<LayoutElement>();
            element.preferredWidth = 250f;
            element.preferredHeight = 120f;
            var row = go.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 8f;
            row.padding = new RectOffset(4, 8, 0, 0);
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;

            var mark = Child(go.GetComponent<RectTransform>(), "Mark");
            var markFit = mark.gameObject.AddComponent<LayoutElement>();
            markFit.preferredWidth = 120f;
            markFit.preferredHeight = 120f;
            var sealRt = Child(mark, "Seal");
            var seal = sealRt.gameObject.AddComponent<Image>();
            seal.sprite = Resources.Load<Sprite>("Ui/Locked/Seals/" + sealName);
            seal.type = Image.Type.Simple;
            seal.preserveAspect = true;
            seal.raycastTarget = true;
            seal.alphaHitTestMinimumThreshold = 0.5f;
            sealRt.anchorMin = new Vector2(0.5f, 0.5f);
            sealRt.anchorMax = new Vector2(0.5f, 0.5f);
            sealRt.pivot = new Vector2(0.5f, 0.5f);
            sealRt.sizeDelta = new Vector2(110f, 112f);
            sealRt.anchoredPosition = Vector2.zero;
            sealRt.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Image selectLine = SealChrome(mark, "SelectLine", "Ui/Locked/ui_shimmer_select_line", new Vector2(110f, 12f), new Vector2(0f, -54f), new Vector2(0.5f, 0f), true);

            var text = Body(go.GetComponent<RectTransform>(), UiType.Tab, TextAlignmentOptions.MidlineLeft);
            text.text = label;
            text.color = ButtonSkin.LabelNormal;
            text.raycastTarget = true;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            var textFit = text.gameObject.AddComponent<LayoutElement>();
            textFit.preferredWidth = 110f;
            textFit.preferredHeight = 36f;
            button.targetGraphic = seal;
            go.AddComponent<DockMark>().Bind(seal, text, selectLine);
            buttons.Add(button);
            return button;
        }

        static Image SealChrome(RectTransform parent, string name, string resource, Vector2 size, Vector2 position, Vector2 pivot, bool fillCenter)
        {
            var rect = Child(parent, name);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = pivot;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            var image = rect.gameObject.AddComponent<Image>();
            Sprite sprite = Resources.Load<Sprite>(resource);
            image.sprite = sprite;
            image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            image.fillCenter = fillCenter;
            image.raycastTarget = false;
            image.color = Color.white;
            image.pixelsPerUnitMultiplier = 1f;
            rect.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            image.gameObject.SetActive(false);
            return image;
        }

        void PlaceTavernKit(bool kharun)
        {
            if (tavernKit == null)
                return;
            if (kharun)
            {
                tavernKit.anchorMin = new Vector2(0f, 0f);
                tavernKit.anchorMax = new Vector2(0f, 1f);
                tavernKit.pivot = new Vector2(0f, 0.5f);
                tavernKit.anchoredPosition = Vector2.zero;
                tavernKit.offsetMin = new Vector2(FrameGap, FrameGap);
                tavernKit.offsetMax = new Vector2(FrameGap + 420f, -FrameGap);
                if (tavernBoard != null)
                {
                    var board = tavernBoard.GetComponent<RectTransform>();
                    board.anchorMin = Vector2.zero;
                    board.anchorMax = Vector2.one;
                    board.pivot = new Vector2(0.5f, 0.5f);
                    board.offsetMin = new Vector2(FrameGap + 436f + QuietWidth + QuietGap, FrameGap);
                    board.offsetMax = new Vector2(-FrameGap, -FrameGap);
                }

                PlaceQuietTrade(true);
                return;
            }

            PlaceQuietTrade(false);

            tavernKit.anchorMin = new Vector2(0.5f, 0.5f);
            tavernKit.anchorMax = new Vector2(0.5f, 0.5f);
            tavernKit.pivot = new Vector2(0.5f, 0.5f);
            tavernKit.anchoredPosition = Vector2.zero;
            tavernKit.sizeDelta = new Vector2(520f, 560f);
            bool city = session != null && EconomyCatalog.IsCity(session.Dock);
            if (tavernBoard != null && city)
            {
                var board = tavernBoard.GetComponent<RectTransform>();
                board.anchorMin = new Vector2(1f, 0f);
                board.anchorMax = new Vector2(1f, 1f);
                board.pivot = new Vector2(1f, 0.5f);
                board.offsetMin = new Vector2(-(FrameGap + 420f), FrameGap);
                board.offsetMax = new Vector2(-FrameGap, -FrameGap);
            }
        }

        Button CardButton(RectTransform parent, string label, Vector2 position, UnityEngine.Events.UnityAction action)
        {
            var button = Tab(parent, label, action);
            var rect = button.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(280f, 110f);
            var element = button.GetComponent<LayoutElement>();
            if (element != null)
                element.ignoreLayout = true;
            return button;
        }

        static void FitLine(TextMeshProUGUI text, float maxSize)
        {
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.enableAutoSizing = true;
            text.fontSizeMin = UiType.Small;
            text.fontSizeMax = maxSize;
        }

        void PressSocialize()
        {
            session.TrySocialize();
        }

        void PressHaggle()
        {
            session.TryHaggle();
        }

        void PressScout()
        {
            if (!roadLit || sarnRoadLit || session == null)
                return;
            if (!session.TryScoutMarket(pendingDest))
                return;
            OpenSwift();
        }

        void PressForage()
        {
            session.TryForage();
        }

        void BuildActionPips(RectTransform cluster)
        {
            int count = GameConfig.Actions.maxPoints;
            if (count < 1)
                count = 4;
            actionPipFull = Resources.Load<Sprite>("Ui/ui_action_point");
            actionPipSpent = Resources.Load<Sprite>("Ui/ui_action_point_spent");
            actionPipArt = actionPipFull != null && actionPipSpent != null;
            if (!actionPipArt)
            {
                actionPipFull = ActionDisc();
                actionPipSpent = actionPipFull;
            }

            var pips = Child(cluster, "ActionPoints");
            var pipFit = pips.gameObject.AddComponent<LayoutElement>();
            pipFit.preferredWidth = count * 22f + Mathf.Max(0, count - 1) * 2f;
            pipFit.minWidth = pipFit.preferredWidth;
            pipFit.preferredHeight = 32f;
            pipFit.flexibleWidth = 0f;
            var row = pips.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 2f;
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;
            actionPips = new Image[count];
            for (int i = 0; i < count; i++)
            {
                var pip = Child(pips, "Pip");
                var image = pip.gameObject.AddComponent<Image>();
                image.sprite = actionPipFull;
                image.preserveAspect = true;
                image.raycastTarget = false;
                var fit = pip.gameObject.AddComponent<LayoutElement>();
                fit.preferredWidth = 22f;
                fit.preferredHeight = 22f;
                actionPips[i] = image;
            }
        }

        void PaintActionPoints()
        {
            if (actionPips == null || session == null)
                return;
            int have = session.ActionPoints;
            for (int i = 0; i < actionPips.Length; i++)
            {
                Image pip = actionPips[i];
                if (pip == null)
                    continue;
                bool filled = i < have;
                pip.sprite = filled || actionPipSpent == null ? actionPipFull : actionPipSpent;
                if (actionPipArt)
                    pip.color = Color.white;
                else
                    pip.color = filled ? FrontUi.Gold : new Color(0.62f, 0.54f, 0.40f, 0.38f);
            }
        }

        void ApplyRoadChrome(bool road)
        {
            if (topBar == null)
                return;
            roadBarOn = road;
            float height = road ? TravelRoad.TravelBar : TopBarHeight;
            TopStrip(topBar, height);
            if (topBarImage != null)
                FrontUi.HideBar(topBarImage, height);
            if (barContent != null)
            {
                FrontUi.HideBarContent(height, out float contentLeft, out float contentRight, out float contentTop, out float contentBottom);
                barContent.offsetMin = new Vector2(contentLeft, contentBottom);
                barContent.offsetMax = new Vector2(-contentRight, -contentTop);
            }
            float below = -(height + UiType.Gap);
            if (logbookRoot != null)
                logbookRoot.offsetMax = new Vector2(-UiType.Gap, below);
            if (loreRoot != null)
                loreRoot.offsetMax = new Vector2(-UiType.Gap, below);
            if (dock != null)
                dock.offsetMax = new Vector2(dock.offsetMax.x, -height);
            if (travel != null)
                travel.offsetMax = new Vector2(travel.offsetMax.x, -height);
            LayoutBarBands();
        }

        void LayoutBarBands()
        {
            if (placeText == null || clockText == null || resourceCluster == null)
                return;
            if (barContent != null && topBar != null)
            {
                float height = topBar.rect.height > 8f ? topBar.rect.height : (roadBarOn ? TravelRoad.TravelBar : TopBarHeight);
                FrontUi.HideBarContent(height, out float contentLeft, out float contentRight, out float contentTop, out float contentBottom);
                barContent.offsetMin = new Vector2(contentLeft, contentBottom);
                barContent.offsetMax = new Vector2(-contentRight, -contentTop);
            }

            placeText.rectTransform.offsetMin = Vector2.zero;
            placeText.rectTransform.offsetMax = Vector2.zero;
            clockText.rectTransform.offsetMin = Vector2.zero;
            clockText.rectTransform.offsetMax = Vector2.zero;
            resourceCluster.offsetMin = Vector2.zero;
            resourceCluster.offsetMax = Vector2.zero;

            barFitWidth = -1f;
            FitTopBar();
        }

        // The bone caps stay a fixed fraction of the bar. The row is right-aligned, so a row wider than the hide spills past the right cap.
        void FitTopBar()
        {
            if (topBar == null || resourceCluster == null || placeText == null)
                return;
            float width = barContent != null ? barContent.rect.width : topBar.rect.width;
            float height = barContent != null ? barContent.rect.height : topBar.rect.height;
            if (width < 8f || height < 8f)
                return;

            var row = resourceCluster.GetComponent<HorizontalLayoutGroup>();
            float items = 0f;
            int count = 0;
            for (int i = 0; i < resourceCluster.childCount; i++)
            {
                var child = resourceCluster.GetChild(i) as RectTransform;
                if (child == null || !child.gameObject.activeInHierarchy)
                    continue;
                items += LayoutUtility.GetPreferredWidth(child);
                count++;
            }

            float chrome = 0f;
            if (row != null)
            {
                if (row.spacing > 2f)
                    row.spacing = 2f;
                chrome = row.padding.horizontal + row.spacing * Mathf.Max(0, count - 1);
            }

            float available = width * (resourceCluster.anchorMax.x - resourceCluster.anchorMin.x)
                + resourceCluster.offsetMax.x
                - resourceCluster.offsetMin.x;
            float room = available - chrome - 2f;
            float scale = 1f;
            if (items > 1f && room < items)
                scale = room / items;
            if (height > 1f && height < 40f)
                scale = Mathf.Min(scale, height / 40f);
            if (scale > 1f)
                scale = 1f;
            if (scale < 0.5f)
                scale = 0.5f;
            bool changed = Mathf.Abs(barFitWidth - width) > 0.5f
                || Mathf.Abs(barFitHeight - height) > 0.5f
                || Mathf.Abs(barFitScale - scale) > 0.002f;
            if (!changed)
                return;
            barFitWidth = width;
            barFitHeight = height;
            barFitScale = scale;
            var fitted = new Vector3(scale, scale, 1f);
            for (int i = 0; i < resourceCluster.childCount; i++)
            {
                var child = resourceCluster.GetChild(i) as RectTransform;
                if (child == null || !child.gameObject.activeInHierarchy)
                    continue;
                child.localScale = fitted;
            }

            if (row != null)
            {
                row.childScaleWidth = true;
                row.childScaleHeight = true;
            }

            LayoutRebuilder.MarkLayoutForRebuild(resourceCluster);
        }

        static Sprite actionDisc;

        static Sprite ActionDisc()
        {
            if (actionDisc != null)
                return actionDisc;
            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            float radius = (size - 1) * 0.5f;
            var center = new Vector2(radius, radius);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), center);
                    float alpha = Mathf.Clamp01(radius - distance + 0.5f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(false);
            texture.hideFlags = HideFlags.HideAndDontSave;
            actionDisc = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
            actionDisc.hideFlags = HideFlags.HideAndDontSave;
            return actionDisc;
        }

        TextMeshProUGUI HudText(RectTransform parent, float width, TextAlignmentOptions alignment)
        {
            var text = Body(parent, UiType.Hud, alignment);
            var element = text.gameObject.AddComponent<LayoutElement>();
            element.preferredWidth = width;
            return text;
        }

        TextMeshProUGUI Body(RectTransform parent, float size, TextAlignmentOptions alignment)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<TextMeshProUGUI>();
            text.font = size == UiType.Header ? FrontArt.Display() : font;
            text.fontSize = Mathf.Max(size, UiType.Small);
            text.color = Ink;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
            return text;
        }

        RectTransform Overlay(RectTransform parent, string name, Vector2 size, int sort)
        {
            var image = ImageOn(Child(parent, name), Panel, true);
            image.rectTransform.sizeDelta = size;
            if (sort > 0)
                RaiseCanvas(image.gameObject, sort);
            return image.rectTransform;
        }

        Image ImageOn(RectTransform rect, Color color, bool raycast)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = quad;
            image.color = color;
            image.raycastTarget = raycast;
            return image;
        }

        static RectTransform Child(RectTransform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        static void Stretch(RectTransform rect, float inset)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }

        // The apartment picture is the whole 1920 by 1080 screen. The house page sits in the body, so the rect reaches the canvas edges.
        static void PlaceHouseFullscreen(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(0f, -(ContentBottom - FrameGap));
            rect.offsetMax = new Vector2(0f, TopBarHeight);
        }

        static void FitGroundCover(RectTransform plate)
        {
            plate.anchorMin = new Vector2(0f, 1f);
            plate.anchorMax = new Vector2(1f, 1f);
            plate.pivot = new Vector2(0.5f, 1f);
            plate.anchoredPosition = new Vector2(0f, SceneTuck);
            plate.sizeDelta = new Vector2(0f, 1080f + GroundOverscan + SceneTuck);
        }

        static void FillBelowBar(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = new Vector2(0f, -TopBarHeight);
        }

        static void TopStrip(RectTransform rect, float height)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(0f, height);
            rect.anchoredPosition = Vector2.zero;
        }

        static void BottomStrip(RectTransform rect, float height)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.sizeDelta = new Vector2(0f, height);
            rect.anchoredPosition = Vector2.zero;
        }

        static void Center(RectTransform rect, Vector2 size)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = Vector2.zero;
        }

        static Canvas RaiseCanvas(GameObject go, int sort)
        {
            var canvas = go.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = sort;
            canvas.additionalShaderChannels = ExtraChannels();
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        static AdditionalCanvasShaderChannels ExtraChannels()
        {
            return AdditionalCanvasShaderChannels.TexCoord1
                | AdditionalCanvasShaderChannels.Normal
                | AdditionalCanvasShaderChannels.Tangent;
        }

        static Sprite MakeSprite(bool circle)
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float radius = size * 0.48f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), center);
                    float alpha = circle ? Mathf.Clamp01(radius - dist) : 1f;
                    if (circle && dist > radius - 3f && dist <= radius)
                        texture.SetPixel(x, y, new Color(0.25f, 0.14f, 0.08f, alpha));
                    else
                        texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 64f);
        }

        static Sprite MakeRing()
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float outer = size * 0.46f;
            float inner = size * 0.30f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), center);
                    float alpha = 0f;
                    if (dist <= outer && dist >= inner)
                        alpha = 1f;
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 64f);
        }

        void LogbookIcon(RectTransform row, GoodId good)
        {
            var slot = Child(row, "Icon");
            var element = slot.gameObject.AddComponent<LayoutElement>();
            element.preferredWidth = 48f;
            element.preferredHeight = 44f;
            CellFace(slot, false);
            Texture2D texture = Resources.Load<Texture2D>("Goods/" + good);
            if (texture != null)
                GoodsPicture(slot, texture);
        }

        Image DocumentOn(RectTransform rect, bool raycast)
        {
            Sprite slate = Resources.Load<Sprite>("Ui/Locked/ui_palestone_slate");
            Image image = SheetOn(rect, slate, raycast);
            image.type = slate != null ? Image.Type.Sliced : Image.Type.Simple;
            image.pixelsPerUnitMultiplier = 1f;
            return image;
        }

        Image DarkBar(RectTransform rect, bool raycast)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = quad;
            image.color = Bar;
            image.raycastTarget = raycast;
            return image;
        }

        Image FrameSheet(RectTransform rect, bool raycast)
        {
            Image sheet = FrontUi.FrameSheet(rect);
            sheet.raycastTarget = raycast;
            return sheet;
        }

        static void Shade(TextMeshProUGUI text)
        {
            if (text == null)
                return;
            var shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = UiType.Shade;
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
        }

        Image SheetOn(RectTransform rect, Sprite sprite, bool raycast)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite != null ? sprite : quad;
            image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            image.fillCenter = true;
            image.color = Color.white;
            image.raycastTarget = raycast;
            return image;
        }

        void SquareSeal(Button button, float height)
        {
            if (button == null)
                return;
            var element = button.GetComponent<LayoutElement>();
            if (element == null)
                element = button.gameObject.AddComponent<LayoutElement>();
            var image = button.GetComponent<Image>();
            float aspect = 1f;
            if (image != null && image.type != Image.Type.Sliced && image.sprite != null && image.sprite.rect.height > 1f)
                aspect = image.sprite.rect.width / image.sprite.rect.height;
            element.preferredHeight = height;
            element.preferredWidth = height * aspect;
            element.flexibleWidth = 0f;
            var rect = button.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(height * aspect, height);
        }

        void HudIcon(RectTransform parent, Sprite sprite, float size)
        {
            var go = new GameObject("Icon", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.sprite = sprite != null ? sprite : quad;
            image.preserveAspect = true;
            image.raycastTarget = false;
            var element = go.AddComponent<LayoutElement>();
            element.preferredWidth = size;
            element.minWidth = size;
            element.preferredHeight = size;
            element.flexibleWidth = 0f;
        }

        Image CellFace(RectTransform rect, bool selected, GoodId? roleGood = null)
        {
            ApprovedArt art = ApprovedArt.Load();
            Sprite sprite = null;
            if (art != null)
                sprite = selected && art.goodsCellSelected != null ? art.goodsCellSelected : art.goodsCell;
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite != null ? sprite : quad;
            image.type = Image.Type.Simple;
            image.preserveAspect = sprite != null;
            image.color = Color.white;
            image.raycastTarget = false;
            if (roleGood.HasValue)
                RoleBorder(rect, sprite != null ? sprite : quad, roleGood.Value);
            return image;
        }

        void RoleBorder(RectTransform rect, Sprite face, GoodId good)
        {
            if (session == null)
                return;
            LocalRoleKind role = EconomyCatalog.LocalRole(session.Dock, good);
            if (role == LocalRoleKind.None)
                return;

            Color tint = RoleTint(role);
            var edgeGo = new GameObject("RoleEdge", typeof(RectTransform));
            edgeGo.transform.SetParent(rect, false);
            var edgeRt = edgeGo.GetComponent<RectTransform>();
            edgeRt.anchorMin = Vector2.zero;
            edgeRt.anchorMax = Vector2.one;
            edgeRt.offsetMin = Vector2.zero;
            edgeRt.offsetMax = Vector2.zero;
            float aspect = 1f;
            if (face != null && face.rect.height > 1f)
                aspect = face.rect.width / face.rect.height;
            var fitter = edgeGo.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = aspect;
            edgeGo.AddComponent<LayoutElement>().ignoreLayout = true;
            // The shimmer edge sprite is a dark line, so a tint on it stays dark.
            // Four white bars take the role colour.
            RoleBar(edgeRt, true, true, tint);
            RoleBar(edgeRt, true, false, tint);
            RoleBar(edgeRt, false, false, tint);
            RoleBar(edgeRt, false, true, tint);
            edgeGo.transform.SetAsFirstSibling();
        }

        void RoleBar(RectTransform parent, bool horizontal, bool end, Color tint)
        {
            var go = new GameObject(horizontal ? (end ? "Top" : "Bottom") : (end ? "Right" : "Left"), typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var bar = go.GetComponent<RectTransform>();
            if (horizontal)
            {
                bar.anchorMin = new Vector2(0f, end ? 1f : 0f);
                bar.anchorMax = new Vector2(1f, end ? 1f : 0f);
                bar.pivot = new Vector2(0.5f, end ? 1f : 0f);
                bar.sizeDelta = new Vector2(0f, 3f);
            }
            else
            {
                bar.anchorMin = new Vector2(end ? 1f : 0f, 0f);
                bar.anchorMax = new Vector2(end ? 1f : 0f, 1f);
                bar.pivot = new Vector2(end ? 1f : 0f, 0.5f);
                bar.sizeDelta = new Vector2(3f, 0f);
            }

            bar.anchoredPosition = Vector2.zero;
            var image = go.AddComponent<Image>();
            image.sprite = quad;
            image.color = tint;
            image.raycastTarget = false;
        }

        static Color RoleTint(LocalRoleKind role)
        {
            const float alpha = 0.8f;
            switch (role)
            {
                case LocalRoleKind.MadeHere:
                    return new Color(200f / 255f, 146f / 255f, 62f / 255f, alpha);
                case LocalRoleKind.NeededHere:
                    return new Color(138f / 255f, 154f / 255f, 107f / 255f, alpha);
                case LocalRoleKind.Contraband:
                    return new Color(158f / 255f, 75f / 255f, 58f / 255f, alpha);
                default:
                    return Color.clear;
            }
        }

        RawImage GoodsPicture(RectTransform parent, Texture2D texture)
        {
            var picture = Child(parent, "Icon");
            picture.anchorMin = new Vector2(0.18f, 0.18f);
            picture.anchorMax = new Vector2(0.82f, 0.82f);
            picture.offsetMin = Vector2.zero;
            picture.offsetMax = Vector2.zero;
            var raw = picture.gameObject.AddComponent<RawImage>();
            raw.texture = texture;
            raw.color = texture != null ? Color.white : Color.clear;
            raw.raycastTarget = false;
            var fit = picture.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = texture != null ? texture.width / (float)Mathf.Max(texture.height, 1) : 1f;
            return raw;
        }

        Texture2D BackdropFor(PlaceId place)
        {
            Texture2D city = CityGround(place);
            if (city != null)
                return city;
            ApprovedArt art = ApprovedArt.Load();
            Texture2D shared = art != null ? art.settlementGeneric : null;
            if (shared != null)
                return shared;
            return FrontArt.SettlementDesert();
        }

        Texture2D CityGround(PlaceId place)
        {
            if (!cityGroundsLoaded)
            {
                cityGroundsLoaded = true;
                zamathGround = Resources.Load<Texture2D>("Ui/Locations/bg_city_zamath");
                thalorGround = Resources.Load<Texture2D>("Ui/Locations/bg_city_thalor");
                veytharGround = Resources.Load<Texture2D>("Ui/Locations/bg_city_veythar");
                ghorathGround = Resources.Load<Texture2D>("Ui/Locations/bg_city_ghorath");
            }

            switch (place)
            {
                case PlaceId.Zamath: return zamathGround;
                case PlaceId.Thalor: return thalorGround;
                case PlaceId.Veythar: return veytharGround;
                case PlaceId.Ghorath: return ghorathGround;
                default: return null;
            }
        }

        void ApplyGround(PlaceId place)
        {
            if (groundImage == null)
                return;
            bool settlement = session == null || !session.Traveling;
            Texture2D plate = settlement ? BackdropFor(place) : null;
            groundImage.texture = plate;
            groundImage.color = plate != null ? Color.white : LoreEdgeInk;
        }

#if UNITY_EDITOR
        bool shotSeeded;
        bool travelRoadShot;
        bool roadPushed;
        bool roadFlagPlanted;
        bool rivalPassHeld;
        bool eventCardShot;
        bool eventCardPushed;
        bool eventApShot;
        bool eventApPushed;
        string eventApId;
        bool campShotReady;
        bool resumeShotReady;
        bool roadPictureSnap;

        public bool ShotMapReady => mapImage != null && mapImage.texture != null;

        // Trailer remake, editor-only. The road picture has to be up before the recorder starts.
        public bool TrailerPictureReady
        {
            get
            {
                if (!ShotMapReady)
                    return false;
                if (session != null && session.Traveling && WantSideScroller())
                    return travelDemo != null && travelDemo.PictureShown;
                return true;
            }
        }

        public void ShotSkipIntro()
        {
            introOpen = false;
            DismissHintForShot();
            Redraw();
        }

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
                if (WantTavernEntry())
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
            shotGoodTip = id == "market-buy";
            shotHaggleTip = id == "market-empty";
            shotPatronTip = id == "ridgewatch";
            shotScoutTip = id == "travel";
            shotNpcTip = id == "travel-npcs" ? 0 : -1;
            shotStore = id.StartsWith("store-") || id.StartsWith("juice-");
            if (shotStore)
            {
                shotGoodTip = false;
                shotHaggleTip = false;
                shotPatronTip = false;
                shotScoutTip = false;
                shotNpcTip = -1;
            }

            HoverTooltip.SuppressPointer = true;
            HideHover();
            switch (id)
            {
                case "market":
                    return ShotCleanMarket();
                case "tavern-zamath":
                    return ShotCityTavern(PlaceId.Zamath);
                case "gates":
                    return ShotCleanGates();
                case "stables":
                    return ShotCleanStables();
                case "house":
                    return ShotCleanHouse();
                case "road-day":
                    return ShotCleanRoad(13.5f, false, false);
                case "road-storm":
                    return ShotCleanRoad(13.5f, true, false);
                case "road-night":
                    return ShotCleanRoad(21f, false, false);
                case "event-card":
                    return ShotCleanRoad(13.5f, false, true);
                case "seed":
                    ShotClearOverlays();
                    if (!shotSeeded)
                    {
                        session.ShotPinRun();
                        session.ShotSeed();
                        shotSeeded = true;
                    }

                    FinishShot();
                    return session.CargoCount > 0 && !introOpen;
                case "intro":
                    ShotClearOverlays();
                    page = Page.House;
                    introOpen = true;
                    FinishShot();
                    return introOpen && page == Page.House && introRoot != null && introRoot.gameObject.activeSelf;
                case "factor-hint":
                    return ShotFactorHint();
                case "market-empty":
                    ShotMarket(false, false, false);
                    return page == Page.Market && !shopSelected && wagonPick < 0 && !sortMenuOpen;
                case "market-buy":
                    ShotMarket(true, false, false);
                    return shopSelected && wagonPick < 0;
                case "market-wagon":
                    if (session.CargoCount < 1)
                        return false;
                    ShotMarket(false, true, false);
                    return wagonPick == 0;
                case "market-sort":
                    ShotMarket(false, false, true);
                    return sortMenuOpen && page == Page.Market;
                case "ridgewatch":
                    ShotClearOverlays();
                    if (session.Dock != PlaceId.Ridgewatch || session.Traveling)
                        session.ShotDockAt(PlaceId.Ridgewatch);
                    page = Page.Market;
                    FinishShot();
                    return session.Dock == PlaceId.Ridgewatch && !session.Traveling;
                case "inn":
                    return ShotPlaza(PlazaSpot.Tavern, false, false);
                case "tavern":
                    return ShotPlaza(PlazaSpot.Tavern, false, false);
                case "tavern-rumours":
                    return ShotPlaza(PlazaSpot.Tavern, false, false);
                case "lore-notice":
                    ShotClearOverlays();
                    if (session.Dock != PlaceId.Kharun || session.Traveling)
                        session.ShotDockAt(PlaceId.Kharun);
                    page = Page.Market;
                    ShowLoreNotice(false, (int)GoodId.LivingLumber, true);
                    FinishShot();
                    return loreNoticeRoot != null
                        && loreNoticeRoot.activeSelf
                        && loreNoticeName != null
                        && loreNoticeName.text == "Living Lumber";
                case "logbook":
                    ShotClearOverlays();
                    session.ShotOwnPieces(1, false);
                    session.ShotPlantLogNotes();
                    page = Page.Market;
                    logbookOpen = true;
                    FinishShot();
                    return logbookOpen
                        && session.MapLogbookBlock().Contains("Sarn Heirloom ·")
                        && session.MessengerReportsBlock().Contains("Sand swift")
                        && !string.IsNullOrEmpty(session.RumoursHeardBlock());
                case "lore-goods":
                    return ShotLoreBook(false);
                case "lore-places":
                    return ShotLoreBook(true);
                case "options":
                    ShotClearOverlays();
                    page = Page.Market;
                    optionsOpen = true;
                    optionsPage = false;
                    FinishShot();
                    return optionsOpen && !optionsPage;
                case "travel":
                    return ShotPlaza(PlazaSpot.Gates, true, false);
                case "road":
                    return ShotPlaza(PlazaSpot.Gates, true, false);
                case "depart":
                    ShotClearOverlays();
                    if (!session.Traveling)
                    {
                        if (!session.ShotDepartPaused(PlaceId.Draven))
                            return false;
                    }

                    page = Page.Plaza;
                    plazaSpot = PlazaSpot.Gates;
                    FinishShot();
                    return session.Traveling && session.Pace == 0 && session.TravelDistance <= 0.000001f;
                case "encounter":
                    ShotClearOverlays();
                    if (!session.Traveling)
                    {
                        if (!session.ShotDepartPaused(PlaceId.Draven))
                            return false;
                    }

                    session.ShotEncounter("CA-03");
                    page = Page.Plaza;
                    plazaSpot = PlazaSpot.Gates;
                    FinishShot();
                    return session.EncounterPending && !session.EncounterResolved && session.EncounterId == "CA-03";
                case "camp":
                    return ShotRoadCamp(false);
                case "resume":
                    return ShotRoadCamp(true);
                case "supplies-hud":
                    ShotClearOverlays();
                    if (session.Traveling || session.Dock != PlaceId.Kharun)
                        session.ShotDockAt(PlaceId.Kharun);
                    session.SetKit(session.KitWaterCapacity, session.KitRationCapacity);
                    session.ShotCargoWaterSkin();
                    page = Page.Market;
                    FinishShot();
                    return page == Page.Market && session.CargoOf(GoodId.Water) >= 1 && !session.Traveling;
                case "skins-low":
                    ShotClearOverlays();
                    if (!session.Traveling)
                    {
                        if (!session.ShotDepartPaused(PlaceId.Draven))
                            return false;
                    }

                    session.ShotDropDrinkPacks();
                    session.SetKit(3.5f, 1.4f);
                    session.ShotOpenCritical();
                    page = Page.Plaza;
                    plazaSpot = PlazaSpot.Gates;
                    FinishShot();
                    return session.CriticalPending && session.Traveling;
                case "departure-short":
                    ShotClearOverlays();
                    if (!session.Traveling)
                    {
                        if (!session.ShotDepartPaused(PlaceId.Draven))
                            return false;
                    }

                    shotDeparture = true;
                    shotDepartureTitle = "You'll run dry";
                    shotDepartureBody = "You'll run dry before Brineford. Take 1 more skins of water and 1 more ration bundles.";
                    departureFromCamp = false;
                    departureOpen = true;
                    page = Page.Plaza;
                    plazaSpot = PlazaSpot.Gates;
                    FinishShot();
                    return departureOpen && session.Traveling;
                case "rescue":
                    ShotClearOverlays();
                    if (!session.Traveling)
                    {
                        if (!session.ShotDepartPaused(PlaceId.Draven))
                            return false;
                    }

                    session.ShotOpenDeath();
                    page = Page.Plaza;
                    plazaSpot = PlazaSpot.Gates;
                    FinishShot();
                    return session.DeathPending && session.RescueTitle == "Dry";
                case "standing-ranks":
                    ShotClearOverlays();
                    if (session.Traveling || session.Dock != PlaceId.Kharun)
                        session.ShotDockAt(PlaceId.Kharun);
                    session.SetKharunPoints(540f);
                    page = Page.Market;
                    FinishShot();
                    return page == Page.Market
                        && standingText != null
                        && standingText.text.Contains("Kharûn")
                        && standingText.text.Contains("Rank 5")
                        && standingText.text.Contains("40 / 100")
                        && !StandingToastVisible();
                case "standing-rankup":
                    ShotClearOverlays();
                    if (session.Traveling || session.Dock != PlaceId.Kharun)
                        session.ShotDockAt(PlaceId.Kharun);
                    session.SetKharunPoints(100f);
                    page = Page.Market;
                    ShowStandingToast("Your standing with House Kharûn has risen to rank 1.");
                    standingToastHold = true;
                    FinishShot();
                    return page == Page.Market
                        && StandingToastVisible()
                        && standingToast.text == "Your standing with House Kharûn has risen to rank 1.";
                case "tavern-locked":
                    return ShotTavernLocked();
                case "tavern-buy":
                    return ShotTavernBuy();
                case "tavern-owned":
                    return ShotTavernOwned();
                case "tavern-leaf":
                    return ShotTavernLeaf();
                case "westmark-gate":
                    return ShotWestmarkGate();
                case "sarns-rest":
                    return ShotSarnsRest();
                case "end-screen":
                    return ShotEndScreen();
                case "tavern-agents":
                    return ShotTavernAgents();
                case "tavern-agents-hired":
                    return ShotTavernAgentsHired();
                case "tavern-park":
                    return ShotTavernPark();
                case "tavern-entry":
                    return ShotTavernEntry();
                case "sarns-rest-locked":
                    return ShotSarnsRestLocked();
                case "city-zamath":
                    return ShotCityTavern(PlaceId.Zamath);
                case "city-thalor":
                    return ShotCityTavern(PlaceId.Thalor);
                case "city-veythar":
                    return ShotCityTavern(PlaceId.Veythar);
                case "city-ghorath":
                    return ShotCityTavern(PlaceId.Ghorath);
                case "map-sandstorm":
                    return ShotMapWeather(WeatherKind.Sandstorm);
                case "map-heat":
                    return ShotMapWeather(WeatherKind.Heat);
                case "gates-storm":
                    return ShotGatesStorm();
                case "travel-duzhu":
                    return ShotMountedTravel(2);
                case "travel-pincer":
                    return ShotMountedTravel(3);
                case "travel-npcs":
                    return ShotNpcTokens();
                case "travel-road":
                    return ShotTravelRoad();
                case "travel-dawn":
                    return ShotTravelAt(5.5f);
                case "travel-midday":
                    return ShotTravelAt(13.5f);
                case "travel-dusk":
                    return ShotTravelAt(17.5f);
                case "travel-night":
                    return ShotTravelAt(21f);
                case "travel-rival":
                    return ShotRivalPass();
                case "travel-draven":
                    return ShotTravelDraven();
                case "travel-flag":
                    return ShotTravelFlag();
                case "travel-pace":
                    return ShotTravelPace();
                case "agent-escorts-one":
                    return ShotAgentEscorts(false);
                case "agent-escorts-two":
                    return ShotAgentEscorts(true);
                case "weather-storm-a":
                    return ShotWeatherStorm(false);
                case "weather-storm-b":
                    return ShotWeatherStorm(true);
                case "road-panel-full":
                    return ShotRoadPanel("full");
                case "road-panel-storm":
                    return ShotRoadPanel("storm");
                case "road-panel-empty":
                    return ShotRoadPanel("empty");
                case "event-ap-paid":
                    return ShotEventApPaid();
                case "event-ap-none":
                    return ShotEventApNone();
                case "event-ap-guard":
                    return ShotEventApGuard();
                case "sand-swift":
                    return ShotSandSwift();
                case "speaker-intro":
                    return ShotSpeakerIntro();
                case "speaker-repeat":
                    return ShotSpeakerRepeat();
                case "speaker-tavern-keeper":
                    return ShotSpeakerKeeper();
                case "store-market-buy":
                    return ShotStoreMarketBuy();
                case "store-market-sell":
                    return ShotStoreMarketSell();
                case "juice-buy-stack":
                    return ShotJuiceBuyStack();
                case "juice-sale-profit":
                    return ShotJuiceSaleProfit();
                case "juice-sale-loss":
                    return ShotJuiceSaleLoss();
                case "store-living-lumber":
                    return ShotStoreLivingLumber();
                case "store-tavern-agents":
                    return ShotStoreTavernAgents();
                case "store-tavern-rumours":
                    return ShotStoreTavernRumours();
                case "store-gates-route":
                    return ShotStoreGatesRoute();
                case "store-road-day-riders":
                    return ShotStoreRoadDayRiders();
                case "store-rival-pass":
                    return ShotStoreRivalPass();
                case "store-stables":
                    return ShotStoreStables();
                case "store-house-apartment":
                    return ShotStoreHouseApartment();
                default:
                    return false;
            }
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
            logbookOpen = false;
            loreOpen = false;
            choosingRoad = false;
            lookingAtMap = false;
            departureOpen = false;
            shotDeparture = false;
            standingToastHold = false;
            HideLoreNotice();
            leafOpen = false;
            tavernFocusMap = false;
            tavernFocusRumours = false;
            ClearJuice();
            HideStandingToast();
            HideAgentToast();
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

        bool ShotCleanHouse()
        {
            ShotCloseCards();
            if (session.Traveling || session.Dock != PlaceId.Kharun)
                session.ShotDockAt(PlaceId.Kharun);
            page = Page.House;
            introOpen = false;
            FinishShot();
            return page == Page.House
                && session.Dock == PlaceId.Kharun
                && !session.Traveling
                && !introOpen
                && !hintOpen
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
                roadFlagPlanted = false;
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

        bool ShotRoadCamp(bool resume)
        {
            bool armed = resume ? resumeShotReady : campShotReady;
            if (!armed)
            {
                ShotClearOverlays();
                session.ChooseRoadPace(RoadPace.Steady);
                if (!session.ShotDepartPaused(PlaceId.Draven))
                    return false;
                if (resume)
                    session.ShotResumePace();
                else
                    session.ShotCamp();
                if (resume)
                    resumeShotReady = true;
                else
                    campShotReady = true;
                roadPictureSnap = true;
                page = Page.Plaza;
                plazaSpot = PlazaSpot.Gates;
                FinishShot();
                return false;
            }

            if (travelDemo == null)
                return false;
            if (roadPictureSnap)
            {
                travelDemo.SnapPicture();
                roadPictureSnap = false;
                return false;
            }

            if (!travelDemo.PictureShown)
                return false;
            if (cardRoot != null && cardRoot.gameObject.activeSelf)
                return false;
            FinishShot();
            if (resume)
                return session.Traveling && !session.AwaitingPace && !session.CampPending && session.Pace == 0;
            return session.Traveling && session.AwaitingPace && !session.CampPending && !session.EncounterPending;
        }

        bool ShotAgentEscorts(bool two)
        {
            bool ready = session.GuardHired && !session.AgentParked("Guard")
                && (!two || (session.HagglerHired && !session.AgentParked("Haggler")));
            if (!ready || !travelRoadShot || !session.Traveling || session.LegDestination != PlaceId.Kaleth)
            {
                ShotClearOverlays();
                if (session.Traveling || session.Dock != PlaceId.Kharun)
                    session.ShotDockAt(PlaceId.Kharun);
                session.SetKharunPoints((two ? 3 : 1) * EconomyRates.StandingPointsPerRank);
                session.SetCoin(Mathf.Max(session.Coin, 400));
                if (!session.GuardHired && !session.TryHireAgent("Guard"))
                    return false;
                if (two && !session.HagglerHired && !session.TryHireAgent("Haggler"))
                    return false;
                session.ChooseRoadPace(RoadPace.Steady);
                if (!session.DepartTo(PlaceId.Kaleth))
                    return false;
                session.ChoosePace(1);
                page = Page.Plaza;
                travelRoadShot = true;
                roadPushed = false;
                roadFlagPlanted = false;
                rivalPassHeld = false;
                FinishShot();
                return false;
            }

            if (!ShotTravelRoad())
                return false;
            return session.GuardHired
                && !session.AgentParked("Guard")
                && (!two || (session.HagglerHired && !session.AgentParked("Haggler")));
        }

        string roadPanelKind = "";

        bool ShotRoadPanel(string kind)
        {
            if (!travelRoadShot || !session.Traveling || session.LegDestination != PlaceId.Kaleth || roadPanelKind != kind)
            {
                ShotClearOverlays();
                if (session.Dock != PlaceId.Kharun || session.Traveling)
                    session.ShotDockAt(PlaceId.Kharun);
                session.DebugClearCargo();
                if (kind == "full")
                {
                    session.GiveCargo(GoodId.ShimmersteelJars, 0.92f);
                    session.GiveCargo(GoodId.LivingLumber, 0.81f);
                    session.GiveCargo(GoodId.MorRoot, 0.74f);
                    session.GiveCargo(GoodId.HulvBone, 1f);
                }
                else if (kind == "storm")
                {
                    session.GiveCargo(GoodId.MorRoot, 0.68f);
                    session.GiveCargo(GoodId.KelkrisFeathers, 0.77f);
                    session.GiveCargo(GoodId.ClackFiendMoltSkin, 0.71f);
                    session.GiveCargo(GoodId.Numbspindle, 0.83f);
                }

                session.ChooseRoadPace(RoadPace.Steady);
                if (!session.DepartTo(PlaceId.Kaleth))
                    return false;
                session.ChoosePace(1);
                page = Page.Plaza;
                travelRoadShot = true;
                roadPushed = false;
                roadFlagPlanted = false;
                rivalPassHeld = false;
                roadPanelKind = kind;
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

            if (kind == "storm")
            {
                if (!session.ShotPlaceWeather(WeatherKind.Sandstorm, session.CaravanPoint, 0.12f))
                    return false;
                SnapWeatherLook();
                PaintRoadWeather();
            }

            return travelDemo != null
                && travelDemo.SecondLegShown
                && session.Traveling
                && (kind != "empty" || session.CargoCount == 0)
                && (kind == "empty" || session.CargoCount > 0)
                && (kind != "storm" || session.WeatherAt(session.CaravanPoint) == WeatherKind.Sandstorm);
        }

        bool ShotTravelRoad()
        {
            // A later shot docks the caravan. The road pictures after that have to depart again.
            if (!travelRoadShot || !session.Traveling || session.LegDestination != PlaceId.Kaleth)
            {
                ShotClearOverlays();
                if (session.Dock != PlaceId.Kharun || session.Traveling)
                    session.ShotDockAt(PlaceId.Kharun);
                session.ChooseRoadPace(RoadPace.Steady);
                if (!session.DepartTo(PlaceId.Kaleth))
                    return false;
                session.ChoosePace(1);
                page = Page.Plaza;
                travelRoadShot = true;
                roadPushed = false;
                roadFlagPlanted = false;
                rivalPassHeld = false;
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

            return travelDemo != null && travelDemo.SecondLegShown;
        }

        bool ShotTravelFlag()
        {
            if (!ShotTravelRoad())
                return false;
            if (!roadFlagPlanted)
            {
                session.ShotPlantComingTell();
                session.SetPaused(true);
                roadFlagPlanted = true;
                FinishShot();
                return false;
            }

            return travelDemo != null && travelDemo.SecondLegShown && session.Traveling;
        }

        bool ShotTravelPace()
        {
            if (!ShotTravelRoad())
                return false;
            if (roadFlagPlanted)
            {
                session.ShotClearComingTell();
                if (travelDemo != null)
                    travelDemo.ClearRoadLog();
                roadFlagPlanted = false;
                FinishShot();
                return false;
            }

            return travelDemo != null && travelDemo.SecondLegShown;
        }

        bool ShotTravelDraven()
        {
            if (!travelRoadShot || !session.Traveling || session.LegDestination != PlaceId.Draven)
            {
                ShotClearOverlays();
                if (session.Dock != PlaceId.Kharun || session.Traveling)
                    session.ShotDockAt(PlaceId.Kharun);
                session.ChooseRoadPace(RoadPace.Steady);
                if (!session.DepartTo(PlaceId.Draven))
                    return false;
                session.ChoosePace(1);
                page = Page.Plaza;
                travelRoadShot = true;
                roadPushed = false;
                rivalPassHeld = false;
                FinishShot();
                return false;
            }

            if (travelDemo == null || !travelDemo.OpeningShown)
                return false;
            session.SetPaused(true);
            int day = session.Day < 1 ? 1 : session.Day;
            session.TrailerSetClock(day, 13.5f);
            return travelDemo.PictureShown;
        }

        bool ShotRivalPass()
        {
            if (!ShotTravelRoad())
                return false;
            if (travelDemo == null)
                return false;
            if (!rivalPassHeld)
            {
                travelDemo.HoldRivalPass(session.ShotRivalLine(), 0, true);
                rivalPassHeld = true;
                return false;
            }

            int day = session.Day < 1 ? 1 : session.Day;
            session.TrailerSetClock(day, 13.5f);
            session.SetPaused(true);
            return travelDemo.RivalPassShown && travelDemo.PasserFullyInView;
        }

        bool ShotEventCard()
        {
            if (!eventCardShot)
            {
                ShotClearOverlays();
                if (session.Dock != PlaceId.Kharun || session.Traveling)
                    session.ShotDockAt(PlaceId.Kharun);
                session.ChooseRoadPace(RoadPace.Steady);
                if (!session.DepartTo(PlaceId.Draven))
                    return false;
                session.ChoosePace(1);
                page = Page.Plaza;
                plazaSpot = PlazaSpot.Gates;
                eventCardShot = true;
                eventCardPushed = false;
                FinishShot();
                return false;
            }

            if (travelDemo == null || !travelDemo.OpeningShown)
                return false;
            if (!eventCardPushed)
            {
                int guard = 0;
                while (session.Traveling && !session.HoldTravel && session.LegProgress < 0.5f && guard < 8000)
                {
                    session.Tick(0.5f);
                    guard++;
                }

                session.SetPaused(true);
                session.ShotEncounter("TE-BL-02");
                eventCardPushed = true;
                page = Page.Plaza;
                plazaSpot = PlazaSpot.Gates;
                FinishShot();
            }

            return session.EncounterPending
                && !session.EncounterResolved
                && session.EncounterId == "TE-BL-02"
                && session.EncounterTitle == "Dagh Counts Packs"
                && session.EncounterChoiceCount >= 3;
        }

        bool ShotEventApPaid()
        {
            return ShotEventAp("TE-DS-01", 2, false);
        }

        bool ShotEventApNone()
        {
            return ShotEventAp("TE-DS-01", 0, false);
        }

        bool ShotEventApGuard()
        {
            return ShotEventAp("CA-02", 2, true);
        }

        bool ShotEventAp(string id, int ap, bool hireGuard)
        {
            if (!eventApShot)
            {
                ShotClearOverlays();
                if (session.Dock != PlaceId.Kharun || session.Traveling)
                    session.ShotDockAt(PlaceId.Kharun);
                session.ChooseRoadPace(RoadPace.Steady);
                if (!session.DepartTo(PlaceId.Draven))
                    return false;
                session.ChoosePace(1);
                page = Page.Plaza;
                plazaSpot = PlazaSpot.Gates;
                eventApShot = true;
                eventApPushed = false;
                eventApId = null;
                FinishShot();
                return false;
            }

            if (travelDemo == null || !travelDemo.OpeningShown)
                return false;
            if (!eventApPushed || eventApId != id)
            {
                int guard = 0;
                while (session.Traveling && !session.HoldTravel && session.LegProgress < 0.5f && guard < 8000)
                {
                    session.Tick(0.5f);
                    guard++;
                }

                session.SetPaused(true);
                if (hireGuard)
                    session.ShotHireGuardTravelling();
                session.ShotSetActionPoints(ap);
                session.ShotEncounter(id);
                eventApPushed = true;
                eventApId = id;
                page = Page.Plaza;
                plazaSpot = PlazaSpot.Gates;
                FinishShot();
            }
            else
            {
                if (hireGuard)
                    session.ShotHireGuardTravelling();
                session.ShotSetActionPoints(ap);
                FinishShot();
            }

            return session.EncounterPending
                && !session.EncounterResolved
                && session.EncounterId == id
                && session.ActionPoints == ap
                && (!hireGuard || session.HasSkill("Guard"));
        }

        bool ShotTravelAt(float hour)
        {
            if (!ShotTravelRoad())
                return false;
            int day = session.Day < 1 ? 1 : session.Day;
            session.TrailerSetClock(day, hour);
            session.SetPaused(true);
            return travelDemo != null && travelDemo.SecondLegShown;
        }

        bool ShotMountedTravel(int tier)
        {
            if (!ShotPlaza(PlazaSpot.Gates, true, false))
                return false;
            session.SetCaravan(tier, 0);
            FinishShot();
            return roadLit && pendingDest == PlaceId.Draven && session.MerchantMountTier == tier;
        }

        bool ShotNpcTokens()
        {
            if (!ShotPlaza(PlazaSpot.Gates, true, false))
                return false;
            session.SetCaravan(1, 0);
            session.ShotShowNpcTokens();
            FinishShot();
            return roadLit && pendingDest == PlaceId.Draven && session.MerchantMountTier == 1;
        }

        bool ShotSandSwift()
        {
            ShotClearOverlays();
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
            session.ShotEnsureScoutPoints();
            if (!session.TryScoutMarket(PlaceId.Draven))
                return false;
            OpenSwift();
            FinishShot();
            return swiftRoot != null
                && swiftRoot.gameObject.activeSelf
                && swiftHeaderLabel != null
                && swiftHeaderLabel.text.Contains("Draven");
        }

        bool ShotPlaza(PlazaSpot spot, bool lit, bool choice)
        {
            ShotClearOverlays();
            if (session.Traveling || session.Dock != PlaceId.Kharun)
                session.ShotDockAt(PlaceId.Kharun);
            page = Page.Plaza;
            plazaSpot = spot;
            if (lit)
            {
                if (!session.CanTakeRoad())
                    return false;
                pendingDest = PlaceId.Draven;
                roadLit = true;
                draftPace = RoadPace.Steady;
            }

            choosingRoad = false;
            if (spot == PlazaSpot.Tavern)
                session.NoteTavernEntry();
            FinishShot();
            if (choice)
                return false;
            if (lit)
                return roadLit && pendingDest == PlaceId.Draven && !choosingRoad;
            return plazaSpot == spot && !roadLit;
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

        bool ShotSpeakerIntro()
        {
            ShotClearOverlays();
            session.ForgetCharacterSeen("kharun.market.sadek");
            if (session.Traveling || session.Dock != PlaceId.Kharun)
                session.ShotDockAt(PlaceId.Kharun);
            page = Page.Market;
            speakerVisit = "";
            FinishShot();
            return speakerRoot != null
                && speakerRoot.gameObject.activeSelf
                && speakerName != null
                && speakerName.text == "Sadek"
                && speakerRole != null
                && speakerRole.gameObject.activeSelf
                && speakerRole.text == "Market clerk"
                && speakerBody != null
                && speakerBody.text.StartsWith("Welcome to the Kharûn market");
        }

        bool ShotSpeakerRepeat()
        {
            ShotClearOverlays();
            if (session.Traveling || session.Dock != PlaceId.Zamath)
                session.ShotDockAt(PlaceId.Zamath);
            session.MarkCharacterSeen("zamath.tavern.lothe");
            page = Page.Plaza;
            plazaSpot = PlazaSpot.Tavern;
            session.NoteTavernEntry();
            speakerVisit = "";
            FinishShot();
            return speakerRoot != null
                && speakerRoot.gameObject.activeSelf
                && speakerName != null
                && speakerName.text == "Lothe"
                && speakerRole != null
                && speakerRole.gameObject.activeSelf
                && speakerRole.text == "Zamath tavern keeper"
                && speakerBody != null
                && !speakerBody.text.StartsWith("Lothe, from the Neth embassy");
        }

        bool ShotSpeakerKeeper()
        {
            ShotClearOverlays();
            if (session.Traveling || session.Dock != PlaceId.Thalor)
                session.ShotDockAt(PlaceId.Thalor);
            page = Page.Plaza;
            plazaSpot = PlazaSpot.Tavern;
            session.NoteTavernEntry();
            speakerVisit = "";
            FinishShot();
            return speakerRoot != null
                && speakerRoot.gameObject.activeSelf
                && speakerName != null
                && speakerName.text == "Thalor tavern keeper"
                && speakerRole != null
                && !speakerRole.gameObject.activeSelf;
        }

        void ShotMarket(bool shop, bool wagon, bool sort)
        {
            ShotClearOverlays();
            page = Page.Market;
            if (shop)
                SelectShop(ShotStocked());
            if (wagon)
                SelectWagon(0);
            if (sort)
                sortMenuOpen = true;
            FinishShot();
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
            logbookOpen = false;
            loreOpen = false;
            choosingRoad = false;
            lookingAtMap = false;
            roadLit = false;
            sarnRoadLit = false;
            landmarkDepart = LandmarkDepart.None;
            departureOpen = false;
            shotDeparture = false;
            standingToastHold = false;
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
                session.ClearRankUpNotice();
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
            HideStandingToast();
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
#endif

        bool StandingToastVisible()
        {
            return standingToast != null && standingToast.transform.parent.gameObject.activeSelf;
        }


        void PaintStanding()
        {
            if (session == null)
                return;
            if (standingText != null)
                standingText.text = session.StandingLine();
            if (patronText != null)
                patronText.text = session.PatronCaption();
            if (patronTip != null)
            {
                patronTip.SetText(session.PatronTip());
                patronTip.ShowPinned(!shotStore && shotPatronTip && page == Page.Market);
            }

            PaintHaggleNote();
        }

        void PaintHaggleNote()
        {
            if (haggleNote == null || session == null)
                return;
            string line = session.HaggleNotice();
            bool show = line.Length > 0;
            haggleNote.gameObject.SetActive(show);
            if (show)
                haggleNote.text = line;
            if (haggleTip != null)
                haggleTip.ShowPinned(!shotStore && shotHaggleTip && page == Page.Market);
            FitTradeStrip();
        }

        void PollRankToast()
        {
            if (standingToastHold || session == null || page != Page.Market || session.Traveling)
                return;
            if (string.IsNullOrEmpty(session.RankUpNotice))
                return;
            ShowStandingToast(session.RankUpNotice);
            session.ClearRankUpNotice();
        }

        bool RankToastStays()
        {
#if UNITY_EDITOR
            return standingToastHold || trailerShot == "14_rank_up_toast";
#else
            return standingToastHold;
#endif
        }

        void FitRankToast()
        {
            if (standingToast == null)
                return;
            bool large = false;
#if UNITY_EDITOR
            large = trailerShot == "14_rank_up_toast";
#endif
            RectTransform bar = standingToast.transform.parent as RectTransform;
            if (bar != null)
                bar.sizeDelta = large ? new Vector2(1568f, 70f) : new Vector2(980f, 44f);
#if UNITY_EDITOR
            if (bar != null)
            {
                if (rankToastSibling < 0)
                    rankToastSibling = bar.GetSiblingIndex();
                if (large)
                    bar.SetAsLastSibling();
                else
                    bar.SetSiblingIndex(rankToastSibling);
            }
#endif
            standingToast.fontSize = large ? 35f : UiType.Small;
        }

        void ShowStandingToast(string line)
        {
            if (standingToast == null)
                return;
            FitRankToast();
            standingToast.text = line;
            standingToast.color = Ink;
            standingToast.transform.parent.gameObject.SetActive(true);
            standingToastLeft = 4.5f;
        }

        void HideStandingToast()
        {
            standingToastHold = false;
            standingToastLeft = 0f;
            if (standingToast != null)
                standingToast.transform.parent.gameObject.SetActive(false);
        }

        void PaintScoutGates()
        {
            if (scoutTip == null)
                return;
            scoutTip.ShowPinned(!shotStore && shotScoutTip && page == Page.Plaza && plazaSpot == PlazaSpot.Gates);
        }

        void PollAgentToast()
        {
            if (agentToast == null || session == null)
                return;
            GameObject bar = agentToast.transform.parent.gameObject;
            if (!AgentToastQuiet())
            {
                bar.SetActive(false);
                return;
            }

            if (!string.IsNullOrEmpty(session.AgentNotice))
            {
                agentToast.text = session.AgentNotice;
                agentToast.color = Ink;
                bar.SetActive(true);
                agentToastLeft = 4.5f;
                session.ClearAgentNotice();
            }

            if (!bar.activeSelf || agentToastLeft <= 0f)
                return;
#if UNITY_EDITOR
            agentToastLeft -= Caravans.FrontDoor.TrailerClock.Delta(Time.unscaledDeltaTime);
#else
            agentToastLeft -= Time.unscaledDeltaTime;
#endif
            if (agentToastLeft < 0.8f)
            {
                Color ink = Ink;
                ink.a = Mathf.Clamp01(agentToastLeft / 0.8f);
                agentToast.color = ink;
            }

            if (agentToastLeft <= 0f)
                bar.SetActive(false);
        }

        bool AgentToastQuiet()
        {
            if (session.Traveling || lookingAtMap)
                return false;
            if (page == Page.Plaza && plazaSpot == PlazaSpot.Gates)
                return false;
            if (introOpen || hintOpen || swiftOpen || optionsOpen || logbookOpen || loreOpen || departureOpen || session.EndScreenUp)
                return false;
            if (cardRoot != null && cardRoot.gameObject.activeSelf)
                return false;
            return true;
        }

        void HideAgentToast()
        {
            agentToastLeft = 0f;
            if (agentToast != null)
                agentToast.transform.parent.gameObject.SetActive(false);
        }

        sealed class DockMark : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
        {
            Image seal;
            TextMeshProUGUI label;
            Image selectLine;
            bool over;
            bool down;
            bool chosen;

            public void Bind(Image face, TextMeshProUGUI text, Image line)
            {
                seal = face;
                label = text;
                selectLine = line;
                Paint();
            }

            public void SetChosen(bool value)
            {
                chosen = value;
                Paint();
            }

            public void OnPointerEnter(PointerEventData eventData)
            {
                over = true;
                Paint();
            }

            public void OnPointerExit(PointerEventData eventData)
            {
                over = false;
                down = false;
                Paint();
            }

            public void OnPointerDown(PointerEventData eventData)
            {
                down = true;
                Paint();
            }

            public void OnPointerUp(PointerEventData eventData)
            {
                down = false;
                Paint();
            }

            void Paint()
            {
                bool hot = over && !chosen;
                if (seal != null)
                {
                    if (down)
                        seal.color = new Color(0.72f, 0.70f, 0.78f, 1f);
                    else if (hot)
                        seal.color = new Color(1.55f, 1.48f, 1.28f, 1f);
                    else
                        seal.color = Color.white;
                }

                if (selectLine != null)
                    selectLine.gameObject.SetActive(chosen);

                if (label == null)
                    return;
                if (chosen)
                    label.color = FrontUi.Gold;
                else if (over)
                    label.color = Color.white;
                else if (down)
                    label.color = ButtonSkin.LabelPressed;
                else
                    label.color = ButtonSkin.LabelNormal;
            }
        }
    }

    sealed class CellHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        PlayPresenter owner;
        string goodsName;

        public void Bind(PlayPresenter host, string name)
        {
            owner = host;
            goodsName = name;
        }

        bool waiting;
        float hoverAt;

        public void OnPointerEnter(PointerEventData eventData)
        {
            waiting = true;
            hoverAt = Time.unscaledTime;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            waiting = false;
            if (owner != null)
                owner.HideHoverFrom((RectTransform)transform);
        }

        void Update()
        {
            if (!waiting)
                return;
            if (Time.unscaledTime - hoverAt < 1f)
                return;
            waiting = false;
            if (owner != null)
                owner.ShowCellName(goodsName, (RectTransform)transform);
        }

        void OnDisable()
        {
            waiting = false;
            if (owner != null)
                owner.HideHoverFrom((RectTransform)transform);
        }
    }

    sealed class KitTip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        PlayPresenter owner;
        bool water;
        bool waiting;
        float hoverAt;

        public void Bind(PlayPresenter host, bool isWater)
        {
            owner = host;
            water = isWater;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            waiting = true;
            hoverAt = Time.unscaledTime;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            waiting = false;
            if (owner != null)
                owner.HideSupplyTip((RectTransform)transform);
        }

        void Update()
        {
            if (!waiting)
                return;
            if (Time.unscaledTime - hoverAt < 1f)
                return;
            waiting = false;
            if (owner != null)
                owner.ShowSupplyTip(water, (RectTransform)transform);
        }

        void OnDisable()
        {
            waiting = false;
            if (owner != null)
                owner.HideSupplyTip((RectTransform)transform);
        }
    }

}
