using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Caravans.FrontDoor;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Caravans.Play
{
    // Live travel loads this scene under the play bars. Opened alone, it returns to the title.
    public sealed class TravelRoad : MonoBehaviour
    {
        [SerializeField] float fullBarDays = 4f;
        [SerializeField] float fullWaterLitres = 60f;
        [SerializeField] float fullRationKg = 20f;
        [SerializeField] int cargoSpace = 12;
        [SerializeField] float fadeOutSeconds = 0.5f;
        [SerializeField] float cardHoldSeconds = 1f;
        [SerializeField] float fadeInSeconds = 0.5f;
        [SerializeField] float pickerCooldownSeconds = 3f;

        // The near foreground runs to the bottom and side edges behind this panel.
        // The road bar is 40 percent taller than the town bar. The picture runs
        // edge to edge behind that bar and this panel. The horizon, the road,
        // and this panel stay put.
        public const float TownBar = 76f;
        public const float TravelBar = TownBar * 1.4f;
        const float CameraBand = 152f;
        const float RouteBand = 52f;
        const float DividerBand = 6f;
        const float RowBand = 128f;
        const int CargoGridCols = 9;
        const int CargoGridRows = 2;
        const int CargoGridCells = CargoGridCols * CargoGridRows;
        const float CargoGridGap = 4f;
        const float CargoBarHeight = 10f;
        const float CargoRiskOutline = 3f;
        const float CargoFlashSeconds = 1.5f;
        const float CargoFadeSeconds = 0.3f;
        static readonly Color RiskOrange = new Color(232f / 255f, 116f / 255f, 59f / 255f, 1f);
        static readonly Color ConditionAmber = new Color(217f / 255f, 164f / 255f, 65f / 255f, 1f);
        static readonly Color ConditionRed = new Color(184f / 255f, 69f / 255f, 46f / 255f, 1f);
        static readonly Color SocketDim = new Color(0.55f, 0.48f, 0.38f, 0.35f);
        const float TopInset = TravelBar;
        public static float PanelHeight
        {
            get
            {
                FrontUi.HideBarContent(TravelBar, out _, out _, out float top, out float bottom);
                return top + RouteBand + 2f + DividerBand + 4f + RowBand + bottom;
            }
        }

        // Trailer remake, editor-only. A full-frame picture hides this panel. No shot sets it.
        public static bool BarePicture;
        // Live road: the travel picture fills the frame behind the top bar and the panel.
        public static bool FullFrame;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetBarePicture()
        {
            BarePicture = false;
            FullFrame = false;
        }

        Color savedClear;
        bool haveSavedClear;

        TravelDemoChart chart;
        TravelDemoView view;
        Camera cam;
        RectTransform canvas;
        RectTransform panel;
        RectTransform speedRoot;
        bool coveredByBook;
        Image foodFill;
        Image waterFill;
        TextMeshProUGUI foodValue;
        TextMeshProUGUI waterValue;
        RectTransform cargoHost;
        GridLayoutGroup cargoGrid;
        string cargoStamp = "";
        readonly List<CargoOutline> cargoOutlines = new List<CargoOutline>();
        readonly bool[] cargoWasAtRisk = new bool[WorldIds.GoodCount];
        readonly float[] cargoFlashAt = new float[WorldIds.GoodCount];
        readonly float[] cargoFadeAt = new float[WorldIds.GoodCount];
        string cargoWeather = "";
        string cargoBiome = "";
        bool cargoRiskReady;
        TextMeshProUGUI nextPlace;
        TextMeshProUGUI weatherLabel;
        HoverTooltip weatherTip;
        TextMeshProUGUI originLabel;
        TextMeshProUGUI destLabel;
        TextMeshProUGUI roadLogOlder;
        TextMeshProUGUI roadLogNewer;
        Image routeFill;
        RectTransform routeTrack;
        RectTransform routeMarker;
        RectTransform routeFlag;
        RectTransform routeNames;
        readonly List<TravelDemoChart.Leg> legs = new List<TravelDemoChart.Leg>();
        readonly List<TextMeshProUGUI> legLabels = new List<TextMeshProUGUI>();
        readonly List<Image> routeTicks = new List<Image>();
        int routeStamp = -2;
        bool forwardStamp = true;
        string overrideStamp = "";
        Button fastButton;
        TextMeshProUGUI speedLabel;
        int timeIndex;
        bool encounterWasOpen;
        readonly string[] roadLines = new string[2];
        int roadCount;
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
        int pace = 1;
        float food = 1f;
        float water = 1f;
        float distance;
        string shownMessage = "";
        string notice = "";
        RectTransform passSlip;
        TextMeshProUGUI passSlipLabel;
        float passLeft;
        bool passHold;
        int passIndex;
        bool passFromAhead;
        bool live;
        bool liveChrome;
        bool platesSynced;
        static bool pendingLive;
        CaravanSession boundSession;
        int liveUsed;

        struct CargoIcon
        {
            public GoodId Good;
            public int Count;
            public float Integrity;
            public bool AtRisk;
        }

        struct CargoOutline
        {
            public GoodId Good;
            public Image[] Bars;
        }

        public bool OpeningShown
        {
            get { return live && view != null && !string.IsNullOrEmpty(view.ShownTerrain); }
        }

        public void ShowCaptureStorm(float weight)
        {
            if (view != null)
                view.ShowCaptureStorm(weight);
        }

        public void ShowRoadWeather(WeatherLook.Weights weights, float dt)
        {
            if (view != null)
                view.ShowRoadWeather(weights, dt);
        }

        // The road picture is up, and the biome fade is not covering it.
        public bool PictureShown
        {
            get
            {
                return OpeningShown
                    && fadePhase != FadePhase.Out
                    && fadePhase != FadePhase.Hold
                    && fadePhase != FadePhase.In
                    && blackAlpha < 0.02f;
            }
        }

        // Drop a leftover fade and plant the terrain the session is actually on.
        public void SnapPicture()
        {
            if (!live || boundSession == null || chart == null || view == null)
                return;
            distance = Mathf.Min(boundSession.LegProgress, 0.999f) * chart.WorldLength;
            ClearFade();
            view.ResetTo(chart.SegmentTerrain(distance));
            view.SetMountTier(boundSession.MerchantMountTier);
            PassEscorts();
            FrameTravelCamera();
            view.Show(chart, distance, boundSession.Hour, 0f);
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
            {
                Debug.Log("Travel road opened alone. Returning to the title.");
                return;
            }
            Scene scene = gameObject.scene;
            if (!scene.IsValid() || !scene.isLoaded)
                return;
            HoldSceneCameras(scene);
        }

        public void SetMountTier(int tier)
        {
            if (view != null)
                view.SetMountTier(tier);
        }

        void PassEscorts()
        {
            if (view == null || boundSession == null)
                return;
            string first = null;
            string second = null;
            if (boundSession.SmugglerHired)
                first = "Smuggler";
            if (boundSession.HagglerHired)
            {
                if (first == null)
                    first = "Haggler";
                else
                    second = "Haggler";
            }

            if (boundSession.SurvivalistHired)
            {
                if (first == null)
                    first = "Survivalist";
                else if (second == null)
                    second = "Survivalist";
            }

            view.SetEscorts(first, second);
        }

        public void BindSession(CaravanSession session, TravelDemoChart bound)
        {
            live = true;
            pendingLive = false;
            boundSession = session;
            if (boundSession != null)
                boundSession.ChooseRoadPace(RoadPace.Steady);
            SetTimeIndex(0);
            if (bound != null)
                chart = bound;
            EnterLive();
            GameMusic.Attach(this);
        }

        void Start()
        {
            if (live || pendingLive)
                return;
            Gate.ShowTitle();
        }

        void Update()
        {
            if (live)
                LiveUpdate();
        }

        // DisplayFrame resets the projection when it writes the camera rect.
        void LateUpdate()
        {
            if (live)
                FrameTravelCamera();
        }

        void FrameTravelCamera()
        {
            if (cam == null)
                return;
            float picture = 1080f - CameraBand - TownBar;
            if (picture < 1f)
                picture = 1f;
            float half = cam.orthographicSize > 0.01f ? cam.orthographicSize : 5.4f;
            float halfWidth = half * (1920f / picture);
            float crop = (TopInset - TownBar) / picture * (half * 2f);
            if (BarePicture)
            {
                // Trailer remake, editor-only. Same horizontal span, more sky and ground, the caravan stays in frame.
                if (!haveSavedClear)
                {
                    savedClear = cam.backgroundColor;
                    haveSavedClear = true;
                }

                cam.backgroundColor = new Color(0.72f, 0.66f, 0.55f, 1f);
                DisplayFrame.SetFrame(cam, new Rect(0f, 0f, 1f, 1f));
                cam.aspect = 1920f / 1080f;
                float fullHalf = half * (1080f / picture);
                float center = -crop * 0.5f;
                cam.projectionMatrix = Matrix4x4.Ortho(
                    -halfWidth, halfWidth, center - fullHalf, center + fullHalf, cam.nearClipPlane, cam.farClipPlane);
                ApplyBareChrome();
                return;
            }

            if (haveSavedClear)
            {
                cam.backgroundColor = savedClear;
                haveSavedClear = false;
            }

            // Keep the old picture mapping so the horizon, the caravan, and the panel stay put,
            // and reveal the sky above the bar and the ground under the panel.
            float viewBottom = CameraBand / 1080f;
            float viewHeight = (1080f - CameraBand - TopInset) / 1080f;
            if (viewHeight < 0.01f)
                viewHeight = 0.01f;
            float projBottom = -half;
            float projTop = half - crop;
            float projHeight = projTop - projBottom;
            float fullBottom = projBottom - viewBottom / viewHeight * projHeight;
            float fullTop = fullBottom + projHeight / viewHeight;
            FullFrame = true;
            DisplayFrame.SetFrame(cam, DisplayFrame.Full);
            cam.aspect = 1920f / picture;
            cam.projectionMatrix = Matrix4x4.Ortho(
                -halfWidth, halfWidth, fullBottom, fullTop, cam.nearClipPlane, cam.farClipPlane);
            ApplyBareChrome();
        }

        public void SetCoveredByBook(bool covered)
        {
            coveredByBook = covered;
            ApplyBareChrome();
        }

        void ApplyBareChrome()
        {
            if (panel != null)
                panel.gameObject.SetActive(!BarePicture);
            if (speedRoot != null)
                speedRoot.gameObject.SetActive(!BarePicture && !coveredByBook);
        }

        void RefreshHud()
        {
            DriveFill(foodFill, food);
            DriveFill(waterFill, water);
            if (foodValue != null)
                foodValue.text = SupplyReadout(boundSession != null ? boundSession.RationKg : food * fullRationKg, "kg", food, false);
            if (waterValue != null)
                waterValue.text = SupplyReadout(boundSession != null ? boundSession.WaterLitres : water * fullWaterLitres, "L", water, true);
            string line = SupplyLine();
            if (line != shownMessage)
            {
                shownMessage = line;
                if (!string.IsNullOrEmpty(line))
                    LogRoad(line);
            }

            RefreshCargo();
            TickCargoOutlines();
            RefreshRoute();
            WeatherKind weather = CurrentWeather();
            if (weather != shownWeather)
                LogBiome(ShownTerrain());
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
                fullBarDays = tuning.fullBarDays;
                fullWaterLitres = tuning.fullWaterLitres;
                fullRationKg = tuning.fullRationKg;
                cargoSpace = tuning.cargoSpace;
                fadeOutSeconds = tuning.fadeOutSeconds;
                cardHoldSeconds = tuning.cardHoldSeconds;
                fadeInSeconds = tuning.fadeInSeconds;
                pickerCooldownSeconds = tuning.pickerCooldownSeconds;
            }
            catch (FileNotFoundException)
            {
            }
        }


        void OnDestroy()
        {
            Time.timeScale = 1f;
            FullFrame = false;
            GameMusic.Detach(this);
            TravelDemoSprites.Clear();
        }

        string SupplyLine()
        {
            if (food <= 0f && water <= 0f)
                return "You're out of food and water.";
            if (food <= 0f)
                return "You're out of food.";
            if (water <= 0f)
                return "You're out of water.";
            return notice ?? "";
        }

        void ToggleFast()
        {
            int next = timeIndex + 1;
            if (next > 2)
                next = 0;
            SetTimeIndex(next);
        }

        void PaintSpeed()
        {
            float[] scales = { 1f, 2f, 4f };
            int shown = timeIndex;
            if (shown < 0 || shown >= scales.Length)
                shown = 0;
            if (speedLabel != null)
                speedLabel.text = scales[shown].ToString("0", CultureInfo.InvariantCulture) + "×";
            if (fastButton != null)
                ButtonSkin.SetChosen(fastButton, shown != 0);
        }

        void ResetSpeedIfNeeded()
        {
            if (boundSession == null)
                return;
            bool cardOpen = boundSession.EncounterPending;
            if (cardOpen && !encounterWasOpen)
                SetTimeIndex(0);
            encounterWasOpen = cardOpen;
            if (!boundSession.Traveling)
                SetTimeIndex(0);
        }

        static void HoldSceneCameras(Scene scene)
        {
            Camera[] cameras = FindObjectsByType<Camera>(FindObjectsInactive.Include);
            for (int i = 0; i < cameras.Length; i++)
            {
                Camera camera = cameras[i];
                if (camera != null && camera.gameObject.scene == scene)
                    camera.enabled = false;
            }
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
            Camera[] cameras = FindObjectsByType<Camera>(FindObjectsInactive.Include);
            for (int i = 0; i < cameras.Length; i++)
            {
                Camera camera = cameras[i];
                if (camera == null)
                    continue;
                if (DisplayFrame.Owns(camera))
                    continue;
                if (camera.gameObject.scene == scene)
                {
                    if (cam == null)
                        cam = camera;
                }
                else
                    DisplayFrame.SetFrame(camera, DisplayFrame.Full);
            }

            if (cam == null)
            {
                var cameraObject = new GameObject("Travel Camera");
                cameraObject.transform.SetParent(transform, false);
                cam = cameraObject.AddComponent<Camera>();
            }

            cam.enabled = false;
            cam.depth = 20f;
            // The picture runs under the panel, out to the bottom and side edges.
            FrameTravelCamera();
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
            FrameTravelCamera();
            if (chart != null && boundSession != null)
            {
                distance = Mathf.Min(boundSession.LegProgress, 0.999f) * chart.WorldLength;
                view.SetMountTier(boundSession.MerchantMountTier);
                PassEscorts();
                view.Show(chart, distance, boundSession.Hour, 0f);
            }

            if (cam != null)
                cam.enabled = true;
            canvas = FrontUi.Canvas("TravelDemoCanvas", 10);
            canvas.SetParent(transform, false);
            LoadTuning();
            BuildPanel();
            SyncPlates();
            BuildFade();
            PlaceFade();
            if (chart != null)
                LogBiome(chart.TerrainAt(distance));
        }

        void LiveUpdate()
        {
            if (chart == null || view == null || boundSession == null)
                return;
            FrameTravelCamera();
            for (int n = 0; n < 4; n++)
            {
                string line = boundSession.TakeRoadLine();
                if (string.IsNullOrEmpty(line))
                    break;
                LogRoad(line);
            }

            PresentPass();
            TickPassSlip(CaptureDelta(Time.unscaledDeltaTime));
            ResetSpeedIfNeeded();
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
            SyncPlates();
            if (fadePhase != FadePhase.None)
                AdvanceFade(delta);
            if (!FadeHoldsRoad())
                WatchChart();
            view.SetMountTier(boundSession.MerchantMountTier);
            PassEscorts();
            view.Show(chart, distance, boundSession.Hour, scroll);
            PullKit();
            RefreshHud();
            RefreshRoadFlag();
            FitRoadLog();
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
        }

        void PresentPass()
        {
            if (passHold)
            {
                view.HoldPasser(passIndex, passFromAhead);
                return;
            }

            string line;
            int index;
            bool fromAhead;
            if (!boundSession.TakePass(out line, out index, out fromAhead))
                return;
            LogRoad(line);
            ShowPassSlip(line, false);
            view.StartPasser(index, fromAhead);
        }

        public void HoldRivalPass(string line, int index, bool fromAhead)
        {
            passHold = true;
            passIndex = index;
            passFromAhead = fromAhead;
            ShowPassSlip(line, true);
            if (view != null)
                view.HoldPasser(index, fromAhead);
        }

        // Store capture, editor-only. The slip stays up while the token slides past.
        public void PlayRivalPass(string line, int index, bool fromAhead)
        {
            PlayRivalPass(line, index, fromAhead, true);
        }

        // Trailer capture, editor-only. A silent pass keeps the rival and leaves the chatter slip off.
        public void PlayRivalPass(string line, int index, bool fromAhead, bool slip)
        {
            passIndex = index;
            passFromAhead = fromAhead;
            if (slip)
                ShowPassSlip(line, false);
            else if (passSlip != null)
                passSlip.gameObject.SetActive(false);
            if (view != null)
                view.StartPasser(index, fromAhead);
        }

        static float CaptureDelta(float unscaled)
        {
#if UNITY_EDITOR
            return TrailerClock.Delta(unscaled);
#else
            return unscaled;
#endif
        }

        public void DismissPass()
        {
            passHold = false;
            passLeft = 0f;
            if (passSlip != null)
                passSlip.gameObject.SetActive(false);
            if (view != null)
                view.StopPasser();
        }

        public bool RivalPassShown
        {
            get { return passHold && passSlip != null && passSlip.gameObject.activeSelf && view != null && view.PasserShown; }
        }

        public bool PasserFullyInView
        {
            get { return view != null && view.PasserFullyInView; }
        }

        void ShowPassSlip(string line, bool hold)
        {
            EnsurePassSlip();
            if (passSlip == null)
                return;
            passHold = hold;
            passLeft = hold ? 1f : TravelDemoView.PasserSeconds;
            if (passSlipLabel != null)
                passSlipLabel.text = line ?? "";
            FitPassSlip();
            passSlip.gameObject.SetActive(true);
            passSlip.SetAsLastSibling();
        }

        void FitPassSlip()
        {
            if (passSlip == null || passSlipLabel == null)
                return;
            passSlipLabel.textWrappingMode = TextWrappingModes.Normal;
            float width = passSlipLabel.preferredWidth + 48f;
            if (width < 320f)
                width = 320f;
            if (width > 1100f)
                width = 1100f;
            passSlip.sizeDelta = new Vector2(width, 56f);
            passSlipLabel.ForceMeshUpdate(true);
            float height = passSlipLabel.preferredHeight + 20f;
            if (height < 56f)
                height = 56f;
            passSlip.sizeDelta = new Vector2(width, height);
        }

        void TickPassSlip(float delta)
        {
            if (passHold || passSlip == null || !passSlip.gameObject.activeSelf)
                return;
            passLeft -= delta;
            if (passLeft <= 0f)
                passSlip.gameObject.SetActive(false);
        }

        void EnsurePassSlip()
        {
            if (passSlip != null || canvas == null)
                return;
            passSlip = FrontUi.Box(canvas, "PassSlip", new Vector2(760f, 64f));
            passSlip.anchorMin = new Vector2(0.5f, 1f);
            passSlip.anchorMax = new Vector2(0.5f, 1f);
            passSlip.pivot = new Vector2(0.5f, 1f);
            passSlip.anchoredPosition = new Vector2(0f, -(TravelBar + 16f));
            passSlip.sizeDelta = new Vector2(760f, 64f);
            FrontUi.FrameSheet(passSlip);
            passSlipLabel = Plain(passSlip, "Line", "", UiType.Body, UiType.Cream, TextAlignmentOptions.Center);
            Stretch(passSlipLabel.rectTransform, 20f, 8f, -20f, -8f);
            passSlipLabel.textWrappingMode = TextWrappingModes.Normal;
            passSlipLabel.overflowMode = TextOverflowModes.Overflow;
            passSlipLabel.transform.SetAsLastSibling();
            passSlip.gameObject.SetActive(false);
        }

        void SyncPlates()
        {
            if (!platesSynced)
            {
                platesSynced = true;
                WirePlates();
            }

            PaintSessionPace();
        }

        internal Button PacePlate(int index)
        {
            return null;
        }

        void WirePlates()
        {
            BindPlate(fastButton, ToggleFast);
            PaintSpeed();
        }

        static void BindPlate(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button == null)
                return;
            button.onClick.RemoveAllListeners();
            button.interactable = true;
            TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null)
                label.color = ButtonSkin.LabelNormal;
            if (action != null)
                button.onClick.AddListener(action);
        }

        void PaintSessionPace()
        {
            if (boundSession == null)
                return;
            int shown = 1;
            if (boundSession.AwaitingPace)
                shown = 0;
            pace = shown;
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
            float panelHeight = PanelHeight;
            FrontUi.HideBarContent(TravelBar, out float side, out float sideRight, out float top, out float bottom);
            panel = FrontUi.Box(canvas, "TravelPanel", new Vector2(1920f, panelHeight));
            panel.anchorMin = new Vector2(0f, 0f);
            panel.anchorMax = new Vector2(1f, 0f);
            panel.pivot = new Vector2(0.5f, 0f);
            panel.anchoredPosition = Vector2.zero;
            panel.sizeDelta = new Vector2(0f, panelHeight);
            var frame = panel.gameObject.AddComponent<Image>();
            FrontUi.HideBar(frame, TravelBar);
            frame.raycastTarget = true;

            var route = FrontUi.Box(panel, "Route", new Vector2(0f, RouteBand));
            route.anchorMin = new Vector2(0f, 1f);
            route.anchorMax = new Vector2(1f, 1f);
            route.pivot = new Vector2(0.5f, 1f);
            route.anchoredPosition = new Vector2(0f, -top);
            route.sizeDelta = new Vector2(-(side + sideRight), RouteBand);
            BuildRoute(route);

            var rule = FrontUi.Box(panel, "Divider", new Vector2(0f, DividerBand));
            rule.anchorMin = new Vector2(0f, 1f);
            rule.anchorMax = new Vector2(1f, 1f);
            rule.pivot = new Vector2(0.5f, 1f);
            rule.anchoredPosition = new Vector2(0f, -(top + RouteBand + 2f));
            rule.sizeDelta = new Vector2(-(side + sideRight + 12f), DividerBand);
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
            row.offsetMin = new Vector2(side, bottom);
            row.offsetMax = new Vector2(-sideRight, -(top + RouteBand + 2f + DividerBand + 4f));
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 10f;
            layout.padding = new RectOffset(4, 4, 0, 0);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;
            RectTransform left = Column(row, "Left", 620f);
            var leftLayout = left.gameObject.AddComponent<VerticalLayoutGroup>();
            leftLayout.spacing = 4f;
            leftLayout.padding = new RectOffset(4, 4, 2, 4);
            leftLayout.childAlignment = TextAnchor.MiddleLeft;
            leftLayout.childControlWidth = true;
            leftLayout.childControlHeight = true;
            leftLayout.childForceExpandWidth = true;
            leftLayout.childForceExpandHeight = false;
            BuildSupplies(left);
            BuildRoadLog(left);
            VRule(row);
            RectTransform cargo = Column(row, "Cargo", 860f);
            cargo.GetComponent<LayoutElement>().flexibleWidth = 1f;
            BuildCargo(cargo);
            BuildSpeed();

            FrontUi.HideBarOrder(panel);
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
            RectTransform body = FrontUi.Box(zone, "Supplies", new Vector2(0f, 52f));
            var fit = body.gameObject.AddComponent<LayoutElement>();
            fit.preferredHeight = 52f;
            fit.minHeight = 48f;
            fit.flexibleHeight = 0f;
            var layout = body.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 0, 0);
            layout.spacing = 2f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            SupplyBar(body, "Food", "Food", "Rations", "travel_fill_food", true);
            SupplyBar(body, "Water", "Water", "Water", "travel_fill_water", false);
        }

        void BuildCargo(RectTransform zone)
        {
            cargoHost = FrontUi.Box(zone, "Tiles", Vector2.zero);
            Stretch(cargoHost, 2f, 2f, -2f, -2f);
            cargoGrid = cargoHost.gameObject.AddComponent<GridLayoutGroup>();
            cargoGrid.spacing = new Vector2(CargoGridGap, CargoGridGap);
            cargoGrid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            cargoGrid.startAxis = GridLayoutGroup.Axis.Horizontal;
            cargoGrid.childAlignment = TextAnchor.UpperLeft;
            cargoGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            cargoGrid.constraintCount = CargoGridCols;
            cargoGrid.cellSize = new Vector2(100f, 64f);
        }

        void SupplyBar(RectTransform parent, string rowName, string caption, string good, string fillName, bool food)
        {
            RectTransform row = BarRow(parent, rowName, 20f);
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

        void RefreshCargo()
        {
            if (cargoHost == null || boundSession == null)
                return;
            if (!cargoHost.gameObject.activeSelf)
                cargoHost.gameObject.SetActive(true);
            float width = cargoHost.rect.width;
            float height = cargoHost.rect.height;
            if (width < 8f || height < 8f)
            {
                Canvas.ForceUpdateCanvases();
                width = cargoHost.rect.width;
                height = cargoHost.rect.height;
            }

            if (width < 8f || height < 8f)
                return;
            FitCargoGrid(width, height);
            string stamp = CargoStamp(width, height);
            if (stamp == cargoStamp)
                return;
            cargoStamp = stamp;
            ClearCargoIcons();
            var cells = new List<CargoIcon>();
            string weather = boundSession.WeatherAt(boundSession.CaravanPoint).ToString();
            string biome = boundSession.RoadBiome(boundSession.LegProgress);
            int count = boundSession.CargoCount;
            for (int i = 0; i < count; i++)
            {
                GoodId good = boundSession.CargoGoodAt(i);
                float integrity = boundSession.CargoIntegrityAt(i);
                int found = -1;
                for (int c = 0; c < cells.Count; c++)
                {
                    if (cells[c].Good != good)
                        continue;
                    found = c;
                    break;
                }

                if (found < 0)
                {
                    cells.Add(new CargoIcon
                    {
                        Good = good,
                        Count = 1,
                        Integrity = integrity,
                        AtRisk = EconomyCatalog.DecayAtRisk(good, weather, biome)
                    });
                    continue;
                }

                CargoIcon cell = cells[found];
                cell.Count += 1;
                if (integrity < cell.Integrity)
                    cell.Integrity = integrity;
                cells[found] = cell;
            }

            cells.Sort(CompareCargo);
            NoteCargoRisk(cells, weather, biome);
            int shown = cells.Count;
            if (shown > CargoGridCells)
                shown = CargoGridCells;
            for (int i = 0; i < shown; i++)
                BuildCargoTile(cells[i], weather, biome);
            int space = boundSession.CargoSpaceCap;
            if (space > CargoGridCells)
                space = CargoGridCells;
            int free = space - boundSession.CargoSpace();
            if (free < 0)
                free = 0;
            int room = CargoGridCells - shown;
            if (free > room)
                free = room;
            for (int i = 0; i < free; i++)
                BuildCargoSocket();
            int filled = shown + free;
            for (int i = filled; i < CargoGridCells; i++)
                BuildCargoBlank();
        }

        void FitCargoGrid(float width, float height)
        {
            if (cargoGrid == null)
                return;
            float cellW = (width - CargoGridGap * (CargoGridCols - 1)) / CargoGridCols;
            float cellH = (height - CargoGridGap * (CargoGridRows - 1)) / CargoGridRows;
            if (cellW < 8f)
                cellW = 8f;
            if (cellH < 8f)
                cellH = 8f;
            cargoGrid.cellSize = new Vector2(cellW, cellH);
        }

        void NoteCargoRisk(List<CargoIcon> cells, string weather, string biome)
        {
            bool changed = cargoRiskReady
                && (!string.Equals(weather, cargoWeather, StringComparison.Ordinal)
                    || !string.Equals(biome, cargoBiome, StringComparison.Ordinal));
            bool flashed = false;
            var nowRisk = new bool[WorldIds.GoodCount];
            for (int i = 0; i < cells.Count; i++)
            {
                int index = (int)cells[i].Good;
                if (index < 0 || index >= nowRisk.Length)
                    continue;
                nowRisk[index] = cells[i].AtRisk;
            }

            float now = Time.unscaledTime;
            for (int i = 0; i < nowRisk.Length; i++)
            {
                if (nowRisk[i] && cargoRiskReady && changed && !cargoWasAtRisk[i])
                {
                    if (!HoverTooltip.SuppressPointer)
                    {
                        cargoFlashAt[i] = now;
                        flashed = true;
                    }

                    cargoFadeAt[i] = 0f;
                }
                else if (!nowRisk[i] && cargoWasAtRisk[i])
                {
                    cargoFadeAt[i] = now;
                    cargoFlashAt[i] = 0f;
                }
                else if (nowRisk[i])
                    cargoFadeAt[i] = 0f;

                cargoWasAtRisk[i] = nowRisk[i];
            }

            cargoWeather = weather ?? "";
            cargoBiome = biome ?? "";
            cargoRiskReady = true;
            if (flashed && timeIndex > 0)
                SetTimeIndex(0);
        }

        void TickCargoOutlines()
        {
            float now = Time.unscaledTime;
            for (int i = 0; i < cargoOutlines.Count; i++)
            {
                CargoOutline cell = cargoOutlines[i];
                if (cell.Bars == null)
                    continue;
                int index = (int)cell.Good;
                if (index < 0 || index >= cargoWasAtRisk.Length)
                    continue;
                float alpha = 0f;
                if (cargoWasAtRisk[index])
                {
                    alpha = 1f;
                    float flashAt = cargoFlashAt[index];
                    if (flashAt > 0f)
                    {
                        float t = (now - flashAt) / CargoFlashSeconds;
                        if (t >= 1f)
                            cargoFlashAt[index] = 0f;
                        else
                        {
                            float wave = 0.5f + 0.5f * Mathf.Cos(t * 3f * Mathf.PI * 2f);
                            alpha = 0.25f + 0.75f * wave;
                        }
                    }
                }
                else if (cargoFadeAt[index] > 0f)
                {
                    float t = (now - cargoFadeAt[index]) / CargoFadeSeconds;
                    if (t >= 1f)
                    {
                        cargoFadeAt[index] = 0f;
                        alpha = 0f;
                    }
                    else
                        alpha = 1f - t;
                }

                Color colour = RiskOrange;
                colour.a = alpha;
                bool on = alpha > 0.01f;
                for (int b = 0; b < cell.Bars.Length; b++)
                {
                    if (cell.Bars[b] == null)
                        continue;
                    cell.Bars[b].color = colour;
                    cell.Bars[b].enabled = on;
                }
            }
        }

        static int CompareCargo(CargoIcon a, CargoIcon b)
        {
            if (a.AtRisk != b.AtRisk)
                return a.AtRisk ? -1 : 1;
            return 0;
        }

        string CargoStamp(float width, float height)
        {
            var text = new System.Text.StringBuilder();
            text.Append(boundSession.Day);
            text.Append(':');
            text.Append(Mathf.FloorToInt(boundSession.Hour));
            text.Append(':');
            text.Append(Mathf.RoundToInt(width));
            text.Append(':');
            text.Append(Mathf.RoundToInt(height));
            text.Append(':');
            text.Append(boundSession.CargoSpaceCap);
            text.Append(':');
            text.Append(boundSession.WeatherAt(boundSession.CaravanPoint));
            text.Append(':');
            text.Append(boundSession.RoadBiome(boundSession.LegProgress));
            int count = boundSession.CargoCount;
            for (int i = 0; i < count; i++)
            {
                text.Append('|');
                text.Append((int)boundSession.CargoGoodAt(i));
                text.Append(':');
                text.Append(Mathf.RoundToInt(boundSession.CargoIntegrityAt(i) * 100f));
            }

            return text.ToString();
        }

        void ClearCargoIcons()
        {
            cargoOutlines.Clear();
            if (cargoHost == null)
                return;
            for (int i = cargoHost.childCount - 1; i >= 0; i--)
            {
                Transform child = cargoHost.GetChild(i);
                child.SetParent(null, false);
                Destroy(child.gameObject);
            }
        }

        void BuildCargoTile(CargoIcon cell, string weather, string biome)
        {
            var rect = FrontUi.Box(cargoHost, "Unit", cargoGrid != null ? cargoGrid.cellSize : new Vector2(100f, 64f));
            var hit = rect.gameObject.AddComponent<Image>();
            hit.color = new Color(0.12f, 0.09f, 0.07f, 0.55f);
            hit.raycastTarget = true;
            Image[] bars = PaintCargoFrame(rect, RiskOrange, CargoRiskOutline);
            bool framed = cell.AtRisk || cargoFadeAt[(int)cell.Good] > 0f;
            for (int b = 0; b < bars.Length; b++)
                bars[b].enabled = framed;
            cargoOutlines.Add(new CargoOutline { Good = cell.Good, Bars = bars });

            var icon = FrontUi.Box(rect, "Icon", Vector2.zero);
            icon.anchorMin = Vector2.zero;
            icon.anchorMax = Vector2.one;
            icon.offsetMin = new Vector2(4f, CargoBarHeight + 6f);
            icon.offsetMax = new Vector2(-4f, -3f);
            var image = icon.gameObject.AddComponent<Image>();
            Sprite sprite = GoodSprite(cell.Good.ToString());
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.color = sprite != null ? Color.white : Color.clear;

            if (cell.Count > 1)
            {
                TextMeshProUGUI count = Plain(rect, "Count", cell.Count.ToString(), 16f, UiType.Cream, TextAlignmentOptions.TopRight);
                count.rectTransform.anchorMin = new Vector2(1f, 1f);
                count.rectTransform.anchorMax = new Vector2(1f, 1f);
                count.rectTransform.pivot = new Vector2(1f, 1f);
                count.rectTransform.anchoredPosition = new Vector2(-4f, -2f);
                count.rectTransform.sizeDelta = new Vector2(28f, 18f);
            }

            int percent = Mathf.RoundToInt(Mathf.Clamp01(cell.Integrity) * 100f);
            var bar = FrontUi.Box(rect, "Condition", new Vector2(0f, CargoBarHeight));
            bar.anchorMin = new Vector2(0.08f, 0f);
            bar.anchorMax = new Vector2(0.92f, 0f);
            bar.pivot = new Vector2(0.5f, 0f);
            bar.anchoredPosition = new Vector2(0f, 4f);
            bar.sizeDelta = new Vector2(0f, CargoBarHeight);
            var track = bar.gameObject.AddComponent<Image>();
            track.color = new Color(0.15f, 0.12f, 0.1f, 0.9f);
            track.raycastTarget = false;
            var fill = FrontUi.Box(bar, "Fill", Vector2.zero);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(Mathf.Clamp01(cell.Integrity), 1f);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            var fillImage = fill.gameObject.AddComponent<Image>();
            fillImage.color = ConditionColour(cell.Integrity);
            fillImage.raycastTarget = false;

            string tip = EconomyCatalog.GoodName(cell.Good)
                + "\n" + cell.Count
                + "\n" + EconomyCatalog.DecayTypeOf(cell.Good)
                + "\n" + percent + "%";
            if (cell.AtRisk)
            {
                string why = EconomyCatalog.DecayRiskWhy(cell.Good, weather, biome);
                if (!string.IsNullOrEmpty(why))
                    tip += "\n" + why;
            }

            var hover = rect.gameObject.AddComponent<HoverTooltip>();
            hover.SetText(tip);
        }

        void BuildCargoSocket()
        {
            var rect = FrontUi.Box(cargoHost, "Socket", cargoGrid != null ? cargoGrid.cellSize : new Vector2(100f, 64f));
            var hit = rect.gameObject.AddComponent<Image>();
            hit.color = new Color(0.12f, 0.09f, 0.07f, 0.12f);
            hit.raycastTarget = false;
            PaintCargoFrame(rect, SocketDim, 2f);
        }

        static Image[] PaintCargoFrame(RectTransform rect, Color colour, float thickness)
        {
            var bars = new Image[4];
            bars[0] = FrameBar(rect, "EdgeT", colour, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, thickness));
            bars[1] = FrameBar(rect, "EdgeB", colour, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, thickness));
            bars[2] = FrameBar(rect, "EdgeL", colour, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(thickness, 0f));
            bars[3] = FrameBar(rect, "EdgeR", colour, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(thickness, 0f));
            return bars;
        }

        static Image FrameBar(RectTransform parent, string name, Color colour, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 size)
        {
            var bar = FrontUi.Box(parent, name, size);
            bar.anchorMin = anchorMin;
            bar.anchorMax = anchorMax;
            bar.pivot = pivot;
            bar.anchoredPosition = Vector2.zero;
            bar.sizeDelta = size;
            var image = bar.gameObject.AddComponent<Image>();
            image.color = colour;
            image.raycastTarget = false;
            return image;
        }

        void BuildCargoBlank()
        {
            var rect = FrontUi.Box(cargoHost, "Blank", cargoGrid != null ? cargoGrid.cellSize : new Vector2(100f, 64f));
            var hit = rect.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            hit.raycastTarget = false;
        }

        static Color ConditionColour(float integrity)
        {
            float value = Mathf.Clamp01(integrity);
            if (value >= 0.5f)
                return FrontUi.Gold;
            if (value >= 0.25f)
                return ConditionAmber;
            return ConditionRed;
        }

        static RectTransform BarRow(RectTransform parent, string name, float height)
        {
            var row = FrontUi.Box(parent, name, new Vector2(0f, height));
            var fit = row.gameObject.AddComponent<LayoutElement>();
            fit.preferredHeight = height;
            fit.minHeight = height;
            fit.flexibleHeight = 1f;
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
            originLabel.rectTransform.anchorMax = new Vector2(0.32f, 1f);
            originLabel.rectTransform.offsetMin = new Vector2(4f, 0f);
            originLabel.rectTransform.offsetMax = Vector2.zero;
            weatherLabel = Plain(next, "Weather", "Day · Clear", UiType.Small, FrontUi.Gold, TextAlignmentOptions.Center);
            weatherLabel.rectTransform.anchorMin = new Vector2(0.32f, 0f);
            weatherLabel.rectTransform.anchorMax = new Vector2(0.68f, 1f);
            weatherLabel.rectTransform.offsetMin = Vector2.zero;
            weatherLabel.rectTransform.offsetMax = Vector2.zero;
            weatherLabel.raycastTarget = true;
            weatherLabel.textWrappingMode = TextWrappingModes.NoWrap;
            weatherLabel.overflowMode = TextOverflowModes.Overflow;
            weatherTip = weatherLabel.gameObject.AddComponent<HoverTooltip>();
            weatherTip.SetText(EconomyCatalog.WeatherTip(WeatherKind.Clear));
            nextPlace = Plain(next, "Next", "", UiType.Small, FrontUi.Hours, TextAlignmentOptions.MidlineRight);
            nextPlace.rectTransform.anchorMin = new Vector2(0.68f, 0f);
            nextPlace.rectTransform.anchorMax = Vector2.one;
            nextPlace.rectTransform.offsetMin = Vector2.zero;
            nextPlace.rectTransform.offsetMax = new Vector2(-8f, 0f);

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
            BuildRoadFlag();
        }

        void BuildRoadFlag()
        {
            if (routeTrack == null)
                return;
            routeFlag = FrontUi.Box(routeTrack, "Flag", new Vector2(24f, 48f));
            routeFlag.anchorMin = new Vector2(0f, 0.5f);
            routeFlag.anchorMax = new Vector2(0f, 0.5f);
            routeFlag.pivot = new Vector2(0.15f, 0f);
            routeFlag.anchoredPosition = new Vector2(0f, 2f);
            routeFlag.sizeDelta = new Vector2(24f, 48f);
            var ignore = routeFlag.gameObject.AddComponent<LayoutElement>();
            ignore.ignoreLayout = true;

            Color flagGold = new Color(1f, 200f / 255f, 60f / 255f, 1f);
            Color flagEdge = new Color(0.08f, 0.06f, 0.04f, 1f);

            RectTransform pole = FrontUi.Box(routeFlag, "Pole", new Vector2(3f, 48f));
            pole.anchorMin = new Vector2(0f, 0f);
            pole.anchorMax = new Vector2(0f, 0f);
            pole.pivot = new Vector2(0.5f, 0f);
            pole.anchoredPosition = new Vector2(1.5f, 0f);
            pole.sizeDelta = new Vector2(3f, 48f);
            var poleImage = pole.gameObject.AddComponent<Image>();
            poleImage.color = flagGold;
            poleImage.raycastTarget = false;
            var poleEdge = pole.gameObject.AddComponent<Outline>();
            poleEdge.effectColor = flagEdge;
            poleEdge.effectDistance = new Vector2(1f, -1f);

            RectTransform pennant = FrontUi.Box(routeFlag, "Pennant", new Vector2(20f, 14f));
            pennant.anchorMin = new Vector2(0f, 1f);
            pennant.anchorMax = new Vector2(0f, 1f);
            pennant.pivot = new Vector2(0f, 1f);
            pennant.anchoredPosition = new Vector2(3f, 0f);
            pennant.sizeDelta = new Vector2(20f, 14f);
            var pennantImage = pennant.gameObject.AddComponent<Image>();
            pennantImage.color = flagGold;
            pennantImage.raycastTarget = false;
            var pennantEdge = pennant.gameObject.AddComponent<Outline>();
            pennantEdge.effectColor = flagEdge;
            pennantEdge.effectDistance = new Vector2(1f, -1f);
            routeFlag.gameObject.SetActive(false);
        }

        void RefreshRoadFlag()
        {
            if (routeFlag == null)
                return;
            float progress = 0f;
            bool show = boundSession != null && boundSession.Traveling
                && boundSession.TryComingRoadFlag(out progress);
            if (routeFlag.gameObject.activeSelf != show)
                routeFlag.gameObject.SetActive(show);
            if (!show)
                return;
            routeFlag.anchorMin = new Vector2(progress, 0.5f);
            routeFlag.anchorMax = new Vector2(progress, 0.5f);
            routeFlag.anchoredPosition = new Vector2(0f, 2f);
            routeFlag.SetAsLastSibling();
        }

        void BuildSpeed()
        {
            FrontUi.HideBarContent(TravelBar, out _, out float sideRight, out _, out _);
            speedRoot = FrontUi.Box(canvas, "Speed", new Vector2(88f, 44f));
            speedRoot.anchorMin = new Vector2(1f, 0f);
            speedRoot.anchorMax = new Vector2(1f, 0f);
            speedRoot.pivot = new Vector2(1f, 0f);
            speedRoot.anchoredPosition = new Vector2(-sideRight, PanelHeight + 8f);
            speedRoot.sizeDelta = new Vector2(88f, 44f);
            var speedCanvas = speedRoot.gameObject.AddComponent<Canvas>();
            speedCanvas.overrideSorting = true;
            speedCanvas.sortingOrder = 40;
            speedCanvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1
                | AdditionalCanvasShaderChannels.Normal
                | AdditionalCanvasShaderChannels.Tangent;
            speedRoot.gameObject.AddComponent<GraphicRaycaster>();
            fastButton = CompactPlate(speedRoot, "1×", 88f, 44f, ToggleFast);
            Stretch(fastButton.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
            speedLabel = fastButton.GetComponentInChildren<TextMeshProUGUI>();
            PaintSpeed();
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
            RectTransform log = FrontUi.Box(zone, "RoadLog", Vector2.zero);
            var fit = log.gameObject.AddComponent<LayoutElement>();
            fit.flexibleHeight = 1f;
            fit.minHeight = 96f;
            log.gameObject.AddComponent<RectMask2D>();
            var layout = log.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(8, 8, 4, 4);
            layout.spacing = 2f;
            layout.childAlignment = TextAnchor.LowerLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            roadLogOlder = RoadLine(log, "Older");
            roadLogNewer = RoadLine(log, "Newer");
            PaintRoadLog();
        }

        static TextMeshProUGUI RoadLine(RectTransform parent, string name)
        {
            TextMeshProUGUI text = Plain(parent, name, "", UiType.LogRow, UiType.Cream, TextAlignmentOptions.MidlineLeft);
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Truncate;
            text.enableAutoSizing = false;
            text.fontSize = UiType.LogRow;
            var fit = text.gameObject.AddComponent<LayoutElement>();
            fit.preferredHeight = 32f;
            fit.minHeight = 32f;
            fit.flexibleWidth = 1f;
            return text;
        }

        void FitRoadLog()
        {
            if (roadLogNewer == null)
                return;
            RectTransform log = roadLogNewer.rectTransform.parent as RectTransform;
            if (log == null)
                return;
            float width = log.rect.width - 16f;
            if (width < 40f)
                width = 580f;
            float avail = log.rect.height - 10f;
            int size = Mathf.RoundToInt(UiType.LogRow);
            while (true)
            {
                float used = FitRoadLine(roadLogOlder, width, size);
                if (roadLogOlder != null && roadLogOlder.gameObject.activeSelf)
                    used += 2f;
                used += FitRoadLine(roadLogNewer, width, size);
                if (avail < 24f || used <= avail || size <= 12)
                    break;
                size--;
            }
        }

        static float FitRoadLine(TextMeshProUGUI label, float width, int size)
        {
            if (label == null || !label.gameObject.activeSelf)
                return 0f;
            label.enableAutoSizing = false;
            label.fontSize = size;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.overflowMode = TextOverflowModes.Truncate;
            float need = 32f;
            if (!string.IsNullOrEmpty(label.text))
            {
                need = label.GetPreferredValues(label.text, width, 0f).y;
                if (need < size)
                    need = size;
            }

            need = Mathf.Ceil(need);
            var fit = label.GetComponent<LayoutElement>();
            if (fit != null)
            {
                fit.preferredHeight = need;
                fit.minHeight = need;
            }

            return need;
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

            nextPlace.text = "Next " + DestName();
            nextPlace.color = FrontUi.Hours;

            if (originLabel != null)
                originLabel.text = OriginName();
            RefreshWeatherBadge();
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

        void RefreshWeatherBadge()
        {
            if (weatherLabel == null)
                return;
            WeatherKind kind = WeatherKind.Clear;
            bool night = false;
            if (boundSession != null)
            {
                kind = boundSession.WeatherAt(boundSession.CaravanPoint);
                night = !TravelScale.IsDayHour(boundSession.Hour);
            }

            weatherLabel.text = (night ? "Night" : "Day") + " \u00b7 " + kind;
            if (weatherTip != null)
                weatherTip.SetText(EconomyCatalog.WeatherTip(kind, night));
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

            if (routeFlag != null)
                routeFlag.SetAsLastSibling();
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

        string SupplyReadout(float amount, string unit, float fraction, bool water)
        {
            string days = live && boundSession != null
                ? (water ? boundSession.WaterDays() : boundSession.FoodDays())
                : Amount(fraction * fullBarDays) + " d";
            return Amount(amount) + " " + unit + " \u00b7 " + days;
        }

        static string Amount(float value)
        {
            return value.ToString("0.#", CultureInfo.InvariantCulture);
        }

        internal void ClearRoadLog()
        {
            roadLines[0] = "";
            roadLines[1] = "";
            roadCount = 0;
            PaintRoadLog();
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
            SetRoadLine(roadLogOlder, roadCount > 1 ? roadLines[0] : "");
            SetRoadLine(roadLogNewer, roadLines[1] ?? "");
            if (roadLogOlder != null)
                roadLogOlder.gameObject.SetActive(roadCount > 1);
            FitRoadLog();
        }

        static void SetRoadLine(TextMeshProUGUI label, string line)
        {
            if (label == null)
                return;
            string next = line ?? "";
            if (label.text == next)
                return;
            label.text = "";
            label.ForceMeshUpdate(true);
            label.text = next;
            label.ForceMeshUpdate(true);
        }

        WeatherKind shownWeather = WeatherKind.Clear;
        string lastAmbient;

        void LogBiome(string terrain)
        {
            string previous = lastAmbient;
            string line = AmbientLine(terrain, CurrentWeather());
            shownWeather = CurrentWeather();
            if (string.IsNullOrEmpty(line))
                return;
            if (roadCount > 0 && roadLines[1] == line)
            {
                lastAmbient = line;
                DropStaleAmbient(line);
                return;
            }

            // A weather or biome change replaces the ambient line already on the log.
            if (!string.IsNullOrEmpty(previous) && previous != line)
            {
                if (roadCount > 0 && roadLines[1] == previous)
                {
                    roadLines[1] = line;
                    lastAmbient = line;
                    DropStaleAmbient(line);
                    PaintRoadLog();
                    return;
                }

                if (roadCount > 1 && roadLines[0] == previous)
                {
                    roadLines[0] = line;
                    lastAmbient = line;
                    DropStaleAmbient(line);
                    PaintRoadLog();
                    return;
                }
            }

            lastAmbient = line;
            LogRoad(line);
            DropStaleAmbient(line);
        }

        void DropStaleAmbient(string keep)
        {
            bool changed = false;
            if (roadCount > 1 && roadLines[0] != keep && IsAmbientLine(roadLines[0]))
            {
                roadLines[0] = roadLines[1];
                roadCount = 1;
                changed = true;
            }

            if (roadCount > 0 && roadLines[1] != keep && IsAmbientLine(roadLines[1]))
            {
                roadCount = roadCount > 1 ? 1 : 0;
                if (roadCount == 1)
                    roadLines[1] = roadLines[0];
                changed = true;
            }

            if (changed)
                PaintRoadLog();
        }

        static bool IsAmbientLine(string line)
        {
            if (string.IsNullOrEmpty(line))
                return false;
            return GameConfig.IsAmbientLine(line);
        }

        internal void RefreshAmbient()
        {
            if (chart == null)
                return;
            LogBiome(ShownTerrain());
        }

        WeatherKind CurrentWeather()
        {
            if (boundSession == null)
                return WeatherKind.Clear;
            return boundSession.WeatherAt(boundSession.CaravanPoint);
        }

        string AmbientLine(string terrain, WeatherKind weather)
        {
            int day = boundSession != null ? boundSession.Day : 1;
            int pick = UnityEngine.Random.Range(0, 1024);
            return GameConfig.AmbientLine(terrain, Climate.Name(weather), Climate.SeasonName(day), lastAmbient, pick);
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

        void WatchChart()
        {
            if (chart == null || view == null || string.IsNullOrEmpty(view.ShownTerrain))
                return;
            if (!string.IsNullOrEmpty(chart.TerrainOverride))
                return;
            // Store capture, editor-only. The store road clips keep the picture they opened on.
#if UNITY_EDITOR
            if (boundSession != null && boundSession.TrailerHoldPicture)
                return;
#endif
            string segment = chart.SegmentTerrain(distance);
            if (segment != view.ShownTerrain)
                BeginFade(segment, true);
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
                fadeTitle.text = "New ground";
            if (fadeName != null)
                fadeName.text = terrain;
            PaintFade();
            GameMusic.OnBiomeCard(fadeTarget, false);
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
                GameMusic.OnBiomeCard(fadeTarget, true);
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
            fadeTitle = Plain(fadeRoot, "ChangingBiomes", "New ground", UiType.Header, UiType.Cream, TextAlignmentOptions.Center);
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
        }

        public bool FirstLeg(out string terrain)
        {
            terrain = "";
            if (chart == null)
                return false;
            chart.Legs(legs);
            if (legs.Count == 0 || string.IsNullOrEmpty(legs[0].terrain))
                return false;
            terrain = legs[0].terrain;
            return true;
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

        internal void SetTimeIndex(int index)
        {
            float[] scales = { 1f, 2f, 4f };
            if (index < 0 || index >= scales.Length)
                index = 0;
            timeIndex = index;
            Time.timeScale = scales[index];
            PaintSpeed();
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

    }
}
