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
        const float DockHeight = 128f;
        // Canvas y where sub-location sheets stop. The speaker band occupies 129–370, and the gap above it is the settlement ground.
        const float ContentBottom = 382f;
        const float WagonPanelWidth = 440f;
        const float DetailWidth = 300f;
        const float FrameGap = UiType.Gap;
        const float FrameHeader = 72f;
        const float WeightLine = 40f;
        const float MeterHeight = 52f;
        const float ShopCellW = 158f;
        const float ShopCellH = 120f;
        const float WagonCellW = 236f;
        const float WagonCellH = 140f;
        const float RoadPanelWidth = 540f;
        const float GatesPanelRight = UiType.Gap + RoadPanelWidth;
        const float LogGoodW = 520f;
        const float LogPriceW = 340f;

        // Off hides the stables and the house room. The tavern, with the kit actions, is on at every dock. Options stays on the top bar.
        public static bool ShowUnfinishedFeatures;
        const int ShopColumns = 8;
        const int WagonColumns = 2;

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
        Button rushButton;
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
        TextMeshProUGUI standingText;
        TextMeshProUGUI patronText;
        HoverTooltip patronTip;
        TextMeshProUGUI standingToast;
        float standingToastLeft;
        bool standingToastHold;
        RectTransform shopHost;
        RectTransform wagonHost;
        GridLayoutGroup shopGrid;
        GridLayoutGroup wagonGrid;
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
        TextMeshProUGUI detailBuy;
        TextMeshProUGUI detailSell;
        TextMeshProUGUI detailLocal;
        TextMeshProUGUI detailHold;
        TextMeshProUGUI detailSeen;
        TextMeshProUGUI detailSeenBody;
        LayoutElement detailSeenFit;
        TextMeshProUGUI detailName;
        TextMeshProUGUI weightText;
        Image detailCell;
        RawImage detailIcon;
        Image meterFill;
        RawImage groundImage;
        AspectRatioFitter groundFit;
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
        Button steadyChoiceA;
        Button steadyChoiceB;
        Button steadyChoiceC;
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
        TextMeshProUGUI tavernBadge;
        Sprite actionPipFull;
        Sprite actionPipSpent;
        bool actionPipArt;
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
        Button mapCamp;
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
                camera.backgroundColor = new Color(0.62f, 0.48f, 0.32f, 1f);
            }
            GameMusic.Ensure().Bind(session);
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
            bool blockPause = introOpen || hintOpen || swiftOpen || departureOpen || tavernEntryOpen || leafShowing || session.EndScreenUp || session.RestPending || session.DeathPending || session.CriticalPending;
            bool readIntro;
            bool readPause;
            bool closedFrame = introClosedThisFrame || hintClosedThisFrame || swiftClosedThisFrame;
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
            if (readPause && !introClosedThisFrame && !hintClosedThisFrame && !swiftClosedThisFrame)
                ReadEscape();
            introClosedThisFrame = false;
            hintClosedThisFrame = false;
            swiftClosedThisFrame = false;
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
            ConsiderHints();
            UpdateLive();
            FitTopBar();
            FlushAutosave();
#if UNITY_EDITOR
            TrailerSample();
#endif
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
            Stretch(root);

            var ground = Child(root, "Ground");
            groundRoot = ground.gameObject;
            Stretch(ground);
            var plate = Child(ground, "Plate");
            Stretch(plate);
            groundImage = plate.gameObject.AddComponent<RawImage>();
            groundImage.raycastTarget = false;
            groundFit = plate.gameObject.AddComponent<AspectRatioFitter>();
            groundFit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            groundFit.aspectRatio = 16f / 9f;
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
            dimmer = ImageOn(Child(root, "Dimmer"), new Color(0.05f, 0.04f, 0.03f, 0.72f), true);
            Stretch(dimmer.rectTransform);
            RaiseCanvas(dimmer.gameObject, 12);
            BuildRoadChoice(root);
            BuildOptions(root);
            BuildIntro(root);
            BuildHint(root);
            BuildSwift(root);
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
            FrameSheet(tabs, false);
            BottomStrip(tabs, DockHeight);
            var row = tabs.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = UiType.Gap;
            row.padding = new RectOffset(28, 28, 4, 8);
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;
            marketTab = DockSeal(tabs, "Market", "seal_market", OpenMarket);
            tavernTab = DockSeal(tabs, "Tavern", "seal_tavern", OpenTavern);
            BuildRumourBadge();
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
            columns.offsetMin = new Vector2(28f, 0f);
            columns.offsetMax = new Vector2(-28f, -36f);
            var row = columns.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 0f;
            row.padding = new RectOffset(8, 8, 8, 8);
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
            shopCol.spacing = 6f;
            shopCol.padding = new RectOffset(8, 8, 0, 0);
            shopCol.childAlignment = TextAnchor.UpperLeft;
            shopCol.childControlWidth = true;
            shopCol.childControlHeight = true;
            shopCol.childForceExpandWidth = true;
            shopCol.childForceExpandHeight = false;

            var shopHead = Child(shop, "Head");
            shopHead.gameObject.AddComponent<LayoutElement>().preferredHeight = FrameHeader;
            var shopRow = shopHead.gameObject.AddComponent<HorizontalLayoutGroup>();
            shopRow.spacing = UiType.Space;
            shopRow.padding = new RectOffset(4, 4, 4, 4);
            shopRow.childAlignment = TextAnchor.MiddleLeft;
            shopRow.childControlWidth = true;
            shopRow.childControlHeight = true;
            shopRow.childForceExpandWidth = false;
            shopRow.childForceExpandHeight = false;
            var shopTitle = Body(shopHead, UiType.Header, TextAlignmentOptions.MidlineLeft);
            shopTitle.color = FrontUi.Gold;
            shopTitle.text = "Settlement Sells";
            shopTitle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            sortButton = Tab(shopHead, "Sort", ToggleSortMenu, true);
            ResizePlate(sortButton, 110f, 64f);
            var sortLabel = sortButton.GetComponentInChildren<TextMeshProUGUI>();
            if (sortLabel != null)
            {
                // A 64 px plate with the shared 16 px inset wraps "Sort".
                sortLabel.textWrappingMode = TextWrappingModes.NoWrap;
                sortLabel.overflowMode = TextOverflowModes.Overflow;
                sortLabel.rectTransform.offsetMin = new Vector2(4f, 2f);
                sortLabel.rectTransform.offsetMax = new Vector2(-4f, -2f);
            }

            shopHost = Child(shop, "Cells");
            var shopHostFit = shopHost.gameObject.AddComponent<LayoutElement>();
            shopHostFit.minWidth = 0f;
            shopHostFit.preferredWidth = 0f;
            shopHostFit.flexibleHeight = 1f;
            shopHostFit.flexibleWidth = 1f;
            shopHost.gameObject.AddComponent<RectMask2D>();
            shopGrid = shopHost.gameObject.AddComponent<GridLayoutGroup>();
            shopGrid.cellSize = new Vector2(ShopCellW, ShopCellH);
            shopGrid.spacing = new Vector2(8f, 4f);
            shopGrid.padding = new RectOffset(4, 4, 4, 4);
            shopGrid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            shopGrid.startAxis = GridLayoutGroup.Axis.Horizontal;
            shopGrid.childAlignment = TextAnchor.UpperCenter;
            shopGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            shopGrid.constraintCount = ShopColumns;

            ColumnRule(columns);

            var detail = Child(columns, "Detail");
            var detailFit = detail.gameObject.AddComponent<LayoutElement>();
            detailFit.minWidth = DetailWidth;
            detailFit.preferredWidth = DetailWidth;
            detailFit.flexibleWidth = 0f;
            var detailColumn = detail.gameObject.AddComponent<VerticalLayoutGroup>();
            detailColumn.spacing = 2f;
            detailColumn.padding = new RectOffset(8, 8, 2, 2);
            detailColumn.childAlignment = TextAnchor.UpperCenter;
            detailColumn.childControlWidth = true;
            detailColumn.childControlHeight = true;
            detailColumn.childForceExpandWidth = false;
            detailColumn.childForceExpandHeight = false;
            detailCell = CellFace(Child(detail, "Preview"), false);
            var previewFit = detailCell.gameObject.AddComponent<LayoutElement>();
            previewFit.preferredHeight = 80f;
            previewFit.minHeight = 64f;
            previewFit.preferredWidth = 80f;
            detailIcon = GoodsPicture(detailCell.rectTransform, null);
            detailName = Body(detail, UiType.DetailName, TextAlignmentOptions.Center);
            detailName.color = Quiet;
            detailName.text = "Select a good";
            detailName.overflowMode = TextOverflowModes.Ellipsis;
            detailName.raycastTarget = true;
            detailTip = detailName.gameObject.AddComponent<HoverTooltip>();
            var nameFit = detailName.gameObject.AddComponent<LayoutElement>();
            nameFit.preferredHeight = 36f;
            nameFit.minHeight = 36f;
            nameFit.preferredWidth = 268f;
            var prices = Child(detail, "Prices");
            var pricesFit = prices.gameObject.AddComponent<LayoutElement>();
            pricesFit.preferredWidth = 268f;
            pricesFit.flexibleWidth = 0f;
            var pricesCol = prices.gameObject.AddComponent<VerticalLayoutGroup>();
            pricesCol.spacing = 0f;
            pricesCol.childAlignment = TextAnchor.UpperCenter;
            pricesCol.childControlWidth = true;
            pricesCol.childControlHeight = true;
            pricesCol.childForceExpandWidth = true;
            pricesCol.childForceExpandHeight = false;
            detailBuy = DetailRow(prices);
            detailSell = DetailRow(prices);
            detailLocal = DetailRow(prices);
            detailHold = DetailRow(prices);
            detailSeen = DetailRow(prices);
            detailSeen.color = FrontUi.Gold;
            detailSeen.alignment = TextAlignmentOptions.Center;
            detailSeenBody = Body(prices, UiType.Small, TextAlignmentOptions.Center);
            detailSeenBody.color = Ink;
            detailSeenBody.textWrappingMode = TextWrappingModes.Normal;
            detailSeenBody.overflowMode = TextOverflowModes.Overflow;
            detailSeenFit = detailSeenBody.gameObject.AddComponent<LayoutElement>();
            detailSeenFit.minHeight = 48f;
            detailSeenFit.preferredHeight = 72f;
            detailSeenFit.preferredWidth = 268f;
            var trades = Child(detail, "Trades");
            var tradesFit = trades.gameObject.AddComponent<LayoutElement>();
            tradesFit.preferredHeight = 64f;
            tradesFit.minHeight = 64f;
            var tradeRow = trades.gameObject.AddComponent<HorizontalLayoutGroup>();
            tradeRow.spacing = UiType.Gap;
            tradeRow.childAlignment = TextAnchor.MiddleCenter;
            tradeRow.childControlWidth = true;
            tradeRow.childControlHeight = true;
            tradeRow.childForceExpandWidth = true;
            tradeRow.childForceExpandHeight = true;
            buyButton = TradeSeal(trades, "Buy", PressBuy);
            sellButton = TradeSeal(trades, "Sell", PressSell);
            haggleButton = StackButton(detail, "Haggle", PressHaggle);
            haggleTip = haggleButton.gameObject.AddComponent<HoverTooltip>();
            haggleTip.SetText("Haggle: 1 action point. Your next trade here pays a smaller spread: 10% instead of 15% each way, or 5% with a haggler travelling with you. One trade only.");
            haggleNote = Body(detail, UiType.Small, TextAlignmentOptions.Center);
            haggleNote.color = Ink;
            haggleNote.textWrappingMode = TextWrappingModes.Normal;
            haggleNote.overflowMode = TextOverflowModes.Overflow;
            var haggleFit = haggleNote.gameObject.AddComponent<LayoutElement>();
            haggleFit.preferredWidth = 268f;
            haggleFit.preferredHeight = 36f;
            haggleFit.minHeight = 36f;
            haggleNote.gameObject.SetActive(false);
            var detailSpacer = Child(detail, "Spacer");
            detailSpacer.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            var meter = Child(detail, "Meter");
            var meterFit = meter.gameObject.AddComponent<LayoutElement>();
            meterFit.preferredHeight = MeterHeight;
            meterFit.minHeight = MeterHeight;
            BuildMeter(meter);

            ColumnRule(columns);

            var wagon = Child(columns, "Wagon");
            var wagonFit = wagon.gameObject.AddComponent<LayoutElement>();
            wagonFit.minWidth = WagonPanelWidth;
            wagonFit.preferredWidth = WagonPanelWidth;
            wagonFit.flexibleWidth = 0f;
            var wagonCol = wagon.gameObject.AddComponent<VerticalLayoutGroup>();
            wagonCol.spacing = 6f;
            wagonCol.padding = new RectOffset(8, 8, 0, 0);
            wagonCol.childAlignment = TextAnchor.UpperCenter;
            wagonCol.childControlWidth = true;
            wagonCol.childControlHeight = true;
            wagonCol.childForceExpandWidth = true;
            wagonCol.childForceExpandHeight = false;
            var wagonTitle = Body(wagon, UiType.Header, TextAlignmentOptions.Center);
            wagonTitle.color = FrontUi.Gold;
            wagonTitle.text = "Your Caravan";
            wagonTitle.textWrappingMode = TextWrappingModes.NoWrap;
            var wagonTitleFit = wagonTitle.gameObject.AddComponent<LayoutElement>();
            wagonTitleFit.preferredHeight = FrameHeader;
            wagonTitleFit.flexibleWidth = 1f;

            wagonHost = Child(wagon, "Slots");
            var wagonHostFit = wagonHost.gameObject.AddComponent<LayoutElement>();
            wagonHostFit.minWidth = 0f;
            wagonHostFit.preferredWidth = 0f;
            wagonHostFit.flexibleHeight = 1f;
            wagonHostFit.flexibleWidth = 1f;
            wagonHost.gameObject.AddComponent<RectMask2D>();
            wagonGrid = wagonHost.gameObject.AddComponent<GridLayoutGroup>();
            wagonGrid.cellSize = new Vector2(WagonCellW, WagonCellH);
            wagonGrid.spacing = new Vector2(8f, 4f);
            wagonGrid.padding = new RectOffset(4, 4, 4, 4);
            wagonGrid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            wagonGrid.startAxis = GridLayoutGroup.Axis.Horizontal;
            wagonGrid.childAlignment = TextAnchor.UpperCenter;
            wagonGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            wagonGrid.constraintCount = WagonColumns;

            weightText = Body(wagon, UiType.Body, TextAlignmentOptions.Center);
            weightText.color = Ink;
            weightText.gameObject.AddComponent<LayoutElement>().preferredHeight = WeightLine;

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
            scoutTip.SetText("Send a sand swift: 2 action points. It comes back with this town's highest demand and highest supply. The report goes in your logbook and under Seen elsewhere at the Market.");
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
            socializeButton = StackButton(restRow, "Socialize", PressSocialize);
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
            var card = CompactCard(page, UiType.CardMinH);
            housePageText = Body(card, UiType.Body, TextAlignmentOptions.Center);
            housePageText.color = Ink;
            housePageText.gameObject.AddComponent<LayoutElement>().preferredHeight = 140f;
            housePageText.textWrappingMode = TextWrappingModes.Normal;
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
            mapCamp = Tab(paceRt, "Camp", PressMapCamp);
            pauseButton = Tab(paceRt, "Pause", () => session.SetPaused(true));
            pace1 = Tab(paceRt, "1×", () => session.ChoosePace(1));
            pace2 = Tab(paceRt, "2×", () => session.ChoosePace(2));
            pace4 = Tab(paceRt, "4×", () => session.ChoosePace(4));
            FitSeal(mapCamp, 140f, 60f);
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
        }

        void BuildTopBar(RectTransform root)
        {
            topBar = Child(root, "TopBar");
            var bar = topBar;
            topBarImage = bar.gameObject.AddComponent<Image>();
            var barImage = topBarImage;
            FrontUi.HideBar(barImage, TopBarHeight);
            TopStrip(bar, TopBarHeight);
            topBarCanvas = RaiseCanvas(bar.gameObject, 20);

            placeText = Body(bar, UiType.Header, TextAlignmentOptions.MidlineLeft);
            placeText.color = FrontUi.Gold;
            FitLine(placeText, UiType.Header);
            var placeRt = placeText.rectTransform;
            placeRt.anchorMin = Vector2.zero;
            placeRt.anchorMax = new Vector2(0.18f, 1f);
            placeRt.offsetMin = new Vector2(UiType.BoneEdge + UiType.Gap + 10f, 14f);
            placeRt.offsetMax = new Vector2(-8f, -14f);

            clockText = Body(bar, UiType.Hud, TextAlignmentOptions.Center);
            clockText.color = Ink;
            FitLine(clockText, UiType.Hud);
            var clockRt = clockText.rectTransform;
            clockRt.anchorMin = new Vector2(0.18f, 0f);
            clockRt.anchorMax = new Vector2(0.36f, 1f);
            clockText.overflowMode = TextOverflowModes.Ellipsis;
            clockRt.offsetMin = new Vector2(8f, 4f);
            clockRt.offsetMax = new Vector2(-8f, -4f);

            var cluster = Child(bar, "Resources");
            cluster.anchorMin = new Vector2(0.36f, 0f);
            cluster.anchorMax = Vector2.one;
            cluster.offsetMin = new Vector2(8f, 6f);
            cluster.offsetMax = new Vector2(-UiType.Gap, -6f);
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
            rushButton = ChoiceButton(panel, "Push", new Vector2(240f, 10f), () => PickPace(RoadPace.Rush));
            dawnButton = ChoiceButton(panel, "Wait until dawn", new Vector2(-200f, -70f), () => session.WaitUntilDawn());
            duskButton = ChoiceButton(panel, "Wait until dusk", new Vector2(200f, -70f), () => session.WaitUntilDusk());
            confirmPaceButton = ChoiceButton(panel, "Take the road", new Vector2(0f, -165f), ConfirmPace);
            campButton = ChoiceButton(panel, "Make camp", new Vector2(0f, -20f), () => session.MakeCamp());
            continueButton = ChoiceButton(panel, "Continue", new Vector2(0f, -20f), ContinueCard);
            backPaceButton = ChoiceButton(panel, "Back", new Vector2(300f, -120f), CloseRoadChoice);
            ResizePlate(carefulButton, 164f, 60f);
            ResizePlate(steadyButton, 164f, 60f);
            ResizePlate(rushButton, 164f, 60f);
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
            steadyChoiceA = ChoiceButton(panel, "Steady", new Vector2(243f, -180f), () => PressSteady(0));
            steadyChoiceB = ChoiceButton(panel, "Steady", new Vector2(243f, -250f), () => PressSteady(1));
            steadyChoiceC = ChoiceButton(panel, "Steady", new Vector2(243f, -320f), () => PressSteady(2));
            foragePaceButton = ChoiceButton(panel, "Forage", new Vector2(-240f, 10f), PressForage);
            ResizePlate(foragePaceButton, 164f, 60f);
            encounterChoiceA.gameObject.SetActive(false);
            encounterChoiceB.gameObject.SetActive(false);
            encounterChoiceC.gameObject.SetActive(false);
            steadyChoiceA.gameObject.SetActive(false);
            steadyChoiceB.gameObject.SetActive(false);
            steadyChoiceC.gameObject.SetActive(false);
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
            FrontUi.MenuItem(pauseList, "QUIT", true, QuitGame, 440f, 64f);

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
            PaintRumourBadge();
            TintPace(marketTab, page == Page.Market);
            TintPace(houseTab, page == Page.House);
            bool side = travelDemo != null || WantSideScroller();
            ApplyRoadChrome(side);
            if (groundRoot != null)
                groundRoot.SetActive(!side);
            if (mapFrame != null)
                mapFrame.gameObject.SetActive(!side);
            paceBar.SetActive(session.Traveling && !side && !session.CampPending && !session.AwaitingPace && !session.EncounterPending);
            backButton.gameObject.SetActive(lookingAtMap && !session.Traveling);
            bool campPaceCard = session.Traveling && !WantSideScroller() && (session.CampPending || session.AwaitingPace);
            bool roadChoice = !session.EndScreenUp && (SupplyCardUp() || session.RestPending || session.EncounterPending || campPaceCard);
            cardRoot.gameObject.SetActive(roadChoice && !introOpen);
            optionsRoot.gameObject.SetActive(optionsOpen && !introOpen && !hintOpen && !swiftOpen);
            if (topBarCanvas != null)
                topBarCanvas.sortingOrder = optionsOpen && !introOpen ? 60 : 20;
            if (pauseList != null)
                pauseList.gameObject.SetActive(!optionsPage);
            if (pauseOptionsFrame != null)
                pauseOptionsFrame.gameObject.SetActive(optionsPage);
            logbookRoot.gameObject.SetActive(logbookOpen && !introOpen && !hintOpen && !swiftOpen);
            if (loreRoot != null)
                loreRoot.gameObject.SetActive(loreOpen && !introOpen && !hintOpen && !swiftOpen);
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
            outlookText.text = session.OutlookLine();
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
            SyncSpeaker();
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
                cardBody.text = camp ? "The travel hours are spent." : "Choose a pace.";
            }

            cardTitle.font = FrontArt.Display();
            cardBody.font = FrontArt.Regular();
            rushButton.gameObject.SetActive(pace);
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
            }

            FitEncounterCard(encounter, choices);
            ShowDeparture(pace);
            if (!pace)
                return;
            if (draftPace == RoadPace.Careful)
                draftPace = RoadPace.Steady;
            TintPace(rushButton, draftPace == RoadPace.Rush);
            TintPace(steadyButton, draftPace == RoadPace.Steady);
            TintPace(carefulButton, false);
            string scoutLine = session.ScoutLine(draftPace, session.Traveling || session.AwaitingPace);
            if (scoutPaceText != null)
            {
                bool showLine = !string.IsNullOrEmpty(scoutLine);
                scoutPaceText.gameObject.SetActive(showLine);
                if (showLine)
                    scoutPaceText.text = scoutLine;
            }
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
                HideSteadyButtons();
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
            bool steadyOk = encounter && choices && session.EncounterPending && !session.RestPending;
            PlaceChoiceRow(encounterChoiceA, steadyChoiceA, top, rowH, steadyOk && session.SteadyVisible(0));
            PlaceChoiceRow(encounterChoiceB, steadyChoiceB, top - step, rowH, steadyOk && session.SteadyVisible(1));
            if (third)
                PlaceChoiceRow(encounterChoiceC, steadyChoiceC, top - step * 2f, rowH, steadyOk && session.SteadyVisible(2));
            else if (steadyChoiceC != null)
                steadyChoiceC.gameObject.SetActive(false);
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

        static void PlaceChoiceRow(Button choice, Button steady, float top, float height, bool showSteady)
        {
            PlaceEncounterChoice(choice, top, height);
            if (choice == null)
                return;
            var rect = choice.GetComponent<RectTransform>();
            if (!showSteady || steady == null)
            {
                rect.sizeDelta = new Vector2(640f, height);
                rect.anchoredPosition = new Vector2(0f, top);
                if (steady != null)
                    steady.gameObject.SetActive(false);
                return;
            }

            steady.gameObject.SetActive(true);
            rect.sizeDelta = new Vector2(470f, height);
            rect.anchoredPosition = new Vector2(-83f, top);
            var steadyRt = steady.GetComponent<RectTransform>();
            steadyRt.anchorMin = steadyRt.anchorMax = new Vector2(0.5f, 1f);
            steadyRt.pivot = new Vector2(0.5f, 1f);
            steadyRt.sizeDelta = new Vector2(150f, height);
            steadyRt.anchoredPosition = new Vector2(243f, top);
            TextMeshProUGUI label = steady.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null)
            {
                label.text = "Steady";
                label.alignment = TextAlignmentOptions.Center;
                label.textWrappingMode = TextWrappingModes.NoWrap;
            }
        }

        void HideActionChoices()
        {
            HideSteadyButtons();
            if (foragePaceButton != null)
                foragePaceButton.gameObject.SetActive(false);
        }

        void HideSteadyButtons()
        {
            if (steadyChoiceA != null)
                steadyChoiceA.gameObject.SetActive(false);
            if (steadyChoiceB != null)
                steadyChoiceB.gameObject.SetActive(false);
            if (steadyChoiceC != null)
                steadyChoiceC.gameObject.SetActive(false);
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
                    encounterChoiceA.interactable = true;
                    encounterChoiceB.interactable = true;
                    if (encounterChoiceC != null)
                        encounterChoiceC.interactable = session.EncounterChoiceCount >= 3;
                    if (steadyChoiceA != null && steadyChoiceA.gameObject.activeSelf)
                        steadyChoiceA.interactable = true;
                    if (steadyChoiceB != null && steadyChoiceB.gameObject.activeSelf)
                        steadyChoiceB.interactable = true;
                    if (steadyChoiceC != null && steadyChoiceC.gameObject.activeSelf)
                        steadyChoiceC.interactable = true;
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

            rushButton.interactable = true;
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
            ClearChildren(shopHost);
            ClearChildren(wagonHost);
            HideHover();
            buttons.RemoveAll(button => button == null);

            if (page != Page.Market || logbookOpen || loreOpen || optionsOpen || choosingRoad
                || session.CampPending || session.AwaitingPace || session.EncounterPending)
                sortMenuOpen = false;

            List<GoodId> goods = OrderShop();
            int slots = session.CargoSpaceCap;
            FitGrids(goods.Count, slots);
            for (int i = 0; i < goods.Count; i++)
            {
                GoodId captured = goods[i];
                int stock = session.StockOf(session.Dock, captured);
                MakeSquare(shopHost, captured.ToString(), CaravanSession.GoodName(captured), stock.ToString(),
                    shopSelected && pickedGood == captured, () => SelectShop(captured), captured);
            }

            for (int i = 0; i < session.CargoCount && i < slots; i++)
            {
                int captured = i;
                GoodId good = session.CargoGoodAt(i);
                MakeSquare(wagonHost, "Slot" + i, CaravanSession.GoodName(good), null,
                    wagonPick == i, () => SelectWagon(captured), good);
            }

            for (int i = session.CargoCount; i < slots; i++)
                MakeSquare(wagonHost, "Empty" + i, null, null, false, null);

            weightText.text = "Weight " + session.CargoWeight() + "/" + session.CargoWeightCap;
            PaintDetail();
            ShowDetail();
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
                if (good != GoodId.Rations)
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

        void FitGrids(int shopCount, int slots)
        {
            // Hidden hosts stay at their unlaid-out rects. A canvas update in the same call that
            // shows the page can also miss the column rules, so rebuild the columns before measuring.
            if (marketPage == null || !marketPage.activeInHierarchy)
                return;
            RectTransform columns = shopHost.parent.parent as RectTransform;
            if (columns != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(columns);
            Canvas.ForceUpdateCanvases();
            FitGrid(shopGrid, shopHost, ShopColumns, RowsOf(shopCount, ShopColumns));
            FitGrid(wagonGrid, wagonHost, WagonColumns, RowsOf(slots, WagonColumns));
        }

        static int RowsOf(int count, int columns)
        {
            if (count <= 0 || columns <= 0)
                return 1;
            return (count + columns - 1) / columns;
        }

        static void FitGrid(GridLayoutGroup grid, RectTransform host, int columns, int rows)
        {
            float width = host.rect.width;
            float height = host.rect.height;
            if (width < 10f || height < 10f || columns <= 0 || rows <= 0)
                return;
            float cellW = (width - grid.padding.horizontal - (columns - 1) * grid.spacing.x) / columns;
            float cellH = (height - grid.padding.vertical - (rows - 1) * grid.spacing.y) / rows;
            if (cellW < 8f || cellH < 8f)
                return;
            grid.cellSize = new Vector2(cellW, cellH);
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
            if (session.TryBuy(good))
                MarketSounds.PlayBuy(good);
        }

        void PressSell()
        {
            if (wagonPick >= 0 && wagonPick < session.CargoCount)
            {
                if (session.TrySellStack(wagonPick))
                {
                    wagonPick = -1;
                    MarketSounds.PlaySale();
                }
                return;
            }

            if (shopSelected && session.TrySell(pickedGood))
                MarketSounds.PlaySale();
        }

        bool SelectionLive()
        {
            if (wagonPick >= 0)
                return wagonPick < session.CargoCount;
            return shopSelected;
        }

        bool CanPressSell()
        {
            if (wagonPick >= 0 && wagonPick < session.CargoCount)
                return session.CanSellStack(wagonPick);
            if (shopSelected)
                return session.CanSell(pickedGood);
            return false;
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

        TextMeshProUGUI DetailRow(RectTransform parent)
        {
            TextMeshProUGUI text = Body(parent, UiType.Price, TextAlignmentOptions.Center);
            text.color = Ink;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            var fit = text.gameObject.AddComponent<LayoutElement>();
            // Bona Nova's line is 1.2em (28.8px at this size). Ellipsis draws nothing in a shorter row.
            fit.minHeight = 36f;
            fit.preferredHeight = 36f;
            fit.preferredWidth = 268f;
            fit.flexibleHeight = 0f;
            return text;
        }

        void PaintDetail()
        {
            if (detailBuy == null)
                return;
            if (!SelectionLive())
            {
                detailBuy.text = string.Empty;
                detailSell.text = string.Empty;
                detailLocal.text = string.Empty;
                detailHold.text = string.Empty;
                detailBuy.gameObject.SetActive(false);
                detailSell.gameObject.SetActive(false);
                detailLocal.gameObject.SetActive(false);
                detailHold.gameObject.SetActive(false);
                PaintMemory(false, default(GoodId));
                return;
            }

            detailBuy.gameObject.SetActive(true);
            detailSell.gameObject.SetActive(true);
            detailLocal.gameObject.SetActive(true);

            GoodId good = SelectedGood();
            bool cargo = wagonPick >= 0 && wagonPick < session.CargoCount;
            if (cargo)
            {
                detailBuy.text = "Buy —";
                detailSell.text = EconomyCatalog.Buys(session.Dock, good)
                    ? "Sell " + session.DealSell(wagonPick) + " coin"
                    : "Sell —";
            }
            else
            {
                detailBuy.text = "Buy " + session.DealBuy(good) + " coin";
                detailSell.text = "Sell —";
            }

            DemandBand band = EconomyCatalog.DemandOf(session.Dock, good, session.StockOf(session.Dock, good));
            if (band == DemandBand.High)
                detailLocal.text = "Local high";
            else if (band == DemandBand.Low)
                detailLocal.text = "Local low";
            else
                detailLocal.text = "Local mid";
            bool held = EconomyCatalog.IsContraband(session.Dock, good);
            detailHold.gameObject.SetActive(held);
            detailHold.text = held ? "Contraband" : string.Empty;
            PaintMemory(true, good);
        }

        void PaintMemory(bool selected, GoodId good)
        {
            if (detailSeen == null || detailSeenBody == null || session == null)
                return;
            if (!selected)
            {
                detailSeen.gameObject.SetActive(false);
                int count = session.RecentTradeCount();
                if (count == 0)
                {
                    detailSeenBody.text = "No trades yet.";
                    FitSeenBody();
                    return;
                }

                var lines = new System.Text.StringBuilder();
                for (int i = 0; i < count; i++)
                {
                    if (i > 0)
                        lines.Append('\n');
                    lines.Append(session.RecentTradeLine(i));
                }

                detailSeenBody.text = lines.ToString();
                FitSeenBody();
                return;
            }

            detailSeen.gameObject.SetActive(true);
            detailSeen.text = "Seen elsewhere";
            var found = new CaravanSession.ElsewherePrice[4];
            int known = session.CopyElsewhere(good, found);
            if (known == 0)
            {
                detailSeenBody.text = "No other prices known.";
                FitSeenBody();
                return;
            }

            var body = new System.Text.StringBuilder();
            for (int i = 0; i < known; i++)
            {
                if (i > 0)
                    body.Append('\n');
                int ago = found[i].DaysAgo;
                string when = ago <= 0 ? "today" : ago == 1 ? "1 day ago" : ago + " days ago";
                body.Append(found[i].Town);
                body.Append("  ");
                body.Append(found[i].Coin);
                body.Append("  ");
                body.Append(when);
            }

            detailSeenBody.text = body.ToString();
            FitSeenBody();
        }

        void FitSeenBody()
        {
            if (detailSeenBody == null || detailSeenFit == null)
                return;
            const float width = 268f;
            Vector2 size = detailSeenBody.GetPreferredValues(detailSeenBody.text, width, 0f);
            float height = size.y + 4f;
            if (height < 48f)
                height = 48f;
            detailSeenFit.minHeight = height;
            detailSeenFit.preferredHeight = height;
        }

        void MakeSquare(RectTransform host, string name, string label, string count, bool selected, UnityEngine.Events.UnityAction action, GoodId? icon = null)
        {
            var rect = Child(host, name);
            bool empty = string.IsNullOrEmpty(label);
            Image face = CellFace(rect, selected && !empty, empty ? (GoodId?)null : icon);
            face.raycastTarget = action != null;
            if (empty)
                face.color = new Color(1f, 1f, 1f, 0.5f);
            if (action != null)
            {
                var button = rect.gameObject.AddComponent<Button>();
                button.targetGraphic = face;
                button.transition = Selectable.Transition.None;
                var nav = button.navigation;
                nav.mode = Navigation.Mode.None;
                button.navigation = nav;
                button.onClick.AddListener(action);
                buttons.Add(button);
            }

            if (empty)
                return;

            if (icon.HasValue)
                GoodsIcon(rect, icon.Value);

            float cellWidth = rect.parent == shopHost && shopGrid != null
                ? shopGrid.cellSize.x
                : wagonGrid != null ? wagonGrid.cellSize.x : ShopCellW;
            bool showName = NameFits(label, cellWidth);
            if (showName)
            {
                var text = Body(rect, UiType.Small, TextAlignmentOptions.Center);
                text.text = label;
                text.color = Ink;
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.overflowMode = TextOverflowModes.Ellipsis;
                Shade(text);
                var textRt = text.rectTransform;
                textRt.anchorMin = Vector2.zero;
                textRt.anchorMax = new Vector2(1f, 0.28f);
                textRt.offsetMin = new Vector2(6f, string.IsNullOrEmpty(count) ? 4f : 28f);
                textRt.offsetMax = new Vector2(-6f, 0f);
            }
            if (icon.HasValue)
            {
                var tip = rect.gameObject.AddComponent<HoverTooltip>();
                tip.SetText(EconomyCatalog.GoodsTip(session.Dock, icon.Value));
            }
            else if (!showName && action != null)
            {
                var hover = rect.gameObject.AddComponent<CellHover>();
                hover.Bind(this, label);
            }

            if (string.IsNullOrEmpty(count))
                return;

            var countText = Body(rect, UiType.Small, TextAlignmentOptions.BottomRight);
            countText.text = count;
            countText.color = Ink;
            countText.textWrappingMode = TextWrappingModes.NoWrap;
            Shade(countText);
            var countRt = countText.rectTransform;
            countRt.anchorMin = new Vector2(1f, 0f);
            countRt.anchorMax = new Vector2(1f, 0f);
            countRt.pivot = new Vector2(1f, 0f);
            countRt.sizeDelta = new Vector2(72f, 28f);
            countRt.anchoredPosition = new Vector2(-6f, 4f);
        }

        static bool NameFits(string label, float cellWidth)
        {
            if (string.IsNullOrEmpty(label) || cellWidth < 16f)
                return false;
            return label.Length * UiType.Small * 0.7f <= cellWidth - 16f;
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

        void PressMapCamp()
        {
            if (session == null || !session.Traveling || session.EncounterPending)
                return;
            session.MakeCamp();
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
            buyButton.interactable = SelectionLive() && session.CanBuy(SelectedGood());
            sellButton.interactable = CanPressSell();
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
            if (mapCamp != null)
                mapCamp.interactable = session.Traveling && !session.HoldTravel && !session.EncounterPending;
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
            placeText.text = session.BoundLabel();
            clockText.text = WorldClock.Format(session.Day, session.Hour);
            if (logbookDate != null)
                logbookDate.text = clockText.text;
            coinText.text = session.Coin.ToString();
            PaintActionPoints();
            int used = session.CargoSpace();
            int cap = session.CargoSpaceCap;
            cargoText.text = used + "/" + cap;
            if (meterFill != null)
                meterFill.fillAmount = cap <= 0 ? 0f : Mathf.Clamp01(used / (float)cap);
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
            if (!standingToastHold && standingToastLeft > 0f)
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
            Image caravanImage = token.GetComponent<Image>();
            ApplyToken(caravanImage, MapTokens.PlayerSpriteName(session.MerchantMountTier));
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
                ApplyToken(npcTokens[i], MapTokens.NpcSpriteName(i));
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
            PlaceOnMap(routeMark.rectTransform, RoadGraph.DockPoint(dest), 72f);
            int count = 0;
            if (!RoadGraph.IsSea(session.Dock, dest))
            {
                IReadOnlyList<Vector2> samples = RoadGraph.Samples(session.Dock, dest);
                if (samples != null && samples.Count > 1)
                    count = samples.Count - 1;
                EnsureRouteSegments(count);
                for (int i = 0; i < count; i++)
                {
                    routeSegments[i].gameObject.SetActive(true);
                    PlaceSegment(routeSegments[i].rectTransform, samples[i], samples[i + 1], 8f);
                }
            }

            for (int i = count; i < routeSegments.Count; i++)
                routeSegments[i].gameObject.SetActive(false);
        }

        void EnsureRouteSegments(int count)
        {
            while (routeSegments.Count < count)
            {
                Image segment = ImageOn(Child(routeRoot, "Leg"), new Color(FrontUi.Hours.r, FrontUi.Hours.g, FrontUi.Hours.b, 0.95f), false);
                routeSegments.Add(segment);
            }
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
        }

        void OpenHouse()
        {
            page = Page.House;
            Redraw();
        }

        void PaintHouseRoom()
        {
            if (housePageText == null || session == null)
                return;
            housePageText.text = session.StandingLine() + "\nThe hall of House Kharûn.";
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
                return verb + " · none on the shelf";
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

        void BuildRumourBadge()
        {
            if (tavernTab == null)
                return;
            Transform mark = tavernTab.transform.Find("Mark");
            if (mark == null)
                return;
            var host = Child((RectTransform)mark, "Badge");
            host.anchorMin = new Vector2(1f, 1f);
            host.anchorMax = new Vector2(1f, 1f);
            host.pivot = new Vector2(1f, 1f);
            host.sizeDelta = new Vector2(32f, 32f);
            host.anchoredPosition = new Vector2(6f, 6f);
            host.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var plate = host.gameObject.AddComponent<Image>();
            plate.sprite = quad;
            plate.color = new Color(0.16f, 0.10f, 0.06f, 0.92f);
            plate.raycastTarget = false;
            tavernBadge = Body(host, UiType.Small, TextAlignmentOptions.Center);
            tavernBadge.color = FrontUi.Gold;
            tavernBadge.textWrappingMode = TextWrappingModes.NoWrap;
            var textRt = tavernBadge.rectTransform;
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = Vector2.zero;
            textRt.offsetMax = Vector2.zero;
            host.gameObject.SetActive(false);
        }

        void PaintRumourBadge()
        {
            if (tavernBadge == null)
                return;
            int count = session != null ? session.ActiveRumourCount() : 0;
            GameObject host = tavernBadge.transform.parent.gameObject;
            host.SetActive(count > 0);
            if (count > 0)
                tavernBadge.text = count.ToString();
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
                    board.offsetMin = new Vector2(FrameGap + 436f, FrameGap);
                    board.offsetMax = new Vector2(-FrameGap, -FrameGap);
                }

                return;
            }

            tavernKit.anchorMin = new Vector2(0.5f, 0.5f);
            tavernKit.anchorMax = new Vector2(0.5f, 0.5f);
            tavernKit.pivot = new Vector2(0.5f, 0.5f);
            tavernKit.anchoredPosition = Vector2.zero;
            tavernKit.sizeDelta = new Vector2(520f, 560f);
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

        void PressSteady(int index)
        {
            if (session.RestPending)
                return;
            session.TrySteady(index);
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
            if (roadBarOn)
            {
                placeText.rectTransform.offsetMin = new Vector2(placeRestMin.x, 14f);
                placeText.rectTransform.offsetMax = new Vector2(placeRestMax.x, -14f);
                clockText.rectTransform.offsetMin = new Vector2(clockRestMin.x, 44f);
                clockText.rectTransform.offsetMax = new Vector2(clockRestMax.x, -8f);
                resourceCluster.offsetMin = new Vector2(clusterRestMin.x, 44f);
                resourceCluster.offsetMax = new Vector2(clusterRestMax.x, -8f);
            }
            else
            {
                placeText.rectTransform.offsetMin = placeRestMin;
                placeText.rectTransform.offsetMax = placeRestMax;
                clockText.rectTransform.offsetMin = clockRestMin;
                clockText.rectTransform.offsetMax = clockRestMax;
                resourceCluster.offsetMin = clusterRestMin;
                resourceCluster.offsetMax = clusterRestMax;
            }

            barFitWidth = -1f;
            FitTopBar();
        }

        // The bone caps stay a fixed fraction of the bar. The row is right-aligned, so a row wider than the hide spills past the right cap.
        void FitTopBar()
        {
            if (topBar == null || resourceCluster == null || placeText == null)
                return;
            float width = topBar.rect.width;
            float height = topBar.rect.height;
            if (width < 8f || height < 8f)
                return;
            float cap = FrontUi.HideBarCap(height);
            float inset = cap + 8f;
            float placeInset = Mathf.Max(placeRestMin.x, inset);
            var place = placeText.rectTransform;
            if (!Mathf.Approximately(place.offsetMin.x, placeInset))
            {
                var min = place.offsetMin;
                min.x = placeInset;
                place.offsetMin = min;
            }

            if (!Mathf.Approximately(resourceCluster.offsetMax.x, -inset))
            {
                var max = resourceCluster.offsetMax;
                max.x = -inset;
                resourceCluster.offsetMax = max;
            }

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
                chrome = row.padding.horizontal + row.spacing * Mathf.Max(0, count - 1);
            float available = width * (resourceCluster.anchorMax.x - resourceCluster.anchorMin.x)
                - inset
                - resourceCluster.offsetMin.x;
            float room = available - chrome - 2f;
            float scale = 1f;
            if (items > 1f && room < items)
                scale = Mathf.Clamp(room / items, 0.72f, 1f);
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

        void ShowDetail()
        {
            if (detailName == null)
                return;
            bool live = SelectionLive();
            detailName.text = live ? CaravanSession.GoodName(SelectedGood()) : "Recent trades";
            detailName.color = live ? FrontUi.Gold : Quiet;
            if (detailTip != null)
            {
                detailTip.SetText(live ? EconomyCatalog.GoodsTip(session.Dock, SelectedGood()) : "");
                detailTip.ShowPinned(!shotStore && shotGoodTip && live);
            }
            if (detailCell != null)
            {
                ApprovedArt art = ApprovedArt.Load();
                Sprite cell = null;
                if (art != null)
                    cell = live && art.goodsCellSelected != null ? art.goodsCellSelected : art.goodsCell;
                if (cell != null)
                    detailCell.sprite = cell;
                detailCell.color = live ? Color.white : new Color(1f, 1f, 1f, 0.5f);
            }

            if (detailIcon == null)
                return;
            Texture2D texture = live ? Resources.Load<Texture2D>("Goods/" + SelectedGood()) : null;
            detailIcon.texture = texture;
            detailIcon.color = texture != null ? Color.white : Color.clear;
            var fit = detailIcon.GetComponent<AspectRatioFitter>();
            if (fit != null && texture != null)
                fit.aspectRatio = texture.width / (float)Mathf.Max(texture.height, 1);
        }

        void BuildMeter(RectTransform meter)
        {
            ApprovedArt art = ApprovedArt.Load();
            Sprite frameSprite = art != null ? art.meterFrame : null;
            var frame = Child(meter, "Frame");
            Stretch(frame);
            var frameImage = frame.gameObject.AddComponent<Image>();
            frameImage.sprite = frameSprite != null ? frameSprite : quad;
            frameImage.type = frameSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            frameImage.fillCenter = true;
            frameImage.raycastTarget = false;
            var fill = Child(meter, "Fill");
            fill.anchorMin = new Vector2(0f, 0.32f);
            fill.anchorMax = new Vector2(1f, 0.67f);
            float inset = 0f;
            if (frameSprite != null && frameSprite.pixelsPerUnit > 0f)
                inset = frameSprite.border.x / frameSprite.pixelsPerUnit;
            fill.offsetMin = new Vector2(inset, 0f);
            fill.offsetMax = new Vector2(-inset, 0f);
            meterFill = fill.gameObject.AddComponent<Image>();
            meterFill.sprite = art != null && art.meterFill != null ? art.meterFill : quad;
            meterFill.type = Image.Type.Filled;
            meterFill.fillMethod = Image.FillMethod.Horizontal;
            meterFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            meterFill.fillAmount = 0f;
            meterFill.preserveAspect = false;
            meterFill.raycastTarget = false;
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
            groundImage.color = plate != null ? Color.white : new Color(0.62f, 0.48f, 0.32f, 1f);
            if (groundFit != null && plate != null && plate.height > 0)
                groundFit.aspectRatio = plate.width / (float)plate.height;
        }

#if UNITY_EDITOR
        bool shotSeeded;
        bool travelRoadShot;
        bool roadPushed;
        bool rivalPassHeld;
        bool eventCardShot;
        bool eventCardPushed;
        bool campShotReady;
        bool resumeShotReady;
        bool roadPictureSnap;

        public bool ShotMapReady => mapImage != null && mapImage.texture != null;

        public void ShotSkipIntro()
        {
            introOpen = false;
            DismissHintForShot();
            Redraw();
        }

        public bool Shot(string id)
        {
            shotHidesHover = true;
            shotGoodTip = id == "market-buy";
            shotHaggleTip = id == "market-empty";
            shotPatronTip = id == "ridgewatch";
            shotScoutTip = id == "gates" || id == "travel";
            shotNpcTip = id == "travel-npcs" ? 0 : -1;
            shotStore = id.StartsWith("store-");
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
                    page = Page.Plaza;
                    plazaSpot = PlazaSpot.Gates;
                    introOpen = true;
                    FinishShot();
                    return introOpen && page == Page.Plaza && plazaSpot == PlazaSpot.Gates && introRoot != null && introRoot.gameObject.activeSelf;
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
                case "gates":
                    return ShotPlaza(PlazaSpot.Gates, false, false);
                case "tavern":
                    return ShotPlaza(PlazaSpot.Tavern, false, false);
                case "stables":
                    return ShotPlaza(PlazaSpot.Stables, false, false);
                case "tavern-rumours":
                    return ShotPlaza(PlazaSpot.Tavern, false, false);
                case "house":
                    ShotClearOverlays();
                    if (session.Dock != PlaceId.Kharun || session.Traveling)
                        session.ShotDockAt(PlaceId.Kharun);
                    page = Page.House;
                    FinishShot();
                    return page == Page.House
                        && EconomyCatalog.IsCity(session.Dock)
                        && housePageText != null
                        && housePageText.text.Contains("The hall of House Kharûn.");
                case "logbook":
                    ShotClearOverlays();
                    session.ShotOwnPieces(1, false);
                    session.ShotPlantLogNotes();
                    page = Page.Market;
                    logbookOpen = true;
                    FinishShot();
                    return logbookOpen
                        && session.MapLogbookBlock().Contains("Piece 1 of 6")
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
                case "event-card":
                    return ShotEventCard();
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
                    shotDepartureTitle = "You will run dry";
                    shotDepartureBody = "You will run dry before Brineford. Haul 1 water and 1 rations more.";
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
                case "sand-swift":
                    return ShotSandSwift();
                case "speaker-intro":
                    return ShotSpeakerIntro();
                case "speaker-repeat":
                    return ShotSpeakerRepeat();
                case "speaker-tavern-keeper":
                    return ShotSpeakerKeeper();
                case "store-market":
                    return ShotStoreMarket();
                case "store-gates":
                    return ShotStoreGates();
                case "store-road-day":
                    return ShotStoreRoad(13.5f);
                case "store-road-night":
                    return ShotStoreRoad(21f);
                case "store-event":
                    return ShotStoreEvent();
                case "store-rival":
                    return ShotStoreRival();
                case "store-swift":
                    return ShotStoreSwift();
                case "store-tavern":
                    return ShotStoreTavern();
                case "store-lore":
                    return ShotStoreLore();
                case "store-thalor":
                    return ShotStoreThalor();
                default:
                    return false;
            }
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

        bool ShotTravelRoad()
        {
            // A later shot docks the caravan. The road pictures after that have to depart again.
            if (!travelRoadShot || !session.Traveling)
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

            return travelDemo.RivalPassShown;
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

        bool ShotCityTavern(PlaceId place)
        {
            ShotClearOverlays();
            if (session.Traveling || session.Dock != place)
                session.ShotDockAt(place);
            page = Page.Plaza;
            plazaSpot = PlazaSpot.Tavern;
            session.NoteTavernEntry();
            FinishShot();
            return session.Dock == place && !session.Traveling && plazaSpot == PlazaSpot.Tavern && !roadLit;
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
                && speakerBody.text.StartsWith("Counting hides");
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
                && speakerRole.text == "Clerk of the Neth embassy"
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
                && speakerName.text == "Tavern keeper"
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
            leafOpen = false;
            tavernFocusMap = false;
            if (session != null)
            {
                session.ShotResetWeather();
                SnapWeatherLook();
                session.ShotClearSupply();
                session.ClearRankUpNotice();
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

        void ShowStandingToast(string line)
        {
            if (standingToast == null)
                return;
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

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (owner != null)
                owner.ShowCellName(goodsName, (RectTransform)transform);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (owner != null)
                owner.HideHoverFrom((RectTransform)transform);
        }

        void OnDisable()
        {
            if (owner != null)
                owner.HideHoverFrom((RectTransform)transform);
        }
    }

    sealed class KitTip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        PlayPresenter owner;
        bool water;

        public void Bind(PlayPresenter host, bool isWater)
        {
            owner = host;
            water = isWater;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (owner != null)
                owner.ShowSupplyTip(water, (RectTransform)transform);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (owner != null)
                owner.HideSupplyTip((RectTransform)transform);
        }

        void OnDisable()
        {
            if (owner != null)
                owner.HideSupplyTip((RectTransform)transform);
        }
    }

}
