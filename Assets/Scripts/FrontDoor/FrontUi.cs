using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Caravans.FrontDoor
{
    // Sizes are points at the 1920×1080 reference. Gold is for a header or a selected line.
    public static class UiType
    {
        public const float Small = 22f;
        public const float LogRow = 24f;
        public const float Price = 24f;
        public const float Tab = 26f;
        public const float Trade = 26f;
        public const float Body = 27f;
        public const float DetailName = 28f;
        public const float Hud = 30f;
        public const float Header = 38f;
        public const float Bar = 76f;
        public const float Space = 16f;
        public const float Gap = 24f;
        public const float SpaceLarge = 32f;
        public const float BoneEdge = 38f;
        public const float WoodEdge = 80f;
        public const float CardMinW = 520f;
        public const float CardMinH = 260f;
        public static readonly Color Cream = new Color(0.918f, 0.863f, 0.753f, 1f);
        public static readonly Color Umber = new Color(0.45f, 0.28f, 0.16f, 1f);
        public static readonly Color Backdrop = new Color(0f, 0f, 0f, 0.55f);
        public static readonly Color Rod = new Color(0.86f, 0.72f, 0.42f, 1f);
        public static readonly Color Shade = new Color(0.08f, 0.05f, 0.02f, 0.9f);

        // Sliced border in reference pixels is sprite.border / (pixelsPerUnit / 100) / multiplier.
        public static float Tuck(Sprite sprite, float edgePx)
        {
            if (sprite == null || edgePx <= 0f)
                return 1f;
            float unit = Mathf.Max(sprite.pixelsPerUnit / 100f, 0.0001f);
            float raw = Mathf.Max(sprite.border.x, sprite.border.y) / unit;
            if (raw <= edgePx)
                return 1f;
            return raw / edgePx;
        }
    }

    public static class FrontUi
    {
        public static readonly Color Shimmer = new Color32(0xE0, 0xE4, 0xF0, 0xFF);
        public static readonly Color Hours = new Color32(0xC5, 0xBE, 0xD6, 0xFF);
        public static readonly Color SteelLine = new Color32(0x68, 0x67, 0x78, 0xFF);
        public static readonly Color LogBody = new Color32(0x3A, 0x24, 0x10, 0xFF);
        public static readonly Color LogSecondary = new Color32(0x60, 0x46, 0x2C, 0xFF);
        public static readonly Color LogHeader = new Color32(0x46, 0x2E, 0x1A, 0xFF);
        public static readonly Color Gold = Shimmer;
        public static readonly Color GoldBright = Shimmer;
        public static readonly Color GoldDim = new Color(0.75f, 0.62f, 0.32f, 1f);
        public static readonly Color TitleGold = Shimmer;
        public static readonly Color Subtitle = new Color(0.85f, 0.72f, 0.5f, 1f);
        public static readonly Color HouseTitle = Shimmer;
        public static readonly Color HouseSubtitle = new Color(0.7f, 0.55f, 0.35f, 1f);
        public static readonly Color Shadow = new Color(0.08f, 0.05f, 0.02f, 0.85f);
        public static readonly Color Disabled = new Color(0.55f, 0.5f, 0.42f, 0.85f);
        public static readonly Color Available = new Color(0.55f, 0.85f, 0.5f, 1f);
        public static readonly Color Locked = new Color(0.55f, 0.4f, 0.3f, 1f);
        public static readonly Color LockedMark = new Color(0.4f, 0.35f, 0.3f, 1f);
        public static readonly Color LockedName = new Color(0.45f, 0.4f, 0.35f, 1f);
        public static readonly Color LockedFlavour = new Color(0.35f, 0.32f, 0.28f, 1f);
        public static readonly Color Bone = new Color(0.9f, 0.85f, 0.75f, 1f);
        public static readonly Color Flavour = new Color(0.7f, 0.6f, 0.45f, 1f);
        public static readonly Color Back = new Color(0.65f, 0.55f, 0.4f, 1f);

        public static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() != null)
                return;
            var host = new GameObject("EventSystem");
            host.AddComponent<EventSystem>();
            var module = host.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }

        public static RectTransform Canvas(string name, int sort)
        {
            var host = new GameObject(name, typeof(RectTransform));
            var canvas = host.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sort;
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1
                | AdditionalCanvasShaderChannels.Normal
                | AdditionalCanvasShaderChannels.Tangent;
            var scaler = host.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            host.AddComponent<GraphicRaycaster>();
            return host.GetComponent<RectTransform>();
        }

        public static RectTransform Box(RectTransform parent, string name, Vector2 size)
        {
            var host = new GameObject(name, typeof(RectTransform));
            host.transform.SetParent(parent, false);
            var rect = host.GetComponent<RectTransform>();
            rect.sizeDelta = size;
            return rect;
        }

        public static TextMeshProUGUI Label(
            RectTransform parent, string text, float size, bool title, Color color, Vector2 preferred, bool wrap = false, bool display = false)
        {
            var host = Box(parent, "Label", preferred);
            var element = host.gameObject.AddComponent<LayoutElement>();
            element.preferredWidth = preferred.x;
            element.preferredHeight = preferred.y;

            var font = display ? FrontArt.Display() : title ? FrontArt.Bold() : FrontArt.Regular();
            var shadow = MakeText(host, "Shadow", text, size, font, Shadow, wrap);
            Stretch(shadow.rectTransform, new Vector2(2f, -2f));
            var label = MakeText(host, "Text", text, size, font, color, wrap);
            Stretch(label.rectTransform, Vector2.zero);
            return label;
        }

        static TextMeshProUGUI MakeText(
            RectTransform parent, string name, string text, float size, TMP_FontAsset font, Color color, bool wrap)
        {
            var rect = Box(parent, name, Vector2.zero);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.fontSize = size;
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.raycastTarget = false;
            label.text = text;
            return label;
        }

        static void Stretch(RectTransform rect, Vector2 shift)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = shift;
            rect.offsetMax = shift;
        }

        public static Image WoodSheet(RectTransform rect)
        {
            var image = rect.gameObject.AddComponent<Image>();
            Sprite wood = FrontArt.WoodPanel();
            image.sprite = wood;
            image.type = wood != null ? Image.Type.Sliced : Image.Type.Simple;
            image.color = wood != null ? Color.white : new Color(0.28f, 0.18f, 0.1f, 0.94f);
            image.raycastTarget = true;
            if (wood != null)
                image.pixelsPerUnitMultiplier = UiType.Tuck(wood, UiType.WoodEdge);
            return image;
        }

        // Bone caps stay in proportion when the bar is shorter than the source.
        public static void HideBar(Image image, float height)
        {
            if (image == null)
                return;
            ApprovedArt art = ApprovedArt.Load();
            Sprite bar = art != null ? art.hideBar : null;
            image.sprite = bar;
            image.type = bar != null ? Image.Type.Sliced : Image.Type.Simple;
            image.color = Color.white;
            image.raycastTarget = false;
            if (bar == null || height <= 1f)
                return;
            float unit = Mathf.Max(bar.pixelsPerUnit, 0.01f);
            float native = bar.rect.height * (100f / unit);
            image.pixelsPerUnitMultiplier = native / height;
        }

        // Bone cap in reference pixels. HideBar maps the sprite height onto the bar, so the cap is that same fraction of the bar height.
        public static float HideBarCap(float height)
        {
            if (height <= 1f)
                return UiType.BoneEdge;
            ApprovedArt art = ApprovedArt.Load();
            Sprite bar = art != null ? art.hideBar : null;
            if (bar == null || bar.rect.height <= 1f || bar.border.x <= 0f)
                return UiType.BoneEdge;
            return bar.border.x / bar.rect.height * height;
        }

        public static MenuRow MenuItem(
            RectTransform parent, string text, bool enabled, UnityAction click, float width, float height)
        {
            var rect = Box(parent, text, new Vector2(width, height));
            var element = rect.gameObject.AddComponent<LayoutElement>();
            element.preferredWidth = width;
            element.preferredHeight = height;
            element.flexibleWidth = 0f;
            element.flexibleHeight = 0f;
            var hit = rect.gameObject.AddComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0f);
            hit.raycastTarget = true;

            var row = rect.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(8, 12, 2, 2);
            row.spacing = 8f;
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;

            var tickGo = Box(rect, "Tick", new Vector2(26f, 29f));
            var tickFit = tickGo.gameObject.AddComponent<LayoutElement>();
            tickFit.preferredWidth = 26f;
            tickFit.preferredHeight = 29f;
            var tick = tickGo.gameObject.AddComponent<Image>();
            tick.sprite = Resources.Load<Sprite>("Ui/Locked/menu_tick_shimmer");
            tick.type = Image.Type.Simple;
            tick.preserveAspect = true;
            tick.raycastTarget = false;
            tick.color = new Color(1f, 1f, 1f, 0f);

            var host = Box(rect, "Label", new Vector2(width - 56f, height));
            var hostFit = host.gameObject.AddComponent<LayoutElement>();
            hostFit.flexibleWidth = 1f;
            hostFit.preferredHeight = height;
            var stripGo = Box(host, "Strip", Vector2.zero);
            Stretch(stripGo, Vector2.zero);
            var strip = stripGo.gameObject.AddComponent<Image>();
            strip.sprite = Resources.Load<Sprite>("FrontDoor/ui_hover_strip");
            strip.type = strip.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            strip.pixelsPerUnitMultiplier = 1f;
            strip.raycastTarget = false;
            strip.color = new Color(1f, 1f, 1f, 0f);
            stripGo.SetAsFirstSibling();
            var font = FrontArt.Display();
            var shadow = MakeText(host, "Shadow", text, UiType.Body, font, Shadow, false);
            Stretch(shadow.rectTransform, new Vector2(2f, -2f));
            var label = MakeText(host, "Text", text, UiType.Body, font, enabled ? Gold : Disabled, false);
            Stretch(label.rectTransform, Vector2.zero);

            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;
            button.interactable = enabled;
            var nav = button.navigation;
            nav.mode = Navigation.Mode.None;
            button.navigation = nav;
            var menu = rect.gameObject.AddComponent<MenuRow>();
            menu.Bind(button, label, shadow, tick, strip, enabled);
            if (click != null)
            {
                button.onClick.AddListener(() =>
                {
                    if (EventSystem.current != null)
                        EventSystem.current.SetSelectedGameObject(rect.gameObject);
                    click();
                });
            }

            return menu;
        }

        // Hide fill with a shimmer edge. The edge does not take layout space.
        public static Image FrameSheet(RectTransform rect)
        {
            var sheet = rect.gameObject.AddComponent<Image>();
            Sprite hide = FrontArt.HideFill();
            sheet.sprite = hide;
            sheet.type = hide != null ? Image.Type.Sliced : Image.Type.Simple;
            sheet.color = Color.white;
            sheet.raycastTarget = true;
            sheet.pixelsPerUnitMultiplier = 1f;

            var edgeGo = new GameObject("Edge", typeof(RectTransform));
            edgeGo.transform.SetParent(rect, false);
            var edgeRt = edgeGo.GetComponent<RectTransform>();
            edgeRt.anchorMin = Vector2.zero;
            edgeRt.anchorMax = Vector2.one;
            edgeRt.offsetMin = Vector2.zero;
            edgeRt.offsetMax = Vector2.zero;
            var edge = edgeGo.AddComponent<Image>();
            Sprite line = Resources.Load<Sprite>("Ui/Locked/ui_shimmer_edge_line");
            edge.sprite = line;
            edge.type = line != null ? Image.Type.Sliced : Image.Type.Simple;
            edge.fillCenter = false;
            edge.raycastTarget = false;
            edge.color = Color.white;
            edge.pixelsPerUnitMultiplier = 1f;
            edgeGo.AddComponent<LayoutElement>().ignoreLayout = true;
            return sheet;
        }
    }

    public sealed class MenuRow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
    {
        TextMeshProUGUI label;
        TextMeshProUGUI shadow;
        Image tick;
        Image strip;
        Button button;
        bool live;
        bool over;
        bool pressed;
        bool selected;
        bool marked;

        public Button Button => button;

        public void Bind(Button host, TextMeshProUGUI text, TextMeshProUGUI shade, Image bone, Image hover, bool enabled)
        {
            button = host;
            label = text;
            shadow = shade;
            tick = bone;
            strip = hover;
            live = enabled;
            Paint();
        }

        public void SetText(string text)
        {
            if (label != null)
                label.text = text;
            if (shadow != null)
                shadow.text = text;
        }

        public void SetChecked(bool on)
        {
            marked = on;
            Paint();
        }

        void Update()
        {
            bool enabled = button == null || button.interactable;
            if (enabled == live)
                return;
            live = enabled;
            if (!live)
            {
                over = false;
                pressed = false;
            }

            Paint();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!live)
                return;
            over = true;
            Paint();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            over = false;
            pressed = false;
            Paint();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!live)
                return;
            pressed = true;
            Paint();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            pressed = false;
            Paint();
        }

        public void OnSelect(BaseEventData eventData)
        {
            selected = true;
            Paint();
        }

        public void OnDeselect(BaseEventData eventData)
        {
            selected = false;
            Paint();
        }

        void Paint()
        {
            bool shown = live && (selected || marked);
            if (tick != null)
                tick.color = shown ? Color.white : new Color(1f, 1f, 1f, 0f);
            if (strip != null)
                strip.color = live && over ? Color.white : new Color(1f, 1f, 1f, 0f);
            if (label == null)
                return;
            if (!live)
                label.color = FrontUi.Disabled;
            else if (pressed)
                label.color = ButtonSkin.LabelPressed;
            else if (over || shown)
                label.color = FrontUi.GoldBright;
            else
                label.color = FrontUi.Gold;
        }
    }

    public sealed class OptionsSheet
    {
        MenuRow fullscreen;
        MenuRow resolution;
        MenuRow introAgain;
        MenuRow hintsAgain;

        public void Build(RectTransform frame, UnityAction close)
        {
            var layout = frame.gameObject.AddComponent<VerticalLayoutGroup>();
            int edge = (int)UiType.WoodEdge;
            layout.padding = new RectOffset(edge, edge, edge, edge);
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            FrontUi.Label(frame, "Options", UiType.Header, false, FrontUi.Gold, new Vector2(520f, 56f), false, true);
            FrontUi.Label(frame, "Master", UiType.Body, false, UiType.Cream, new Vector2(520f, 32f), false, true);
            VolumeSlider(frame, SessionSettings.Master, SessionSettings.SetMaster);
            FrontUi.Label(frame, "Music", UiType.Body, false, UiType.Cream, new Vector2(520f, 32f), false, true);
            VolumeSlider(frame, SessionSettings.Music, SessionSettings.SetMusic);
            FrontUi.Label(frame, "SFX", UiType.Body, false, UiType.Cream, new Vector2(520f, 32f), false, true);
            VolumeSlider(frame, SessionSettings.Sfx, SessionSettings.SetSfx);
            bool displayLive = !Application.isEditor;
            fullscreen = FrontUi.MenuItem(frame, FullscreenLine(), displayLive, ToggleFullscreen, 520f, 52f);
            resolution = FrontUi.MenuItem(frame, ResolutionLine(), displayLive, CycleResolution, 520f, 52f);
            if (!displayLive)
                FrontUi.Label(frame, "Display settings apply in the built game", UiType.Small, false, FrontUi.Disabled, new Vector2(520f, 36f), true);
            introAgain = FrontUi.MenuItem(frame, IntroLine(), true, ToggleIntroAgain, 520f, 52f);
            hintsAgain = FrontUi.MenuItem(frame, HintsLine(), true, ToggleHintsAgain, 520f, 52f);
            FrontUi.MenuItem(frame, "CLOSE", true, close, 520f, 52f);
            Refresh();
        }

        public void Refresh()
        {
            if (fullscreen != null)
            {
                fullscreen.SetText(FullscreenLine());
                fullscreen.SetChecked(!Application.isEditor && DisplayFrame.Fullscreen);
            }

            if (resolution != null)
                resolution.SetText(ResolutionLine());
            if (introAgain != null)
            {
                introAgain.SetText(IntroLine());
                introAgain.SetChecked(SessionSettings.ShowIntroAgain);
            }

            if (hintsAgain != null)
            {
                hintsAgain.SetText(HintsLine());
                hintsAgain.SetChecked(SessionSettings.ShowHintsAgain);
            }
        }

        static string FullscreenLine()
        {
            bool full = Application.isEditor ? Screen.fullScreen : DisplayFrame.Fullscreen;
            return full ? "Display: Fullscreen" : "Display: Windowed";
        }

        static string ResolutionLine()
        {
            if (Application.isEditor)
                return Screen.width + " \u00d7 " + Screen.height;
            return DisplayFrame.Width + " \u00d7 " + DisplayFrame.Height;
        }

        static string IntroLine()
        {
            return SessionSettings.ShowIntroAgain ? "Show intro again: On" : "Show intro again: Off";
        }

        static string HintsLine()
        {
            return SessionSettings.ShowHintsAgain ? "Show hints again: On" : "Show hints again: Off";
        }

        void ToggleIntroAgain()
        {
            SessionSettings.SetShowIntroAgain(!SessionSettings.ShowIntroAgain);
            Refresh();
        }

        void ToggleHintsAgain()
        {
            SessionSettings.SetShowHintsAgain(!SessionSettings.ShowHintsAgain);
            Refresh();
        }

        void ToggleFullscreen()
        {
            if (Application.isEditor)
                return;
            DisplayFrame.ApplyChoice(!DisplayFrame.Fullscreen, DisplayFrame.Width, DisplayFrame.Height);
            Refresh();
        }

        void CycleResolution()
        {
            if (Application.isEditor)
                return;
            int count = DisplayFrame.OfferedCount();
            if (count < 1)
                return;
            int next = 0;
            for (int i = 0; i < count; i++)
            {
                DisplayFrame.Offered(i, out int width, out int height);
                if (width == DisplayFrame.Width && height == DisplayFrame.Height)
                {
                    next = (i + 1) % count;
                    break;
                }
            }

            DisplayFrame.Offered(next, out int chosenW, out int chosenH);
            DisplayFrame.ApplyChoice(DisplayFrame.Fullscreen, chosenW, chosenH);
            Refresh();
        }

        static Slider VolumeSlider(RectTransform parent, float value, UnityAction<float> changed)
        {
            var row = FrontUi.Box(parent, "Volume", new Vector2(520f, 28f));
            var fit = row.gameObject.AddComponent<LayoutElement>();
            fit.preferredWidth = 520f;
            fit.preferredHeight = 28f;
            var bg = row.gameObject.AddComponent<Image>();
            bg.color = UiType.Umber;

            var fillGo = FrontUi.Box(row, "Fill", Vector2.zero);
            var fillRt = fillGo.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = new Vector2(4f, 8f);
            fillRt.offsetMax = new Vector2(-4f, -8f);
            var fill = fillGo.gameObject.AddComponent<Image>();
            fill.color = UiType.Cream;

            var handleGo = FrontUi.Box(row, "Handle", new Vector2(16f, 28f));
            var handleRt = handleGo.GetComponent<RectTransform>();
            handleRt.sizeDelta = new Vector2(16f, 28f);
            var handle = handleGo.gameObject.AddComponent<Image>();
            handle.color = FrontUi.Gold;

            var slider = row.gameObject.AddComponent<Slider>();
            slider.fillRect = fillRt;
            slider.handleRect = handleRt;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = value;
            var nav = slider.navigation;
            nav.mode = Navigation.Mode.None;
            slider.navigation = nav;
            if (changed != null)
                slider.onValueChanged.AddListener(changed);
            return slider;
        }
    }

    // The four intro lines live here so a later tone pass edits one place.
    public static class IntroCardCopy
    {
        public const string Header = "Kharûn, at the edge of the Cutting Sands.";
        public const string Body = "Your House has given you one caravan and a purse of scrubstone. Buy where goods are cheap, cross the sands, and sell where they're dear. Watch your water and rations, because the desert takes payment from anyone who forgets them. Prices change as towns run short or fill up, and your logbook keeps what you've seen.";
        public const string Tagline = "Every road has a price.";
        public const string Begin = "BEGIN";
    }

    // Player-facing factor hints. One slip at a time. A new game opens on the first slip.
    public static class FactorHintCopy
    {
        public const string Header = "Gesh, House Factor";
        public const string Continue = "Continue";
        public const string Skip = "Skip the hints";

        public const string BuyGates = "buy-gates";
        public const string BuyMarket = "buy-market";
        public const string Route = "route";
        public const string Depart = "depart";
        public const string Pace = "pace";
        public const string Supplies = "supplies";
        public const string Camp = "camp";
        public const string Encounter = "encounter";
        public const string Arrive = "arrive";
        public const string Standing = "standing";

        public static readonly string[] Ids =
        {
            BuyGates, BuyMarket, Route, Depart, Pace, Supplies, Camp, Encounter, Arrive, Standing
        };

        public const string BuyGatesBody = "Your packs are empty. Start at the Market: click its seal below.";
        public const string BuyMarketBody = "Buy where the shelf is full and prices are low. The packs hold four units, up to ten weight. Selling back to the same shelf won't make you a profit.";
        public const string RouteBody = "Pick a road on the map to light it up. The hours shown are for Steady pace. Kaleth is the short hop from here, a little under half a day.";
        public const string DepartBody = "Fill the skins and the ration bag here if they run short. Embark leaves at once.";
        public const string PaceBody = "Steady is the honest pace. Push covers the ground faster, but a bad stretch can cost a pack.";
        public const string SuppliesBody = "The bar above counts the days left in the skins and the bag. Kit is the water and food the caravan uses each day.";
        public const string CampBody = "Make camp when the hours run down. Six hours of rest fill the travel hours again. Let them fall to three and the caravan is Spent, but the leg goes on anyway.";
        public const string EncounterBody = "The road has a price. Read the card and choose.";
        public const string ArriveBody = "You're in. Sell what you carried at the Market. Your profit is the gap between a full shelf and a thin one.";
        public const string StandingBody = "Each profitable sale raises your standing with House Kharûn. Your rank shows on the market panel. Rank one takes time, and the House will tell you when it comes.";

        public static string BodyFor(string id)
        {
            if (id == BuyGates)
                return BuyGatesBody;
            if (id == BuyMarket)
                return BuyMarketBody;
            if (id == Route)
                return RouteBody;
            if (id == Depart)
                return DepartBody;
            if (id == Pace)
                return PaceBody;
            if (id == Supplies)
                return SuppliesBody;
            if (id == Camp)
                return CampBody;
            if (id == Encounter)
                return EncounterBody;
            if (id == Arrive)
                return ArriveBody;
            if (id == Standing)
                return StandingBody;
            return "";
        }
    }

    // Master rides on the listener. Music scales the title theme and play music. SFX scales the goods clicks.
    public static class SessionSettings
    {
        const string MasterKey = "caravans.vol.master";
        const string MusicKey = "caravans.vol.music";
        const string SfxKey = "caravans.vol.sfx";
        public const string IntroSeenKey = "caravans.intro.seen";
        public const string IntroShowAgainKey = "caravans.intro.showAgain";
        public const string HintsSeenAllKey = "caravans.hints.seenAll";
        public const string HintsShowAgainKey = "caravans.hints.showAgain";
        public const string HintKeyPrefix = "caravans.hint.";

        public static float Master { get; private set; } = 1f;
        public static float Music { get; private set; } = 1f;
        public static float Sfx { get; private set; } = 1f;
        public static bool IntroSeen { get; private set; }
        public static bool ShowIntroAgain { get; private set; }
        public static bool HintsSeenAll { get; private set; }
        public static bool ShowHintsAgain { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            Master = Mathf.Clamp01(PlayerPrefs.GetFloat(MasterKey, 1f));
            Music = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, 1f));
            Sfx = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxKey, 1f));
            AudioListener.volume = Master;
            LoadIntro();
            LoadHints();
        }

        public static void LoadIntro()
        {
            IntroSeen = PlayerPrefs.GetInt(IntroSeenKey, 0) != 0;
            ShowIntroAgain = PlayerPrefs.GetInt(IntroShowAgainKey, 0) != 0;
        }

        public static bool ShouldShowIntro()
        {
            return !IntroSeen || ShowIntroAgain;
        }

        public static void MarkIntroSeen()
        {
            IntroSeen = true;
            ShowIntroAgain = false;
            PlayerPrefs.SetInt(IntroSeenKey, 1);
            PlayerPrefs.SetInt(IntroShowAgainKey, 0);
        }

        public static void SetShowIntroAgain(bool show)
        {
            ShowIntroAgain = show;
            PlayerPrefs.SetInt(IntroShowAgainKey, show ? 1 : 0);
        }

        public static void LoadHints()
        {
            HintsSeenAll = PlayerPrefs.GetInt(HintsSeenAllKey, 0) != 0;
            ShowHintsAgain = PlayerPrefs.GetInt(HintsShowAgainKey, 0) != 0;
        }

        public static bool HintMarked(string id)
        {
            if (string.IsNullOrEmpty(id))
                return false;
            return PlayerPrefs.GetInt(HintKeyPrefix + id, 0) != 0;
        }

        public static bool AnyHintMarked()
        {
            for (int i = 0; i < FactorHintCopy.Ids.Length; i++)
            {
                if (HintMarked(FactorHintCopy.Ids[i]))
                    return true;
            }

            return false;
        }

        public static bool UnseenHintsRemain()
        {
            for (int i = 0; i < FactorHintCopy.Ids.Length; i++)
            {
                if (!HintMarked(FactorHintCopy.Ids[i]))
                    return true;
            }

            return false;
        }

        // Seen-all off, and either some beats are still open, none have been marked, or the player asked to see them again.
        // Show hints again is enough on its own, so a later New Game can replay the set.
        public static bool ShouldShowHints()
        {
            if (ShowHintsAgain)
                return true;
            if (HintsSeenAll)
                return false;
            return UnseenHintsRemain() || !AnyHintMarked();
        }

        public static void MarkHintSeen(string id)
        {
            if (string.IsNullOrEmpty(id))
                return;
            PlayerPrefs.SetInt(HintKeyPrefix + id, 1);
            if (!UnseenHintsRemain())
                FinishHints();
        }

        public static void SkipHints()
        {
            for (int i = 0; i < FactorHintCopy.Ids.Length; i++)
                PlayerPrefs.SetInt(HintKeyPrefix + FactorHintCopy.Ids[i], 1);
            FinishHints();
        }

        public static void SetShowHintsAgain(bool show)
        {
            ShowHintsAgain = show;
            PlayerPrefs.SetInt(HintsShowAgainKey, show ? 1 : 0);
        }

        // A New Game with the row on plays the set from the first slip.
        public static void ArmHintReplay()
        {
            if (!ShowHintsAgain)
                return;
            for (int i = 0; i < FactorHintCopy.Ids.Length; i++)
                PlayerPrefs.DeleteKey(HintKeyPrefix + FactorHintCopy.Ids[i]);
            HintsSeenAll = false;
            PlayerPrefs.SetInt(HintsSeenAllKey, 0);
        }

        static void FinishHints()
        {
            HintsSeenAll = true;
            ShowHintsAgain = false;
            PlayerPrefs.SetInt(HintsSeenAllKey, 1);
            PlayerPrefs.SetInt(HintsShowAgainKey, 0);
        }

        public static void SetMaster(float value)
        {
            Master = Mathf.Clamp01(value);
            AudioListener.volume = Master;
            PlayerPrefs.SetFloat(MasterKey, Master);
        }

        public static void SetMusic(float value)
        {
            Music = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(MusicKey, Music);
        }

        public static void SetSfx(float value)
        {
            Sfx = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(SfxKey, Sfx);
        }
    }
}
