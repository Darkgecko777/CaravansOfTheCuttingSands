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

        // SandFill sits about 20 reference px under the near strips, inside the
        // travel picture. The orthographic size is fixed, so raising the camera
        // band would slide that fill up with it. The panel grows past the band
        // and covers the fill plus a few pixels of the strip. The fade follows
        // the panel, over the picture that stays visible. The road bar is 40
        // percent taller than the town bar. The extra height crops sky from the
        // top of this picture. The horizon, the road, and this panel stay put.
        public const float TownBar = 76f;
        public const float TravelBar = TownBar * 1.4f;
        public const float WeatherBadgeWidth = 252f;
        const float CameraBand = 152f;
        const float RouteBand = 52f;
        const float DividerBand = 6f;
        const float RowBand = 102f;
        const float TopInset = TravelBar;
        static float PanelHeight
        {
            get
            {
                FrontUi.HideBarContent(TravelBar, out _, out _, out float top, out float bottom);
                return top + RouteBand + 2f + DividerBand + 4f + RowBand + bottom;
            }
        }

        // Trailer remake, editor-only. A full-frame picture hides this panel. No shot sets it.
        public static bool BarePicture;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetBarePicture()
        {
            BarePicture = false;
        }

        Color savedClear;
        bool haveSavedClear;

        TravelDemoChart chart;
        TravelDemoView view;
        Camera cam;
        RectTransform canvas;
        RectTransform panel;
        RectTransform weatherBadge;
        Image foodFill;
        Image waterFill;
        TextMeshProUGUI foodValue;
        TextMeshProUGUI waterValue;
        TextMeshProUGUI cargoCount;
        RectTransform cargoHost;
        TextMeshProUGUI cargoEmpty;
        string cargoStamp = "";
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
        readonly Button[] paceButtons = new Button[2];
        Button forageButton;
        Button fastButton;
        FastMark fastMark;
        int timeIndex;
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

        public void SetMountTier(int tier)
        {
            if (view != null)
                view.SetMountTier(tier);
        }

        void PassEscorts()
        {
            if (view == null || boundSession == null)
                return;
            bool guard = boundSession.GuardHired && !boundSession.AgentParked("Guard");
            bool haggler = boundSession.HagglerHired && !boundSession.AgentParked("Haggler");
            view.SetEscorts(guard, haggler);
        }

        public void BindSession(CaravanSession session, TravelDemoChart bound)
        {
            live = true;
            pendingLive = false;
            boundSession = session;
            if (boundSession != null && boundSession.ChosenPace == RoadPace.Rush)
                boundSession.ChooseRoadPace(RoadPace.Steady);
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

            DisplayFrame.SetFrame(cam, new Rect(0f, CameraBand / 1080f, 1f, (1080f - CameraBand - TopInset) / 1080f));
            cam.aspect = 1920f / picture;
            cam.projectionMatrix = Matrix4x4.Ortho(
                -halfWidth, halfWidth, -half, half - crop, cam.nearClipPlane, cam.farClipPlane);
            ApplyBareChrome();
        }

        void ApplyBareChrome()
        {
            if (panel != null)
                panel.gameObject.SetActive(!BarePicture);
            if (weatherBadge != null)
                weatherBadge.gameObject.SetActive(!BarePicture);
        }

        void RefreshHud()
        {
            DriveFill(foodFill, food);
            DriveFill(waterFill, water);
            if (foodValue != null)
                foodValue.text = SupplyReadout(boundSession != null ? boundSession.RationKg : food * fullRationKg, "kg", food, false);
            if (waterValue != null)
                waterValue.text = SupplyReadout(boundSession != null ? boundSession.WaterLitres : water * fullWaterLitres, "L", water, true);
            if (cargoCount != null)
                cargoCount.text = liveUsed + "/" + cargoSpace;
            string line = SupplyLine();
            if (line != shownMessage)
            {
                shownMessage = line;
                if (!string.IsNullOrEmpty(line))
                    LogRoad(line);
            }

            RefreshCargo();
            RefreshRoute();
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

        internal void SetPace(int index)
        {
            if (boundSession == null)
                return;
            if (index == 0)
            {
                if (!boundSession.Traveling || boundSession.EncounterPending)
                    return;
                boundSession.MakeCamp();
                if (!string.IsNullOrEmpty(boundSession.LastNotice))
                {
                    notice = boundSession.LastNotice;
                    shownMessage = notice;
                    LogRoad(notice);
                }

                PaintSessionPace();
                return;
            }

            bool changed = boundSession.ChosenPace != RoadPace.Steady || boundSession.AwaitingPace;
            boundSession.ChooseRoadPace(RoadPace.Steady);
            PaintSessionPace();
            if (changed)
                LogRoad("Steady pace.");
        }

        void PaintPace()
        {
            for (int i = 0; i < paceButtons.Length; i++)
            {
                Button button = paceButtons[i];
                if (button == null)
                    continue;
                if (!button.interactable)
                {
                    ButtonSkin.SetChosen(button, false);
                    TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>(true);
                    if (label != null)
                        label.color = ButtonSkin.LabelDisabled;
                    continue;
                }

                MarkPlate(button, i == pace);
            }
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
            // The picture runs under the panel. The panel covers the sand fill at its bottom.
            FrameTravelCamera();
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
            passIndex = index;
            passFromAhead = fromAhead;
            ShowPassSlip(line, false);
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
            float width = passSlipLabel.preferredWidth + 48f;
            float height = passSlipLabel.preferredHeight + 20f;
            if (width < 320f)
                width = 320f;
            if (height < 56f)
                height = 56f;
            if (width > 1280f)
                width = 1280f;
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
            passSlipLabel.textWrappingMode = TextWrappingModes.NoWrap;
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
            if (index < 0 || index >= paceButtons.Length)
                return null;
            return paceButtons[index];
        }

        void WirePlates()
        {
            BindPlate(paceButtons[0], () => SetPace(0));
            BindPlate(paceButtons[1], () => SetPace(1));
            BindPlate(forageButton, Forage);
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
            PaintMarch();
            PaintPace();
        }

        void Forage()
        {
            if (boundSession == null)
                return;
            string line = boundSession.TryForage();
            if (!string.IsNullOrEmpty(line))
                LogRoad(line);
            PaintSessionPace();
        }

        void PaintMarch()
        {
            if (boundSession == null)
                return;
            if (forageButton != null)
            {
                bool show = boundSession.AwaitingPace;
                if (forageButton.gameObject.activeSelf != show)
                    forageButton.gameObject.SetActive(show);
                if (show)
                {
                    forageButton.interactable = boundSession.CanForage();
                    if (forageButton.interactable)
                        MarkPlate(forageButton, false);
                    else
                    {
                        ButtonSkin.SetChosen(forageButton, false);
                        TextMeshProUGUI label = forageButton.GetComponentInChildren<TextMeshProUGUI>();
                        if (label != null)
                            label.color = ButtonSkin.LabelDisabled;
                    }
                }
            }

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
            BuildSupplies(Column(row, "Supplies", 560f));
            VRule(row);
            BuildRoadLog(Column(row, "RoadLog", 280f));
            VRule(row);
            RectTransform controls = Column(row, "Controls", 860f);
            controls.GetComponent<LayoutElement>().flexibleWidth = 1f;
            BuildControls(controls);

            Transform fill = panel.Find("Fill");
            if (fill != null)
                fill.SetAsFirstSibling();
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
            layout.padding = new RectOffset(4, 4, 2, 8);
            layout.spacing = 2f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            SupplyBar(body, "Food", "Food", "Rations", "travel_fill_food", true);
            SupplyBar(body, "Water", "Water", "Water", "travel_fill_water", false);
            CargoRow(body);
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

        void CargoRow(RectTransform parent)
        {
            RectTransform row = BarRow(parent, "Cargo", 48f);
            LayoutElement rowFit = row.GetComponent<LayoutElement>();
            rowFit.preferredHeight = 48f;
            rowFit.minHeight = 44f;
            rowFit.flexibleHeight = 0f;
            ApprovedArt art = ApprovedArt.Load();
            HudIcon(row, art != null ? art.iconCapacity : null, 32f);
            TextMeshProUGUI title = Plain(row, "Caption", "Cargo", UiType.Small, UiType.Cream, TextAlignmentOptions.MidlineLeft);
            var titleFit = title.gameObject.AddComponent<LayoutElement>();
            titleFit.preferredWidth = 78f;
            titleFit.preferredHeight = 44f;
            cargoHost = FrontUi.Box(row, "Icons", new Vector2(40f, 44f));
            var hostFit = cargoHost.gameObject.AddComponent<LayoutElement>();
            hostFit.flexibleWidth = 1f;
            hostFit.preferredHeight = 44f;
            hostFit.minHeight = 44f;
            var icons = cargoHost.gameObject.AddComponent<HorizontalLayoutGroup>();
            icons.spacing = 4f;
            icons.childAlignment = TextAnchor.MiddleLeft;
            icons.childControlWidth = true;
            icons.childControlHeight = true;
            icons.childForceExpandWidth = false;
            icons.childForceExpandHeight = false;
            cargoEmpty = Plain(row, "Empty", "Packs empty", UiType.Small, UiType.Cream, TextAlignmentOptions.MidlineLeft);
            var emptyFit = cargoEmpty.gameObject.AddComponent<LayoutElement>();
            emptyFit.flexibleWidth = 1f;
            emptyFit.preferredHeight = 44f;
            cargoEmpty.gameObject.SetActive(false);
            cargoCount = Plain(row, "Count", "", UiType.Small, UiType.Cream, TextAlignmentOptions.MidlineRight);
            var countFit = cargoCount.gameObject.AddComponent<LayoutElement>();
            countFit.preferredWidth = 88f;
            countFit.preferredHeight = 44f;
        }

        void RefreshCargo()
        {
            if (cargoHost == null || boundSession == null)
                return;
            int count = boundSession.CargoCount;
            if (count <= 0)
            {
                if (cargoStamp != "empty")
                {
                    cargoStamp = "empty";
                    ClearCargoIcons();
                }

                if (cargoHost.gameObject.activeSelf)
                    cargoHost.gameObject.SetActive(false);
                if (cargoEmpty != null && !cargoEmpty.gameObject.activeSelf)
                {
                    cargoEmpty.text = "Packs empty";
                    cargoEmpty.gameObject.SetActive(true);
                }

                return;
            }

            if (cargoEmpty != null && cargoEmpty.gameObject.activeSelf)
                cargoEmpty.gameObject.SetActive(false);
            if (!cargoHost.gameObject.activeSelf)
                cargoHost.gameObject.SetActive(true);
            float width = cargoHost.rect.width;
            if (width < 8f)
            {
                Canvas.ForceUpdateCanvases();
                width = cargoHost.rect.width;
            }

            if (width < 8f)
                return;
            bool group = count * 40f > width + 0.5f;
            string stamp = CargoStamp(group);
            if (stamp == cargoStamp)
                return;
            cargoStamp = stamp;
            ClearCargoIcons();
            var cells = new List<CargoIcon>();
            if (!group)
            {
                for (int i = 0; i < count; i++)
                {
                    cells.Add(new CargoIcon
                    {
                        Good = boundSession.CargoGoodAt(i),
                        Count = 1,
                        Integrity = boundSession.CargoIntegrityAt(i)
                    });
                }
            }
            else
            {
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
                        cells.Add(new CargoIcon { Good = good, Count = 1, Integrity = integrity });
                        continue;
                    }

                    CargoIcon cell = cells[found];
                    cell.Count += 1;
                    if (integrity < cell.Integrity)
                        cell.Integrity = integrity;
                    cells[found] = cell;
                }
            }

            for (int i = 0; i < cells.Count; i++)
                BuildCargoIcon(cells[i]);
        }

        string CargoStamp(bool group)
        {
            var text = new System.Text.StringBuilder();
            text.Append(boundSession.Day);
            text.Append(':');
            text.Append(Mathf.FloorToInt(boundSession.Hour));
            text.Append(group ? ":g" : ":u");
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
            if (cargoHost == null)
                return;
            for (int i = cargoHost.childCount - 1; i >= 0; i--)
            {
                Transform child = cargoHost.GetChild(i);
                child.SetParent(null, false);
                Destroy(child.gameObject);
            }
        }

        void BuildCargoIcon(CargoIcon cell)
        {
            var rect = FrontUi.Box(cargoHost, "Unit", new Vector2(36f, 44f));
            var fit = rect.gameObject.AddComponent<LayoutElement>();
            fit.preferredWidth = 36f;
            fit.preferredHeight = 44f;
            fit.flexibleWidth = 0f;
            var hit = rect.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            hit.raycastTarget = true;
            var icon = FrontUi.Box(rect, "Icon", new Vector2(32f, 32f));
            icon.anchorMin = new Vector2(0.5f, 1f);
            icon.anchorMax = new Vector2(0.5f, 1f);
            icon.pivot = new Vector2(0.5f, 1f);
            icon.anchoredPosition = Vector2.zero;
            icon.sizeDelta = new Vector2(32f, 32f);
            var image = icon.gameObject.AddComponent<Image>();
            Sprite sprite = GoodSprite(cell.Good.ToString());
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.color = sprite != null ? Color.white : Color.clear;
            var bar = FrontUi.Box(rect, "Condition", new Vector2(32f, 4f));
            bar.anchorMin = new Vector2(0.5f, 0f);
            bar.anchorMax = new Vector2(0.5f, 0f);
            bar.pivot = new Vector2(0.5f, 0f);
            bar.anchoredPosition = new Vector2(0f, 1f);
            bar.sizeDelta = new Vector2(32f, 4f);
            var track = bar.gameObject.AddComponent<Image>();
            track.color = new Color(0.15f, 0.12f, 0.1f, 0.9f);
            track.raycastTarget = false;
            var fill = FrontUi.Box(bar, "Fill", Vector2.zero);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(Mathf.Clamp01(cell.Integrity), 1f);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            var fillImage = fill.gameObject.AddComponent<Image>();
            fillImage.color = FrontUi.Gold;
            fillImage.raycastTarget = false;
            if (cell.Count > 1)
            {
                TextMeshProUGUI count = Plain(rect, "Count", cell.Count.ToString(), 16f, UiType.Cream, TextAlignmentOptions.BottomRight);
                Stretch(count.rectTransform, 0f, 4f, -2f, -2f);
                count.transform.SetAsLastSibling();
            }

            int percent = Mathf.RoundToInt(Mathf.Clamp01(cell.Integrity) * 100f);
            var tip = rect.gameObject.AddComponent<HoverTooltip>();
            tip.SetText(EconomyCatalog.DecayTip(cell.Good) + "\nCondition " + percent + "%");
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
            originLabel.rectTransform.anchorMax = new Vector2(0.34f, 1f);
            originLabel.rectTransform.offsetMin = new Vector2(4f, 0f);
            originLabel.rectTransform.offsetMax = Vector2.zero;
            nextPlace = Plain(next, "Next", "", UiType.Small, FrontUi.Hours, TextAlignmentOptions.MidlineRight);
            nextPlace.rectTransform.anchorMin = new Vector2(0.34f, 0f);
            nextPlace.rectTransform.anchorMax = Vector2.one;
            nextPlace.rectTransform.offsetMin = Vector2.zero;
            nextPlace.rectTransform.offsetMax = new Vector2(-8f, 0f);

            weatherBadge = FrontUi.Box(canvas, "Weather", new Vector2(WeatherBadgeWidth, 30f));
            RectTransform badge = weatherBadge;
            badge.anchorMin = new Vector2(1f, 1f);
            badge.anchorMax = new Vector2(1f, 1f);
            badge.pivot = new Vector2(1f, 1f);
            FrontUi.HideBarContent(TravelBar, out _, out float badgeRight, out float badgeTop, out float badgeBottom);
            float badgeBand = TravelBar - badgeTop - badgeBottom;
            float badgeY = -(badgeTop + Mathf.Max(0f, (badgeBand - 30f) * 0.5f));
            badge.anchoredPosition = new Vector2(-badgeRight, badgeY);
            badge.sizeDelta = new Vector2(WeatherBadgeWidth, 30f);
            FrontUi.FrameSheet(badge);
            var badgeCanvas = badge.gameObject.AddComponent<Canvas>();
            badgeCanvas.overrideSorting = true;
            badgeCanvas.sortingOrder = 40;
            badgeCanvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1
                | AdditionalCanvasShaderChannels.Normal
                | AdditionalCanvasShaderChannels.Tangent;
            badge.gameObject.AddComponent<GraphicRaycaster>();
            weatherLabel = Plain(badge, "Name", "Day · Clear", UiType.Small, FrontUi.Gold, TextAlignmentOptions.Center);
            Stretch(weatherLabel.rectTransform, 8f, 0f, -8f, 0f);
            weatherLabel.raycastTarget = false;
            weatherLabel.textWrappingMode = TextWrappingModes.NoWrap;
            weatherLabel.overflowMode = TextOverflowModes.Overflow;
            weatherLabel.transform.SetAsLastSibling();
            weatherTip = badge.gameObject.AddComponent<HoverTooltip>();
            weatherTip.SetText(EconomyCatalog.WeatherTip(WeatherKind.Clear));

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

        void BuildControls(RectTransform zone)
        {
            var layout = zone.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            paceButtons[0] = CompactPlate(zone, "Camp", 164f, 60f, () => SetPace(0));
            paceButtons[1] = CompactPlate(zone, "Steady", 164f, 60f, () => SetPace(1));
            forageButton = CompactPlate(zone, "Forage", 140f, 60f, Forage);
            forageButton.gameObject.SetActive(false);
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
            zone.gameObject.AddComponent<RectMask2D>();
            var layout = zone.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(8, 8, 4, 4);
            layout.spacing = 2f;
            layout.childAlignment = TextAnchor.LowerLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            roadLogOlder = RoadLine(zone, "Older");
            roadLogNewer = RoadLine(zone, "Newer");
            PaintRoadLog();
        }

        static TextMeshProUGUI RoadLine(RectTransform parent, string name)
        {
            TextMeshProUGUI text = Plain(parent, name, "", UiType.LogRow, UiType.Cream, TextAlignmentOptions.MidlineLeft);
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Overflow;
            text.enableAutoSizing = true;
            text.fontSizeMin = 16f;
            text.fontSizeMax = UiType.LogRow;
            var fit = text.gameObject.AddComponent<LayoutElement>();
            fit.preferredHeight = 48f;
            fit.flexibleWidth = 1f;
            return text;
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
                return "There's salt spray on the wind.";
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
            float[] scales = { 1f, 2f, 4f, 8f, 0f };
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
