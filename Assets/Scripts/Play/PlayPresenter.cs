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
        const float TopBarHeight = TravelRoad.TravelBar;
        const float GroundOverscan = 8f;
        // Scene art overlaps the hide bar's lower edge so the town grain shows past the trim.
        const float SceneTuck = 8f;
        const float LocationGap = 8f;
        const float BarGap = 5f;
        const float GatesPanelWidth = 450f;
        const float CaravanPanelWidth = 500f;
        const float QuietPanelWidth = 580f;
        const float AgentsPanelWidth = 680f;
        const float StablesKitWidth = 390f;
        static float DockHeight => TravelRoad.PanelHeight;

        // Canvas y where sub-location sheets stop. The speaker band sits on the dock, and the gap above it is the settlement ground.
        static float ContentBottom => TownBottom;
        const float FrameGap = UiType.Gap;
        const float RoadPanelWidth = 540f;
        const float GatesPanelRight = UiType.Gap + RoadPanelWidth;
        const float BookClose = 44f;
        const float BookPad = 36f;
        const float SlimScroll = 10f;
        const float SlimScrollGap = 4f;

        // Off hides the stables. The tavern, with the kit actions, is on at every dock. Options stays on the top bar.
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

        enum Page { None, Market, Plaza }
        enum PlazaSpot { Gates, Tavern, Stables }
        enum ShopSort { Catalog, Name, PriceHigh, PriceLow, Demand, DemandLow }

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
        bool bookPauseHeld;
        int bookPace;
        bool choosingRoad;
        bool roadLit;
        PlaceId pendingDest;
        RoadPace draftPace = RoadPace.Steady;
        RectTransform dock;
        RectTransform townBody;
        RectTransform locationBar;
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
        RectTransform cardBodyScroll;
        RectTransform cardBodyView;
        RectTransform cardBodyContent;
        ScrollRect cardBodyRect;
        RectTransform cardBodyBar;
        const float CardWidth = 920f;
        const float CardInset = 98f;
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
        TextMeshProUGUI weatherPredictText;
        TextMeshProUGUI weatherChangeText;
        TextMeshProUGUI travelTimeText;
        HoverTooltip weatherPredictTip;
        HoverTooltip travelTimeTip;
        RectTransform gatesInfo;
        TextMeshProUGUI legText;
        RectTransform shopHost;
        RectTransform shopLeft;
        RectTransform shopRight;
        ScrollRect shopScroll;
        const float ShopRowHeight = 48f;
        const float ShopIconSize = 40f;
        const float ShopHeaderHeight = 40f;
        RectTransform wagonHost;
        RectTransform wagonColumn;
        TextMeshProUGUI wagonTitle;
        RectTransform sortMenu;
        RectTransform hoverChip;
        RectTransform hoverSource;
        TextMeshProUGUI hoverLabel;
        bool shotHidesHover;
        bool shotStore;
        HoverTooltip detailTip;
        HoverTooltip haggleTip;
        HoverTooltip scoutTip;
        TextMeshProUGUI haggleNote;
        TextMeshProUGUI detailName;
        TextMeshProUGUI tradeBuyText;
        TextMeshProUGUI tradeSellText;
        TextMeshProUGUI lastTradeLine;
        TextMeshProUGUI tradeLockLine;
        TextMeshProUGUI haggleMark;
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
        string tradeLock = string.Empty;
        RawImage groundImage;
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
        Button buyButton;
        Button sellButton;
        Button sortButton;
        Button gatesTab;
        Button tavernTab;
        Button stablesTab;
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
            PlaySfx.Ensure().Bind(session);
            RoadAmbience.Ensure().Bind(session);
            MarketSounds.Bind(gameObject);
            Build();
            if (!session.Traveling)
            {
                page = Page.Plaza;
                plazaSpot = PlazaSpot.Gates;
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
            else
                RunAchievements.PushLocal();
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
            bool blockPause = introOpen || hintOpen || swiftOpen || rumourOpen || gateNotice || departureOpen || tavernEntryOpen || leafShowing || session.EndScreenUp || session.RestPending || session.DeathPending || session.CriticalPending;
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
            if (!introOpen && !closedFrame)
                ReadBookKeys();
            RoadAmbience.SetGamePaused(optionsOpen || logbookOpen || loreOpen);
            introClosedThisFrame = false;
            hintClosedThisFrame = false;
            swiftClosedThisFrame = false;
            inspectionClosedThisFrame = false;
            if (!introOpen && !hintOpen && !swiftOpen && !departureOpen && session.Traveling && !session.HoldTravel && !optionsOpen && !lookingAtMap && !logbookOpen && !loreOpen)
            {
                float step = Time.unscaledDeltaTime;
#if UNITY_EDITOR
                step = Caravans.FrontDoor.TrailerClock.Delta(step);
#endif
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                step *= PlayDebugPanel.TickScale;
#endif
                step *= Time.timeScale;
                session.Tick(step);
            }
            SyncTravelScene();
            bool arrived = wasTraveling && !session.Traveling;
#if UNITY_EDITOR
            if (Caravans.FrontDoor.TrailerClock.Active && !TrailerTownArrival)
                arrived = false;
#endif
            if (arrived)
            {
                page = Page.Plaza;
                plazaSpot = PlazaSpot.Gates;
#if UNITY_EDITOR
                if (Caravans.FrontDoor.TrailerClock.Active)
                    TrailerOpenTownAfterArrival();
#endif
            }

            rumourClosedThisFrame = false;
            if (rumourOpen)
                ReadRumourKeys();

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
            if (townLayoutRetry && session != null && !session.Traveling)
            {
                townLayoutRetry = false;
                LayoutTown();
            }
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
            BuildLocationBar(root);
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
            BuildSpeaker(locationBar);
            BuildRumourPopup(root);
            BuildJumpFade(root);
        }

        void BuildDock()
        {
            townBody = Child(dock, "Body");
            townBody.anchorMin = Vector2.zero;
            townBody.anchorMax = Vector2.one;
            townBody.offsetMin = new Vector2(LocationGap, DockHeight + BarGap);
            townBody.offsetMax = new Vector2(-LocationGap, -BarGap);
            var body = townBody;

            marketPage = BuildMarket(body);
            plazaPage = BuildPlaza(body);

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
        }

        void BuildLocationBar(RectTransform root)
        {
            locationBar = Child(root, "LocationBar");
            locationBar.anchorMin = new Vector2(0f, 0f);
            locationBar.anchorMax = new Vector2(1f, 0f);
            locationBar.pivot = new Vector2(0.5f, 0f);
            locationBar.anchoredPosition = Vector2.zero;
            locationBar.sizeDelta = new Vector2(0f, DockHeight);
            var frame = locationBar.gameObject.AddComponent<Image>();
            FrontUi.HideBar(frame, TopBarHeight);
            frame.raycastTarget = true;
            RaiseCanvas(locationBar.gameObject, 16);

            FrontUi.HideBarContent(TopBarHeight, out float side, out float sideRight, out float top, out float bottom);
            var content = Child(locationBar, "Content");
            content.anchorMin = Vector2.zero;
            content.anchorMax = Vector2.one;
            content.offsetMin = new Vector2(side, bottom);
            content.offsetMax = new Vector2(-sideRight, -top);

            var seals = Child(content, "Seals");
            seals.anchorMin = new Vector2(0.60f, 0f);
            seals.anchorMax = new Vector2(1f, 1f);
            seals.offsetMin = Vector2.zero;
            seals.offsetMax = Vector2.zero;
            var grid = seals.gameObject.AddComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.spacing = new Vector2(8f, 4f);
            grid.padding = new RectOffset(8, 4, 4, 4);
            grid.childAlignment = TextAnchor.MiddleCenter;
            grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            gatesTab = DockSeal(seals, "Gates", "seal_gates", ClickGates);
            marketTab = DockSeal(seals, "Market", "seal_market", ClickMarket);
            tavernTab = DockSeal(seals, "Tavern", "seal_tavern", ClickTavern);
            stablesTab = DockSeal(seals, "Stables", "seal_stables", ClickStables);
        }

        GameObject BuildMarket(RectTransform body)
        {
            var page = Child(body, "Market");
            Stretch(page);

            var panel = FrameSheet(Child(page, "MarketPanel"), false);
            marketPanel = panel.rectTransform;
            Sprite hideFill = FrontArt.HideFill();
            if (hideFill != null)
            {
                panel.sprite = hideFill;
                panel.type = Image.Type.Sliced;
                panel.pixelsPerUnitMultiplier = 1f;
            }

            FillBody(marketPanel, 0f, -(CaravanPanelWidth + LocationGap));

            var columns = Child(panel.rectTransform, "Columns");
            Stretch(columns);
            columns.offsetMin = new Vector2(16f, 20f);
            columns.offsetMax = new Vector2(-16f, -8f);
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
            shopRow.spacing = 16f;
            shopRow.padding = new RectOffset(2, (int)(SlimScroll + SlimScrollGap), 0, 0);
            shopRow.childAlignment = TextAnchor.MiddleLeft;
            shopRow.childControlWidth = true;
            shopRow.childControlHeight = true;
            shopRow.childForceExpandWidth = false;
            shopRow.childForceExpandHeight = true;
            RoleLegend(shopHead);
            sortButton = Tab(shopHead, "Sort", ToggleSortMenu, true);
            ResizePlate(sortButton, 96f, 32f);
            ButtonSkin.ApplyScrubstone(sortButton);
            var sortLabel = sortButton.GetComponentInChildren<TextMeshProUGUI>();
            if (sortLabel != null)
            {
                sortLabel.fontSize = UiType.Small;
                sortLabel.textWrappingMode = TextWrappingModes.NoWrap;
                sortLabel.overflowMode = TextOverflowModes.Overflow;
                sortLabel.rectTransform.offsetMin = new Vector2(10f, 2f);
                sortLabel.rectTransform.offsetMax = new Vector2(-10f, -2f);
            }

            LedgerHeader(shop);

            shopHost = Child(shop, "Cells");
            var shopHostFit = shopHost.gameObject.AddComponent<LayoutElement>();
            shopHostFit.minWidth = 0f;
            shopHostFit.preferredWidth = 0f;
            shopHostFit.minHeight = 0f;
            shopHostFit.flexibleHeight = 1f;
            shopHostFit.flexibleWidth = 1f;
            shopScroll = shopHost.gameObject.AddComponent<ScrollRect>();
            shopScroll.horizontal = false;
            shopScroll.vertical = true;
            shopScroll.movementType = ScrollRect.MovementType.Clamped;
            shopScroll.scrollSensitivity = 28f;
            var viewport = Child(shopHost, "Viewport");
            Stretch(viewport);
            var viewportImage = viewport.gameObject.AddComponent<Image>();
            viewportImage.sprite = quad;
            viewportImage.color = new Color(1f, 1f, 1f, 0.01f);
            viewportImage.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();
            shopLeft = LedgerColumn(viewport, "Left");
            var shopLeftFit = shopLeft.GetComponent<LayoutElement>();
            if (shopLeftFit != null)
                shopLeftFit.flexibleHeight = 0f;
            shopLeft.anchorMin = new Vector2(0f, 1f);
            shopLeft.anchorMax = new Vector2(1f, 1f);
            shopLeft.pivot = new Vector2(0.5f, 1f);
            shopLeft.anchoredPosition = Vector2.zero;
            shopLeft.sizeDelta = new Vector2(0f, 0f);
            var shopContentFit = shopLeft.gameObject.AddComponent<ContentSizeFitter>();
            shopContentFit.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            shopContentFit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            shopScroll.viewport = viewport;
            shopScroll.content = shopLeft;
            AttachSlimScrollbar(shopScroll);
            shopRight = null;

            var wagon = Child(page, "Caravan");
            caravanPanel = wagon;
            var wagonFace = FrameSheet(wagon, false);
            if (hideFill != null)
            {
                wagonFace.sprite = hideFill;
                wagonFace.type = Image.Type.Sliced;
                wagonFace.pixelsPerUnitMultiplier = 1f;
            }

            FillBody(caravanPanel, 0f, 0f);
            wagonColumn = wagon;
            var wagonCol = wagon.gameObject.AddComponent<VerticalLayoutGroup>();
            wagonCol.spacing = 4f;
            wagonCol.padding = new RectOffset(16, 16, 12, 20);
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
            wagonHostFit.minHeight = 0f;
            wagonHostFit.flexibleHeight = 1f;
            wagonHostFit.flexibleWidth = 1f;
            wagonHost.gameObject.AddComponent<RectMask2D>();
            var wagonRows = wagonHost.gameObject.AddComponent<VerticalLayoutGroup>();
            wagonRows.spacing = 0f;
            wagonRows.childAlignment = TextAnchor.UpperLeft;
            wagonRows.childControlWidth = true;
            wagonRows.childControlHeight = true;
            wagonRows.childForceExpandWidth = true;
            wagonRows.childForceExpandHeight = false;

            BuildCargoTotals(wagon);
            BuildTradeStrip(wagon);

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
            AddSortChoice(sortMenu, "Demand, high to low", ShopSort.Demand);
            AddSortChoice(sortMenu, "Demand, low to high", ShopSort.DemandLow);
            sortMenu.sizeDelta = new Vector2(420f, 300f);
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
            FillBody(gatesColumn, 0f, GatesPanelWidth);
            var gatesLayout = gatesColumn.gameObject.AddComponent<VerticalLayoutGroup>();
            gatesLayout.spacing = 1f;
            gatesLayout.padding = new RectOffset(8, 8, 2, 2);
            gatesLayout.childAlignment = TextAnchor.UpperCenter;
            gatesLayout.childControlWidth = true;
            gatesLayout.childControlHeight = true;
            gatesLayout.childForceExpandWidth = true;
            gatesLayout.childForceExpandHeight = false;
            gatesInfo = Child(gatesColumn, "Info");
            FrameSheet(gatesInfo, true);
            var infoLayout = gatesInfo.gameObject.AddComponent<VerticalLayoutGroup>();
            infoLayout.spacing = 4f;
            infoLayout.padding = new RectOffset(16, 16, 12, 12);
            infoLayout.childAlignment = TextAnchor.UpperCenter;
            infoLayout.childControlWidth = true;
            infoLayout.childControlHeight = true;
            infoLayout.childForceExpandWidth = true;
            infoLayout.childForceExpandHeight = false;
            var infoFit = gatesInfo.gameObject.AddComponent<LayoutElement>();
            infoFit.preferredHeight = 36f;
            infoFit.minHeight = 36f;
            outlookText = Body(gatesInfo, UiType.Body, TextAlignmentOptions.Center);
            outlookText.color = Ink;
            outlookFit = outlookText.gameObject.AddComponent<LayoutElement>();
            outlookFit.preferredHeight = 36f;
            outlookFit.minHeight = 32f;
            weatherPredictText = Body(gatesInfo, UiType.Body, TextAlignmentOptions.Center);
            weatherPredictText.color = Ink;
            weatherPredictText.raycastTarget = true;
            weatherPredictTip = weatherPredictText.gameObject.AddComponent<HoverTooltip>();
            weatherPredictTip.SetBeside(gatesInfo);
            weatherChangeText = Body(gatesInfo, UiType.Body, TextAlignmentOptions.Center);
            weatherChangeText.color = Ink;
            travelTimeText = Body(gatesInfo, UiType.Body, TextAlignmentOptions.Center);
            travelTimeText.color = Ink;
            travelTimeText.raycastTarget = true;
            travelTimeTip = travelTimeText.gameObject.AddComponent<HoverTooltip>();
            travelTimeTip.SetBeside(gatesInfo);
            var spacer = Child(gatesColumn, "Spacer");
            spacer.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            scoutMarketButton = StackButton(gatesColumn, "Send a sand swift", PressScout);
            ButtonSkin.ApplyScrubstone(scoutMarketButton);
            scoutTip = scoutMarketButton.gameObject.AddComponent<HoverTooltip>();
            scoutTip.SetText("Send a sand swift for 2 action points. It brings back every price in this town, and they go in your logbook.");
            waterButton = StackButton(gatesColumn, "Fill water", () => session.TryFillWater());
            foodButton = StackButton(gatesColumn, "Fill food", () => session.TryFillFood());
            embarkButton = StackButton(gatesColumn, "Embark", Embark);
            ResizePlate(embarkButton, 300f, 68f);
            ButtonSkin.ApplyScrubstone(waterButton);
            ButtonSkin.ApplyScrubstone(foodButton);
            ButtonSkin.ApplyScrubstone(embarkButton);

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
            ButtonSkin.ApplyScrubstone(restButton);
            ButtonSkin.ApplyScrubstone(socializeButton);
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

        void ClickGates()
        {
            HearTownSpotSwitch("gates");
            OpenGates();
        }

        void ClickMarket()
        {
            HearTownSpotSwitch("market");
            OpenMarket();
        }

        void ClickTavern()
        {
            HearTownSpotSwitch("tavern");
            OpenTavern();
        }

        void ClickStables()
        {
            HearTownSpotSwitch("stables");
            OpenStables();
        }

        void HearTownSpotSwitch(string next)
        {
            if (TownSpotKey() == next)
                return;
            PlaySfx.PlayLocation(next);
        }

        void BuildTravel()
        {
            mapFrame = Child(travel, "MapFrame");
            Stretch(mapFrame, 12f);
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
            var logbookTip = logbookButton.gameObject.AddComponent<HoverTooltip>();
            logbookTip.SetText("Logbook (L)");
            loreButton = BarSeal(cluster, "Lore Book", ToggleLore, UiType.Small);
            ResizePlate(loreButton, 147f, 40f);
            PadHit(loreButton);
            var loreTip = loreButton.gameObject.AddComponent<HoverTooltip>();
            loreTip.SetText("Lore Book (B)");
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
            PlaceBook(logbookRoot);
            DocumentOn(logbookRoot, true);
            RaiseCanvas(logbookRoot.gameObject, 18);
            BookCloseButton(logbookRoot, CloseBooks);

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
            headerRow.padding = new RectOffset(16, 16 + (int)(SlimScroll + SlimScrollGap), 8, 8);
            headerRow.spacing = 12f;
            headerRow.childAlignment = TextAnchor.MiddleCenter;
            headerRow.childControlWidth = true;
            headerRow.childControlHeight = true;
            headerRow.childForceExpandWidth = true;
            headerRow.childForceExpandHeight = true;
            RectTransform goodHead = ChartColumn(header, "GoodHead");
            var iconGap = Child(goodHead, "IconGap");
            var iconGapFit = iconGap.gameObject.AddComponent<LayoutElement>();
            iconGapFit.preferredWidth = 48f;
            iconGapFit.minWidth = 48f;
            iconGapFit.flexibleWidth = 0f;
            ChartFlex(goodHead, "Good").color = FrontUi.LogHeader;
            ChartFlex(header, "Cheapest buy").color = FrontUi.LogHeader;
            ChartFlex(header, "Best sale").color = FrontUi.LogHeader;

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
            AttachSlimScrollbar(scroll);
            Transform close = logbookRoot.Find("Close");
            if (close != null)
                close.SetAsLastSibling();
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
            Center(panel, new Vector2(CardWidth, 520f));
            FrontUi.WoodSheet(panel);
            cardTitle = Body(panel, UiType.Header, TextAlignmentOptions.Center);
            cardTitle.color = FrontUi.Gold;
            cardTitle.text = "The road";
            var titleRt = cardTitle.rectTransform;
            titleRt.anchorMin = new Vector2(0f, 1f);
            titleRt.anchorMax = Vector2.one;
            titleRt.pivot = new Vector2(0.5f, 1f);
            titleRt.sizeDelta = new Vector2(-CardInset * 2f, 52f);
            titleRt.anchoredPosition = new Vector2(0f, -CardInset);
            BuildCardBodyScroll(panel);
            scoutPaceText = Body(panel, UiType.Small, TextAlignmentOptions.Center);
            scoutPaceText.color = Ink;
            scoutPaceText.raycastTarget = false;
            var scoutPaceRt = scoutPaceText.rectTransform;
            scoutPaceRt.anchorMin = new Vector2(0f, 1f);
            scoutPaceRt.anchorMax = Vector2.one;
            scoutPaceRt.pivot = new Vector2(0.5f, 1f);
            scoutPaceRt.sizeDelta = new Vector2(-CardInset * 2f, 34f);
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
            PlaceRoadCard(520f);
        }

        void BuildCardBodyScroll(RectTransform panel)
        {
            cardBodyScroll = Child(panel, "BodyScroll");
            cardBodyScroll.anchorMin = new Vector2(0f, 1f);
            cardBodyScroll.anchorMax = Vector2.one;
            cardBodyScroll.pivot = new Vector2(0.5f, 1f);
            cardBodyScroll.sizeDelta = new Vector2(-CardInset * 2f, 72f);
            cardBodyScroll.anchoredPosition = new Vector2(0f, -(CardInset + 56f));
            cardBodyRect = cardBodyScroll.gameObject.AddComponent<ScrollRect>();
            cardBodyRect.horizontal = false;
            cardBodyRect.vertical = false;
            cardBodyRect.movementType = ScrollRect.MovementType.Clamped;
            cardBodyRect.scrollSensitivity = 24f;
            cardBodyView = Child(cardBodyScroll, "Viewport");
            Stretch(cardBodyView);
            var viewImage = cardBodyView.gameObject.AddComponent<Image>();
            viewImage.color = Color.clear;
            viewImage.raycastTarget = true;
            cardBodyView.gameObject.AddComponent<RectMask2D>();
            cardBodyContent = Child(cardBodyView, "Content");
            cardBodyContent.anchorMin = new Vector2(0f, 1f);
            cardBodyContent.anchorMax = Vector2.one;
            cardBodyContent.pivot = new Vector2(0.5f, 1f);
            cardBodyContent.sizeDelta = new Vector2(0f, 72f);
            cardBodyContent.anchoredPosition = Vector2.zero;
            cardBody = Body(cardBodyContent, UiType.Body, TextAlignmentOptions.Center);
            cardBody.color = Ink;
            var bodyRt = cardBody.rectTransform;
            bodyRt.anchorMin = Vector2.zero;
            bodyRt.anchorMax = Vector2.one;
            bodyRt.offsetMin = Vector2.zero;
            bodyRt.offsetMax = Vector2.zero;
            cardBodyRect.viewport = cardBodyView;
            cardBodyRect.content = cardBodyContent;
        }

        void CloseRoadChoice()
        {
            if (departureOpen)
            {
                departureOpen = false;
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
            UiClicks.Hook(backdropButton);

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
            Center(pauseOptionsFrame, new Vector2(680f, 860f));
            FrontUi.WoodSheet(pauseOptionsFrame);
            optionsControls = new OptionsSheet();
            optionsControls.Build(pauseOptionsFrame, ClosePauseOptions);
            FrontUi.Label(pauseOptionsFrame, "v" + Application.version, UiType.Small, false, new Color(0.86f, 0.82f, 0.74f, 0.78f), new Vector2(520f, 28f));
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
            introPanel = panel;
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

            const float lineW = 700f;
            IntroLine(panel, IntroCardCopy.Header, UiType.Header, FrontArt.Display(), FontStyles.Normal, lineW);
            introScroll = BuildCardScroll(panel, out introScrollRect, out introScrollContent, out introScrollFit);
            var introBodyLayout = introScrollContent.GetComponent<VerticalLayoutGroup>();
            if (introBodyLayout != null)
                introBodyLayout.spacing = 20f;
            IntroLine(introScrollContent, IntroCardCopy.Body, UiType.Body, FrontArt.Regular(), FontStyles.Normal, lineW);
            IntroLine(introScrollContent, IntroCardCopy.Tagline, UiType.Small, FrontArt.Regular(), FontStyles.Italic, lineW);
            IntroBegin(panel, lineW);
            FitIntroCard();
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

            const float lineW = 820f;
            EntryLine(tavernEntryPanel, out tavernEntryTitle, out tavernEntryTitleShade, out tavernEntryTitleFit, "Tavern", UiType.Header, FrontArt.Display(), lineW);
            tavernEntryScroll = BuildCardScroll(tavernEntryPanel, out tavernEntryScrollRect, out tavernEntryScrollContent, out tavernEntryScrollFit);
            EntryLine(tavernEntryScrollContent, out tavernEntryLine, out tavernEntryLineShade, out tavernEntryLineFit, " ", UiType.Body, FrontArt.Regular(), lineW);
            EntryLine(tavernEntryScrollContent, out tavernEntryBody, out tavernEntryBodyShade, out tavernEntryBodyFit, " ", UiType.Body, FrontArt.Regular(), lineW);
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
            FitTavernEntry();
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
            if (!optionsOpen && (logbookOpen || loreOpen))
            {
                CloseBooks();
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
            PlaySfx.StopForTitle();
            RoadAmbience.StopForTitle();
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
            if (string.IsNullOrEmpty(TownSpotKey()))
                PlaySfx.StopLocation();
            bool gatesMap = !session.Traveling && page == Page.Plaza && plazaSpot == PlazaSpot.Gates;
            bool townUi = !session.Traveling && !lookingAtMap && !session.RestPending;
            dock.gameObject.SetActive(townUi);
            if (locationBar != null)
                locationBar.gameObject.SetActive(townUi);
            travel.gameObject.SetActive(session.Traveling || lookingAtMap || gatesMap);
            PaintLegStrip();
            FitMapFrame();
            LayoutTown();
            marketPage.SetActive(page == Page.Market);
            plazaPage.SetActive(page == Page.Plaza);
            ShowPlazaSpot();
            tavernTab.gameObject.SetActive(true);
            stablesTab.gameObject.SetActive(EconomyCatalog.IsCity(session.Dock));
            TintPace(marketTab, page == Page.Market);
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
            if (travelDemo != null)
                travelDemo.SetCoveredByBook(logbookOpen || loreOpen);
            if (introRoot != null)
            {
                introRoot.gameObject.SetActive(introOpen);
                if (introOpen)
                    FitIntroCard();
            }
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
            PaintHaggleNote();
            SyncRoads();
            PlaceRoadButtons();
            PaintGatesInfo();
            FitOutlook();
            PaintScoutGates();
            PaintLock(waterButton, session.CanFillWater(), FillReady("Fill water", GoodId.Water, session.WaterLitres, session.KitWaterCapacity), FillLock("Fill water", GoodId.Water, session.WaterLitres, session.KitWaterCapacity));
            PaintLock(foodButton, session.CanFillFood(), FillReady("Fill food", GoodId.Rations, session.RationKg, session.KitRationCapacity), FillLock("Fill food", GoodId.Rations, session.RationKg, session.KitRationCapacity));

            RebuildMarket();
            NoteSelection();
            RebuildLogbook();
            RebuildLore();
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
            else if (rumourOpen)
            {
                LockButtons();
                if (rumourRoot != null)
                    EnableUnder(rumourRoot);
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
        }

        void HideUnfinished()
        {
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
            var continueRt = continueButton.GetComponent<RectTransform>();
            bool written = encounter && (session.EncounterWritten || session.RestPending);
            if (!written)
            {
                FitCardBody(72f, false);
                ShowCardBodyBar(false);
                PlaceRoadCard(520f);
                continueRt.anchorMin = continueRt.anchorMax = new Vector2(0.5f, 0.5f);
                continueRt.pivot = new Vector2(0.5f, 0.5f);
                continueRt.sizeDelta = new Vector2(280f, 56f);
                continueRt.anchoredPosition = new Vector2(0f, -20f);
                return;
            }

            ShowCardBodyBar(false);
            float textNeed = MeasureCardBody();
            bool third = encounterChoiceC != null && encounterChoiceC.gameObject.activeSelf;
            float rowA = choices ? ChoicePlateHeight(encounterChoiceA) : 0f;
            float rowB = choices ? ChoicePlateHeight(encounterChoiceB) : 0f;
            float rowC = third ? ChoicePlateHeight(encounterChoiceC) : 0f;
            float buttonBlock = choices ? rowA + 12f + rowB + (third ? 12f + rowC : 0f) : 64f;
            float head = CardInset + 56f;
            float textH;
            float panelH;
            bool scroll;
            FitCardBand(textNeed, buttonBlock, out textH, out panelH, out scroll);
            if (scroll)
            {
                ShowCardBodyBar(true);
                textNeed = MeasureCardBody();
                FitCardBand(textNeed, buttonBlock, out textH, out panelH, out scroll);
            }

            FitCardBody(textH, scroll);
            ShowCardBodyBar(scroll);
            PlaceRoadCard(panelH);
            float top = -(head + textH + 20f);
            if (choices)
            {
                PlaceEncounterChoice(encounterChoiceA, top, rowA);
                PlaceEncounterChoice(encounterChoiceB, top - rowA - 12f, rowB);
                if (third)
                    PlaceEncounterChoice(encounterChoiceC, top - rowA - rowB - 24f, rowC);
                ResizePlate(encounterChoiceA, 680f, rowA);
                ResizePlate(encounterChoiceB, 680f, rowB);
                if (third)
                    ResizePlate(encounterChoiceC, 680f, rowC);
            }

            continueRt.anchorMin = continueRt.anchorMax = new Vector2(0.5f, 1f);
            continueRt.pivot = new Vector2(0.5f, 1f);
            continueRt.sizeDelta = new Vector2(320f, 56f);
            continueRt.anchoredPosition = new Vector2(0f, top);
            ResizePlate(continueButton, 320f, 56f);
        }

        void FitCardBand(float textNeed, float buttonBlock, out float textH, out float panelH, out bool scroll)
        {
            float head = CardInset + 56f;
            float gap = 24f;
            float chrome = head + gap + buttonBlock;
            float maxH = CardBandMax();
            float need = chrome + textNeed + CardInset;
            scroll = false;
            if (need <= maxH)
            {
                textH = textNeed;
                panelH = Mathf.Max(520f, need);
                return;
            }

            panelH = maxH;
            float room = maxH - chrome - CardInset;
            if (textNeed <= room + 1f)
            {
                textH = textNeed;
                return;
            }

            const float framePad = 64f;
            float tightRoom = maxH - chrome - framePad;
            if (textNeed <= tightRoom + 1f)
            {
                textH = textNeed;
                return;
            }

            scroll = true;
            textH = SnapCardBodyLines(Mathf.Max(CardBodyLineHeight(), room));
        }

        float MeasureCardBody()
        {
            float width = CardBodyWidth();
            string copy = cardBody.text ?? "";
            cardBody.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            cardBody.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 640f);
            cardBody.ForceMeshUpdate();
            float line = CardBodyLineHeight();
            int lines = 1;
            if (cardBody.textInfo != null)
                lines = Mathf.Max(1, cardBody.textInfo.lineCount);
            float preferred = cardBody.GetPreferredValues(copy, width, 0f).y;
            int prefLines = Mathf.Max(1, Mathf.CeilToInt((preferred - 0.5f) / Mathf.Max(1f, line)));
            if (prefLines > lines)
                lines = prefLines;
            return lines * line + 6f;
        }

        float CardBodyWidth()
        {
            float width = CardWidth - CardInset * 2f;
            if (cardBodyBar != null && cardBodyBar.gameObject.activeSelf)
                width -= SlimScroll + SlimScrollGap;
            return width;
        }

        float CardBodyLineHeight()
        {
            if (cardBody != null)
            {
                cardBody.ForceMeshUpdate();
                if (cardBody.textInfo != null && cardBody.textInfo.lineCount > 0)
                    return Mathf.Max(UiType.Body, cardBody.textInfo.lineInfo[0].lineHeight);
            }

            return UiType.Body * 1.25f;
        }

        float SnapCardBodyLines(float height)
        {
            float line = CardBodyLineHeight();
            int lines = Mathf.Max(1, Mathf.FloorToInt((height + 0.5f) / Mathf.Max(1f, line)));
            return lines * line;
        }

        void ShowCardBodyBar(bool scroll)
        {
            if (cardBodyScroll == null || cardBodyRect == null)
                return;
            if (cardBodyBar == null)
            {
                AttachSlimScrollbar(cardBodyRect);
                Transform found = cardBodyScroll.Find("Bar");
                if (found != null)
                    cardBodyBar = found as RectTransform;
            }

            if (cardBodyBar != null)
                cardBodyBar.gameObject.SetActive(scroll);
            if (cardBodyView != null)
            {
                cardBodyView.offsetMin = Vector2.zero;
                cardBodyView.offsetMax = scroll
                    ? new Vector2(-(SlimScroll + SlimScrollGap), 0f)
                    : Vector2.zero;
            }

            if (cardBodyRect != null)
            {
                cardBodyRect.verticalScrollbarVisibility = scroll
                    ? ScrollRect.ScrollbarVisibility.Permanent
                    : ScrollRect.ScrollbarVisibility.AutoHide;
            }
        }

        void FitCardBody(float textH, bool scroll)
        {
            if (cardBodyScroll == null || cardBodyContent == null)
                return;
            cardBodyScroll.sizeDelta = new Vector2(-CardInset * 2f, textH);
            cardBodyScroll.anchoredPosition = new Vector2(0f, -(CardInset + 56f));
            float contentH = scroll ? Mathf.Max(textH, MeasureCardBody()) : textH;
            cardBodyContent.sizeDelta = new Vector2(0f, contentH);
            cardBodyContent.anchoredPosition = Vector2.zero;
            if (cardBodyRect != null)
            {
                cardBodyRect.vertical = scroll;
                cardBodyRect.verticalNormalizedPosition = 1f;
            }
        }

        float CardBandMax()
        {
            return OverlayBandMax();
        }

        void PlaceRoadCard(float height)
        {
            if (cardPanel == null)
                return;
            float maxH = CardBandMax();
            if (height > maxH)
                height = maxH;
            cardPanel.sizeDelta = new Vector2(CardWidth, height);
            cardPanel.anchorMin = cardPanel.anchorMax = new Vector2(0.5f, 0.5f);
            cardPanel.pivot = new Vector2(0.5f, 0.5f);
            cardPanel.anchoredPosition = new Vector2(0f, (DockHeight - TopBarHeight) * 0.5f);
        }

        float ChoicePlateHeight(Button button)
        {
            if (button == null)
                return 64f;
            var text = button.GetComponentInChildren<TextMeshProUGUI>();
            if (text == null)
                return 64f;
            float width = 640f - 32f;
            float need = text.GetPreferredValues(text.text ?? "", width, 0f).y + 18f;
            return Mathf.Max(64f, need);
        }

        static void PlaceEncounterChoice(Button button, float top, float height)
        {
            if (button == null)
                return;
            var rect = button.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(680f, height);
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
            text.alignment = TextAlignmentOptions.Center;
            text.enableAutoSizing = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            var textRt = text.rectTransform;
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = new Vector2(16f, 6f);
            textRt.offsetMax = new Vector2(-16f, -6f);
            if (string.IsNullOrEmpty(hint))
            {
                text.richText = false;
                text.text = label;
                return;
            }

            text.richText = true;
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
            {
                text.color = on ? ButtonSkin.LabelNormal : ButtonSkin.LabelDisabled;
                text.textWrappingMode = TextWrappingModes.Normal;
                text.overflowMode = TextOverflowModes.Overflow;
                text.enableAutoSizing = false;
                text.fontSize = UiType.Body;
            }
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
                bool embark = session.MapJourneyUnlocked;
                encounterChoiceA.interactable = embark;
                encounterChoiceB.interactable = true;
                if (!embark)
                    PaintLock(encounterChoiceA, false, session.RestEmbarkLabel, "Need all five Sarn Heirlooms");
                else
                    PaintLock(encounterChoiceA, true, session.RestEmbarkLabel, "");
                PaintLock(encounterChoiceB, true, session.RestReturnLabel, "");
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
                PaintLock(dawnButton, session.CanWaitUntilDawn(), "Wait until dawn", "Already dawn");
                PaintLock(duskButton, session.CanWaitUntilDusk(), "Wait until dusk", "Already dusk");
                if (foragePaceButton != null && foragePaceButton.gameObject.activeSelf)
                    PaintLock(foragePaceButton, session.CanForage(), "Forage", ForageLock());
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
            ClearChildren(wagonHost);
            HideHover();
            buttons.RemoveAll(button => button == null);

            if (page != Page.Market || logbookOpen || loreOpen || optionsOpen || choosingRoad
                || session.CampPending || session.AwaitingPace || session.EncounterPending)
                sortMenuOpen = false;

            List<GoodId> goods = OrderShop();
            for (int i = 0; i < goods.Count; i++)
                LedgerGood(shopLeft, goods[i]);
            KeepSelectedShopRow();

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
                hostFit.minHeight = 0f;
                hostFit.flexibleHeight = 1f;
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
                order = session.DealBuy(b).CompareTo(session.DealBuy(a));
            else if (shopSort == ShopSort.PriceLow)
                order = session.DealBuy(a).CompareTo(session.DealBuy(b));
            else if (shopSort == ShopSort.Demand)
                order = DemandRank(a).CompareTo(DemandRank(b));
            else if (shopSort == ShopSort.DemandLow)
                order = DemandRankLow(a).CompareTo(DemandRankLow(b));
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

        int DemandRankLow(GoodId good)
        {
            switch (EconomyCatalog.DemandOf(session.Dock, good, session.StockOf(session.Dock, good)))
            {
                case DemandBand.Low:
                    return 0;
                case DemandBand.Mid:
                    return 1;
                case DemandBand.High:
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
            tradeLock = string.Empty;
            drawn = -1;
        }

        void ClickShop(GoodId good)
        {
            if (!ShiftHeld())
            {
                SelectShop(good);
                return;
            }

            SelectShop(good);
            ShiftBuy(good);
        }

        void ClickWagon(int index)
        {
            if (!ShiftHeld())
            {
                SelectWagon(index);
                return;
            }

            SelectWagon(index);
            if (index < 0 || session == null || index >= session.CargoCount)
                return;
            ShiftSell(session.CargoGoodAt(index));
        }

        static bool ShiftHeld()
        {
            Keyboard keyboard = Keyboard.current;
            return keyboard != null && (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);
        }

        void ShiftBuy(GoodId good)
        {
            if (session.CanBuy(good))
            {
                PressBuy();
                return;
            }

            tradeLock = BuyLock(true, good);
            drawn = -1;
        }

        void ShiftSell(GoodId good)
        {
            if (session.CanSell(good))
            {
                PressSell();
                return;
            }

            tradeLock = SellLock(true, good);
            drawn = -1;
        }

        void KeepSelectedShopRow()
        {
            if (shopScroll == null || shopLeft == null || shopScroll.viewport == null || !shopSelected)
                return;
            Canvas.ForceUpdateCanvases();
            Transform found = shopLeft.Find(pickedGood.ToString());
            RectTransform row = found as RectTransform;
            if (row == null)
                return;
            RectTransform viewport = shopScroll.viewport;
            float contentH = shopLeft.rect.height;
            float viewH = viewport.rect.height;
            if (contentH <= viewH + 1f)
            {
                shopScroll.verticalNormalizedPosition = 1f;
                return;
            }

            Vector3[] viewCorners = new Vector3[4];
            Vector3[] rowCorners = new Vector3[4];
            viewport.GetWorldCorners(viewCorners);
            row.GetWorldCorners(rowCorners);
            float shift = 0f;
            if (rowCorners[1].y > viewCorners[1].y)
                shift = rowCorners[1].y - viewCorners[1].y;
            else if (rowCorners[0].y < viewCorners[0].y)
                shift = rowCorners[0].y - viewCorners[0].y;
            if (Mathf.Abs(shift) < 0.5f)
                return;
            float range = contentH - viewH;
            float current = (1f - shopScroll.verticalNormalizedPosition) * range;
            float next = Mathf.Clamp(current - shift, 0f, range);
            shopScroll.verticalNormalizedPosition = 1f - next / range;
        }

        internal void ShotScrollShop(bool bottom)
        {
            if (shopScroll == null)
                return;
            Canvas.ForceUpdateCanvases();
            shopScroll.verticalNormalizedPosition = bottom ? 0f : 1f;
        }

        void SelectWagon(int index)
        {
            if (index < 0 || index >= session.CargoCount)
                return;
            shopSelected = false;
            wagonPick = index;
            pickedGood = session.CargoGoodAt(index);
            sortMenuOpen = false;
            tradeLock = string.Empty;
            drawn = -1;
        }

        void PressBuy()
        {
            if (!SelectionLive())
                return;
            GoodId good = SelectedGood();
            int coinBefore = session.Coin;
            if (!session.TryBuy(good))
                return;
            tradeLock = string.Empty;
            MarketSounds.PlayBuy(good);
            ShowBuyJuice(coinBefore - session.Coin);
        }

        void PressSell()
        {
            if (!SelectionLive())
                return;
            SellUnits(SelectedGood(), 1);
        }

        void PressMaxBuy()
        {
            if (!SelectionLive())
                return;
            GoodId good = SelectedGood();
            int coinBefore = session.Coin;
            bool moved = false;
            while (session.TryBuy(good))
                moved = true;
            if (!moved)
                return;
            tradeLock = string.Empty;
            MarketSounds.PlayBuy(good);
            ShowBuyJuice(coinBefore - session.Coin);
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
            tradeLock = string.Empty;
            int gained = session.Coin - coinBefore;
            MarketSounds.PlaySale(gained);
            PlaySfx.PlayCoin();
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
            RowLayout(row, 28f);
            LegendItem(row, LocalRoleKind.MadeHere, "Made here");
            LegendItem(row, LocalRoleKind.NeededHere, "Needed here");
            LegendItem(row, LocalRoleKind.Contraband, "Contraband");
        }

        void LegendItem(RectTransform parent, LocalRoleKind role, string label)
        {
            var item = Child(parent, label);
            RowLayout(item, 6f);
            var itemFit = item.gameObject.AddComponent<LayoutElement>();
            itemFit.flexibleWidth = 0f;
            RoleMark(item, role);
            TextMeshProUGUI text = Body(item, UiType.Small, TextAlignmentOptions.MidlineLeft);
            text.text = label;
            text.color = Ink;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            float width = Mathf.Ceil(text.GetPreferredValues(label).x) + 4f;
            var textFit = text.gameObject.AddComponent<LayoutElement>();
            textFit.preferredWidth = width;
            textFit.minWidth = width;
            textFit.flexibleWidth = 0f;
            itemFit.preferredWidth = 16f + 6f + width;
            itemFit.minWidth = itemFit.preferredWidth;
        }

        void LedgerHeader(RectTransform host)
        {
            var row = Child(host, "Head");
            PinHeight(row, ShopHeaderHeight, 0f);
            RowLayout(row, 8f);
            LedgerIcon(row, null, ShopIconSize);
            ShopName(row, "Good", Quiet);
            RoleMark(row, LocalRoleKind.None);
            ShopGap(row);
            LedgerLine(row, "Stock", 78f, TextAlignmentOptions.MidlineRight, Quiet);
            LedgerLine(row, "Buy", 72f, TextAlignmentOptions.MidlineRight, Quiet);
            LedgerLine(row, "Demand", 112f, TextAlignmentOptions.MidlineRight, Quiet);
        }

        void LedgerGood(RectTransform host, GoodId good)
        {
            var row = Child(host, good.ToString());
            var fit = row.gameObject.AddComponent<LayoutElement>();
            fit.flexibleHeight = 0f;
            fit.minHeight = ShopRowHeight;
            fit.preferredHeight = ShopRowHeight;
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
            button.onClick.AddListener(() => ClickShop(captured));
            UiClicks.Hook(button);
            buttons.Add(button);
            RowLayout(row, 8f);

            LocalRoleKind role = EconomyCatalog.LocalRole(session.Dock, good);
            LedgerIcon(row, good, ShopIconSize);
            ShopName(row, CaravanSession.GoodName(good), Ink);
            RoleMark(row, role);
            ShopGap(row);
            int stock = session.StockOf(session.Dock, good);
            LedgerLine(row, stock.ToString(), 78f, TextAlignmentOptions.MidlineRight, Ink);
            LedgerLine(row, session.DealBuy(good).ToString(), 72f, TextAlignmentOptions.MidlineRight, RoleInk(role));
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
            button.onClick.AddListener(() => ClickWagon(captured));
            UiClicks.Hook(button);
            buttons.Add(button);
            RowLayout(row, 4f);

            LedgerIcon(row, good);
            LedgerName(row, CaravanSession.GoodName(good), Ink);
            int qty = session.CargoOf(good);
            LedgerLine(row, qty.ToString(), 44f, TextAlignmentOptions.MidlineRight, Ink);
            LedgerLine(row, (qty * EconomyCatalog.Weight(good)).ToString(), 44f, TextAlignmentOptions.MidlineRight, Ink);
            int worst = WorstHeld(good);
            bool buys = EconomyCatalog.Buys(session.Dock, good);
            string sell = buys && worst >= 0 ? session.DealSell(worst).ToString() : "\u2014";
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
            tradeStripFit.preferredHeight = 156f;
            tradeStripFit.minHeight = 156f;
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
            haggleMark = Body(prices, UiType.Small, TextAlignmentOptions.MidlineLeft);
            haggleMark.color = FrontUi.Gold;
            haggleMark.text = "Haggled";
            haggleMark.textWrappingMode = TextWrappingModes.NoWrap;
            haggleMark.overflowMode = TextOverflowModes.Overflow;
            var markFit = haggleMark.gameObject.AddComponent<LayoutElement>();
            markFit.flexibleWidth = 0f;
            markFit.preferredWidth = 72f;
            markFit.minWidth = 72f;
            haggleMark.gameObject.SetActive(false);
            tradeSellText = Body(prices, UiType.Small, TextAlignmentOptions.MidlineRight);
            tradeSellText.color = Ink;
            tradeSellText.textWrappingMode = TextWrappingModes.NoWrap;
            tradeSellText.overflowMode = TextOverflowModes.Overflow;
            var sellFit = tradeSellText.gameObject.AddComponent<LayoutElement>();
            sellFit.flexibleWidth = 1f;

            var actions = Child(strip, "Actions");
            PinHeight(actions, 44f, 0f);
            RowLayout(actions, 8f);
            buyButton = TradePlate(actions, "Buy", PressBuy, 0f, 44f);
            sellButton = TradePlate(actions, "Sell", PressSell, 0f, 44f);

            var haggleRow = Child(strip, "HaggleRow");
            PinHeight(haggleRow, 44f, 0f);
            var haggleLayout = haggleRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            haggleLayout.spacing = 0f;
            haggleLayout.padding = new RectOffset(2, 2, 0, 0);
            haggleLayout.childAlignment = TextAnchor.MiddleCenter;
            haggleLayout.childControlWidth = true;
            haggleLayout.childControlHeight = true;
            haggleLayout.childForceExpandWidth = false;
            haggleLayout.childForceExpandHeight = true;
            var haggleLeft = Child(haggleRow, "Left");
            var haggleLeftFit = haggleLeft.gameObject.AddComponent<LayoutElement>();
            haggleLeftFit.flexibleWidth = 1f;
            haggleLeftFit.minWidth = 0f;
            haggleButton = TradePlate(haggleRow, "Haggle", PressHaggle, 168f, 44f);
            var haggleRight = Child(haggleRow, "Right");
            var haggleRightFit = haggleRight.gameObject.AddComponent<LayoutElement>();
            haggleRightFit.flexibleWidth = 1f;
            haggleRightFit.minWidth = 0f;
            haggleTip = haggleButton.gameObject.AddComponent<HoverTooltip>();
            PaintHaggleTip();

            lastTradeLine = Body(strip, UiType.Small, TextAlignmentOptions.MidlineLeft);
            lastTradeLine.color = Ink;
            lastTradeLine.textWrappingMode = TextWrappingModes.NoWrap;
            lastTradeLine.overflowMode = TextOverflowModes.Overflow;
            PinHeight(lastTradeLine.rectTransform, 22f, 0f);
            lastTradeLine.gameObject.SetActive(false);

            tradeLockLine = Body(strip, UiType.Small, TextAlignmentOptions.MidlineLeft);
            tradeLockLine.color = Ink;
            tradeLockLine.textWrappingMode = TextWrappingModes.NoWrap;
            tradeLockLine.overflowMode = TextOverflowModes.Overflow;
            PinHeight(tradeLockLine.rectTransform, 22f, 0f);
            tradeLockLine.gameObject.SetActive(false);

            haggleNote = Body(strip, UiType.Small, TextAlignmentOptions.Center);
            haggleNote.color = Ink;
            haggleNote.textWrappingMode = TextWrappingModes.Normal;
            haggleNote.overflowMode = TextOverflowModes.Overflow;
            PinHeight(haggleNote.rectTransform, 28f, 0f);
            haggleNote.gameObject.SetActive(false);
        }

        Button TradePlate(RectTransform parent, string label, UnityEngine.Events.UnityAction action, float width)
        {
            return TradePlate(parent, label, action, width, 36f);
        }

        Button TradePlate(RectTransform parent, string label, UnityEngine.Events.UnityAction action, float width, float height)
        {
            Button button = Tab(parent, label, action, true);
            TextMeshProUGUI text = button.GetComponentInChildren<TextMeshProUGUI>();
            if (text != null)
            {
                text.fontSize = UiType.Small;
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.overflowMode = TextOverflowModes.Overflow;
                text.alignment = TextAlignmentOptions.Center;
                text.rectTransform.offsetMin = new Vector2(4f, 0f);
                text.rectTransform.offsetMax = new Vector2(-4f, 0f);
            }

            LayoutElement element = button.GetComponent<LayoutElement>();
            element.preferredHeight = height;
            element.minHeight = height;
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

            ButtonSkin.ApplyScrubstone(button);
            ButtonSkin.Fit(button);
            if (button.GetComponent<HoverTooltip>() == null)
                button.gameObject.AddComponent<HoverTooltip>();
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
            bool live = SelectionLive();
            GoodId good = SelectedGood();
            detailName.text = live ? CaravanSession.GoodName(good) : "Select a good";
            detailName.color = live ? FrontUi.Gold : Quiet;
            if (detailTip != null)
            {
                detailTip.SetText(live ? EconomyCatalog.GoodsTip(session.Dock, good) : "");
                detailTip.ShowPinned(false);
            }

            if (tradeIcon != null)
            {
                Texture2D texture = live ? Resources.Load<Texture2D>("Goods/" + good) : null;
                tradeIcon.texture = texture;
                tradeIcon.color = texture != null ? Color.white : Color.clear;
            }

            int oneTaken = 0;
            int oneCoin = 0;
            if (live)
                oneCoin = session.QuoteSellRun(good, 1, out oneTaken);

            bool haggled = session.HagglePending;
            if (tradeBuyText != null)
            {
                tradeBuyText.text = live ? "Buy " + session.DealBuy(good) : "Buy: none";
                tradeBuyText.color = live && haggled ? FrontUi.Gold : Ink;
                FitTradePrice(tradeBuyText);
            }
            if (haggleMark != null)
                haggleMark.gameObject.SetActive(live && haggled);
            if (tradeSellText != null)
            {
                tradeSellText.text = live && oneTaken > 0 ? "Sell " + oneCoin : "Sell: none held";
                tradeSellText.color = live && oneTaken > 0 && haggled ? FrontUi.Gold : Ink;
                FitTradePrice(tradeSellText);
            }
            PlateText(buyButton, "Buy");
            PlateText(sellButton, "Sell");
            PaintLastTrade(good, live);
            PaintTradeLockLine();
            PaintHaggleTip();
            FitTradeStrip();
            ApplyFreeButtons();
        }

        void PaintTradeLockLine()
        {
            if (tradeLockLine == null)
                return;
            bool show = !string.IsNullOrEmpty(tradeLock);
            tradeLockLine.gameObject.SetActive(show);
            if (show)
                tradeLockLine.text = tradeLock;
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
            float height = 156f;
            if (lastTradeLine != null && lastTradeLine.gameObject.activeSelf)
                height += 26f;
            if (tradeLockLine != null && tradeLockLine.gameObject.activeSelf)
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
            LedgerIcon(row, good, 28f);
        }

        void LedgerIcon(RectTransform row, GoodId? good, float size)
        {
            var slot = Child(row, "Icon");
            var fit = slot.gameObject.AddComponent<LayoutElement>();
            fit.preferredWidth = size;
            fit.minWidth = size;
            fit.preferredHeight = size;
            fit.minHeight = size;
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

        void ShopName(RectTransform row, string value, Color color)
        {
            var box = Child(row, "Name");
            var fit = box.gameObject.AddComponent<LayoutElement>();
            TextMeshProUGUI text = Body(box, UiType.Small, TextAlignmentOptions.MidlineLeft);
            Stretch(text.rectTransform);
            text.text = value;
            text.color = color;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            float width = Mathf.Ceil(text.GetPreferredValues(value).x) + 2f;
            fit.preferredWidth = width;
            fit.minWidth = width;
            fit.flexibleWidth = 0f;
        }

        void ShopGap(RectTransform row)
        {
            var gap = Child(row, "Gap");
            var fit = gap.gameObject.AddComponent<LayoutElement>();
            fit.minWidth = 8f;
            fit.preferredWidth = 8f;
            fit.flexibleWidth = 1f;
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
            SelectDefaultRoad();
        }

        void SelectDefaultRoad()
        {
            if (session == null || session.Traveling || roadLit || sarnRoadLit)
                return;
            if (neighborDests.Count == 0 || !session.CanTakeRoad())
                return;
            pendingDest = neighborDests[0];
            roadLit = true;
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
            if (!onMap && gatesInfo != null)
                gatesInfo.SetSiblingIndex(neighborRoads.Count + (sarnRoadButton != null ? 1 : 0));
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

        void PaintGatesInfo()
        {
            bool show = roadLit || sarnRoadLit;
            if (gatesInfo != null)
                gatesInfo.gameObject.SetActive(show);
            if (!show)
            {
                if (outlookText != null)
                    outlookText.text = string.Empty;
                if (weatherPredictText != null)
                    weatherPredictText.text = string.Empty;
                if (weatherChangeText != null)
                    weatherChangeText.text = string.Empty;
                if (travelTimeText != null)
                    travelTimeText.text = string.Empty;
                if (nextCampText != null)
                    nextCampText.gameObject.SetActive(false);
                return;
            }

            if (nextCampText != null)
                nextCampText.gameObject.SetActive(false);

            if (sarnRoadLit)
            {
                if (outlookText != null)
                {
                    outlookText.gameObject.SetActive(true);
                    outlookText.text = session.OutlookSarnLine();
                }

                if (weatherPredictText != null)
                    weatherPredictText.gameObject.SetActive(false);
                if (weatherChangeText != null)
                    weatherChangeText.gameObject.SetActive(false);
                if (travelTimeText != null)
                    travelTimeText.gameObject.SetActive(false);
                return;
            }

            if (outlookText != null)
                outlookText.gameObject.SetActive(false);
            if (weatherPredictText != null)
            {
                weatherPredictText.gameObject.SetActive(true);
                weatherPredictText.text = session.GatesWeatherLine(pendingDest);
            }

            string change = session.GatesChangeLine(pendingDest);
            if (weatherChangeText != null)
            {
                weatherChangeText.text = change;
                weatherChangeText.gameObject.SetActive(!string.IsNullOrEmpty(change));
            }

            if (travelTimeText != null)
            {
                travelTimeText.gameObject.SetActive(true);
                travelTimeText.text = session.GatesTravelLine(pendingDest);
            }

            if (weatherPredictTip != null)
                weatherPredictTip.SetText(session.GatesWeatherTip(pendingDest));
            if (travelTimeTip != null)
                travelTimeTip.SetText(session.GatesRationTip(pendingDest));
        }

        void FitOutlook()
        {
            Canvas.ForceUpdateCanvases();
            FitGatesLine(outlookText, outlookFit);
            FitGatesLine(weatherPredictText, null);
            FitGatesLine(weatherChangeText, null);
            FitGatesLine(travelTimeText, null);
            if (gatesInfo != null)
            {
                var infoFit = gatesInfo.GetComponent<LayoutElement>();
                if (infoFit == null)
                    infoFit = gatesInfo.gameObject.AddComponent<LayoutElement>();
                // A set preferred height wins over the layout group, so clear it before measuring the lines.
                infoFit.preferredHeight = -1f;
                infoFit.minHeight = -1f;
                LayoutRebuilder.ForceRebuildLayoutImmediate(gatesInfo);
                float height = LayoutUtility.GetPreferredHeight(gatesInfo);
                if (height < 36f)
                    height = 36f;
                infoFit.preferredHeight = height;
                infoFit.minHeight = height;
            }

            if (gatesColumn != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(gatesColumn);
            FitGatesColumn();
        }

        void FitGatesLine(TextMeshProUGUI line, LayoutElement fit)
        {
            if (line == null || !line.gameObject.activeSelf)
                return;
            line.textWrappingMode = TextWrappingModes.Normal;
            line.overflowMode = TextOverflowModes.Overflow;
            float width = GatesInfoTextWidth();
            float height = Mathf.Ceil(line.GetPreferredValues(line.text ?? string.Empty, width, 0f).y);
            float lineHeight = UiType.Body * 1.3f;
            if (height < lineHeight)
                height = lineHeight;
            if (fit == null)
                fit = line.GetComponent<LayoutElement>();
            if (fit == null)
                fit = line.gameObject.AddComponent<LayoutElement>();
            fit.preferredHeight = height;
            fit.minHeight = height;
        }

        float GatesInfoTextWidth()
        {
            if (gatesInfo != null && gatesInfo.rect.width > 80f)
                return Mathf.Max(80f, gatesInfo.rect.width - 32f);
            return Mathf.Max(80f, GatesPanelWidth - 16f - 32f);
        }

        string NextCampLine()
        {
            if (!roadLit && !sarnRoadLit)
                return string.Empty;
            string place = sarnRoadLit ? "Sarn's Rest" : CaravanSession.PlaceName(pendingDest);
            return "Travel to " + place;
        }

        void ApplyFreeButtons()
        {
            gearButton.interactable = true;
            logbookButton.interactable = true;
            loreButton.interactable = true;
            marketTab.interactable = true;
            bool canRoad = session.CanTakeRoad();
            for (int i = 0; i < neighborRoads.Count; i++)
            {
                if (neighborRoads[i] == null)
                    continue;
                string roadReady = "Take the road to " + CaravanSession.PlaceName(neighborDests[i]);
                PaintLock(neighborRoads[i], canRoad, roadReady, "Already on the road");
                PinGatesRoadLabel(neighborRoads[i]);
                bool chosen = roadLit && neighborDests[i] == pendingDest;
                TintRoad(neighborRoads[i], chosen);
            }

            if (sarnRoadButton != null)
            {
                PaintLock(sarnRoadButton, canRoad, "Take the road to Sarn's Rest", "Already on the road");
                PinGatesRoadLabel(sarnRoadButton);
                TintRoad(sarnRoadButton, sarnRoadLit);
            }
            bool embarkOn = (roadLit || sarnRoadLit) && canRoad;
            string embarkLock = !canRoad ? "Already on the road" : "Light a road first";
            PaintLock(embarkButton, embarkOn, "Embark", embarkLock);
            bool trading = SelectionLive();
            GoodId tradeGood = SelectedGood();
            bool canBuy = trading && session.CanBuy(tradeGood);
            bool canSell = trading && session.CanSell(tradeGood);
            PaintTradeLock(buyButton, canBuy, "Buy", canBuy
                ? "Buy one. Shift-click a good in the market list to buy one straight away."
                : BuyLock(trading, tradeGood));
            PaintTradeLock(sellButton, canSell, "Sell", canSell
                ? "Sell one. Shift-click a good in Your Caravan to sell one straight away."
                : SellLock(trading, tradeGood));
            sortButton.interactable = true;
            for (int i = 0; i < sortChoices.Count; i++)
                sortChoices[i].interactable = true;
            gatesTab.interactable = true;
            tavernTab.interactable = true;
            stablesTab.interactable = true;
            PaintLock(restButton, session.CanRest(), "Rest", RestLock());
            if (socializeButton != null)
                PaintLock(socializeButton, session.CanSocialize(), "Socialise", SocializeLock());
            if (haggleButton != null)
            {
                bool pending = session.HagglePending;
                bool haggleOn = pending || session.CanHaggle();
                PaintLock(haggleButton, haggleOn, "Haggle", HaggleLock());
                TintPace(haggleButton, pending);
                if (haggleTip != null && !haggleOn)
                    haggleTip.SetText(HaggleLock());
                else
                    PaintHaggleTip();
            }

            if (scoutMarketButton != null)
            {
                bool scoutOn = roadLit && !sarnRoadLit && session.CanScoutMarket(pendingDest);
                string scoutLock = ScoutLock();
                PaintLock(scoutMarketButton, scoutOn, "Send a sand swift", scoutLock);
                TextMeshProUGUI scoutLabel = scoutMarketButton.GetComponentInChildren<TextMeshProUGUI>();
                if (scoutLabel != null)
                {
                    scoutLabel.enableAutoSizing = false;
                    scoutLabel.fontSize = UiType.Body;
                    scoutLabel.fontSizeMin = UiType.Body;
                    scoutLabel.fontSizeMax = UiType.Body;
                }

                if (scoutTip != null)
                    scoutTip.SetText(scoutOn
                        ? "Send a sand swift for 2 action points. It brings back every price in this town, and they go in your logbook."
                        : scoutLock);
            }

            PinGatesRoadLabels();
            FitGatesColumn();
            PaintLock(waterButton, session.CanFillWater(), FillReady("Fill water", GoodId.Water, session.WaterLitres, session.KitWaterCapacity), FillLock("Fill water", GoodId.Water, session.WaterLitres, session.KitWaterCapacity));
            PaintLock(foodButton, session.CanFillFood(), FillReady("Fill food", GoodId.Rations, session.RationKg, session.KitRationCapacity), FillLock("Fill food", GoodId.Rations, session.RationKg, session.KitRationCapacity));
            string paceLock = !session.Traveling ? "Not on the road" : "The road is held";
            bool paceOn = session.Traveling && !session.HoldTravel;
            PaintLock(pauseButton, paceOn, "Pause", paceLock);
            PaintLock(pace1, paceOn, "1×", paceLock);
            PaintLock(pace2, paceOn, "2×", paceLock);
            PaintLock(pace4, paceOn, "4×", paceLock);
            backButton.interactable = true;
        }

        static void PaintTradeLock(Button button, bool on, string ready, string hover)
        {
            if (button == null)
                return;
            button.interactable = on;
            PlateText(button, ready);
            SetLockTip(button, hover ?? "");
        }

        static void PaintLock(Button button, bool on, string ready, string reason)
        {
            if (button == null)
                return;
            button.interactable = on;
            TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>();
            if (label == null)
                return;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.enableAutoSizing = false;
            bool locked = !on && !string.IsNullOrEmpty(reason);
            bool selectOnly = locked && reason == "Select a good";
            bool showReason = locked && !selectOnly && ReasonFits(button, label, reason);
            label.text = showReason ? reason : ready;
            SetLockTip(button, locked && !showReason ? reason : "");
        }

        static bool ReasonFits(Button button, TextMeshProUGUI label, string reason)
        {
            RectTransform rect = button.transform as RectTransform;
            if (rect == null || label == null || string.IsNullOrEmpty(reason))
                return false;
            float width = rect.rect.width - 10f;
            if (width < 28f)
                return false;
            Vector2 size = label.GetPreferredValues(reason);
            if (size.x > width)
                return false;
            float line = Mathf.Max(12f, label.fontSize) * 1.45f;
            return size.y <= line;
        }

        static void SetLockTip(Button button, string tip)
        {
            HoverTooltip hover = button.GetComponent<HoverTooltip>();
            if (hover == null)
            {
                if (string.IsNullOrEmpty(tip))
                    return;
                hover = button.gameObject.AddComponent<HoverTooltip>();
            }

            hover.SetText(tip ?? "");
        }

        string BuyLock(bool trading, GoodId good)
        {
            if (!trading)
                return "Select a good";
            if (session.StockOf(session.Dock, good) <= 0)
                return "None for sale";
            int price = session.DealBuy(good);
            if (session.Coin < price)
                return "Need " + price + " coin";
            if (session.CargoSpace() + EconomyCatalog.Space(good) > session.CargoSpaceCap)
                return "Cargo full";
            if (session.CargoWeight() + EconomyCatalog.Weight(good) > session.CargoWeightCap)
                return "Too heavy";
            return "Cannot buy";
        }

        string SellLock(bool trading, GoodId good)
        {
            if (!trading)
                return "Select a good";
            if (session.CargoOf(good) <= 0)
                return "None held";
            if (!EconomyCatalog.Buys(session.Dock, good))
                return "This place does not buy it";
            return "Cannot sell";
        }

        string RestLock()
        {
            if (session.Traveling)
                return "Already on the road";
            if (session.RestedThisVisit)
                return "Already rested this visit";
            return "Action points are full.";
        }

        string SocializeLock()
        {
            if (session.Traveling)
                return "Already on the road";
            int need = GameConfig.Actions.socialize;
            return "Need " + need + (need == 1 ? " action point" : " action points");
        }

        string HaggleLock()
        {
            if (session.Traveling)
                return "Already on the road";
            int need = GameConfig.Actions.haggle;
            return "Need " + need + (need == 1 ? " action point" : " action points");
        }

        string ScoutLock()
        {
            if (session.Traveling)
                return "Already on the road";
            if (sarnRoadLit)
                return "Sarn's Rest has no market to scout";
            if (!roadLit)
                return "Light a neighbour road first";
            int need = GameConfig.Actions.scout;
            return "Need " + need + (need == 1 ? " action point" : " action points");
        }

        string FillReady(string verb, GoodId good, float held, float capacity)
        {
            if (held >= capacity - 0.0001f)
                return verb + " · full";
            if (session.StockOf(session.Dock, good) <= 0)
                return verb + " · none for sale";
            return verb + " · " + session.BuyCost(session.Dock, good) + " coin";
        }

        string FillLock(string verb, GoodId good, float held, float capacity)
        {
            if (session.Traveling)
                return "Already on the road";
            if (held >= capacity - 0.0001f)
                return verb + " · full";
            if (session.StockOf(session.Dock, good) <= 0)
                return verb + " · none for sale";
            int price = session.BuyCost(session.Dock, good);
            if (session.Coin < price)
                return "Need " + price + " coin";
            return verb;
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
            PaintHaggleNote();
            PollAgentToast();
            ConsiderLoreNotice();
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
                    npcTip.ShowPinned(false);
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

            float travelH = 1080f - TopBarHeight;
            float midH = travelH - DockHeight - BarGap * 2f;
            float mapH = Mathf.Max(8f, midH);
            float mapW = mapH * RoadPath.Aspect;
            float rowW = GatesPanelWidth + LocationGap + mapW;
            float bodyW = 1920f - LocationGap * 2f;
            float rowLeft = LocationGap + Mathf.Max(0f, (bodyW - rowW) * 0.5f);
            float mapLeft = rowLeft + GatesPanelWidth + LocationGap;
            mapFrame.anchorMin = Vector2.zero;
            mapFrame.anchorMax = Vector2.one;
            mapFrame.offsetMin = new Vector2(mapLeft, DockHeight + BarGap);
            mapFrame.offsetMax = new Vector2(mapLeft + mapW - 1920f, -BarGap);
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

        string TownSpotKey()
        {
            if (session == null || session.Traveling)
                return "";
            if (page == Page.Market)
                return "market";
            if (page != Page.Plaza)
                return "";
            if (plazaSpot == PlazaSpot.Tavern)
                return "tavern";
            if (plazaSpot == PlazaSpot.Stables)
                return "stables";
            return "gates";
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

        void ToggleLogbook()
        {
            if (logbookOpen)
            {
                CloseBooks();
                return;
            }

            OpenLogbook();
        }

        void OpenLogbook()
        {
            bool wasLore = loreOpen;
            logbookOpen = true;
            loreOpen = false;
            HoldBookPause();
            if (wasLore)
                PlaySfx.PlayBookClose();
            PlaySfx.PlayBookOpen();
            Redraw();
        }

        void CloseBooks()
        {
            if (!logbookOpen && !loreOpen)
                return;
            logbookOpen = false;
            loreOpen = false;
            ReleaseBookPause();
            PlaySfx.PlayBookClose();
            Redraw();
        }

        void HoldBookPause()
        {
            if (session == null || bookPauseHeld)
                return;
            bookPace = session.Pace;
            bookPauseHeld = true;
            if (session.Pace != 0)
                session.SetPaused(true);
        }

        void ReleaseBookPause()
        {
            if (!bookPauseHeld)
                return;
            bookPauseHeld = false;
            if (session == null)
                return;
            if (bookPace == 1 || bookPace == 2 || bookPace == 4)
                session.ChoosePace(bookPace);
        }

        bool BookHotkeysBlocked()
        {
            if (session == null || introOpen || hintOpen || swiftOpen || rumourOpen || optionsOpen)
                return true;
            if (departureOpen || session.EndScreenUp || session.EncounterPending || GateNoticeUp())
                return true;
            if (WantTavernEntry() || ShowMapLeaf())
                return true;
            if (session.RestPending || session.DeathPending || session.CriticalPending)
                return true;
            var events = EventSystem.current;
            if (events == null || events.currentSelectedGameObject == null)
                return false;
            GameObject selected = events.currentSelectedGameObject;
            return selected.GetComponent<TMP_InputField>() != null
                || selected.GetComponent<InputField>() != null;
        }

        void ReadBookKeys()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || BookHotkeysBlocked())
                return;
            if (keyboard.lKey.wasPressedThisFrame)
                ToggleLogbook();
            else if (keyboard.bKey.wasPressedThisFrame)
                ToggleLore();
        }

        void PlaceBook(RectTransform book)
        {
            if (book == null)
                return;
            book.anchorMin = Vector2.zero;
            book.anchorMax = Vector2.one;
            book.offsetMin = Vector2.zero;
            book.offsetMax = new Vector2(0f, -(TopBarHeight - SceneTuck));
        }

        Button BookCloseButton(RectTransform book, UnityEngine.Events.UnityAction close)
        {
            var go = new GameObject("Close", typeof(RectTransform));
            go.transform.SetParent(book, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-18f, -16f);
            rect.sizeDelta = new Vector2(BookClose, BookClose);
            go.AddComponent<Image>();
            var button = go.AddComponent<Button>();
            button.onClick.AddListener(close);
            ButtonSkin.ApplyWide(button);
            ButtonSkin.Fit(button);
            BookCloseBar(rect, 45f);
            BookCloseBar(rect, -45f);
            buttons.Add(button);
            go.transform.SetAsLastSibling();
            return button;
        }

        void BookCloseBar(RectTransform parent, float angle)
        {
            var bar = Child(parent, angle > 0f ? "SlashA" : "SlashB");
            bar.anchorMin = new Vector2(0.5f, 0.5f);
            bar.anchorMax = new Vector2(0.5f, 0.5f);
            bar.pivot = new Vector2(0.5f, 0.5f);
            bar.sizeDelta = new Vector2(22f, 3.5f);
            bar.anchoredPosition = Vector2.zero;
            bar.localEulerAngles = new Vector3(0f, 0f, angle);
            var image = bar.gameObject.AddComponent<Image>();
            image.sprite = quad;
            image.color = new Color(0.82f, 0.18f, 0.16f, 1f);
            image.raycastTarget = false;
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
            float notesHeight = LogbookSection(logbookNotes, "SarnsMap", "SARN HEIRLOOMS", AfterTitle(session.MapLogbookBlock(), "Sarn Heirlooms"));
            notesHeight += LogbookSection(logbookNotes, "RoadNotes", "ROAD NOTES", AfterTitle(session.RoadNotesBlock(), "Road notes"));
            notesHeight += 10f;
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
                layout.childForceExpandWidth = true;
                layout.childForceExpandHeight = true;
                RectTransform goodCol = ChartColumn(row, "Good");
                LogbookIcon(goodCol, good);
                TextMeshProUGUI goodName = ChartFlex(goodCol, CaravanSession.GoodName(good));
                goodName.color = FrontUi.LogBody;
                goodName.raycastTarget = true;
                var goodTip = goodName.gameObject.AddComponent<HoverTooltip>();
                goodTip.SetText(EconomyCatalog.GoodsTip(session.Dock, good));
                ChartFlex(row, LoggedBuyText(good)).color = FrontUi.LogBody;
                ChartFlex(row, LoggedSaleText(good)).color = FrontUi.LogBody;
            }
        }

        float LogbookSection(RectTransform parent, string name, string title, string body)
        {
            int lines = LogbookLines(body);
            float bodyH = lines * 28f + 4f;
            float height = 36f + bodyH;
            var block = Child(parent, name);
            block.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            var column = block.gameObject.AddComponent<VerticalLayoutGroup>();
            column.spacing = 2f;
            column.padding = new RectOffset(0, 0, 0, 4);
            column.childAlignment = TextAnchor.UpperLeft;
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;
            BookSectionHead(block, title);
            TextMeshProUGUI text = Body(block, UiType.LogRow, TextAlignmentOptions.TopLeft);
            text.color = FrontUi.LogBody;
            text.text = body ?? "";
            text.textWrappingMode = TextWrappingModes.Normal;
            text.gameObject.AddComponent<LayoutElement>().preferredHeight = bodyH;
            return height;
        }

        static string AfterTitle(string block, string title)
        {
            if (string.IsNullOrEmpty(block))
                return "";
            if (!string.IsNullOrEmpty(title) && block.StartsWith(title, System.StringComparison.Ordinal))
            {
                if (block.Length == title.Length)
                    return "";
                if (block[title.Length] == '\n')
                    return block.Substring(title.Length + 1);
            }

            return block;
        }

        void BookSectionHead(RectTransform parent, string title)
        {
            var head = Child(parent, "Head");
            var headFit = head.gameObject.AddComponent<LayoutElement>();
            headFit.preferredHeight = 32f;
            headFit.minHeight = 32f;
            var row = head.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 12f;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = true;
            var label = Body(head, UiType.Small, TextAlignmentOptions.MidlineLeft);
            label.font = FrontArt.Bold();
            label.fontStyle = FontStyles.Normal;
            label.color = FrontUi.LogHeader;
            label.text = title;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            var ruleHost = Child(head, "Rule");
            var ruleFit = ruleHost.gameObject.AddComponent<LayoutElement>();
            ruleFit.flexibleWidth = 1f;
            ruleFit.minHeight = 28f;
            var line = Child(ruleHost, "Line");
            line.anchorMin = new Vector2(0f, 0.5f);
            line.anchorMax = new Vector2(1f, 0.5f);
            line.pivot = new Vector2(0.5f, 0.5f);
            line.sizeDelta = new Vector2(0f, 2f);
            line.anchoredPosition = Vector2.zero;
            var ruleImage = line.gameObject.AddComponent<Image>();
            ruleImage.sprite = quad;
            ruleImage.color = new Color(FrontUi.LogHeader.r, FrontUi.LogHeader.g, FrontUi.LogHeader.b, 0.45f);
            ruleImage.raycastTarget = false;
        }

        static int LogbookLines(string block)
        {
            if (string.IsNullOrEmpty(block))
                return 1;
            const int perLine = 160;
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
            const float pagePad = BookPad;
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
                    dateBand.sizeDelta = new Vector2(-(pagePad * 2f + BookClose), dateH);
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
            PlaceId town;
            int price;
            int daysAgo;
            if (!session.BestBuy(good, out town, out price, out daysAgo))
                return string.Empty;
            return CaravanSession.PlaceName(town) + ", " + price + " coin, " + CaravanSession.PriceAge(daysAgo);
        }

        string LoggedSaleText(GoodId good)
        {
            PlaceId town;
            int price;
            int daysAgo;
            if (!session.BestSale(good, out town, out price, out daysAgo))
                return string.Empty;
            return CaravanSession.PlaceName(town) + ", " + price + " coin, " + CaravanSession.PriceAge(daysAgo);
        }

        RectTransform ChartColumn(RectTransform parent, string name)
        {
            RectTransform col = Child(parent, name);
            var fit = col.gameObject.AddComponent<LayoutElement>();
            fit.flexibleWidth = 1f;
            fit.minWidth = 0f;
            fit.preferredWidth = 0f;
            var row = col.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 8f;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = true;
            return col;
        }

        TextMeshProUGUI ChartFlex(RectTransform parent, string label)
        {
            var text = Body(parent, UiType.LogRow, TextAlignmentOptions.MidlineLeft);
            text.color = Ink;
            text.text = label;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Overflow;
            var element = text.gameObject.AddComponent<LayoutElement>();
            element.flexibleWidth = 1f;
            element.minWidth = 0f;
            element.preferredWidth = 0f;
            return text;
        }

        void AttachSlimScrollbar(ScrollRect scroll)
        {
            if (scroll == null || scroll.viewport == null)
                return;
            RectTransform host = scroll.transform as RectTransform;
            if (host == null || host.Find("Bar") != null)
                return;

            var barRt = Child(host, "Bar");
            barRt.anchorMin = new Vector2(1f, 0f);
            barRt.anchorMax = new Vector2(1f, 1f);
            barRt.pivot = new Vector2(1f, 0.5f);
            barRt.sizeDelta = new Vector2(SlimScroll, 0f);
            barRt.anchoredPosition = Vector2.zero;
            var track = barRt.gameObject.AddComponent<Image>();
            track.sprite = quad;
            track.color = new Color(0.08f, 0.06f, 0.04f, 0.94f);
            track.raycastTarget = true;

            var sliding = Child(barRt, "Sliding Area");
            Stretch(sliding, 1f);
            var handle = Child(sliding, "Handle");
            Stretch(handle);
            var thumb = handle.gameObject.AddComponent<Image>();
            thumb.sprite = quad;
            thumb.color = FrontUi.GoldBright;
            thumb.raycastTarget = true;

            var bar = barRt.gameObject.AddComponent<Scrollbar>();
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.handleRect = handle;
            bar.targetGraphic = thumb;
            bar.value = 1f;
            bar.size = 0.35f;

            scroll.verticalScrollbar = bar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
            scroll.verticalScrollbarSpacing = SlimScrollGap;

            RectTransform view = scroll.viewport;
            view.offsetMax = new Vector2(-(SlimScroll + SlimScrollGap), view.offsetMax.y);
        }

        string ForageLock()
        {
            if (session.ActionPoints < GameConfig.Actions.forage)
            {
                int need = GameConfig.Actions.forage;
                return "Need " + need + (need == 1 ? " action point" : " action points");
            }

            return "Already foraged this camp";
        }

        static string Amount(float value)
        {
            return value.ToString("0.#", CultureInfo.InvariantCulture);
        }

        void ShowRoadEdge(Button button, bool on)
        {
            if (button == null)
                return;
            Transform existing = button.transform.Find("RoadEdge");
            if (!on)
            {
                if (existing != null)
                    existing.gameObject.SetActive(false);
                return;
            }

            RectTransform edge;
            if (existing == null)
            {
                var holder = new GameObject("RoadEdge", typeof(RectTransform));
                holder.transform.SetParent(button.transform, false);
                edge = holder.GetComponent<RectTransform>();
                RoadEdgeBar(edge, true, true);
                RoadEdgeBar(edge, true, false);
                RoadEdgeBar(edge, false, false);
                RoadEdgeBar(edge, false, true);
            }
            else
            {
                edge = (RectTransform)existing;
            }

            var ignore = edge.GetComponent<LayoutElement>();
            if (ignore == null)
                ignore = edge.gameObject.AddComponent<LayoutElement>();
            ignore.ignoreLayout = true;
            edge.anchorMin = Vector2.zero;
            edge.anchorMax = Vector2.one;
            edge.offsetMin = Vector2.zero;
            edge.offsetMax = Vector2.zero;

            edge.gameObject.SetActive(true);
            edge.SetAsLastSibling();
        }

        void RoadEdgeBar(RectTransform parent, bool horizontal, bool end)
        {
            var go = new GameObject(horizontal ? "EdgeH" : "EdgeV", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform bar = go.GetComponent<RectTransform>();
            if (horizontal)
            {
                bar.anchorMin = new Vector2(0f, end ? 1f : 0f);
                bar.anchorMax = new Vector2(1f, end ? 1f : 0f);
                bar.pivot = new Vector2(0.5f, end ? 1f : 0f);
                bar.sizeDelta = new Vector2(0f, 4f);
            }
            else
            {
                bar.anchorMin = new Vector2(end ? 1f : 0f, 0f);
                bar.anchorMax = new Vector2(end ? 1f : 0f, 1f);
                bar.pivot = new Vector2(end ? 1f : 0f, 0.5f);
                bar.sizeDelta = new Vector2(4f, 0f);
            }

            bar.anchoredPosition = Vector2.zero;
            var image = go.AddComponent<Image>();
            image.sprite = quad;
            image.color = FrontUi.GoldBright;
            image.raycastTarget = false;
        }

        void TintRoad(Button button, bool selected)
        {
            TintPace(button, selected);
            ButtonSkin.SetRoadPick(button, selected);
            ShowRoadEdge(button, selected);
            if (button == null)
                return;
            var plateColors = button.colors;
            plateColors.normalColor = selected ? ButtonSkin.ScrubstoneRoad : Color.white;
            plateColors.highlightedColor = selected
                ? ButtonSkin.ScrubstoneRoad
                : new Color(1.12f, 1.08f, 1.02f, 1f);
            button.colors = plateColors;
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

            if (button.GetComponent<ButtonPlate>() != null)
            {
                ButtonSkin.SetChosen(button, selected);
                var plateColors = button.colors;
                plateColors.normalColor = selected ? ButtonSkin.ScrubstoneChosen : Color.white;
                plateColors.highlightedColor = selected
                    ? ButtonSkin.ScrubstoneChosenHot
                    : new Color(1.12f, 1.08f, 1.02f, 1f);
                button.colors = plateColors;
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
            ButtonSkin.ApplyScrubstone(button);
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
            UiClicks.Hook(button);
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
            element.minHeight = 72f;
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

            ButtonSkin.ApplyScrubstone(button);
            ButtonSkin.Fit(button);
            PinGatesRoadLabel(button);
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
            ButtonSkin.ApplyScrubstone(button);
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
            var hit = go.AddComponent<Image>();
            hit.sprite = quad;
            hit.color = new Color(1f, 1f, 1f, 0f);
            hit.raycastTarget = true;
            var button = go.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            var nav = button.navigation;
            nav.mode = Navigation.Mode.None;
            button.navigation = nav;
            button.onClick.AddListener(action);
            UiClicks.Hook(button);
            var row = go.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 10f;
            row.padding = new RectOffset(8, 8, 4, 4);
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;

            var mark = Child(go.GetComponent<RectTransform>(), "Mark");
            var markFit = mark.gameObject.AddComponent<LayoutElement>();
            markFit.preferredWidth = 64f;
            markFit.preferredHeight = 64f;
            markFit.minWidth = 64f;
            markFit.minHeight = 64f;
            var sealRt = Child(mark, "Seal");
            var seal = sealRt.gameObject.AddComponent<Image>();
            seal.sprite = Resources.Load<Sprite>("Ui/Locked/Seals/" + sealName);
            seal.type = Image.Type.Simple;
            seal.preserveAspect = true;
            seal.raycastTarget = false;
            sealRt.anchorMin = new Vector2(0.5f, 0.5f);
            sealRt.anchorMax = new Vector2(0.5f, 0.5f);
            sealRt.pivot = new Vector2(0.5f, 0.5f);
            sealRt.sizeDelta = new Vector2(64f, 64f);
            sealRt.anchoredPosition = Vector2.zero;
            sealRt.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Image selectLine = SealChrome(mark, "SelectLine", "Ui/Locked/ui_shimmer_select_line", new Vector2(64f, 8f), new Vector2(0f, -32f), new Vector2(0.5f, 0f), true);

            var text = Body(go.GetComponent<RectTransform>(), UiType.Small, TextAlignmentOptions.MidlineLeft);
            text.text = label;
            text.color = ButtonSkin.LabelNormal;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            var textFit = text.gameObject.AddComponent<LayoutElement>();
            textFit.flexibleWidth = 1f;
            textFit.preferredHeight = 28f;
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
            float bodyW = townBody != null && townBody.rect.width > 8f ? townBody.rect.width : 1920f - LocationGap * 2f;
            float kitW = Mathf.Max(430f, bodyW - QuietPanelWidth - AgentsPanelWidth - LocationGap * 2f);
            FillBody(tavernKit, 0f, kitW - bodyW);
            if (tavernBoard != null)
                FillBody(tavernBoard.GetComponent<RectTransform>(), bodyW - AgentsPanelWidth, 0f);
            PlaceQuietTrade(kharun);
        }

        Button CardButton(RectTransform parent, string label, Vector2 position, UnityEngine.Events.UnityAction action)
        {
            var button = Tab(parent, label, action);
            ButtonSkin.ApplyWidePlates(button);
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
            if (session != null && session.TrySocialize())
                OpenRumourPopup();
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
            float height = TopBarHeight;
            TopStrip(topBar, height);
            if (topBarImage != null)
                FrontUi.HideBar(topBarImage, height);
            if (barContent != null)
            {
                FrontUi.HideBarContent(height, out float contentLeft, out float contentRight, out float contentTop, out float contentBottom);
                barContent.offsetMin = new Vector2(contentLeft, contentBottom);
                barContent.offsetMax = new Vector2(-contentRight, -contentTop);
            }
            if (logbookRoot != null)
                PlaceBook(logbookRoot);
            if (loreRoot != null)
                PlaceBook(loreRoot);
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
                float height = topBar.rect.height > 8f ? topBar.rect.height : TopBarHeight;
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
            rect.offsetMin = new Vector2(0f, 0f);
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
            Texture2D texture = Resources.Load<Texture2D>("Goods/" + good);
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

        void ApplyGround(PlaceId place)
        {
            if (groundImage == null)
                return;
            bool settlement = session == null || !session.Traveling;
            if (settlement)
            {
                Texture2D grain = Resources.Load<Texture2D>("Ui/ui_town_grain");
                groundImage.texture = grain;
                groundImage.color = grain != null ? Color.white : LoreEdgeInk;
                if (grain != null)
                {
                    grain.wrapMode = TextureWrapMode.Repeat;
                    float tw = Mathf.Max(1f, grain.width);
                    float th = Mathf.Max(1f, grain.height);
                    groundImage.uvRect = new Rect(0f, 0f, 1920f / tw, 1080f / th);
                }

                return;
            }

            groundImage.texture = null;
            groundImage.uvRect = new Rect(0f, 0f, 1f, 1f);
            groundImage.color = LoreEdgeInk;
        }


#if UNITY_EDITOR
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
#endif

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
            {
                PaintHaggleTip();
                haggleTip.ShowPinned(false);
            }
            FitTradeStrip();
        }

        void PaintHaggleTip()
        {
            if (haggleTip == null || session == null)
                return;
            int standing = Mathf.RoundToInt(session.MerchantSpread() * 100f);
            float deal = session.HagglerHired
                ? GameConfig.Actions.haggleTravellingSpread
                : GameConfig.Actions.haggleSpread;
            int haggled = Mathf.RoundToInt(deal * 100f);
            int baseSpread = Mathf.RoundToInt(EconomyRates.MerchantSpread * 100f);
            int hagglerSpread = Mathf.RoundToInt(EconomyRates.HagglerSpread * 100f);
            string tip = "Haggle for 1 action point. Your next trade here loses less to the spread: "
                + haggled + "% instead of " + standing + "% each way. It only lasts for one trade.";
            if (session.HagglerHired)
                tip += " Haggler: spread cut from " + baseSpread + "% to " + hagglerSpread + "%.";
            haggleTip.SetText(tip);
        }

        void PaintScoutGates()
        {
            if (scoutTip == null)
                return;
            scoutTip.ShowPinned(false);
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
