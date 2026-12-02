using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Caravans.FrontDoor;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Caravans.Play
{
    // Sandbox when this scene is opened alone. BindSession plays one session leg under the play bars.
    public sealed class TravelDemo : MonoBehaviour
    {
        // Placeholder rates. Systems will balance them later.
        [SerializeField] float campScroll = 0f;
        [SerializeField] float steadyScroll = 2.8f;
        [SerializeField] float pushScroll = 5.2f;
        [SerializeField] float carefulScroll = 1.9f;
        [SerializeField] float campFoodPerSecond = 0.005f;
        [SerializeField] float campWaterPerSecond = 0.007f;
        [SerializeField] float steadyFoodPerSecond = 0.014f;
        [SerializeField] float steadyWaterPerSecond = 0.018f;
        [SerializeField] float pushFoodPerSecond = 0.032f;
        [SerializeField] float pushWaterPerSecond = 0.042f;
        [SerializeField] float carefulFoodPerSecond = 0.011f;
        [SerializeField] float carefulWaterPerSecond = 0.014f;
        [SerializeField] int startCoin = 400;
        [SerializeField] float barStep = 0.1f;
        [SerializeField] float fullBarDays = 4f;
        [SerializeField] float fullWaterLitres = 60f;
        [SerializeField] float fullRationKg = 20f;
        [SerializeField] int cargoSpace = 12;
        [SerializeField] float fadeOutSeconds = 0.5f;
        [SerializeField] float cardHoldSeconds = 1f;
        [SerializeField] float fadeInSeconds = 0.5f;
        [SerializeField] float pickerCooldownSeconds = 3f;
        [SerializeField] bool autoEvents;

        static readonly string[] TerrainNames =
        {
            "Dune Sea", "Salt Flats", "Badlands", "Dry Scrub", "Highlands", "Coast",
        };

        const float PanelHeight = 152f;
        const float TopInset = 76f;

        TravelDemoChart chart;
        TravelDemoView view;
        Camera cam;
        RectTransform canvas;
        RectTransform panel;
        Image foodFill;
        Image waterFill;
        TextMeshProUGUI foodValue;
        TextMeshProUGUI waterValue;
        TextMeshProUGUI cargoCount;
        TextMeshProUGUI cargoLine;
        TextMeshProUGUI dayLabel;
        TextMeshProUGUI clockText;
        TextMeshProUGUI coinText;
        TextMeshProUGUI waterText;
        TextMeshProUGUI rationText;
        TextMeshProUGUI cargoText;
        TextMeshProUGUI nextPlace;
        TextMeshProUGUI originLabel;
        TextMeshProUGUI destLabel;
        TextMeshProUGUI roadLogText;
        Image routeFill;
        RectTransform routeTrack;
        RectTransform routeMarker;
        RectTransform routeNames;
        readonly List<TravelDemoChart.Leg> legs = new List<TravelDemoChart.Leg>();
        readonly List<TextMeshProUGUI> legLabels = new List<TextMeshProUGUI>();
        readonly List<Image> routeTicks = new List<Image>();
        int routeStamp = -2;
        bool forwardStamp = true;
        string overrideStamp = "";
        readonly Button[] paceButtons = new Button[4];
        Button fastButton;
        FastMark fastMark;
        int timeIndex;
        readonly string[] roadLines = new string[2];
        int roadCount;
        TravelDemoEvents events;
        TravelDemoBench bench;
        TMP_Dropdown routeDrop;
        TMP_Dropdown directionDrop;
        Button[] zoneButtons;
        TextMeshProUGUI[] zoneLabels;
        string[] zoneCaptions;
        Button nextButton;
        TextMeshProUGUI nextLabel;
        Image fadeImage;
        TextMeshProUGUI fadeTitle;
        TextMeshProUGUI fadeName;
        RectTransform fadeRoot;
        FadePhase fadePhase;
        float fadeTime;
        string fadeTarget = "";
        bool fadeToChart;
        bool fadeRebuilt;
        float blackAlpha;
        float textAlpha;
        bool allowAnyJump;
        TMP_InputField seedField;
        Slider clockSlider;
        int pace = 1;
        float hour = 9.5f;
        float clockSpeed = 0.35f;
        float food = 1f;
        float water = 1f;
        float distance;
        string shownMessage = "";
        string shownCargo = "";
        string notice = "";
        bool live;
        bool liveChrome;
        static bool pendingLive;
        CaravanSession boundSession;
        int liveUsed;
        string liveLine = "";

        public bool ShotReady { get; private set; }

        public bool OpeningShown
        {
            get { return live && view != null && !string.IsNullOrEmpty(view.ShownTerrain); }
        }

        // The second chart segment is on screen, and the Changing Biomes card is not covering it.
        public bool SecondLegShown
        {
            get
            {
                if (!live || view == null || chart == null)
                    return false;
                if (fadePhase != FadePhase.Cool && fadePhase != FadePhase.None)
                    return false;
                chart.Legs(legs);
                if (legs.Count < 2)
                    return false;
                return view.ShownTerrain == legs[1].terrain;
            }
        }

        public static void PrepareLive()
        {
            pendingLive = true;
        }

        public static void CancelLive()
        {
            pendingLive = false;
        }

        void Awake()
        {
            if (!pendingLive)
                return;
            Scene scene = gameObject.scene;
            if (!scene.IsValid() || !scene.isLoaded)
                return;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i] == null)
                    continue;
                AudioListener[] ears = roots[i].GetComponentsInChildren<AudioListener>(true);
                for (int j = 0; j < ears.Length; j++)
                {
                    if (ears[j] != null)
                        ears[j].enabled = false;
                }
            }
        }

        public void BindSession(CaravanSession session, TravelDemoChart bound)
        {
            live = true;
            pendingLive = false;
            boundSession = session;
            if (bound != null)
                chart = bound;
            EnterLive();
        }

        void Start()
        {
            if (live || pendingLive)
                return;
            FrontUi.EnsureEventSystem();
            ShimmerCursor.Install();
            cam = Camera.main;
            if (cam == null)
            {
                var cameraObject = new GameObject("Main Camera");
                cameraObject.tag = "MainCamera";
                cam = cameraObject.AddComponent<Camera>();
                cameraObject.AddComponent<AudioListener>();
            }

            var world = new GameObject("TravelWorld");
            world.transform.SetParent(transform, false);
            view = world.AddComponent<TravelDemoView>();
            cam.rect = new Rect(0f, PanelHeight / 1080f, 1f, (1080f - PanelHeight - TopInset) / 1080f);
            view.Build(cam);
            canvas = FrontUi.Canvas("TravelDemoCanvas", 40);
            canvas.SetParent(transform, false);
            try
            {
                chart = TravelDemoChart.Load();
                if (chart.Routes.Length != 18)
                    Debug.LogWarning("Travel demo expected 18 roads, read " + chart.Routes.Length + ".");
                LoadTuning();
                events = new TravelDemoEvents(this);
                events.Load();
                events.Auto = autoEvents;
                BuildHud();
                Debug.Log("Travel demo ready. " + chart.Routes.Length + " roads. Run confirmed: " + Gate.RunConfirmed);
            }
            catch (System.Exception error)
            {
                Debug.LogException(error);
                FrontUi.Label(canvas, error.Message, UiType.Body, false, UiType.Cream, new Vector2(1200f, 80f));
            }

            ShotReady = chart != null;
        }

        void Update()
        {
            if (live)
            {
                LiveUpdate();
                return;
            }

            if (chart == null || view == null)
                return;
            float delta = Time.deltaTime;
            bool hold = (events != null && events.CardOpen) || FadeHoldsRoad();
            if (!hold)
            {
                hour = Mathf.Repeat(hour + clockSpeed * delta, 24f);
                distance += ScrollSpeed() * Time.smoothDeltaTime;
                if (distance < 0f)
                    distance = 0f;
                food = Mathf.Max(0f, food - FoodRate() * delta);
                water = Mathf.Max(0f, water - WaterRate() * delta);
                if (events != null)
                    events.TickTravel(delta, pace != 0, ShownTerrain());
            }

            if (fadePhase != FadePhase.None)
                AdvanceFade(delta);
            if (!FadeHoldsRoad())
                WatchChart();

            view.Show(chart, distance, hour, ScrollSpeed());
            RefreshHud();

            if (dayLabel != null)
            {
                int minutes = Mathf.FloorToInt(Mathf.Repeat(hour, 24f) * 60f);
                dayLabel.text = WorldClock.DayPart(hour) + "  " + (minutes / 60).ToString("00") + ":" + (minutes % 60).ToString("00");
            }

            if (clockText != null)
                clockText.text = WorldClock.Format(1, hour);

            PaintZones();
            PollKeys();
        }

        void OnDestroy()
        {
            Time.timeScale = 1f;
            TravelDemoSprites.Clear();
        }

        public void PrepareStill()
        {
            if (chart == null)
                return;
            chart.SelectRoute(TravelDemoChart.DefaultRouteId);
            chart.SetForward(true);
            chart.SetOverride(null);
            chart.SetSeed(112);
            pace = 1;
            hour = 9.6f;
            clockSpeed = 0f;
            food = 0.78f;
            water = 0.64f;
            distance = chart.WorldLength * 0.48f;
            if (clockSlider != null)
                clockSlider.SetValueWithoutNotify(0f);
            if (seedField != null)
                seedField.SetTextWithoutNotify("112");
            RefreshRouteDropdown();
            RefreshDirectionDropdown();
            ClearFade();
            PaintZones();

            PaintPace();
            timeIndex = 0;
            Time.timeScale = 1f;
            PaintSpeed();
            if (bench != null)
            {
                bench.SetOpen(false);
                bench.PaintTime(0);
            }

            if (events != null)
                events.SeedCargo(112, 3);
            shownCargo = null;
            string stillTerrain = chart.SegmentTerrain(distance);
            view.ResetTo(stillTerrain);
            view.Show(chart, distance, hour, ScrollSpeed());
            RefreshHud();
            LogBiome(stillTerrain);
        }

        float ScrollSpeed()
        {
            if (pace == 0)
                return campScroll;
            if (pace == 2)
                return pushScroll;
            if (pace == 3)
                return carefulScroll;
            return steadyScroll;
        }

        float FoodRate()
        {
            if (pace == 0)
                return campFoodPerSecond;
            if (pace == 2)
                return pushFoodPerSecond;
            if (pace == 3)
                return carefulFoodPerSecond;
            return steadyFoodPerSecond;
        }

        float WaterRate()
        {
            if (pace == 0)
                return campWaterPerSecond;
            if (pace == 2)
                return pushWaterPerSecond;
            if (pace == 3)
                return carefulWaterPerSecond;
            return steadyWaterPerSecond;
        }

        string SupplyLine()
        {
            if (food <= 0f && water <= 0f)
                return "The food and the water are gone.";
            if (food <= 0f)
                return "The food is gone.";
            if (water <= 0f)
                return "The water is gone.";
            return notice ?? "";
        }

        void RefreshHud()
        {
            DriveFill(foodFill, food);
            DriveFill(waterFill, water);
            if (foodValue != null)
                foodValue.text = KitLine(food * fullRationKg, "kg", food);
            if (waterValue != null)
                waterValue.text = KitLine(water * fullWaterLitres, "L", water);
            int used = live ? liveUsed : (events != null ? events.CargoUsed : 0);
            if (cargoCount != null)
                cargoCount.text = used + "/" + cargoSpace;
            if (coinText != null)
            {
                int coin = startCoin;
                if (events != null)
                    coin += events.Coin;
                coinText.text = coin.ToString();
            }

            if (waterText != null)
                waterText.text = KitLine(water * fullWaterLitres, "L", water);
            if (rationText != null)
                rationText.text = KitLine(food * fullRationKg, "kg", food);
            if (cargoText != null)
                cargoText.text = used + "/" + cargoSpace;
            string line = SupplyLine();
            if (line != shownMessage)
            {
                shownMessage = line;
                if (!string.IsNullOrEmpty(line))
                    LogRoad(line);
            }

            string cargo = live ? (liveLine ?? "") : (events != null ? events.CargoLine() : "");
            if (cargoLine != null && cargo != shownCargo)
            {
                shownCargo = cargo;
                cargoLine.text = cargo;
            }

            RefreshRoute();
        }

        void BuildHud()
        {
            BuildTopBar();
            var bar = FrontUi.Box(canvas, "DebugBar", new Vector2(1920f, 96f));
            bar.anchorMin = new Vector2(0f, 1f);
            bar.anchorMax = new Vector2(1f, 1f);
            bar.pivot = new Vector2(0.5f, 1f);
            bar.anchoredPosition = new Vector2(0f, -TopInset);
            bar.sizeDelta = new Vector2(0f, 96f);
            var backing = bar.gameObject.AddComponent<Image>();
            backing.color = new Color(0.08f, 0.05f, 0.03f, 0.88f);
            backing.raycastTarget = false;
            var row = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(16, 16, 14, 14);
            row.spacing = 12f;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;

            FrontUi.MenuItem(bar, "BACK", true, Leave, 200f, 64f);
            routeDrop = Dropdown(bar, "Route", 320f);
            directionDrop = Dropdown(bar, "Direction", 240f);
            BiomeButton(bar);
            seedField = SeedBox(bar);
            dayLabel = Plain(bar, "DayPart", WorldClock.DayPart(hour), UiType.Hud, UiType.Cream, TextAlignmentOptions.MidlineLeft);
            var dayFit = dayLabel.rectTransform.gameObject.AddComponent<LayoutElement>();
            dayFit.preferredWidth = 210f;
            dayFit.preferredHeight = 40f;
            clockSlider = ClockBox(bar);
            RefreshRouteDropdown();
            RefreshDirectionDropdown();
            BuildZoneRow();
            BuildPanel();
            PaintPace();
            PaintSpeed();
            if (events != null)
                events.BuildCard(canvas);
            bench = new TravelDemoBench();
            bench.Build(this, canvas, bar);
            BuildFade();
            PlaceFade();
            RefreshHud();
            if (chart != null)
                LogBiome(chart.TerrainAt(distance));
        }

        internal void SetPace(int index)
        {
            if (index < 0 || index > 3)
                index = 1;
            bool changed = pace != index;
            pace = index;
            PaintPace();
            if (changed)
                LogRoad(PaceName(pace) + " pace.");
        }

        void PaintPace()
        {
            for (int i = 0; i < paceButtons.Length; i++)
                MarkPlate(paceButtons[i], i == pace);
        }

        void ToggleFast()
        {
            SetTimeIndex(timeIndex == 0 ? 2 : 0);
        }

        void PaintSpeed()
        {
            bool hot = timeIndex == 1 || timeIndex == 2;
            if (fastButton != null)
                ButtonSkin.SetChosen(fastButton, hot);
            if (fastMark != null)
                fastMark.SetHot(hot);
        }

        static void MarkPlate(Button button, bool chosen)
        {
            if (button == null)
                return;
            ButtonSkin.SetChosen(button, chosen);
            TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null)
                label.color = chosen ? ButtonSkin.LabelSelected : ButtonSkin.LabelNormal;
        }

        static string PaceName(int index)
        {
            if (index == 0)
                return "Camp";
            if (index == 2)
                return "Rush";
            if (index == 3)
                return "Careful";
            return "Steady";
        }

        void OnRoute(int index)
        {
            chart.SelectRoute(index);
            distance = 0f;
            RefreshDirectionDropdown();
        }

        void OnDirection(int index)
        {
            chart.SetForward(index == 0);
            distance = 0f;
        }

        void PollKeys()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
                return;
            if (keyboard.f1Key.wasPressedThisFrame && bench != null)
                bench.Toggle();
            if (chart == null || (seedField != null && seedField.isFocused) || PickerLocked())
                return;
            if (keyboard.bKey.wasPressedThisFrame || keyboard.rightBracketKey.wasPressedThisFrame)
                CycleBiome(1);
            else if (keyboard.leftBracketKey.wasPressedThisFrame)
                CycleBiome(-1);
        }

        public void PickEnabledNeighbour()
        {
            CycleBiome(1);
        }

        public bool BiomeCardReady
        {
            get { return fadePhase == FadePhase.Hold && blackAlpha >= 0.99f && textAlpha >= 0.99f; }
        }

        void CycleBiome(int direction)
        {
            if (PickerLocked() || chart == null || direction == 0)
                return;
            string shown = ShownTerrain();
            int current = -1;
            for (int i = 0; i < TerrainNames.Length; i++)
            {
                if (TerrainNames[i] == shown)
                    current = i;
            }

            int count = TerrainNames.Length;
            for (int step = 1; step <= count; step++)
            {
                int next = current < 0
                    ? (direction > 0 ? step - 1 : count - step)
                    : current + direction * step;
                next %= count;
                if (next < 0)
                    next += count;
                string name = TerrainNames[next];
                if (!BiomeSelectable(name))
                    continue;
                PickZone(name);
                return;
            }
        }

        void BiomeButton(RectTransform parent)
        {
            var rect = FrontUi.Box(parent, "NextBiome", new Vector2(150f, 40f));
            var fit = rect.gameObject.AddComponent<LayoutElement>();
            fit.preferredWidth = 150f;
            fit.preferredHeight = 40f;
            var image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(0.16f, 0.11f, 0.07f, 1f);
            nextLabel = Plain(rect, "Text", "Next biome", UiType.Small, UiType.Cream, TextAlignmentOptions.Center);
            Stretch(nextLabel.rectTransform);
            nextButton = rect.gameObject.AddComponent<Button>();
            nextButton.targetGraphic = image;
            nextButton.transition = Selectable.Transition.None;
            nextButton.onClick.AddListener(delegate { CycleBiome(1); });
        }

        void OnSeed(string text)
        {
            int seed;
            if (int.TryParse(text, out seed))
                chart.SetSeed(seed);
        }

        void OnClock(float value)
        {
            clockSpeed = value;
        }

        void RefreshRouteDropdown()
        {
            var labels = new List<string>();
            for (int i = 0; i < chart.Routes.Length; i++)
                labels.Add(chart.RouteLabel(i));
            Fill(routeDrop, labels, chart.RouteIndex);
            routeDrop.onValueChanged.AddListener(OnRoute);
        }

        void RefreshDirectionDropdown()
        {
            var labels = new List<string>
            {
                chart.DirectionLabel(true),
                chart.DirectionLabel(false),
            };
            Fill(directionDrop, labels, chart.Forward ? 0 : 1);
            directionDrop.onValueChanged.AddListener(OnDirection);
        }

        internal static void FillDropdown(TMP_Dropdown dropdown, List<string> labels, int index)
        {
            Fill(dropdown, labels, index);
        }

        static void Fill(TMP_Dropdown dropdown, List<string> labels, int index)
        {
            dropdown.onValueChanged.RemoveAllListeners();
            dropdown.ClearOptions();
            dropdown.AddOptions(labels);
            dropdown.SetValueWithoutNotify(Mathf.Clamp(index, 0, Mathf.Max(0, labels.Count - 1)));
            dropdown.RefreshShownValue();
        }

        internal TMP_Dropdown MakeDropdown(RectTransform parent, string name, float width)
        {
            return Dropdown(parent, name, width);
        }

        TMP_Dropdown Dropdown(RectTransform parent, string name, float width)
        {
            var rect = FrontUi.Box(parent, name, new Vector2(width, 40f));
            var fit = rect.gameObject.AddComponent<LayoutElement>();
            fit.preferredWidth = width;
            fit.preferredHeight = 40f;
            var image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(0.14f, 0.10f, 0.07f, 1f);
            var caption = Plain(rect, "Label", name, UiType.Small, UiType.Cream, TextAlignmentOptions.MidlineLeft);
            Stretch(caption.rectTransform, 10f, 8f, -28f, -8f);
            var arrow = Plain(rect, "Arrow", "v", UiType.Small, FrontUi.Gold, TextAlignmentOptions.MidlineRight);
            var arrowRect = arrow.rectTransform;
            arrowRect.anchorMin = new Vector2(1f, 0f);
            arrowRect.anchorMax = new Vector2(1f, 1f);
            arrowRect.pivot = new Vector2(1f, 0.5f);
            arrowRect.sizeDelta = new Vector2(24f, 0f);
            arrowRect.anchoredPosition = new Vector2(-8f, 0f);

            var template = FrontUi.Box(rect, "Template", new Vector2(width, 280f));
            template.anchorMin = new Vector2(0f, 0f);
            template.anchorMax = new Vector2(1f, 0f);
            template.pivot = new Vector2(0.5f, 1f);
            template.anchoredPosition = Vector2.zero;
            template.sizeDelta = new Vector2(0f, 280f);
            var templateImage = template.gameObject.AddComponent<Image>();
            templateImage.color = new Color(0.10f, 0.07f, 0.05f, 0.98f);
            var scroll = template.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            var viewport = FrontUi.Box(template, "Viewport", new Vector2(width, 280f));
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = Vector2.zero;
            viewport.offsetMax = Vector2.zero;
            viewport.gameObject.AddComponent<RectMask2D>();

            var content = FrontUi.Box(viewport, "Content", new Vector2(width, 32f));
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, 32f);
            var contentLayout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            contentLayout.childControlHeight = true;
            contentLayout.childControlWidth = true;
            contentLayout.childForceExpandHeight = false;
            contentLayout.childForceExpandWidth = true;
            var contentFit = content.gameObject.AddComponent<ContentSizeFitter>();
            contentFit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var item = FrontUi.Box(content, "Item", new Vector2(width, 32f));
            var itemFit = item.gameObject.AddComponent<LayoutElement>();
            itemFit.preferredHeight = 32f;
            var itemBack = item.gameObject.AddComponent<Image>();
            itemBack.color = new Color(0.18f, 0.13f, 0.09f, 1f);
            var toggle = item.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = itemBack;
            var itemLabel = Plain(item, "Item Label", name, UiType.Small, UiType.Cream, TextAlignmentOptions.MidlineLeft);
            Stretch(itemLabel.rectTransform, 10f, 4f, -10f, -4f);

            scroll.viewport = viewport;
            scroll.content = content;
            var dropdown = rect.gameObject.AddComponent<TMP_Dropdown>();
            dropdown.targetGraphic = image;
            dropdown.template = template;
            dropdown.captionText = caption;
            dropdown.itemText = itemLabel;
            dropdown.template.gameObject.SetActive(false);
            return dropdown;
        }

        TMP_InputField SeedBox(RectTransform parent)
        {
            var rect = FrontUi.Box(parent, "Seed", new Vector2(120f, 40f));
            var fit = rect.gameObject.AddComponent<LayoutElement>();
            fit.preferredWidth = 120f;
            fit.preferredHeight = 40f;
            var image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(0.14f, 0.10f, 0.07f, 1f);
            var area = FrontUi.Box(rect, "Text Area", new Vector2(100f, 32f));
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.one;
            area.offsetMin = new Vector2(8f, 4f);
            area.offsetMax = new Vector2(-8f, -4f);
            area.gameObject.AddComponent<RectMask2D>();
            var text = Plain(area, "Text", "112", UiType.Small, UiType.Cream, TextAlignmentOptions.MidlineLeft);
            Stretch(text.rectTransform);
            var input = rect.gameObject.AddComponent<TMP_InputField>();
            input.textViewport = area;
            input.textComponent = text;
            input.fontAsset = FrontArt.Regular();
            input.pointSize = UiType.Small;
            input.contentType = TMP_InputField.ContentType.IntegerNumber;
            input.text = "112";
            input.onEndEdit.AddListener(OnSeed);
            return input;
        }

        Slider ClockBox(RectTransform parent)
        {
            var rect = FrontUi.Box(parent, "Clock", new Vector2(180f, 40f));
            var fit = rect.gameObject.AddComponent<LayoutElement>();
            fit.preferredWidth = 180f;
            fit.preferredHeight = 40f;
            var image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(0.14f, 0.10f, 0.07f, 1f);
            var fillArea = FrontUi.Box(rect, "Fill Area", new Vector2(160f, 8f));
            fillArea.anchorMin = new Vector2(0f, 0.5f);
            fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.offsetMin = new Vector2(10f, -4f);
            fillArea.offsetMax = new Vector2(-10f, 4f);
            var fill = FrontUi.Box(fillArea, "Fill", new Vector2(160f, 8f));
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            var fillImage = fill.gameObject.AddComponent<Image>();
            fillImage.color = FrontUi.Gold;
            fillImage.sprite = TrackSprite();
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Horizontal;
            var handle = FrontUi.Box(rect, "Handle", new Vector2(14f, 28f));
            var handleImage = handle.gameObject.AddComponent<Image>();
            handleImage.color = UiType.Cream;
            var slider = rect.gameObject.AddComponent<Slider>();
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handleImage;
            slider.minValue = 0f;
            slider.maxValue = 4f;
            slider.value = clockSpeed;
            slider.onValueChanged.AddListener(OnClock);
            return slider;
        }

        static Sprite trackSprite;

        static Sprite TrackSprite()
        {
            if (trackSprite != null)
                return trackSprite;
            var texture = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var pixels = new Color[16];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = Color.white;
            texture.SetPixels(pixels);
            texture.Apply(false);
            texture.hideFlags = HideFlags.HideAndDontSave;
            trackSprite = Sprite.Create(texture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 4f);
            trackSprite.hideFlags = HideFlags.HideAndDontSave;
            return trackSprite;
        }

        static Sprite discSprite;

        static Sprite DiscSprite()
        {
            if (discSprite != null)
                return discSprite;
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
            discSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
            discSprite.hideFlags = HideFlags.HideAndDontSave;
            return discSprite;
        }

        static TextMeshProUGUI Plain(RectTransform parent, string name, string text, float size, Color color, TextAlignmentOptions align)
        {
            var rect = FrontUi.Box(parent, name, new Vector2(40f, 28f));
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = FrontArt.Regular();
            label.fontSize = size;
            label.color = color;
            label.alignment = align;
            label.text = text;
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            return label;
        }

        static void Stretch(RectTransform rect)
        {
            Stretch(rect, 0f, 0f, 0f, 0f);
        }

        static void Stretch(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(right, top);
        }

        void LoadTuning()
        {
            try
            {
                TuningFile tuning = GameConfig.ReadFile<TuningFile>(
                    "travel_demo_tuning.json",
                    "campScroll", "steadyScroll", "pushScroll", "carefulScroll",
                    "campFoodPerSecond", "campWaterPerSecond",
                    "steadyFoodPerSecond", "steadyWaterPerSecond",
                    "pushFoodPerSecond", "pushWaterPerSecond",
                    "carefulFoodPerSecond", "carefulWaterPerSecond",
                    "barStep", "fullBarDays", "fullWaterLitres", "fullRationKg",
                    "cargoSpace", "fadeOutSeconds", "cardHoldSeconds", "fadeInSeconds", "pickerCooldownSeconds", "autoEvents");
                campScroll = tuning.campScroll;
                steadyScroll = tuning.steadyScroll;
                pushScroll = tuning.pushScroll;
                carefulScroll = tuning.carefulScroll;
                campFoodPerSecond = tuning.campFoodPerSecond;
                campWaterPerSecond = tuning.campWaterPerSecond;
                steadyFoodPerSecond = tuning.steadyFoodPerSecond;
                steadyWaterPerSecond = tuning.steadyWaterPerSecond;
                pushFoodPerSecond = tuning.pushFoodPerSecond;
                pushWaterPerSecond = tuning.pushWaterPerSecond;
                carefulFoodPerSecond = tuning.carefulFoodPerSecond;
                carefulWaterPerSecond = tuning.carefulWaterPerSecond;
                barStep = tuning.barStep;
                fullBarDays = tuning.fullBarDays;
                fullWaterLitres = tuning.fullWaterLitres;
                fullRationKg = tuning.fullRationKg;
                cargoSpace = tuning.cargoSpace;
                fadeOutSeconds = tuning.fadeOutSeconds;
                cardHoldSeconds = tuning.cardHoldSeconds;
                fadeInSeconds = tuning.fadeInSeconds;
                pickerCooldownSeconds = tuning.pickerCooldownSeconds;
                autoEvents = tuning.autoEvents;
            }
            catch (FileNotFoundException)
            {
            }
        }

        void Leave()
        {
            Time.timeScale = 1f;
            Gate.ReturnToTitle();
        }

        void EnterLive()
        {
            if (liveChrome)
                return;
            liveChrome = true;
            if (canvas != null)
            {
                Destroy(canvas.gameObject);
                canvas = null;
            }

            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform child = transform.GetChild(i);
                if (child != null && child.name == "TravelWorld")
                    Destroy(child.gameObject);
            }

            view = null;
            Scene scene = gameObject.scene;
            cam = null;
            Camera[] cameras = FindObjectsByType<Camera>(FindObjectsInactive.Exclude);
            for (int i = 0; i < cameras.Length; i++)
            {
                Camera camera = cameras[i];
                if (camera == null)
                    continue;
                if (camera.gameObject.scene == scene)
                {
                    if (cam == null)
                        cam = camera;
                }
                else
                    camera.rect = new Rect(0f, 0f, 1f, 1f);
            }

            if (cam == null)
            {
                var cameraObject = new GameObject("Travel Camera");
                cameraObject.transform.SetParent(transform, false);
                cam = cameraObject.AddComponent<Camera>();
            }

            cam.depth = 20f;
            cam.rect = new Rect(0f, PanelHeight / 1080f, 1f, (1080f - PanelHeight - TopInset) / 1080f);
            AudioListener[] listeners = FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude);
            for (int i = 0; i < listeners.Length; i++)
            {
                AudioListener listener = listeners[i];
                if (listener != null && listener.gameObject.scene == scene)
                    listener.enabled = false;
            }

            EventSystem[] systems = FindObjectsByType<EventSystem>(FindObjectsInactive.Exclude);
            for (int i = 0; i < systems.Length; i++)
            {
                EventSystem system = systems[i];
                if (system != null && system.gameObject.scene == scene)
                    system.enabled = false;
            }

            var world = new GameObject("TravelWorld");
            world.transform.SetParent(transform, false);
            view = world.AddComponent<TravelDemoView>();
            view.Build(cam);
            canvas = FrontUi.Canvas("TravelDemoCanvas", 10);
            canvas.SetParent(transform, false);
            LoadTuning();
            BuildPanel();
            HoldPlates();
            BuildFade();
            PlaceFade();
            if (chart != null)
                LogBiome(chart.TerrainAt(distance));
        }

        void LiveUpdate()
        {
            if (chart == null || view == null || boundSession == null)
                return;
            float delta = Time.unscaledDeltaTime;
            float next = Mathf.Min(boundSession.LegProgress, 0.999f) * chart.WorldLength;
            float scroll = 0f;
            if (!boundSession.HoldTravel && boundSession.Pace != 0 && delta > 0.00001f)
            {
                scroll = (next - distance) / delta;
                if (scroll < 0f)
                    scroll = 0f;
            }

            distance = next;
            if (fadePhase != FadePhase.None)
                AdvanceFade(delta);
            if (!FadeHoldsRoad())
                WatchChart();
            view.Show(chart, distance, boundSession.Hour, scroll);
            PullKit();
            RefreshHud();
        }

        void PullKit()
        {
            float waterCap = boundSession.KitWaterCapacity;
            float foodCap = boundSession.KitRationCapacity;
            water = waterCap > 0.001f ? Mathf.Clamp01(boundSession.WaterLitres / waterCap) : 0f;
            food = foodCap > 0.001f ? Mathf.Clamp01(boundSession.RationKg / foodCap) : 0f;
            if (waterCap > 0.001f)
                fullWaterLitres = waterCap;
            if (foodCap > 0.001f)
                fullRationKg = foodCap;
            cargoSpace = Mathf.Max(1, boundSession.CargoSpaceCap);
            liveUsed = boundSession.CargoSpace();
            liveLine = SessionCargoLine();
        }

        string SessionCargoLine()
        {
            int count = boundSession.CargoCount;
            if (count <= 0)
                return "";
            var text = new System.Text.StringBuilder();
            for (int i = 0; i < count; i++)
            {
                if (i > 0)
                    text.Append(", ");
                text.Append(CaravanSession.GoodName(boundSession.CargoGoodAt(i)));
            }

            return text.ToString();
        }

        void HoldPlates()
        {
            for (int i = 0; i < paceButtons.Length; i++)
                GreyPlate(paceButtons[i]);
            GreyPlate(fastButton);
        }

        static void GreyPlate(Button button)
        {
            if (button == null)
                return;
            button.onClick.RemoveAllListeners();
            button.interactable = false;
            ButtonSkin.SetChosen(button, false);
            TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null)
                label.color = ButtonSkin.LabelDisabled;
        }

        void BuildTopBar()
        {
            var band = FrontUi.Box(canvas, "TopBand", new Vector2(1920f, TopInset));
            band.anchorMin = new Vector2(0f, 1f);
            band.anchorMax = new Vector2(1f, 1f);
            band.pivot = new Vector2(0.5f, 1f);
            band.anchoredPosition = Vector2.zero;
            band.sizeDelta = new Vector2(0f, TopInset);

            var bar = FrontUi.Box(band, "TopBar", new Vector2(1920f, UiType.Bar));
            bar.anchorMin = Vector2.zero;
            bar.anchorMax = Vector2.one;
            bar.offsetMin = Vector2.zero;
            bar.offsetMax = Vector2.zero;
            var ink = bar.gameObject.AddComponent<Image>();
            FrontUi.HideBar(ink, TopInset);

            var place = FrontUi.Box(bar, "Place", Vector2.zero);
            place.anchorMin = Vector2.zero;
            place.anchorMax = new Vector2(0.22f, 1f);
            place.offsetMin = new Vector2(UiType.Gap, 4f);
            place.offsetMax = new Vector2(-8f, -4f);
            var placeText = place.gameObject.AddComponent<TextMeshProUGUI>();
            placeText.font = FrontArt.Display();
            placeText.fontSize = UiType.Header;
            placeText.color = FrontUi.Gold;
            placeText.alignment = TextAlignmentOptions.MidlineLeft;
            placeText.text = "THE ROAD";
            placeText.raycastTarget = false;
            FitLine(placeText, UiType.Header);

            var clock = FrontUi.Box(bar, "Clock", Vector2.zero);
            clock.anchorMin = new Vector2(0.22f, 0f);
            clock.anchorMax = new Vector2(0.48f, 1f);
            clock.offsetMin = new Vector2(8f, 4f);
            clock.offsetMax = new Vector2(-8f, -4f);
            clockText = clock.gameObject.AddComponent<TextMeshProUGUI>();
            clockText.font = FrontArt.Regular();
            clockText.fontSize = UiType.Hud;
            clockText.color = UiType.Cream;
            clockText.alignment = TextAlignmentOptions.Center;
            clockText.text = WorldClock.Format(1, hour);
            clockText.raycastTarget = false;
            FitLine(clockText, UiType.Hud);

            var cluster = FrontUi.Box(bar, "Resources", Vector2.zero);
            cluster.anchorMin = new Vector2(0.48f, 0f);
            cluster.anchorMax = Vector2.one;
            cluster.offsetMin = new Vector2(8f, 6f);
            cluster.offsetMax = new Vector2(-UiType.Gap, -6f);
            var row = cluster.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 8f;
            row.childAlignment = TextAnchor.MiddleRight;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;

            ApprovedArt art = ApprovedArt.Load();
            HudIcon(cluster, art != null ? art.iconScrubstone : null, 52f);
            coinText = HudText(cluster, 90f, TextAlignmentOptions.MidlineLeft);
            coinText.color = UiType.Cream;
            coinText.fontSize = UiType.Hud;

            var kitColumn = FrontUi.Box(cluster, "Kit", new Vector2(280f, 56f));
            var kitLayout = kitColumn.gameObject.AddComponent<VerticalLayoutGroup>();
            kitLayout.spacing = 0f;
            kitLayout.childAlignment = TextAnchor.MiddleRight;
            kitLayout.childControlWidth = true;
            kitLayout.childControlHeight = true;
            kitLayout.childForceExpandWidth = false;
            kitLayout.childForceExpandHeight = false;
            var kitElement = kitColumn.gameObject.AddComponent<LayoutElement>();
            kitElement.preferredWidth = 280f;
            waterText = KitReadout(kitColumn, "Water", Resources.Load<Sprite>("Goods/Water"));
            rationText = KitReadout(kitColumn, "Rations", Resources.Load<Sprite>("Goods/Rations"));

            HudIcon(cluster, art != null ? art.iconCapacity : null, 52f);
            cargoText = HudText(cluster, 70f, TextAlignmentOptions.MidlineLeft);
            cargoText.color = UiType.Cream;
            cargoText.fontSize = UiType.Hud;
            WidePlate(cluster, "Logbook", 156f, 40f);

            var optionsGap = FrontUi.Box(cluster, "OptionsGap", new Vector2(32f, 40f));
            var gapFit = optionsGap.gameObject.AddComponent<LayoutElement>();
            gapFit.preferredWidth = 32f;
            gapFit.minWidth = 32f;
            gapFit.preferredHeight = 40f;
            gapFit.flexibleWidth = 0f;
            var optionsRule = FrontUi.Box(cluster, "OptionsRule", new Vector2(2f, 40f));
            var optionsRuleImage = optionsRule.gameObject.AddComponent<Image>();
            optionsRuleImage.color = FrontUi.SteelLine;
            optionsRuleImage.raycastTarget = false;
            var ruleFit = optionsRule.gameObject.AddComponent<LayoutElement>();
            ruleFit.preferredWidth = 2f;
            ruleFit.minWidth = 2f;
            ruleFit.preferredHeight = 40f;
            ruleFit.flexibleWidth = 0f;
            var optionsGroup = FrontUi.Box(cluster, "OptionsGroup", new Vector2(64f, 64f));
            var optionsLayout = optionsGroup.gameObject.AddComponent<HorizontalLayoutGroup>();
            optionsLayout.padding = new RectOffset(12, 0, 0, 0);
            optionsLayout.childAlignment = TextAnchor.MiddleRight;
            optionsLayout.childControlWidth = true;
            optionsLayout.childControlHeight = true;
            optionsLayout.childForceExpandWidth = false;
            optionsLayout.childForceExpandHeight = false;
            WidePlate(optionsGroup, "Options", 147f, 40f);
        }

        static TextMeshProUGUI KitReadout(RectTransform column, string name, Sprite icon)
        {
            var row = FrontUi.Box(column, name, new Vector2(280f, 28f));
            var fit = row.gameObject.AddComponent<LayoutElement>();
            fit.preferredHeight = 28f;
            fit.preferredWidth = 280f;
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 6f;
            layout.childAlignment = TextAnchor.MiddleRight;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            HudIcon(row, icon, 28f);
            TextMeshProUGUI text = Plain(row, "Text", "", UiType.Small, UiType.Cream, TextAlignmentOptions.MidlineRight);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            var textFit = text.gameObject.AddComponent<LayoutElement>();
            textFit.flexibleWidth = 1f;
            textFit.preferredHeight = 28f;
            return text;
        }

        static void FitLine(TextMeshProUGUI text, float maxSize)
        {
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.enableAutoSizing = true;
            text.fontSizeMin = UiType.Small;
            text.fontSizeMax = maxSize;
        }

        static void HudIcon(RectTransform parent, Sprite sprite, float size)
        {
            var rect = FrontUi.Box(parent, "Icon", new Vector2(size, size));
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite != null ? sprite : TrackSprite();
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.color = sprite != null ? Color.white : Color.clear;
            var element = rect.gameObject.AddComponent<LayoutElement>();
            element.preferredWidth = size;
            element.preferredHeight = size;
        }

        static TextMeshProUGUI HudText(RectTransform parent, float width, TextAlignmentOptions alignment)
        {
            TextMeshProUGUI text = Plain(parent, "Text", "", UiType.Hud, UiType.Cream, alignment);
            var element = text.gameObject.AddComponent<LayoutElement>();
            element.preferredWidth = width;
            element.preferredHeight = 40f;
            return text;
        }

        static Button WidePlate(RectTransform parent, string caption, float width, float height)
        {
            var go = new GameObject(caption, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            var button = go.AddComponent<Button>();
            float size = UiType.Body;
            var element = go.AddComponent<LayoutElement>();
            element.preferredHeight = height;
            element.minWidth = width;
            element.preferredWidth = width;
            var row = go.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 0f;
            row.padding = new RectOffset(12, 12, 0, 0);
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;
            TextMeshProUGUI text = Plain(go.GetComponent<RectTransform>(), "Text", caption, size, ButtonSkin.LabelNormal, TextAlignmentOptions.Center);
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            Shade(text);
            var textFit = text.gameObject.AddComponent<LayoutElement>();
            textFit.flexibleWidth = 1f;
            textFit.preferredHeight = Mathf.Max(22f, height - 4f);
            button.interactable = false;
            ButtonSkin.ApplyWide(button);
            ButtonSkin.Fit(button);
            image.raycastPadding = new Vector4(0f, -8f, 0f, -8f);
            return button;
        }

        static void Shade(TextMeshProUGUI text)
        {
            if (text == null)
                return;
            var shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = UiType.Shade;
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
        }

        void BuildPanel()
        {
            panel = FrontUi.Box(canvas, "TravelPanel", new Vector2(1920f, PanelHeight));
            panel.anchorMin = new Vector2(0f, 0f);
            panel.anchorMax = new Vector2(1f, 0f);
            panel.pivot = new Vector2(0.5f, 0f);
            panel.anchoredPosition = Vector2.zero;
            panel.sizeDelta = new Vector2(0f, PanelHeight);
            FrontUi.FrameSheet(panel);

            var route = FrontUi.Box(panel, "Route", new Vector2(0f, 52f));
            route.anchorMin = new Vector2(0f, 1f);
            route.anchorMax = new Vector2(1f, 1f);
            route.pivot = new Vector2(0.5f, 1f);
            route.anchoredPosition = new Vector2(0f, -8f);
            route.sizeDelta = new Vector2(-36f, 52f);
            BuildRoute(route);

            var rule = FrontUi.Box(panel, "Divider", new Vector2(0f, 6f));
            rule.anchorMin = new Vector2(0f, 1f);
            rule.anchorMax = new Vector2(1f, 1f);
            rule.pivot = new Vector2(0.5f, 1f);
            rule.anchoredPosition = new Vector2(0f, -62f);
            rule.sizeDelta = new Vector2(-48f, 6f);
            var ruleImage = rule.gameObject.AddComponent<Image>();
            Sprite divider = Resources.Load<Sprite>("Ui/Locked/ui_shimmer_divider");
            ruleImage.sprite = divider;
            ruleImage.type = divider != null ? Image.Type.Sliced : Image.Type.Simple;
            ruleImage.color = divider != null ? Color.white : FrontUi.SteelLine;
            ruleImage.raycastTarget = false;
            ruleImage.pixelsPerUnitMultiplier = 1f;

            var row = FrontUi.Box(panel, "Row", Vector2.zero);
            row.anchorMin = Vector2.zero;
            row.anchorMax = Vector2.one;
            row.offsetMin = new Vector2(16f, 6f);
            row.offsetMax = new Vector2(-16f, -72f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 10f;
            layout.padding = new RectOffset(4, 4, 0, 0);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;
            BuildSupplies(Column(row, "Supplies", 340f));
            VRule(row);
            BuildRoadLog(Column(row, "RoadLog", 380f));
            VRule(row);
            RectTransform controls = Column(row, "Controls", 860f);
            controls.GetComponent<LayoutElement>().flexibleWidth = 1f;
            BuildControls(controls);

            Transform edge = panel.Find("Edge");
            if (edge != null)
                edge.SetAsLastSibling();
        }

        static RectTransform Column(RectTransform parent, string name, float width)
        {
            var column = FrontUi.Box(parent, name, new Vector2(width, 0f));
            var fit = column.gameObject.AddComponent<LayoutElement>();
            fit.preferredWidth = width;
            fit.flexibleHeight = 1f;
            return column;
        }

        static void VRule(RectTransform parent)
        {
            var rule = FrontUi.Box(parent, "Rule", new Vector2(8f, 0f));
            var fit = rule.gameObject.AddComponent<LayoutElement>();
            fit.preferredWidth = 8f;
            fit.flexibleWidth = 0f;
            var image = rule.gameObject.AddComponent<Image>();
            Sprite sprite = Resources.Load<Sprite>("Ui/Locked/ui_shimmer_divider_v");
            image.sprite = sprite;
            image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            image.color = sprite != null ? Color.white : FrontUi.SteelLine;
            image.raycastTarget = false;
            image.pixelsPerUnitMultiplier = 1f;
        }

        static RectTransform Dock(RectTransform parent, string name, float y, float height)
        {
            var rect = FrontUi.Box(parent, name, new Vector2(0f, height));
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -y);
            rect.sizeDelta = new Vector2(0f, height);
            return rect;
        }

        void BuildSupplies(RectTransform zone)
        {
            RectTransform body = zone;
            var layout = body.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(4, 4, 4, 0);
            layout.spacing = 6f;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            SupplyBar(body, "Food", "Food", "Rations", "travel_fill_food", true);
            SupplyBar(body, "Water", "Water", "Water", "travel_fill_water", false);
            CargoRow(body);
            cargoLine = Plain(body, "CargoLine", "", UiType.Small, UiType.Cream, TextAlignmentOptions.MidlineLeft);
            cargoLine.textWrappingMode = TextWrappingModes.NoWrap;
            cargoLine.overflowMode = TextOverflowModes.Ellipsis;
            var lineFit = cargoLine.gameObject.AddComponent<LayoutElement>();
            lineFit.preferredHeight = 28f;
            lineFit.flexibleWidth = 1f;
        }

        void SupplyBar(RectTransform parent, string rowName, string caption, string good, string fillName, bool food)
        {
            RectTransform row = BarRow(parent, rowName, 36f);
            GoodsIcon(row, good);
            TextMeshProUGUI title = Plain(row, "Caption", caption, UiType.Small, UiType.Cream, TextAlignmentOptions.MidlineLeft);
            var titleFit = title.gameObject.AddComponent<LayoutElement>();
            titleFit.preferredWidth = 78f;
            titleFit.preferredHeight = 32f;
            var track = FrontUi.Box(row, "Track", new Vector2(40f, 18f));
            var trackFit = track.gameObject.AddComponent<LayoutElement>();
            trackFit.flexibleWidth = 1f;
            trackFit.preferredHeight = 18f;
            trackFit.minHeight = 18f;
            PaintTrack(track.gameObject.AddComponent<Image>());
            Image fill = SlicedFill(track, fillName, Color.white);
            if (food)
                foodFill = fill;
            else
                waterFill = fill;
            TextMeshProUGUI value = Plain(row, "Value", "", UiType.Small, UiType.Cream, TextAlignmentOptions.MidlineRight);
            var valueFit = value.gameObject.AddComponent<LayoutElement>();
            valueFit.preferredWidth = 188f;
            valueFit.preferredHeight = 32f;
            if (food)
                foodValue = value;
            else
                waterValue = value;
        }

        void CargoRow(RectTransform parent)
        {
            RectTransform row = BarRow(parent, "Cargo", 36f);
            ApprovedArt art = ApprovedArt.Load();
            HudIcon(row, art != null ? art.iconCapacity : null, 32f);
            TextMeshProUGUI title = Plain(row, "Caption", "Cargo", UiType.Small, UiType.Cream, TextAlignmentOptions.MidlineLeft);
            var titleFit = title.gameObject.AddComponent<LayoutElement>();
            titleFit.preferredWidth = 78f;
            titleFit.preferredHeight = 32f;
            var spacer = FrontUi.Box(row, "Gap", new Vector2(8f, 8f));
            var gap = spacer.gameObject.AddComponent<LayoutElement>();
            gap.flexibleWidth = 1f;
            gap.preferredHeight = 8f;
            cargoCount = Plain(row, "Count", "", UiType.Small, UiType.Cream, TextAlignmentOptions.MidlineRight);
            var countFit = cargoCount.gameObject.AddComponent<LayoutElement>();
            countFit.preferredWidth = 88f;
            countFit.preferredHeight = 32f;
        }

        static RectTransform BarRow(RectTransform parent, string name, float height)
        {
            var row = FrontUi.Box(parent, name, new Vector2(0f, height));
            var fit = row.gameObject.AddComponent<LayoutElement>();
            fit.preferredHeight = height;
            fit.flexibleWidth = 1f;
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            return row;
        }

        static void GoodsIcon(RectTransform parent, string good)
        {
            HudIcon(parent, GoodSprite(good), 32f);
        }

        static void PaintTrack(Image image)
        {
            Sprite sprite = TravelSprite("travel_bar_track");
            image.sprite = sprite != null ? sprite : TrackSprite();
            image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            image.color = Color.white;
            image.raycastTarget = false;
            if (sprite != null)
                image.pixelsPerUnitMultiplier = 2f;
        }

        static Image SlicedFill(RectTransform track, string spriteName, Color tint)
        {
            var rect = FrontUi.Box(track, "Fill", Vector2.zero);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(1f, 1f);
            rect.offsetMax = new Vector2(-1f, -1f);
            var ignore = rect.gameObject.AddComponent<LayoutElement>();
            ignore.ignoreLayout = true;
            var image = rect.gameObject.AddComponent<Image>();
            Sprite sprite = TravelSprite(spriteName);
            image.sprite = sprite != null ? sprite : TrackSprite();
            image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            image.color = tint;
            image.raycastTarget = false;
            if (sprite != null)
                image.pixelsPerUnitMultiplier = 2f;
            return image;
        }

        void BuildRoute(RectTransform zone)
        {
            RectTransform next = Dock(zone, "Next", 0f, 24f);
            originLabel = Plain(next, "Origin", "", UiType.Small, FrontUi.Gold, TextAlignmentOptions.MidlineLeft);
            originLabel.rectTransform.anchorMin = Vector2.zero;
            originLabel.rectTransform.anchorMax = new Vector2(0.34f, 1f);
            originLabel.rectTransform.offsetMin = new Vector2(4f, 0f);
            originLabel.rectTransform.offsetMax = Vector2.zero;
            nextPlace = Plain(next, "Next", "", UiType.Small, FrontUi.Hours, TextAlignmentOptions.MidlineRight);
            nextPlace.rectTransform.anchorMin = new Vector2(0.34f, 0f);
            nextPlace.rectTransform.anchorMax = Vector2.one;
            nextPlace.rectTransform.offsetMin = Vector2.zero;
            nextPlace.rectTransform.offsetMax = new Vector2(-4f, 0f);

            RectTransform strip = Dock(zone, "Strip", 26f, 22f);
            routeTrack = FrontUi.Box(strip, "Track", new Vector2(0f, 18f));
            routeTrack.anchorMin = new Vector2(0f, 0.5f);
            routeTrack.anchorMax = new Vector2(1f, 0.5f);
            routeTrack.pivot = new Vector2(0.5f, 0.5f);
            routeTrack.anchoredPosition = Vector2.zero;
            routeTrack.sizeDelta = new Vector2(0f, 18f);
            PaintTrack(routeTrack.gameObject.AddComponent<Image>());
            routeFill = SlicedFill(routeTrack, "travel_fill_food", FrontUi.Hours);
            routeFill.sprite = TrackSprite();
            routeFill.type = Image.Type.Simple;
            routeFill.color = FrontUi.Hours;

            routeMarker = FrontUi.Box(strip, "Marker", new Vector2(16f, 16f));
            routeMarker.anchorMin = new Vector2(0f, 0.5f);
            routeMarker.anchorMax = new Vector2(0f, 0.5f);
            routeMarker.pivot = new Vector2(0.5f, 0.5f);
            routeMarker.anchoredPosition = Vector2.zero;
            routeMarker.sizeDelta = new Vector2(16f, 16f);
            var markerImage = routeMarker.gameObject.AddComponent<Image>();
            markerImage.sprite = DiscSprite();
            markerImage.preserveAspect = true;
            markerImage.raycastTarget = false;
            markerImage.color = FrontUi.Gold;
            routeMarker.SetAsLastSibling();
        }

        void BuildControls(RectTransform zone)
        {
            var layout = zone.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            paceButtons[3] = CompactPlate(zone, "Careful", 164f, 60f, () => SetPace(3));
            paceButtons[1] = CompactPlate(zone, "Steady", 164f, 60f, () => SetPace(1));
            paceButtons[2] = CompactPlate(zone, "Rush", 164f, 60f, () => SetPace(2));
            paceButtons[0] = CompactPlate(zone, "Camp", 164f, 60f, () => SetPace(0));
            fastButton = FastPlate(zone);
        }

        Button FastPlate(RectTransform parent)
        {
            Button button = CompactPlate(parent, "", 176f, 60f, ToggleFast);
            TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null)
                label.gameObject.SetActive(false);
            var iconRt = FrontUi.Box(button.GetComponent<RectTransform>(), "Icon", new Vector2(28f, 28f));
            iconRt.anchorMin = new Vector2(0.5f, 0.5f);
            iconRt.anchorMax = new Vector2(0.5f, 0.5f);
            iconRt.pivot = new Vector2(0.5f, 0.5f);
            iconRt.anchoredPosition = Vector2.zero;
            iconRt.sizeDelta = new Vector2(28f, 28f);
            iconRt.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var icon = iconRt.gameObject.AddComponent<Image>();
            icon.sprite = Resources.Load<Sprite>("Ui/Locked/icon_fastforward_normal");
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.color = FrontUi.Hours;
            fastMark = button.gameObject.AddComponent<FastMark>();
            fastMark.Bind(icon);
            return button;
        }

        static Button CompactPlate(RectTransform parent, string caption, float width, float height, UnityEngine.Events.UnityAction action)
        {
            var go = new GameObject(caption, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.AddComponent<Image>();
            var button = go.AddComponent<Button>();
            var element = go.AddComponent<LayoutElement>();
            element.preferredWidth = width;
            element.preferredHeight = height;
            element.minWidth = width;
            TextMeshProUGUI text = Plain(go.GetComponent<RectTransform>(), "Text", caption, UiType.Small, ButtonSkin.LabelNormal, TextAlignmentOptions.Center);
            Stretch(text.rectTransform, 6f, 2f, -6f, -2f);
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            Shade(text);
            if (action != null)
                button.onClick.AddListener(action);
            ButtonSkin.ApplyCompact(button);
            ButtonSkin.Fit(button);
            return button;
        }

        void BuildRoadLog(RectTransform zone)
        {
            RectTransform body = zone;
            body.gameObject.AddComponent<RectMask2D>();
            roadLogText = Plain(body, "Lines", "", UiType.LogRow, UiType.Cream, TextAlignmentOptions.BottomLeft);
            Stretch(roadLogText.rectTransform, 4f, 4f, -4f, -4f);
            roadLogText.textWrappingMode = TextWrappingModes.Normal;
            roadLogText.overflowMode = TextOverflowModes.Overflow;
            PaintRoadLog();
        }

        void RefreshRoute()
        {
            if (chart == null || nextPlace == null)
                return;
            string pending = chart.PendingTerrain ?? "";
            if (chart.RouteIndex != routeStamp || chart.Forward != forwardStamp || pending != overrideStamp)
            {
                routeStamp = chart.RouteIndex;
                forwardStamp = chart.Forward;
                overrideStamp = pending;
                RebuildRouteLegs();
            }

            float progress = Mathf.Clamp01(chart.Progress(distance));
            DriveFill(routeFill, progress);
            if (routeMarker != null)
            {
                routeMarker.anchorMin = new Vector2(progress, 0.5f);
                routeMarker.anchorMax = new Vector2(progress, 0.5f);
                routeMarker.anchoredPosition = Vector2.zero;
            }

            float left = (1f - progress) * chart.Route.hoursClearSteady;
            nextPlace.text = "Next " + DestName() + "  ·  " + Amount(left) + " h left";
            nextPlace.color = FrontUi.Hours;

            if (originLabel != null)
                originLabel.text = OriginName();
            if (destLabel != null)
                destLabel.text = DestName();
            string shown = ShownTerrain();
            for (int i = 0; i < legLabels.Count && i < legs.Count; i++)
            {
                if (legLabels[i] == null)
                    continue;
                legLabels[i].color = legs[i].terrain == shown ? FrontUi.Gold : UiType.Cream;
            }
        }

        void RebuildRouteLegs()
        {
            for (int i = 0; i < legLabels.Count; i++)
            {
                if (legLabels[i] != null)
                    Destroy(legLabels[i].gameObject);
            }

            legLabels.Clear();
            for (int i = 0; i < routeTicks.Count; i++)
            {
                if (routeTicks[i] != null)
                    Destroy(routeTicks[i].gameObject);
            }

            routeTicks.Clear();
            if (chart == null)
                return;
            chart.Legs(legs);
            if (routeNames != null)
            {
                for (int i = 0; i < legs.Count; i++)
                {
                    TravelDemoChart.Leg leg = legs[i];
                    TextMeshProUGUI label = Plain(routeNames, "Leg", leg.terrain, UiType.Small, UiType.Cream, TextAlignmentOptions.Center);
                    RectTransform rect = label.rectTransform;
                    rect.anchorMin = new Vector2(leg.start, 0f);
                    rect.anchorMax = new Vector2(Mathf.Max(leg.start, leg.end), 1f);
                    rect.offsetMin = Vector2.zero;
                    rect.offsetMax = Vector2.zero;
                    label.textWrappingMode = TextWrappingModes.NoWrap;
                    label.overflowMode = TextOverflowModes.Ellipsis;
                    legLabels.Add(label);
                }
            }

            bool ticks = routeTrack != null && string.IsNullOrEmpty(chart.TerrainOverride) && legs.Count > 1;
            if (!ticks)
                return;
            for (int i = 0; i < legs.Count - 1; i++)
            {
                float x = legs[i].end;
                if (x <= 0.001f || x >= 0.999f)
                    continue;
                var tick = FrontUi.Box(routeTrack, "Tick", new Vector2(2f, 18f));
                tick.anchorMin = new Vector2(x, 0f);
                tick.anchorMax = new Vector2(x, 1f);
                tick.pivot = new Vector2(0.5f, 0.5f);
                tick.anchoredPosition = Vector2.zero;
                tick.sizeDelta = new Vector2(2f, 0f);
                var image = tick.gameObject.AddComponent<Image>();
                image.color = FrontUi.SteelLine;
                image.raycastTarget = false;
                var ignore = tick.gameObject.AddComponent<LayoutElement>();
                ignore.ignoreLayout = true;
                routeTicks.Add(image);
            }
        }

        static void DriveFill(Image fill, float amount)
        {
            if (fill == null)
                return;
            amount = Mathf.Clamp01(amount);
            if (amount <= 0.001f)
            {
                fill.gameObject.SetActive(false);
                return;
            }

            if (!fill.gameObject.activeSelf)
                fill.gameObject.SetActive(true);
            RectTransform rect = fill.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(amount, 1f);
            rect.offsetMin = new Vector2(1f, 1f);
            rect.offsetMax = new Vector2(-1f, -1f);
        }

        string KitLine(float amount, string unit, float fraction)
        {
            return Amount(amount) + " " + unit + " \u00b7 " + Amount(fraction * fullBarDays) + " d";
        }

        static string Amount(float value)
        {
            return value.ToString("0.#", CultureInfo.InvariantCulture);
        }

        internal void LogRoad(string line)
        {
            if (string.IsNullOrEmpty(line))
                return;
            if (roadCount <= 0)
            {
                roadLines[1] = line;
                roadCount = 1;
            }
            else
            {
                roadLines[0] = roadLines[1];
                roadLines[1] = line;
                roadCount = 2;
            }

            PaintRoadLog();
        }

        void PaintRoadLog()
        {
            if (roadLogText == null)
                return;
            if (roadCount <= 1)
                roadLogText.text = roadLines[1] ?? "";
            else
                roadLogText.text = roadLines[0] + "\n" + roadLines[1];
        }

        void LogBiome(string terrain)
        {
            string line = BiomeLine(terrain);
            if (roadCount > 0 && roadLines[1] == line)
                return;
            LogRoad(line);
        }

        static string BiomeLine(string terrain)
        {
            if (terrain == "Salt Flats")
                return "Heat shimmer over the flats.";
            if (terrain == "Badlands")
                return "Broken ledges crowd the road.";
            if (terrain == "Dry Scrub")
                return "Dry brush rattles in the wind.";
            if (terrain == "Highlands")
                return "The road climbs into cooler air.";
            if (terrain == "Coast")
                return "Salt spray on the wind.";
            return "Wind combs the dunes into new ridges.";
        }

        static Sprite TravelSprite(string name)
        {
            return Resources.Load<Sprite>("Ui/TravelPanel/" + name);
        }

        static Sprite GoodSprite(string name)
        {
            return Resources.Load<Sprite>("Goods/" + name);
        }

        enum FadePhase
        {
            None,
            Out,
            Hold,
            In,
            Cool,
        }

        bool FadeHoldsRoad()
        {
            return fadePhase == FadePhase.Out || fadePhase == FadePhase.Hold || fadePhase == FadePhase.In;
        }

        bool PickerLocked()
        {
            return fadePhase != FadePhase.None;
        }

        void WatchChart()
        {
            if (chart == null || view == null || string.IsNullOrEmpty(view.ShownTerrain))
                return;
            if (!string.IsNullOrEmpty(chart.TerrainOverride))
                return;
            string segment = chart.SegmentTerrain(distance);
            if (segment != view.ShownTerrain)
                BeginFade(segment, true);
        }

        void PickZone(string terrain)
        {
            if (PickerLocked() || chart == null)
                return;
            bool toChart = string.IsNullOrEmpty(terrain);
            string target = toChart ? chart.SegmentTerrain(distance) : terrain;
            bool onChart = string.IsNullOrEmpty(chart.TerrainOverride);
            if (toChart && onChart)
                return;
            if (!toChart && chart.TerrainOverride == terrain && ShownTerrain() == terrain)
                return;
            BeginFade(target, toChart);
        }

        void BeginFade(string terrain, bool toChart)
        {
            if (string.IsNullOrEmpty(terrain))
                terrain = "Dune Sea";
            fadePhase = FadePhase.Out;
            fadeTime = 0f;
            fadeTarget = terrain;
            fadeToChart = toChart;
            fadeRebuilt = false;
            blackAlpha = 0f;
            textAlpha = 0f;
            if (fadeTitle != null)
                fadeTitle.text = "Changing Biomes";
            if (fadeName != null)
                fadeName.text = terrain;
            PaintFade();
        }

        void ClearFade()
        {
            fadePhase = FadePhase.None;
            fadeTime = 0f;
            fadeRebuilt = false;
            blackAlpha = 0f;
            textAlpha = 0f;
            PaintFade();
        }

        void AdvanceFade(float delta)
        {
            if (fadePhase == FadePhase.Cool)
            {
                fadeTime += delta;
                if (fadeTime >= pickerCooldownSeconds)
                    ClearFade();
                return;
            }

            if (fadePhase == FadePhase.Out)
            {
                fadeTime += delta;
                float dur = Mathf.Max(0.01f, fadeOutSeconds);
                blackAlpha = Mathf.Clamp01(fadeTime / dur);
                textAlpha = 0f;
                if (fadeTime >= dur)
                    EnterHold();
            }
            else if (fadePhase == FadePhase.Hold)
            {
                fadeTime += delta;
                blackAlpha = 1f;
                float hold = Mathf.Max(0.01f, cardHoldSeconds);
                float inDur = Mathf.Clamp(fadeOutSeconds, 0.05f, hold);
                textAlpha = Mathf.Clamp01(fadeTime / inDur);
                if (fadeTime >= hold)
                {
                    fadePhase = FadePhase.In;
                    fadeTime = 0f;
                }
            }
            else if (fadePhase == FadePhase.In)
            {
                fadeTime += delta;
                float dur = Mathf.Max(0.01f, fadeInSeconds);
                blackAlpha = 1f - Mathf.Clamp01(fadeTime / dur);
                textAlpha = blackAlpha;
                if (fadeTime >= dur)
                {
                    fadePhase = FadePhase.Cool;
                    fadeTime = 0f;
                    blackAlpha = 0f;
                    textAlpha = 0f;
                }
            }

            PaintFade();
        }

        void EnterHold()
        {
            fadePhase = FadePhase.Hold;
            fadeTime = 0f;
            blackAlpha = 1f;
            textAlpha = 0f;
            if (!fadeRebuilt && view != null && chart != null)
            {
                fadeRebuilt = true;
                if (fadeToChart)
                    chart.SetOverride(null);
                else
                    chart.SetOverride(fadeTarget);
                view.ResetTo(fadeTarget);
                LogBiome(fadeTarget);
            }

            PaintFade();
        }

        void PaintFade()
        {
            if (fadeImage != null)
            {
                fadeImage.color = new Color(0f, 0f, 0f, blackAlpha);
                fadeImage.raycastTarget = blackAlpha > 0.01f;
            }

            Color cream = UiType.Cream;
            cream.a = textAlpha;
            if (fadeTitle != null)
                fadeTitle.color = cream;
            if (fadeName != null)
                fadeName.color = cream;
        }

        float LockRemaining()
        {
            if (fadePhase == FadePhase.Out)
                return Mathf.Max(0f, fadeOutSeconds - fadeTime) + cardHoldSeconds + fadeInSeconds + pickerCooldownSeconds;
            if (fadePhase == FadePhase.Hold)
                return Mathf.Max(0f, cardHoldSeconds - fadeTime) + fadeInSeconds + pickerCooldownSeconds;
            if (fadePhase == FadePhase.In)
                return Mathf.Max(0f, fadeInSeconds - fadeTime) + pickerCooldownSeconds;
            if (fadePhase == FadePhase.Cool)
                return Mathf.Max(0f, pickerCooldownSeconds - fadeTime);
            return 0f;
        }

        void BuildZoneRow()
        {
            var row = FrontUi.Box(canvas, "ZoneRow", new Vector2(1920f, 52f));
            row.anchorMin = new Vector2(0f, 1f);
            row.anchorMax = new Vector2(1f, 1f);
            row.pivot = new Vector2(0.5f, 1f);
            row.anchoredPosition = new Vector2(0f, -174f);
            row.sizeDelta = new Vector2(0f, 52f);
            var backing = row.gameObject.AddComponent<Image>();
            backing.color = new Color(0.08f, 0.05f, 0.03f, 0.88f);
            backing.raycastTarget = false;
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 6, 6);
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;

            int count = 1 + TerrainNames.Length;
            zoneButtons = new Button[count];
            zoneLabels = new TextMeshProUGUI[count];
            zoneCaptions = new string[count];
            zoneCaptions[0] = "Chart";
            zoneLabels[0] = ZoneButton(row, "Chart", null, out zoneButtons[0]);
            for (int i = 0; i < TerrainNames.Length; i++)
            {
                string name = TerrainNames[i];
                zoneCaptions[i + 1] = name;
                zoneLabels[i + 1] = ZoneButton(row, name, name, out zoneButtons[i + 1]);
            }
        }

        TextMeshProUGUI ZoneButton(RectTransform parent, string caption, string terrain, out Button button)
        {
            float width = Mathf.Max(128f, 28f + caption.Length * 13f);
            var rect = FrontUi.Box(parent, "Zone" + caption.Replace(" ", ""), new Vector2(width, 40f));
            var fit = rect.gameObject.AddComponent<LayoutElement>();
            fit.preferredWidth = width;
            fit.preferredHeight = 40f;
            var image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(0.16f, 0.11f, 0.07f, 1f);
            var label = Plain(rect, "Text", caption, UiType.Small, UiType.Cream, TextAlignmentOptions.Center);
            Stretch(label.rectTransform);
            button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.None;
            string captured = terrain;
            button.onClick.AddListener(delegate { PickZone(captured); });
            return label;
        }

        void PaintZones()
        {
            if (zoneButtons == null)
                return;
            bool locked = PickerLocked();
            int seconds = 0;
            if (locked)
            {
                seconds = Mathf.CeilToInt(LockRemaining() - 0.001f);
                if (seconds < 1)
                    seconds = 1;
            }

            string count = seconds.ToString();
            for (int i = 0; i < zoneButtons.Length; i++)
            {
                string caption = zoneCaptions[i];
                bool chartButton = i == 0;
                bool on = chartButton ? OnChart() : IsCurrentBiome(caption);
                bool enabled = chartButton ? ChartSelectable() : BiomeSelectable(caption);
                if (zoneButtons[i] != null)
                {
                    zoneButtons[i].interactable = !locked && enabled && !on;
                    Image image = zoneButtons[i].targetGraphic as Image;
                    if (image != null)
                        image.color = !locked && (on || enabled)
                            ? new Color(0.16f, 0.11f, 0.07f, 1f)
                            : new Color(0.10f, 0.08f, 0.06f, 1f);
                }
                if (zoneLabels[i] == null)
                    continue;
                zoneLabels[i].text = locked ? count : caption;
                if (locked)
                    zoneLabels[i].color = FrontUi.Disabled;
                else if (on)
                    zoneLabels[i].color = FrontUi.Gold;
                else if (enabled)
                    zoneLabels[i].color = UiType.Cream;
                else
                    zoneLabels[i].color = FrontUi.Disabled;
            }

            if (nextButton != null)
            {
                nextButton.interactable = !locked && AnyCycleTarget();
                Image image = nextButton.targetGraphic as Image;
                if (image != null)
                    image.color = nextButton.interactable
                        ? new Color(0.16f, 0.11f, 0.07f, 1f)
                        : new Color(0.10f, 0.08f, 0.06f, 1f);
            }
            if (nextLabel != null)
            {
                nextLabel.text = locked ? count : "Next biome";
                nextLabel.color = nextButton != null && nextButton.interactable ? UiType.Cream : FrontUi.Disabled;
            }
        }

        bool OnChart()
        {
            return chart == null || string.IsNullOrEmpty(chart.TerrainOverride);
        }

        bool IsCurrentBiome(string name)
        {
            return chart != null && chart.TerrainOverride == name;
        }

        bool ChartSelectable()
        {
            return chart != null && !string.IsNullOrEmpty(chart.TerrainOverride);
        }

        bool BiomeSelectable(string name)
        {
            if (string.IsNullOrEmpty(name))
                return false;
            if (allowAnyJump)
                return true;
            return Adjacent(ShownTerrain(), name);
        }

        bool AnyCycleTarget()
        {
            string shown = ShownTerrain();
            for (int i = 0; i < TerrainNames.Length; i++)
            {
                if (TerrainNames[i] == shown)
                    continue;
                if (BiomeSelectable(TerrainNames[i]))
                    return true;
            }

            return false;
        }

        static bool Adjacent(string a, string b)
        {
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b) || a == b)
                return false;
            return Pair(a, b, "Dry Scrub", "Dune Sea")
                || Pair(a, b, "Badlands", "Highlands")
                || Pair(a, b, "Coast", "Dune Sea")
                || Pair(a, b, "Badlands", "Dune Sea")
                || Pair(a, b, "Dry Scrub", "Badlands")
                || Pair(a, b, "Badlands", "Coast")
                || Pair(a, b, "Dune Sea", "Salt Flats");
        }

        static bool Pair(string a, string b, string left, string right)
        {
            return (a == left && b == right) || (a == right && b == left);
        }

        void BuildFade()
        {
            fadeRoot = FrontUi.Box(canvas, "BiomeFade", new Vector2(1920f, 1080f));
            fadeRoot.anchorMin = Vector2.zero;
            fadeRoot.anchorMax = Vector2.one;
            fadeRoot.offsetMin = new Vector2(0f, PanelHeight);
            fadeRoot.offsetMax = new Vector2(0f, -TopInset);
            fadeImage = fadeRoot.gameObject.AddComponent<Image>();
            fadeImage.color = new Color(0f, 0f, 0f, 0f);
            fadeImage.raycastTarget = false;
            fadeTitle = Plain(fadeRoot, "ChangingBiomes", "Changing Biomes", UiType.Header, UiType.Cream, TextAlignmentOptions.Center);
            CentreLine(fadeTitle.rectTransform, 34f, 980f, 56f);
            fadeName = Plain(fadeRoot, "BiomeName", "", UiType.Hud, UiType.Cream, TextAlignmentOptions.Center);
            CentreLine(fadeName.rectTransform, -22f, 980f, 44f);
            PaintFade();
        }

        static void CentreLine(RectTransform rect, float y, float width, float height)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(0f, y);
        }

        void PlaceFade()
        {
            if (panel != null)
                panel.SetSiblingIndex(0);
            if (fadeRoot != null)
                fadeRoot.SetSiblingIndex(1);
            if (bench != null)
                bench.BringToFront();
        }

        internal string ShownTerrain()
        {
            if (view != null && !string.IsNullOrEmpty(view.ShownTerrain))
                return view.ShownTerrain;
            if (chart == null)
                return "Dune Sea";
            return chart.TerrainAt(distance);
        }

        internal string OriginName()
        {
            if (chart == null)
                return "";
            TravelSegmentsFile.Route route = chart.Route;
            if (chart.Forward)
                return string.IsNullOrEmpty(route.fromName) ? route.from : route.fromName;
            return string.IsNullOrEmpty(route.toName) ? route.to : route.toName;
        }

        internal string DestName()
        {
            if (chart == null)
                return "";
            TravelSegmentsFile.Route route = chart.Route;
            if (chart.Forward)
                return string.IsNullOrEmpty(route.toName) ? route.to : route.toName;
            return string.IsNullOrEmpty(route.fromName) ? route.from : route.fromName;
        }

        internal float Food
        {
            get { return food; }
            set { food = Mathf.Clamp01(value); }
        }

        internal float Water
        {
            get { return water; }
            set { water = Mathf.Clamp01(value); }
        }

        internal float FullBarDays
        {
            get { return fullBarDays; }
        }

        internal float FullWaterLitres
        {
            get { return fullWaterLitres; }
        }

        internal float FullRationKg
        {
            get { return fullRationKg; }
        }

        internal int CargoSpace
        {
            get { return cargoSpace; }
        }

        internal string Notice
        {
            get { return notice; }
            set { notice = value ?? ""; }
        }

        internal bool Auto
        {
            get { return events != null && events.Auto; }
        }

        internal int EventCount
        {
            get { return events == null ? 0 : events.Count; }
        }

        internal List<string> EventLabels()
        {
            return events == null ? new List<string>() : events.Labels();
        }

        internal void ShiftClock(float hours)
        {
            hour = Mathf.Repeat(hour + hours, 24f);
        }

        internal void DrainForHours(float hours)
        {
            if (hours <= 0f)
                return;
            float per = events != null && events.SecondsPerRoadHour > 0f ? events.SecondsPerRoadHour : 2.5f;
            float seconds = hours * per;
            food = Mathf.Max(0f, food - FoodRate() * seconds);
            water = Mathf.Max(0f, water - WaterRate() * seconds);
        }

        internal void NudgeFood(float direction)
        {
            food = Mathf.Clamp01(food + direction * barStep);
        }

        internal void NudgeWater(float direction)
        {
            water = Mathf.Clamp01(water + direction * barStep);
        }

        internal void RefillBars()
        {
            food = 1f;
            water = 1f;
        }

        internal void EmptyBars()
        {
            food = 0f;
            water = 0f;
        }

        internal void AddRandomCargo()
        {
            if (events != null)
                events.AddRandom();
        }

        internal void ClearCargo()
        {
            if (events != null)
                events.ClearCargo();
        }

        internal void RandomEvent()
        {
            if (FadeHoldsRoad() || events == null)
                return;
            events.ShowRandom(ShownTerrain());
        }

        internal void FireEvent(int index)
        {
            if (FadeHoldsRoad() || events == null)
                return;
            events.ShowAt(index);
        }

        internal void ToggleAnyJump()
        {
            allowAnyJump = !allowAnyJump;
            if (bench != null)
                bench.PaintAnyJump(allowAnyJump);
        }

        internal void ToggleAuto()
        {
            if (events == null)
                return;
            events.Auto = !events.Auto;
            if (bench != null)
                bench.PaintAuto(events.Auto);
        }

        internal void SetTimeIndex(int index)
        {
            float[] scales = { 1f, 2f, 4f, 8f, 0f };
            if (index < 0 || index >= scales.Length)
                index = 0;
            timeIndex = index;
            Time.timeScale = scales[index];
            if (bench != null)
                bench.PaintTime(index);
            PaintSpeed();
        }

        internal void ResetDemo()
        {
            food = 1f;
            water = 1f;
            distance = 0f;
            notice = "";
            SetPace(1);
            SetTimeIndex(0);
            if (events != null)
                events.ResetState();
        }

        [System.Serializable]
        class TuningFile
        {
            public float campScroll;
            public float steadyScroll;
            public float pushScroll;
            public float carefulScroll;
            public float campFoodPerSecond;
            public float campWaterPerSecond;
            public float steadyFoodPerSecond;
            public float steadyWaterPerSecond;
            public float pushFoodPerSecond;
            public float pushWaterPerSecond;
            public float carefulFoodPerSecond;
            public float carefulWaterPerSecond;
            public float barStep;
            public float fullBarDays;
            public float fullWaterLitres;
            public float fullRationKg;
            public int cargoSpace;
            public float fadeOutSeconds;
            public float cardHoldSeconds;
            public float fadeInSeconds;
            public float pickerCooldownSeconds;
            public bool autoEvents;
        }

        sealed class FastMark : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
        {
            Image icon;
            bool over;
            bool hot;

            public void Bind(Image face)
            {
                icon = face;
                Paint();
            }

            public void SetHot(bool value)
            {
                hot = value;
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
                Paint();
            }

            void Paint()
            {
                if (icon == null)
                    return;
                icon.color = over || hot ? FrontUi.Gold : FrontUi.Hours;
            }
        }
    }
}
