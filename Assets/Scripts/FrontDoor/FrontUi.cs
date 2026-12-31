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
        public static readonly Color GoldBright = new Color32(0xE0, 0xB0, 0x70, 0xFF);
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

        // Bone caps stay in proportion. The trim tiles along the width, and the bone shaft tiles down the height.
        // The grain fills the whole bar under the border, so the bone frame draws on top of the fill.
        public static void HideBar(Image image, float height)
        {
            if (image == null)
                return;
            ApprovedArt art = ApprovedArt.Load();
            Sprite bar = art != null ? art.hideBar : null;
            image.sprite = null;
            image.type = Image.Type.Simple;
            image.fillCenter = true;
            image.color = Color.clear;
            image.raycastTarget = false;
            if (bar == null || height <= 1f)
                return;
            float unit = Mathf.Max(bar.pixelsPerUnit, 0.01f);
            float native = bar.rect.height * (100f / unit);
            float multiplier = native / height;
            HideBarFill(image.rectTransform, height);
            HideBarBorder(image.rectTransform, bar, multiplier);
            HideBarOrder(image.rectTransform);
        }

        public static void HideBarOrder(RectTransform frame)
        {
            if (frame == null)
                return;
            Transform fill = frame.Find("Fill");
            Transform border = frame.Find("Border");
            if (fill != null)
                fill.SetAsFirstSibling();
            if (border != null)
                border.SetSiblingIndex(fill != null ? 1 : 0);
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

        // Inner leather, before the 8 px content pad. Top 40 and bottom 37 of the 187 px art.
        public static void HideBarInner(float height, out float left, out float right, out float top, out float bottom)
        {
            float cap = HideBarCap(height);
            left = cap;
            right = cap;
            top = 40f / 187f * height;
            bottom = 37f / 187f * height;
        }

        public static void HideBarContent(float height, out float left, out float right, out float top, out float bottom)
        {
            HideBarInner(height, out left, out right, out top, out bottom);
            left += 8f;
            right += 8f;
            top += 8f;
            bottom += 8f;
        }

        // Fill runs up to the bone caps and the studded trim, so the picture or grain shows outside the frame.
        static void HideBarFillInset(float height, out float left, out float right, out float top, out float bottom)
        {
            float scale = height > 1f ? height / 187f : 1f;
            left = 52f * scale;
            right = 52f * scale;
            top = 40f * scale;
            bottom = 37f * scale;
        }

        // One tiled hide fills the bar behind the bone border. Grain size stays at 1.
        static void HideBarFill(RectTransform frame, float height)
        {
            Transform existing = frame.Find("Fill");
            RectTransform fillRt;
            Image fill;
            if (existing == null)
            {
                var go = new GameObject("Fill", typeof(RectTransform));
                go.transform.SetParent(frame, false);
                fillRt = go.GetComponent<RectTransform>();
                fill = go.AddComponent<Image>();
                var ignore = go.AddComponent<LayoutElement>();
                ignore.ignoreLayout = true;
            }
            else
            {
                fillRt = existing as RectTransform;
                fill = existing.GetComponent<Image>();
                if (fillRt == null || fill == null)
                    return;
            }

            fillRt.SetAsFirstSibling();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            HideBarFillInset(height, out float left, out float right, out float top, out float bottom);
            fillRt.offsetMin = new Vector2(left, bottom);
            fillRt.offsetMax = new Vector2(-right, -top);
            Sprite hide = FrontArt.HideFill();
            fill.sprite = hide;
            fill.type = hide != null ? Image.Type.Tiled : Image.Type.Simple;
            fill.fillCenter = true;
            fill.color = Color.white;
            fill.raycastTarget = false;
            fill.pixelsPerUnitMultiplier = 1f;
        }

        static void HideBarBorder(RectTransform frame, Sprite bar, float multiplier)
        {
            Transform existing = frame.Find("Border");
            RectTransform borderRt;
            Image border;
            if (existing == null)
            {
                var go = new GameObject("Border", typeof(RectTransform));
                go.transform.SetParent(frame, false);
                borderRt = go.GetComponent<RectTransform>();
                border = go.AddComponent<Image>();
                var ignore = go.AddComponent<LayoutElement>();
                ignore.ignoreLayout = true;
            }
            else
            {
                borderRt = existing as RectTransform;
                border = existing.GetComponent<Image>();
                if (borderRt == null || border == null)
                    return;
            }

            borderRt.anchorMin = Vector2.zero;
            borderRt.anchorMax = Vector2.one;
            borderRt.offsetMin = Vector2.zero;
            borderRt.offsetMax = Vector2.zero;
            border.sprite = bar;
            border.type = Image.Type.Tiled;
            border.fillCenter = false;
            border.color = Color.white;
            border.raycastTarget = false;
            border.pixelsPerUnitMultiplier = multiplier;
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

            var host = Box(rect, "Label", new Vector2(width - 20f, height));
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
            menu.Bind(button, label, shadow, strip, enabled);
            UiClicks.Hook(button);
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
        Image strip;
        Button button;
        bool live;
        bool over;
        bool pressed;
        bool selected;
        bool marked;

        public Button Button => button;

        public void Bind(Button host, TextMeshProUGUI text, TextMeshProUGUI shade, Image hover, bool enabled)
        {
            button = host;
            label = text;
            shadow = shade;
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
            if (strip != null)
                strip.color = live && over ? Color.white : new Color(1f, 1f, 1f, 0f);
            if (label == null)
                return;
            if (!live)
                label.color = FrontUi.Disabled;
            else if (pressed)
                label.color = ButtonSkin.LabelPressed;
            else if (shown)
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
            FrontUi.Label(frame, "Effects volume", UiType.Body, false, UiType.Cream, new Vector2(520f, 32f), false, true);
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
        public const string Body = "Your House has given you one caravan and a purse of scrubstone. Buy where goods are cheap, cross the sands, and sell where they fetch more. Watch your water and rations, because the desert punishes anyone who forgets them. Prices change as towns run short or fill up, and your logbook keeps what you've seen.";
        public const string Tagline = "Every road has a price.";
        public const string Begin = "BEGIN";
    }

    // Gesh's slips. In Kharûn he speaks them. Anywhere else the same slip is a letter.
    public static class FactorHintCopy
    {
        public const string HeaderSpoken = "Gesh, your servant";
        public const string HeaderWritten = "A letter from Gesh";
        public const string Continue = "Continue";
        public const string Skip = "Skip the hints";

        public const string Intro = "gesh-intro";
        public const string BuyGates = "buy-gates";
        public const string BuyMarket = "buy-market";
        public const string Route = "route";
        public const string Depart = "depart";
        public const string Pace = "pace";
        public const string Supplies = "supplies";
        public const string Camp = "camp";
        public const string Encounter = "encounter";
        public const string Arrive = "arrive";
        public const string Decay = "gesh-decay";
        public const string TownGoods = "gesh-town-goods";
        public const string Night = "gesh-night";
        public const string Weather = "gesh-weather";
        public const string Stables = "gesh-stables";
        public const string Tavern = "gesh-tavern";
        public const string Contraband = "gesh-contraband";
        public const string Haggle = "gesh-haggle";
        public const string Actions = "gesh-actions";
        public const string Swift = "gesh-swift";
        public const string Hire = "gesh-hire";
        public const string SarnFirst = "gesh-sarn-first";
        public const string SarnAll = "gesh-sarn-all";

        public static readonly string[] Ids =
        {
            Intro, BuyGates, BuyMarket, Route, Depart, Pace, Supplies, Camp, Encounter, Arrive,
            Decay, TownGoods, Night, Weather, Stables, Tavern, Contraband, Haggle, Actions,
            Swift, Hire, SarnFirst, SarnAll
        };

        public const string IntroSpoken = "I'm Gesh, and House Kharûn has assigned me to you. I'll look after your affairs while you're on the road, and when you're away from Kharûn I'll send letters ahead.";
        public const string IntroWritten = "Master, I'm Gesh. House Kharûn has assigned me to you. I'll look after your affairs, and I'll send letters ahead wherever you travel.\nGesh";
        public const string BuyGatesBody = "Master, your packs are empty. Start at the Market: click its seal below.";
        public const string BuyGatesLetter = "Master, your packs are empty when you start out. Start at the Market: click its seal below.\nGesh";
        public const string BuyMarketBody = "Buy where goods are plentiful and prices are low. Your packs hold four units, up to ten weight.";
        public const string BuyMarketLetter = "Buy where goods are plentiful and prices are low. Your packs hold four units, up to ten weight.\nGesh";
        public const string RouteBody = "Pick a road on the map to light it up. Kaleth is the short hop from here.";
        public const string RouteLetter = "Pick a road on the map to light it up. Kaleth is the short hop from here.\nGesh";
        public const string DepartBody = "Top up your skins and ration bag here if they're low. When you press Embark, you leave straight away.";
        public const string DepartLetter = "Top up your skins and ration bag at the Gates if they're low. When you press Embark, you leave straight away.\nGesh";
        public const string PaceBody = "Steady is the normal pace.";
        public const string PaceLetter = "Steady is the normal pace.\nGesh";
        public const string SuppliesBody = "The bar above shows how many days of water and food you have left in your skins and ration bag.";
        public const string SuppliesLetter = "The bar on the road screen shows how many days of water and food you have left in your skins and ration bag.\nGesh";
        public const string CampBody = "Action points refill when you rest in a town, once per visit.";
        public const string CampLetter = "Master, action points refill when you rest in a town, once per visit.\nGesh";
        public const string EncounterBody = "Something's happened on the road. Read the card and pick what to do.";
        public const string EncounterLetter = "Something's happened on the road. Read the card and pick what to do.\nGesh";
        public const string ArriveBody = "You're in. Sell what you carried at the Market. Goods sell for more where they're scarce than where they're plentiful.";
        public const string ArriveLetter = "You've arrived. Sell what you carried at the Market. Goods sell for more where they're scarce than where they're plentiful.\nGesh";
        public const string DecayBody = "Most goods lose condition on the road, and the worse their condition, the less they sell for. Different goods spoil in different weather, so check a good before you buy it.";
        public const string DecayLetter = "Most goods lose condition on the road, and the worse their condition, the less they sell for. Different goods spoil in different weather, so check a good before you buy it.\nGesh";
        public const string TownGoodsBody = "Goods in your packs lose condition more slowly while you're in a town than on the road.";
        public const string TownGoodsLetter = "Goods in your packs lose condition more slowly while you're in a town than on the road.\nGesh";
        public const string NightBody = "At night the weather does half as much harm and your cargo ages more slowly, but bandits are half again as likely.";
        public const string NightLetter = "At night the weather does half as much harm and your cargo ages more slowly, but bandits are half again as likely.\nGesh";
        public const string WeatherBody = "Weather affects your cargo and your water. Heat makes you go through your skins faster, and wind and sandstorms damage some goods.";
        public const string WeatherLetter = "Weather affects your cargo and your water. Heat makes you go through your skins faster, and wind and sandstorms damage some goods.\nGesh";
        public const string StablesBody = "A bigger mount carries more, but it also drinks and eats more every day, so fill your skins and ration bag to match.";
        public const string StablesLetter = "A bigger mount carries more, but it also drinks and eats more every day, so fill your skins and ration bag to match.\nGesh";
        public const string TavernBody = "Spend time in a town's tavern and you'll learn more about the place. What you learn goes into your Lore Book.";
        public const string TavernLetter = "Spend time in a town's tavern and you'll learn more about the place. What you learn goes into your Lore Book.\nGesh";
        public const string ContrabandBody = "This tavern buys banned goods quietly and pays more than a market would. Buy them where they're legal. If gate guards find them in your packs, they may take them or fine you.";
        public const string ContrabandLetter = "Some taverns buy banned goods quietly and pay more than a market would. Buy them where they're legal. If gate guards find them in your packs, they may take them or fine you.\nGesh";
        public const string HaggleBody = "Haggling costs an action point and gets you a better price on your next trade here.";
        public const string HaggleLetter = "Haggling costs an action point and gets you a better price on your next trade in that town.\nGesh";
        public const string ActionsBody = "Action points buy town errands and safer road choices. Resting in a town refills them, once per visit.";
        public const string ActionsLetter = "Action points buy town errands and safer road choices. Resting in a town refills them, once per visit.\nGesh";
        public const string SwiftBody = "A sand swift costs two action points. It brings back word of what a neighbouring town wants most and has the most of.";
        public const string SwiftLetter = "A sand swift costs two action points. It brings back word of what a neighbouring town wants most and has the most of.\nGesh";
        public const string HireBody = "Some taverns have an agent looking for work. Agents are paid a wage every day, and if you can't pay it, they leave.";
        public const string HireLetter = "Some taverns have an agent looking for work. Agents are paid a wage every day, and if you can't pay it, they leave.\nGesh";
        public const string SarnFirstBody = "That's a Sarn Heirloom, old writing by Sarn on molt-skin, Master. Nobody knows what it's for, but there may be others out there.";
        public const string SarnFirstLetter = "I hear you bought a Sarn Heirloom, old writing by Sarn on molt-skin. Nobody knows what it's for, but there may be others out there.\nGesh";
        public const string SarnAllBody = "You have all five Sarn Heirlooms, Master. Why not pay a visit to Sarn's Rest?";
        public const string SarnAllLetter = "I hear you have all five Sarn Heirlooms. Why not pay a visit to Sarn's Rest.\nGesh";

        public static string HeaderFor(bool inKharun)
        {
            return inKharun ? HeaderSpoken : HeaderWritten;
        }

        // The encounter card uses the spoken line and has no portrait. Every other slip follows the place.
        public static string BodyFor(string id, bool inKharun)
        {
            string spoken;
            string written;
            if (!TryCopy(id, out spoken, out written))
                return "";
            if (id == Encounter)
                return spoken;
            return inKharun ? spoken : written;
        }

        static bool TryCopy(string id, out string spoken, out string written)
        {
            spoken = "";
            written = "";
            if (id == Intro)
            {
                spoken = IntroSpoken;
                written = IntroWritten;
            }
            else if (id == BuyGates)
            {
                spoken = BuyGatesBody;
                written = BuyGatesLetter;
            }
            else if (id == BuyMarket)
            {
                spoken = BuyMarketBody;
                written = BuyMarketLetter;
            }
            else if (id == Route)
            {
                spoken = RouteBody;
                written = RouteLetter;
            }
            else if (id == Depart)
            {
                spoken = DepartBody;
                written = DepartLetter;
            }
            else if (id == Pace)
            {
                spoken = PaceBody;
                written = PaceLetter;
            }
            else if (id == Supplies)
            {
                spoken = SuppliesBody;
                written = SuppliesLetter;
            }
            else if (id == Camp)
            {
                spoken = CampBody;
                written = CampLetter;
            }
            else if (id == Encounter)
            {
                spoken = EncounterBody;
                written = EncounterLetter;
            }
            else if (id == Arrive)
            {
                spoken = ArriveBody;
                written = ArriveLetter;
            }
            else if (id == Decay)
            {
                spoken = DecayBody;
                written = DecayLetter;
            }
            else if (id == TownGoods)
            {
                spoken = TownGoodsBody;
                written = TownGoodsLetter;
            }
            else if (id == Night)
            {
                spoken = NightBody;
                written = NightLetter;
            }
            else if (id == Weather)
            {
                spoken = WeatherBody;
                written = WeatherLetter;
            }
            else if (id == Stables)
            {
                spoken = StablesBody;
                written = StablesLetter;
            }
            else if (id == Tavern)
            {
                spoken = TavernBody;
                written = TavernLetter;
            }
            else if (id == Contraband)
            {
                spoken = ContrabandBody;
                written = ContrabandLetter;
            }
            else if (id == Haggle)
            {
                spoken = HaggleBody;
                written = HaggleLetter;
            }
            else if (id == Actions)
            {
                spoken = ActionsBody;
                written = ActionsLetter;
            }
            else if (id == Swift)
            {
                spoken = SwiftBody;
                written = SwiftLetter;
            }
            else if (id == Hire)
            {
                spoken = HireBody;
                written = HireLetter;
            }
            else if (id == SarnFirst)
            {
                spoken = SarnFirstBody;
                written = SarnFirstLetter;
            }
            else if (id == SarnAll)
            {
                spoken = SarnAllBody;
                written = SarnAllLetter;
            }
            else
                return false;
            return true;
        }
    }

    // Master rides on the listener. Music scales the title theme and play music. SFX scales effects.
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

        // An unmarked slip still shows, including slips added after an older set was finished.
        // Show hints again is enough on its own, so a later New Game can replay the set.
        public static bool ShouldShowHints()
        {
            if (ShowHintsAgain)
                return true;
            if (UnseenHintsRemain())
                return true;
            if (HintsSeenAll)
                return false;
            return !AnyHintMarked();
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
