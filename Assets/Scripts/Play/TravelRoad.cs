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
        // the panel, over the picture that stays visible.
        const float CameraBand = 152f;
        const float PanelHeight = 180f;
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
        RectTransform routeNames;
        readonly List<TravelDemoChart.Leg> legs = new List<TravelDemoChart.Leg>();
        readonly List<TextMeshProUGUI> legLabels = new List<TextMeshProUGUI>();
        readonly List<Image> routeTicks = new List<Image>();
        int routeStamp = -2;
        bool forwardStamp = true;
        string overrideStamp = "";
        readonly Button[] paceButtons = new Button[4];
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
        string shownCargo = "";
        string notice = "";
        bool live;
        bool liveChrome;
        bool platesSynced;
        bool spentSeen;
        static bool pendingLive;
        CaravanSession boundSession;
        int liveUsed;
        string liveLine = "";

        public bool OpeningShown
        {
            get { return live && view != null && !string.IsNullOrEmpty(view.ShownTerrain); }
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

        public void BindSession(CaravanSession session, TravelDemoChart bound)
        {
            live = true;
            pendingLive = false;
            boundSession = session;
            if (boundSession != null && boundSession.ChosenPace == RoadPace.Rush && boundSession.PushHours <= 0.00001f)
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

            string cargo = liveLine ?? "";
            if (cargoLine != null && cargo != shownCargo)
            {
                shownCargo = cargo;
                cargoLine.text = cargo;
            }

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
                return "The food and the water are gone.";
            if (food <= 0f)
                return "The food is gone.";
            if (water <= 0f)
                return "The water is gone.";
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

            if (index == 2)
            {
                if (boundSession.TryPush())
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
            DisplayFrame.SetFrame(cam, new Rect(0f, CameraBand / 1080f, 1f, (1080f - CameraBand - TopInset) / 1080f));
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
            if (chart != null && boundSession != null)
            {
                distance = Mathf.Min(boundSession.LegProgress, 0.999f) * chart.WorldLength;
                view.SetMountTier(boundSession.MerchantMountTier);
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
            for (int n = 0; n < 4; n++)
            {
                string line = boundSession.TakeRoadLine();
                if (string.IsNullOrEmpty(line))
                    break;
                LogRoad(line);
            }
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

        void SyncPlates()
        {
            if (!platesSynced)
            {
                platesSynced = true;
                WirePlates();
            }

            PaintSessionPace();
            WatchSpent();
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
            BindPlate(paceButtons[2], () => SetPace(2));
            BindPlate(forageButton, Forage);
            BindPlate(fastButton, ToggleFast);
            PaintSpeed();
        }

        void WatchSpent()
        {
            if (boundSession == null)
                return;
            bool spent = boundSession.Spent;
            if (spent && !spentSeen)
            {
                LogRoad("The hours are spent.");
                if (timeIndex == 2)
                    SetTimeIndex(0);
            }

            spentSeen = spent;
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
            else if (boundSession.PushHours > 0.0001f)
                shown = 2;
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

            Button push = paceButtons.Length > 2 ? paceButtons[2] : null;
            if (push == null)
                return;
            bool running = boundSession.PushHours > 0.0001f;
            push.interactable = running || boundSession.CanPush();
            if (push.interactable)
                return;
            ButtonSkin.SetChosen(push, false);
            TextMeshProUGUI pushLabel = push.GetComponentInChildren<TextMeshProUGUI>();
            if (pushLabel != null)
                pushLabel.color = ButtonSkin.LabelDisabled;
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
            RectTransform row = BarRow(parent, "Cargo", 20f);
            ApprovedArt art = ApprovedArt.Load();
            HudIcon(row, art != null ? art.iconCapacity : null, 32f);
            TextMeshProUGUI title = Plain(row, "Caption", "Cargo", UiType.Small, UiType.Cream, TextAlignmentOptions.MidlineLeft);
            var titleFit = title.gameObject.AddComponent<LayoutElement>();
            titleFit.preferredWidth = 78f;
            titleFit.preferredHeight = 18f;
            cargoLine = Plain(row, "CargoLine", "", UiType.Small, UiType.Cream, TextAlignmentOptions.MidlineLeft);
            cargoLine.textWrappingMode = TextWrappingModes.NoWrap;
            cargoLine.overflowMode = TextOverflowModes.Ellipsis;
            var lineFit = cargoLine.gameObject.AddComponent<LayoutElement>();
            lineFit.flexibleWidth = 1f;
            lineFit.preferredHeight = 18f;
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
            nextPlace.rectTransform.offsetMax = new Vector2(-188f, 0f);

            RectTransform badge = FrontUi.Box(next, "Weather", new Vector2(176f, 26f));
            badge.anchorMin = new Vector2(1f, 0.5f);
            badge.anchorMax = new Vector2(1f, 0.5f);
            badge.pivot = new Vector2(1f, 0.5f);
            badge.anchoredPosition = new Vector2(-4f, 0f);
            badge.sizeDelta = new Vector2(176f, 26f);
            FrontUi.FrameSheet(badge);
            weatherLabel = Plain(badge, "Name", "Clear", UiType.Small, FrontUi.Gold, TextAlignmentOptions.Center);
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
            paceButtons[2] = CompactPlate(zone, "Push", 164f, 60f, () => SetPace(2));
            paceButtons[2].gameObject.AddComponent<PushTip>();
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
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Truncate;
            var fit = text.gameObject.AddComponent<LayoutElement>();
            fit.preferredHeight = 28f;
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
            if (boundSession != null)
                kind = boundSession.WeatherAt(boundSession.CaravanPoint);
            weatherLabel.text = kind.ToString();
            if (weatherTip != null)
                weatherTip.SetText(EconomyCatalog.WeatherTip(kind));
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

        sealed class PushTip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
        {
            const string Line = "Push: 1 action point. Travel faster for three hours.";
            GameObject tip;

            void Awake()
            {
                var rect = FrontUi.Box((RectTransform)transform, "Tip", new Vector2(640f, 36f));
                var ignore = rect.gameObject.AddComponent<LayoutElement>();
                ignore.ignoreLayout = true;
                rect.anchorMin = new Vector2(0.5f, 1f);
                rect.anchorMax = new Vector2(0.5f, 1f);
                rect.pivot = new Vector2(0.5f, 0f);
                rect.anchoredPosition = new Vector2(0f, 8f);
                rect.sizeDelta = new Vector2(640f, 36f);
                TextMeshProUGUI label = Plain(rect, "Line", Line, UiType.Small, FrontUi.Gold, TextAlignmentOptions.Center);
                Stretch(label.rectTransform);
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.overflowMode = TextOverflowModes.Overflow;
                tip = rect.gameObject;
                tip.SetActive(false);
            }

            public void OnPointerEnter(PointerEventData eventData)
            {
                if (tip != null)
                    tip.SetActive(true);
            }

            public void OnPointerExit(PointerEventData eventData)
            {
                if (tip != null)
                    tip.SetActive(false);
            }
        }
    }
}
