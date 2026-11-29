using System.Collections.Generic;
using System.IO;
using Caravans.FrontDoor;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Caravans.Play
{
    // Editor travel sandbox. It does not start a run and does not retune live travel.
    public sealed class TravelDemo : MonoBehaviour
    {
        // Placeholder rates. Systems will balance them later.
        [SerializeField] float campScroll = 0f;
        [SerializeField] float steadyScroll = 2.8f;
        [SerializeField] float pushScroll = 5.2f;
        [SerializeField] float campFoodPerSecond = 0.005f;
        [SerializeField] float campWaterPerSecond = 0.007f;
        [SerializeField] float steadyFoodPerSecond = 0.014f;
        [SerializeField] float steadyWaterPerSecond = 0.018f;
        [SerializeField] float pushFoodPerSecond = 0.032f;
        [SerializeField] float pushWaterPerSecond = 0.042f;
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

        TravelDemoChart chart;
        TravelDemoView view;
        Camera cam;
        RectTransform canvas;
        RectTransform supply;
        Image foodFill;
        Image waterFill;
        TextMeshProUGUI message;
        TextMeshProUGUI cargoLine;
        TextMeshProUGUI dayLabel;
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
        readonly TextMeshProUGUI[] paceLabels = new TextMeshProUGUI[3];
        int pace = 1;
        float hour = 9.5f;
        float clockSpeed = 0.35f;
        float food = 1f;
        float water = 1f;
        float distance;
        string shownMessage = "";
        string shownCargo = "";
        string notice = "";

        public bool ShotReady { get; private set; }

        void Start()
        {
            FrontUi.EnsureEventSystem();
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
            Time.timeScale = 1f;
            if (bench != null)
            {
                bench.SetOpen(true);
                bench.PaintTime(0);
            }

            if (events != null)
                events.SeedCargo(112, 3);
            shownCargo = null;
            view.ResetTo(chart.SegmentTerrain(distance));
            view.Show(chart, distance, hour, ScrollSpeed());
            RefreshHud();
        }

        float ScrollSpeed()
        {
            if (pace == 0)
                return campScroll;
            if (pace == 2)
                return pushScroll;
            return steadyScroll;
        }

        float FoodRate()
        {
            if (pace == 0)
                return campFoodPerSecond;
            if (pace == 2)
                return pushFoodPerSecond;
            return steadyFoodPerSecond;
        }

        float WaterRate()
        {
            if (pace == 0)
                return campWaterPerSecond;
            if (pace == 2)
                return pushWaterPerSecond;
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
            if (foodFill != null)
                foodFill.fillAmount = food;
            if (waterFill != null)
                waterFill.fillAmount = water;
            string line = SupplyLine();
            string cargo = events != null ? events.CargoLine() : "";
            bool changed = false;
            if (message != null && line != shownMessage)
            {
                shownMessage = line;
                message.text = line;
                changed = true;
            }

            if (cargoLine != null && cargo != shownCargo)
            {
                shownCargo = cargo;
                cargoLine.text = cargo;
                changed = true;
            }

            if (changed && supply != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(supply);
        }

        void BuildHud()
        {
            var bar = FrontUi.Box(canvas, "DebugBar", new Vector2(1920f, 96f));
            bar.anchorMin = new Vector2(0f, 1f);
            bar.anchorMax = new Vector2(1f, 1f);
            bar.pivot = new Vector2(0.5f, 1f);
            bar.anchoredPosition = Vector2.zero;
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

            supply = FrontUi.Box(canvas, "Supplies", new Vector2(720f, 220f));
            supply.anchorMin = new Vector2(0.5f, 0f);
            supply.anchorMax = new Vector2(0.5f, 0f);
            supply.pivot = new Vector2(0.5f, 0f);
            supply.anchoredPosition = new Vector2(0f, 24f);
            var supplyBack = supply.gameObject.AddComponent<Image>();
            supplyBack.color = new Color(0.08f, 0.05f, 0.03f, 0.82f);
            supplyBack.raycastTarget = false;
            var supplyLayout = supply.gameObject.AddComponent<VerticalLayoutGroup>();
            supplyLayout.padding = new RectOffset(16, 16, 14, 14);
            supplyLayout.spacing = 8f;
            supplyLayout.childAlignment = TextAnchor.UpperCenter;
            supplyLayout.childControlWidth = true;
            supplyLayout.childControlHeight = true;
            supplyLayout.childForceExpandWidth = true;
            supplyLayout.childForceExpandHeight = false;
            var supplyFit = supply.gameObject.AddComponent<ContentSizeFitter>();
            supplyFit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            supplyFit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var supplyWidth = supply.gameObject.AddComponent<LayoutElement>();
            supplyWidth.preferredWidth = 720f;

            foodFill = Bar(supply, "FOOD", new Color(0.75f, 0.16f, 0.12f, 1f));
            waterFill = Bar(supply, "WATER", new Color(0.20f, 0.45f, 0.82f, 1f));
            var paces = FrontUi.Box(supply, "Paces", new Vector2(400f, 52f));
            var paceFit = paces.gameObject.AddComponent<LayoutElement>();
            paceFit.preferredHeight = 52f;
            paceFit.preferredWidth = 400f;
            var paceRow = paces.gameObject.AddComponent<HorizontalLayoutGroup>();
            paceRow.spacing = 8f;
            paceRow.childAlignment = TextAnchor.MiddleCenter;
            paceRow.childControlWidth = true;
            paceRow.childControlHeight = true;
            paceRow.childForceExpandWidth = true;
            paceRow.childForceExpandHeight = false;
            paceLabels[0] = PaceButton(paces, "Camp", 0);
            paceLabels[1] = PaceButton(paces, "Steady", 1);
            paceLabels[2] = PaceButton(paces, "Push", 2);
            message = Plain(supply, "SupplyMessage", "", UiType.Body, FrontUi.Gold, TextAlignmentOptions.Center);
            var messageFit = message.rectTransform.gameObject.AddComponent<LayoutElement>();
            messageFit.preferredHeight = 36f;
            messageFit.preferredWidth = 400f;
            cargoLine = Plain(supply, "CargoLine", "", UiType.Small, UiType.Cream, TextAlignmentOptions.Center);
            cargoLine.textWrappingMode = TextWrappingModes.NoWrap;
            var cargoFit = cargoLine.rectTransform.gameObject.AddComponent<LayoutElement>();
            cargoFit.preferredHeight = 36f;
            cargoFit.preferredWidth = 400f;
            PaintPace();
            if (events != null)
                events.BuildCard(canvas);
            bench = new TravelDemoBench();
            bench.Build(this, canvas, bar);
            BuildFade();
            PlaceFade();
            RefreshHud();
        }

        Image Bar(RectTransform parent, string caption, Color fill)
        {
            var row = FrontUi.Box(parent, caption, new Vector2(400f, 28f));
            var fit = row.gameObject.AddComponent<LayoutElement>();
            fit.preferredHeight = 28f;
            fit.preferredWidth = 400f;
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 10f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            var label = Plain(row, "Caption", caption, UiType.Small, UiType.Cream, TextAlignmentOptions.MidlineLeft);
            var labelFit = label.rectTransform.gameObject.AddComponent<LayoutElement>();
            labelFit.preferredWidth = 84f;
            labelFit.preferredHeight = 28f;
            var track = FrontUi.Box(row, "Track", new Vector2(280f, 18f));
            var trackFit = track.gameObject.AddComponent<LayoutElement>();
            trackFit.preferredWidth = 280f;
            trackFit.preferredHeight = 18f;
            trackFit.flexibleWidth = 1f;
            var trackImage = track.gameObject.AddComponent<Image>();
            trackImage.color = new Color(0.16f, 0.12f, 0.09f, 1f);
            trackImage.raycastTarget = false;
            var fillRect = FrontUi.Box(track, "Fill", new Vector2(280f, 18f));
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            var fillImage = fillRect.gameObject.AddComponent<Image>();
            fillImage.color = fill;
            fillImage.raycastTarget = false;
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Horizontal;
            fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImage.fillAmount = 1f;
            fillImage.sprite = TrackSprite();
            return fillImage;
        }

        TextMeshProUGUI PaceButton(RectTransform parent, string caption, int index)
        {
            var rect = FrontUi.Box(parent, caption, new Vector2(120f, 48f));
            var fit = rect.gameObject.AddComponent<LayoutElement>();
            fit.preferredWidth = 120f;
            fit.preferredHeight = 48f;
            fit.flexibleWidth = 1f;
            var image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(0.16f, 0.11f, 0.07f, 1f);
            var label = Plain(rect, "Text", caption, UiType.Tab, UiType.Cream, TextAlignmentOptions.Center);
            Stretch(label.rectTransform);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.None;
            int captured = index;
            button.onClick.AddListener(delegate { SetPace(captured); });
            return label;
        }

        internal void SetPace(int index)
        {
            pace = index;
            PaintPace();
        }

        void PaintPace()
        {
            for (int i = 0; i < paceLabels.Length; i++)
            {
                if (paceLabels[i] != null)
                    paceLabels[i].color = i == pace ? FrontUi.Gold : UiType.Cream;
            }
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
                    "campScroll", "steadyScroll", "pushScroll",
                    "campFoodPerSecond", "campWaterPerSecond",
                    "steadyFoodPerSecond", "steadyWaterPerSecond",
                    "pushFoodPerSecond", "pushWaterPerSecond",
                    "barStep", "fullBarDays", "fullWaterLitres", "fullRationKg",
                    "cargoSpace", "fadeOutSeconds", "cardHoldSeconds", "fadeInSeconds", "pickerCooldownSeconds", "autoEvents");
                campScroll = tuning.campScroll;
                steadyScroll = tuning.steadyScroll;
                pushScroll = tuning.pushScroll;
                campFoodPerSecond = tuning.campFoodPerSecond;
                campWaterPerSecond = tuning.campWaterPerSecond;
                steadyFoodPerSecond = tuning.steadyFoodPerSecond;
                steadyWaterPerSecond = tuning.steadyWaterPerSecond;
                pushFoodPerSecond = tuning.pushFoodPerSecond;
                pushWaterPerSecond = tuning.pushWaterPerSecond;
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
            row.anchoredPosition = new Vector2(0f, -96f);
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
            fadeRoot.offsetMin = Vector2.zero;
            fadeRoot.offsetMax = Vector2.zero;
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
            if (supply != null)
                supply.SetSiblingIndex(0);
            if (fadeRoot != null)
                fadeRoot.SetSiblingIndex(1);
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
            Time.timeScale = scales[index];
            if (bench != null)
                bench.PaintTime(index);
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
            public float campFoodPerSecond;
            public float campWaterPerSecond;
            public float steadyFoodPerSecond;
            public float steadyWaterPerSecond;
            public float pushFoodPerSecond;
            public float pushWaterPerSecond;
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
