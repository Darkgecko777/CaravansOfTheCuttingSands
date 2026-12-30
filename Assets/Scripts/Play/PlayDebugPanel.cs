#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using System.Globalization;
using Caravans.FrontDoor;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Caravans.Play
{
    // Play canvases are overlay, so this panel is a plain runtime canvas above them.
    // It is not stored in a scene. Release players do not compile this file.
    public sealed class PlayDebugPanel : MonoBehaviour
    {
        const float PanelWidth = 440f;
        static readonly float[] Speeds = { 0.25f, 0.5f, 1f, 2f, 4f, 8f, 0f };
        static readonly string[] SpeedLabels = { "0.25", "0.5", "1", "2", "4", "8", "Pause" };
        static readonly Color Ink = new Color(0.07f, 0.05f, 0.04f, 0.94f);
        static readonly Color ButtonFace = new Color(0.20f, 0.15f, 0.11f, 1f);
        static readonly Color ButtonHot = new Color(0.55f, 0.42f, 0.22f, 1f);
        static readonly Color FieldFace = new Color(0.14f, 0.10f, 0.07f, 1f);
        static readonly Color Cream = new Color(0.93f, 0.88f, 0.78f, 1f);
        static readonly Color Header = new Color(0.86f, 0.78f, 0.58f, 1f);

        static PlayDebugPanel live;
        static Sprite white;

        public static float TickScale { get; private set; } = 1f;

        public static bool IsOpen
        {
            get { return live != null && live.open; }
        }

        PlayPresenter host;
        CaravanSession session;
        Canvas canvas;
        GraphicRaycaster raycaster;
        bool open;
        TMP_FontAsset font;
        TextMeshProUGUI readout;
        TextMeshProUGUI consequencesLabel;
        TextMeshProUGUI suppressLabel;
        TextMeshProUGUI terrainLabel;
        TextMeshProUGUI encounterLabel;
        TextMeshProUGUI placeLabel;
        Button nextButton;
        Button terrainButton;
        Button teleportButton;
        Button placeButton;
        Button[] speedButtons;
        Image[] speedFaces;
        TMP_InputField waterInput;
        TMP_InputField rationInput;
        TMP_InputField coinInput;
        TMP_InputField hourInput;
        TMP_InputField rankInput;
        TMP_InputField pieceInput;
        RectTransform terrainList;
        RectTransform encounterList;
        RectTransform placeList;
        readonly List<TravelDemoChart.Leg> legs = new List<TravelDemoChart.Leg>();
        string terrainSig = "";
        int terrainIndex;
        int encounterIndex;
        int placeIndex;
        string[] encounterIds = new string[0];

        public static void Spawn(PlayPresenter presenter, CaravanSession bound)
        {
            TickScale = 1f;
            if (presenter == null || bound == null)
                return;
            var go = new GameObject("PlayDebugPanel");
            go.transform.SetParent(presenter.transform, false);
            var panel = go.AddComponent<PlayDebugPanel>();
            panel.host = presenter;
            panel.session = bound;
            panel.Build();
        }

        public static void OpenForShot()
        {
            if (live != null)
                live.SetOpen(true);
        }

        public static void ResetTickScale()
        {
            TickScale = 1f;
        }

        void OnEnable()
        {
            live = this;
        }

        void OnDisable()
        {
            if (live == this)
                live = null;
        }

        void OnDestroy()
        {
            if (live == this)
                live = null;
            TickScale = 1f;
        }

        void Update()
        {
            if (PressedF1())
                SetOpen(!open);
            if (!open || session == null)
                return;
            Paint();
        }

        static bool PressedF1()
        {
            Keyboard keyboard = Keyboard.current;
            return keyboard != null && keyboard.f1Key.wasPressedThisFrame;
        }

        void SetOpen(bool value)
        {
            open = value;
            if (canvas != null)
                canvas.enabled = value;
            if (raycaster != null)
                raycaster.enabled = value;
            if (!value)
                ReleaseTyping();
        }

        void ReleaseTyping()
        {
            Release(waterInput);
            Release(rationInput);
            Release(coinInput);
            Release(hourInput);
            Release(rankInput);
            Release(pieceInput);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
        }

        static void Release(TMP_InputField field)
        {
            if (field != null && field.isFocused)
                field.DeactivateInputField();
        }

        void Build()
        {
            font = FrontArt.Regular();
            var root = new GameObject("DebugCanvas", typeof(RectTransform));
            root.transform.SetParent(transform, false);
            canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200;
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1
                | AdditionalCanvasShaderChannels.Normal
                | AdditionalCanvasShaderChannels.Tangent;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            raycaster = root.AddComponent<GraphicRaycaster>();

            var panel = NewRect("Panel", root.transform);
            panel.anchorMin = new Vector2(1f, 0f);
            panel.anchorMax = new Vector2(1f, 1f);
            panel.pivot = new Vector2(1f, 0.5f);
            panel.offsetMin = new Vector2(-12f - PanelWidth, 164f);
            panel.offsetMax = new Vector2(-12f, -88f);
            var back = panel.gameObject.AddComponent<Image>();
            back.sprite = White();
            back.color = Ink;
            back.raycastTarget = true;

            var scroll = NewRect("Scroll", panel);
            Stretch(scroll);
            var scrollRect = scroll.gameObject.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 28f;

            var viewport = NewRect("Viewport", scroll);
            Stretch(viewport);
            var viewportImage = viewport.gameObject.AddComponent<Image>();
            viewportImage.sprite = White();
            viewportImage.color = new Color(1f, 1f, 1f, 0.01f);
            viewportImage.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();

            var content = NewRect("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, 0f);
            var column = content.gameObject.AddComponent<VerticalLayoutGroup>();
            column.padding = new RectOffset(10, 10, 10, 10);
            column.spacing = 4f;
            column.childAlignment = TextAnchor.UpperCenter;
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;
            var fit = content.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scrollRect.viewport = viewport;
            scrollRect.content = content;

            var titleRow = Row(content, "Title", 36f);
            AddLabel(titleRow, "Debug  ·  F1", 20f, Header, TextAlignmentOptions.MidlineLeft);
            AddButton(titleRow, "Close", 88f, delegate { SetOpen(false); });

            readout = AddBlock(content, "Readout", 260f);

            AddHeader(content, "Travel");
            nextButton = AddButton(content, "Next segment", 0f, NextSegment);
            AddWeatherButtons(content);
            var terrainRow = Row(content, "TerrainRow", 36f);
            terrainButton = AddButton(terrainRow, "Terrain", 0f, ToggleTerrainList);
            terrainLabel = terrainButton.GetComponentInChildren<TextMeshProUGUI>();
            terrainList = ListRoot(content, "TerrainList");
            var speeds = Row(content, "Speeds", 36f);
            speedButtons = new Button[Speeds.Length];
            speedFaces = new Image[Speeds.Length];
            for (int i = 0; i < Speeds.Length; i++)
            {
                int captured = i;
                speedButtons[i] = AddButton(speeds, SpeedLabels[i], 0f, delegate { SetSpeed(captured); });
                speedFaces[i] = speedButtons[i].GetComponent<Image>();
            }

            var clockRow = Row(content, "Clock", 36f);
            AddButton(clockRow, "Dawn", 0f, delegate { SkipToMark(EconomyRates.MorningHour); });
            AddButton(clockRow, "Dusk", 0f, delegate { SkipToMark(EconomyRates.NightHour); });
            AddButton(clockRow, "Set hour", 0f, ApplyHour);
            hourInput = AddField(content, "Hour", TMP_InputField.ContentType.DecimalNumber);
            consequencesLabel = AddButton(content, "Consequences off", 0f, ToggleConsequences).GetComponentInChildren<TextMeshProUGUI>();
            var encounterButton = AddButton(content, "Encounter", 0f, ToggleEncounterList);
            encounterLabel = encounterButton.GetComponentInChildren<TextMeshProUGUI>();
            encounterList = ListRoot(content, "EncounterList");
            BuildEncounterList();
            var fireRow = Row(content, "Fire", 36f);
            AddButton(fireRow, "Fire", 0f, FireEncounter);
            suppressLabel = AddButton(fireRow, "Suppress: off", 0f, ToggleSuppress).GetComponentInChildren<TextMeshProUGUI>();

            AddHeader(content, "Supplies and money");
            waterInput = FieldRow(content, "Water", "Set", TMP_InputField.ContentType.DecimalNumber, ApplyWater);
            rationInput = FieldRow(content, "Rations", "Set", TMP_InputField.ContentType.DecimalNumber, ApplyRations);
            coinInput = FieldRow(content, "Coin", "Set", TMP_InputField.ContentType.IntegerNumber, ApplyCoin);
            var kitRow = Row(content, "Kit", 36f);
            AddButton(kitRow, "Refill kit", 0f, RefillKit);
            AddButton(kitRow, "Empty kit", 0f, EmptyKit);
            var cargoRow = Row(content, "Cargo", 36f);
            AddButton(cargoRow, "Clear cargo", 0f, delegate { session.DebugClearCargo(); });
            AddButton(cargoRow, "Add cargo", 0f, delegate { session.DebugAddRandomCargo(); });
            AddButton(cargoRow, "Fill hold", 0f, FillHold);

            AddHeader(content, "World");
            var skipRow = Row(content, "Skip", 36f);
            AddButton(skipRow, "+1 hour", 0f, delegate { session.AdvanceHours(1f); });
            AddButton(skipRow, "+1 day", 0f, delegate { session.AdvanceHours(EconomyRates.DayHours); });
            AddButton(skipRow, "+3 days", 0f, delegate { session.AdvanceHours(EconomyRates.DayHours * 3f); });
            placeButton = AddButton(content, "Town", 0f, TogglePlaceList);
            placeLabel = placeButton.GetComponentInChildren<TextMeshProUGUI>();
            placeList = ListRoot(content, "PlaceList");
            BuildPlaceList();
            teleportButton = AddButton(content, "Teleport", 0f, Teleport);

            AddHeader(content, "Progress");
            rankInput = FieldRow(content, "Rank", "Set rank", TMP_InputField.ContentType.IntegerNumber, ApplyRank);
            pieceInput = FieldRow(content, "Pieces", "Grant", TMP_InputField.ContentType.IntegerNumber, ApplyPieces);

            SetOpen(false);
        }

        void Paint()
        {
            bool road = host != null && host.OnTravelSceneRoad;
            if (host != null)
                host.CopyRouteLegs(legs);
            else
                legs.Clear();
            if (terrainIndex >= legs.Count)
                terrainIndex = 0;
            bool canStep = road && legs.Count > 0;
            if (nextButton != null)
                nextButton.interactable = canStep;
            if (terrainButton != null)
                terrainButton.interactable = canStep;
            if (!canStep && terrainList != null && terrainList.gameObject.activeSelf)
                terrainList.gameObject.SetActive(false);
            RebuildTerrainList();
            if (terrainLabel != null)
                terrainLabel.text = canStep ? (terrainIndex + 1) + "  " + legs[terrainIndex].terrain : "Terrain";
            PaintSpeeds();
            if (consequencesLabel != null)
                consequencesLabel.text = session.TravelConsequences ? "Consequences on" : "Consequences off";
            if (suppressLabel != null)
                suppressLabel.text = session.SuppressEncounters ? "Suppress: on" : "Suppress: off";
            if (encounterLabel != null)
            {
                string id = encounterIndex >= 0 && encounterIndex < encounterIds.Length ? encounterIds[encounterIndex] : "";
                encounterLabel.text = string.IsNullOrEmpty(id) ? "Encounter" : id;
            }
            bool docked = !session.Traveling;
            if (teleportButton != null)
                teleportButton.interactable = docked;
            if (placeButton != null)
                placeButton.interactable = docked;
            if (!docked && placeList != null && placeList.gameObject.activeSelf)
                placeList.gameObject.SetActive(false);
            if (placeLabel != null && placeIndex >= 0 && placeIndex < WorldIds.PlaceCount)
                placeLabel.text = CaravanSession.PlaceName((PlaceId)placeIndex);
            ShowNumber(waterInput, session.WaterLitres.ToString("0.##", CultureInfo.InvariantCulture));
            ShowNumber(rationInput, session.RationKg.ToString("0.##", CultureInfo.InvariantCulture));
            ShowNumber(coinInput, session.Coin.ToString(CultureInfo.InvariantCulture));
            ShowNumber(hourInput, session.Hour.ToString("0.##", CultureInfo.InvariantCulture));
            ShowNumber(rankInput, session.GetKharunRank().ToString(CultureInfo.InvariantCulture));
            ShowNumber(pieceInput, session.OwnedMapPieces.ToString(CultureInfo.InvariantCulture));
            if (readout != null)
            {
                readout.text = session.BoundLabel()
                    + "\n" + WorldClock.Format(session.Day, session.Hour) + "   " + session.Hour.ToString("0.00", CultureInfo.InvariantCulture)
                    + "\nWater " + session.WaterLitres.ToString("0.0", CultureInfo.InvariantCulture) + " / " + session.KitWaterCapacity.ToString("0.0", CultureInfo.InvariantCulture)
                    + "\nRations " + session.RationKg.ToString("0.0", CultureInfo.InvariantCulture) + " / " + session.KitRationCapacity.ToString("0.0", CultureInfo.InvariantCulture)
                    + "\nCoin " + session.Coin.ToString(CultureInfo.InvariantCulture)
                    + "\nCargo " + session.CargoSpace() + " / " + session.CargoSpaceCap
                    + "\n" + (session.TravelConsequences ? "Consequences on" : "Consequences off")
                    + "\n" + session.StandingLine()
                    + "\nMap pieces " + session.OwnedMapPieces;
            }
        }

        void PaintSpeeds()
        {
            if (speedFaces == null)
                return;
            for (int i = 0; i < speedFaces.Length; i++)
            {
                if (speedFaces[i] == null)
                    continue;
                bool on = Mathf.Abs(TickScale - Speeds[i]) <= 0.001f;
                speedFaces[i].color = on ? ButtonHot : ButtonFace;
            }
        }

        void SetSpeed(int index)
        {
            if (index < 0 || index >= Speeds.Length)
                return;
            TickScale = Speeds[index];
            PaintSpeeds();
        }

        void NextSegment()
        {
            if (session == null || legs.Count == 0 || host == null || !host.OnTravelSceneRoad)
                return;
            float t = session.LegProgress;
            int current = legs.Count - 1;
            for (int i = 0; i < legs.Count; i++)
            {
                if (t < legs[i].end - 0.0001f)
                {
                    current = i;
                    break;
                }
            }

            int next = current + 1;
            if (next >= legs.Count)
                next = 0;
            terrainIndex = next;
            session.DebugSetProgress(legs[next].start);
        }

        void ToggleTerrainList()
        {
            if (terrainList == null || terrainButton == null || !terrainButton.interactable)
                return;
            bool show = !terrainList.gameObject.activeSelf;
            CloseLists();
            terrainList.gameObject.SetActive(show);
        }

        void RebuildTerrainList()
        {
            if (terrainList == null)
                return;
            string sig = "";
            for (int i = 0; i < legs.Count; i++)
                sig += i + ":" + legs[i].terrain + ";";
            if (sig == terrainSig)
                return;
            terrainSig = sig;
            bool shown = terrainList.gameObject.activeSelf;
            ClearChildren(terrainList);
            for (int i = 0; i < legs.Count; i++)
            {
                int captured = i;
                string caption = (i + 1) + "  " + legs[i].terrain;
                AddButton(terrainList, caption, 0f, delegate { PickTerrain(captured); });
            }

            terrainList.gameObject.SetActive(shown && legs.Count > 0);
        }

        void PickTerrain(int index)
        {
            if (session == null || index < 0 || index >= legs.Count)
                return;
            terrainIndex = index;
            session.DebugSetProgress(legs[index].start);
            if (terrainList != null)
                terrainList.gameObject.SetActive(false);
        }

        void BuildEncounterList()
        {
            EncounterCards.EnsureLoaded();
            IReadOnlyList<EncounterCard> cards = EncounterCards.All;
            encounterIds = new string[cards.Count];
            for (int i = 0; i < cards.Count; i++)
            {
                EncounterCard card = cards[i];
                string id = card == null || string.IsNullOrEmpty(card.id) ? "" : card.id;
                string title = card == null || string.IsNullOrEmpty(card.title) ? id : card.title;
                encounterIds[i] = id;
                int captured = i;
                string caption = string.IsNullOrEmpty(title) || title == id ? id : id + "  " + title;
                AddButton(encounterList, caption, 0f, delegate { PickEncounter(captured); });
            }
        }

        void PickEncounter(int index)
        {
            if (index < 0 || index >= encounterIds.Length)
                return;
            encounterIndex = index;
            if (encounterList != null)
                encounterList.gameObject.SetActive(false);
        }

        void ToggleEncounterList()
        {
            if (encounterList == null)
                return;
            bool show = !encounterList.gameObject.activeSelf;
            CloseLists();
            encounterList.gameObject.SetActive(show);
        }

        void FireEncounter()
        {
            if (session == null || encounterIndex < 0 || encounterIndex >= encounterIds.Length)
                return;
            string id = encounterIds[encounterIndex];
            if (string.IsNullOrEmpty(id))
                return;
            session.OpenEncounter(id);
        }

        void BuildPlaceList()
        {
            for (int i = 0; i < WorldIds.PlaceCount; i++)
            {
                int captured = i;
                AddButton(placeList, CaravanSession.PlaceName((PlaceId)i), 0f, delegate { PickPlace(captured); });
            }
        }

        void PickPlace(int index)
        {
            if (index < 0 || index >= WorldIds.PlaceCount)
                return;
            placeIndex = index;
            if (placeList != null)
                placeList.gameObject.SetActive(false);
        }

        void TogglePlaceList()
        {
            if (placeList == null || placeButton == null || !placeButton.interactable)
                return;
            bool show = !placeList.gameObject.activeSelf;
            CloseLists();
            placeList.gameObject.SetActive(show);
        }

        void AddWeatherButtons(RectTransform content)
        {
            AddHeader(content, "Weather");
            AddButton(content, "Re-roll forecasts", 0f, delegate
            {
                if (session != null)
                    session.DebugRerollForecasts();
            });
            AddButton(content, "Re-roll weather now", 0f, delegate
            {
                if (session != null)
                    session.DebugRerollWeather();
            });
            AddWeatherKindRow(content, WeatherKind.Clear);
            AddWeatherKindRow(content, WeatherKind.Heat);
            AddWeatherKindRow(content, WeatherKind.Wind);
            AddWeatherKindRow(content, WeatherKind.Sandstorm);
            AddWeatherKindRow(content, WeatherKind.Fog);
        }

        void AddWeatherKindRow(RectTransform content, WeatherKind kind)
        {
            var row = Row(content, kind + "Row", 36f);
            WeatherKind captured = kind;
            AddButton(row, Climate.Name(kind) + " light", 0f, delegate
            {
                if (session != null)
                    session.DebugSetWeather(captured, false);
            });
            if (kind == WeatherKind.Clear)
                return;
            AddButton(row, Climate.Name(kind) + " heavy", 0f, delegate
            {
                if (session != null)
                    session.DebugSetWeather(captured, true);
            });
        }

        void CloseLists()
        {
            if (terrainList != null)
                terrainList.gameObject.SetActive(false);
            if (encounterList != null)
                encounterList.gameObject.SetActive(false);
            if (placeList != null)
                placeList.gameObject.SetActive(false);
        }

        void Teleport()
        {
            if (session == null || session.Traveling)
                return;
            if (placeIndex < 0 || placeIndex >= WorldIds.PlaceCount)
                return;
            session.ShotDockAt((PlaceId)placeIndex);
            if (host != null)
                host.OpenGates();
        }

        void ToggleConsequences()
        {
            if (session == null)
                return;
            session.TravelConsequences = !session.TravelConsequences;
        }

        void ToggleSuppress()
        {
            if (session == null)
                return;
            session.SuppressEncounters = !session.SuppressEncounters;
        }

        void SkipToMark(int mark)
        {
            if (session == null)
                return;
            float day = EconomyRates.DayHours;
            if (day <= 0.0001f)
                return;
            float hour = session.Hour;
            float delta;
            if (Mathf.Abs(hour - mark) <= 0.0001f)
                delta = day;
            else if (hour < mark)
                delta = mark - hour;
            else
                delta = day - hour + mark;
            session.AdvanceHours(delta);
        }

        void ApplyHour()
        {
            if (session == null || hourInput == null)
                return;
            float target;
            if (!float.TryParse(hourInput.text, NumberStyles.Float, CultureInfo.InvariantCulture, out target))
                return;
            float day = EconomyRates.DayHours;
            if (day <= 0.0001f)
                return;
            target = Mathf.Repeat(target, day);
            float delta = target - session.Hour;
            if (delta < -0.0001f)
                delta += day;
            if (delta > 0.0001f)
                session.AdvanceHours(delta);
        }

        void ApplyWater()
        {
            if (session == null || waterInput == null)
                return;
            float water;
            if (!float.TryParse(waterInput.text, NumberStyles.Float, CultureInfo.InvariantCulture, out water))
                return;
            session.DebugSetKit(water, session.RationKg);
        }

        void ApplyRations()
        {
            if (session == null || rationInput == null)
                return;
            float rations;
            if (!float.TryParse(rationInput.text, NumberStyles.Float, CultureInfo.InvariantCulture, out rations))
                return;
            session.DebugSetKit(session.WaterLitres, rations);
        }

        void ApplyCoin()
        {
            if (session == null || coinInput == null)
                return;
            int coin;
            if (!int.TryParse(coinInput.text, NumberStyles.Integer, CultureInfo.InvariantCulture, out coin))
                return;
            session.DebugSetCoin(coin);
        }

        void RefillKit()
        {
            if (session == null)
                return;
            session.DebugSetKit(session.KitWaterCapacity, session.KitRationCapacity);
        }

        void EmptyKit()
        {
            if (session == null)
                return;
            session.DebugSetKit(0f, 0f);
        }

        void FillHold()
        {
            if (session == null)
                return;
            int guard = 0;
            while (session.DebugAddRandomCargo() && guard < 64)
                guard++;
        }

        void ApplyRank()
        {
            if (session == null || rankInput == null)
                return;
            int rank;
            if (!int.TryParse(rankInput.text, NumberStyles.Integer, CultureInfo.InvariantCulture, out rank))
                return;
            int cap = EconomyRates.StandingCap;
            if (rank < 0)
                rank = 0;
            if (rank > cap)
                rank = cap;
            session.SetKharunPoints(rank * EconomyRates.StandingPointsPerRank);
        }

        void ApplyPieces()
        {
            if (session == null || pieceInput == null)
                return;
            int count;
            if (!int.TryParse(pieceInput.text, NumberStyles.Integer, CultureInfo.InvariantCulture, out count))
                return;
            if (count < 0)
                count = 0;
            if (count > 6)
                count = 6;
            session.ShotOwnPieces(count, true);
        }

        static void ShowNumber(TMP_InputField field, string text)
        {
            if (field == null || field.isFocused || field.text == text)
                return;
            field.SetTextWithoutNotify(text);
        }

        RectTransform Row(RectTransform parent, string name, float height)
        {
            var rect = NewRect(name, parent);
            var element = rect.gameObject.AddComponent<LayoutElement>();
            element.preferredHeight = height;
            element.minHeight = height;
            var row = rect.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 6f;
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = true;
            row.childForceExpandHeight = true;
            return rect;
        }

        RectTransform ListRoot(RectTransform parent, string name)
        {
            var rect = NewRect(name, parent);
            var column = rect.gameObject.AddComponent<VerticalLayoutGroup>();
            column.spacing = 2f;
            column.childAlignment = TextAnchor.UpperCenter;
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;
            var fit = rect.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            rect.gameObject.SetActive(false);
            return rect;
        }

        void AddHeader(RectTransform parent, string text)
        {
            AddBlock(parent, text, 32f).text = text;
        }

        TextMeshProUGUI AddBlock(RectTransform parent, string name, float height)
        {
            var rect = NewRect(name, parent);
            var element = rect.gameObject.AddComponent<LayoutElement>();
            element.preferredHeight = height;
            element.minHeight = height;
            TextMeshProUGUI label = MakeText(rect, "Text", "", 20f, Cream, TextAlignmentOptions.TopLeft);
            Stretch(label.rectTransform);
            label.textWrappingMode = TextWrappingModes.Normal;
            label.overflowMode = TextOverflowModes.Truncate;
            rect.gameObject.AddComponent<RectMask2D>();
            return label;
        }

        TextMeshProUGUI AddLabel(RectTransform parent, string text, float size, Color color, TextAlignmentOptions align)
        {
            var rect = NewRect("Label", parent);
            var element = rect.gameObject.AddComponent<LayoutElement>();
            element.flexibleWidth = 1f;
            element.preferredHeight = 36f;
            TextMeshProUGUI label = MakeText(rect, "Text", text, size, color, align);
            Stretch(label.rectTransform);
            label.overflowMode = TextOverflowModes.Ellipsis;
            return label;
        }

        Button AddButton(RectTransform parent, string caption, float width, UnityAction click)
        {
            var rect = NewRect(caption, parent);
            var element = rect.gameObject.AddComponent<LayoutElement>();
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
                element.flexibleWidth = 1f;
            }

            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = White();
            image.color = ButtonFace;
            image.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.65f);
            colors.fadeDuration = 0.05f;
            button.colors = colors;
            if (click != null)
                button.onClick.AddListener(click);
            UiClicks.Hook(button);
            var label = MakeText(rect, "Text", caption, 18f, Cream, TextAlignmentOptions.Center);
            Stretch(label.rectTransform, 6f, 2f, -6f, -2f);
            return button;
        }

        TMP_InputField FieldRow(RectTransform parent, string name, string action, TMP_InputField.ContentType kind, UnityAction apply)
        {
            var row = Row(parent, name, 36f);
            TMP_InputField field = AddField(row, name, kind);
            AddButton(row, action, 96f, apply);
            return field;
        }

        TMP_InputField AddField(RectTransform parent, string name, TMP_InputField.ContentType kind)
        {
            var rect = NewRect(name, parent);
            var element = rect.gameObject.AddComponent<LayoutElement>();
            element.preferredHeight = 36f;
            element.minHeight = 36f;
            element.flexibleWidth = 1f;
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = White();
            image.color = FieldFace;
            image.raycastTarget = true;
            var area = NewRect("Text Area", rect);
            Stretch(area, 8f, 4f, -8f, -4f);
            area.gameObject.AddComponent<RectMask2D>();
            TextMeshProUGUI text = MakeText(area, "Text", "", 18f, Cream, TextAlignmentOptions.MidlineLeft);
            Stretch(text.rectTransform);
            var input = rect.gameObject.AddComponent<TMP_InputField>();
            input.textViewport = area;
            input.textComponent = text;
            input.fontAsset = font;
            input.pointSize = 18f;
            input.contentType = kind;
            input.text = "";
            return input;
        }

        TextMeshProUGUI MakeText(RectTransform parent, string name, string text, float size, Color color, TextAlignmentOptions align)
        {
            var rect = NewRect(name, parent);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.fontSize = size;
            label.color = color;
            label.alignment = align;
            label.text = text;
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            return label;
        }

        static void ClearChildren(RectTransform root)
        {
            for (int i = root.childCount - 1; i >= 0; i--)
            {
                GameObject child = root.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
        }

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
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

        static Sprite White()
        {
            if (white != null)
                return white;
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            white = Sprite.Create(tex, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
            return white;
        }
    }
}
#endif
