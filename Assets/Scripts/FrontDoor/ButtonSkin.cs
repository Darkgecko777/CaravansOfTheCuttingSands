using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Caravans.FrontDoor
{
    // One locked plate for every skinned button. Wide and compact are the same sprite set.
    public static class ButtonSkin
    {
        public static readonly Color LabelNormal = new Color32(0xEA, 0xDC, 0xC0, 0xFF);
        public static readonly Color LabelHover = new Color32(0xF4, 0xE8, 0xC8, 0xFF);
        public static readonly Color LabelPressed = new Color32(0xC8, 0xBA, 0x9E, 0xFF);
        public static readonly Color LabelDisabled = new Color32(0x8C, 0x80, 0x6B, 220);
        public static readonly Color LabelSelected = new Color32(0xE0, 0xE4, 0xF0, 0xFF);
        public static readonly Color ScrubstoneInk = new Color32(0x6B, 0x29, 0x0B, 0xFF);
        public static readonly Color ScrubstoneDisabled = new Color32(0x6B, 0x29, 0x0B, 230);
        public static readonly Color ScrubstoneOutline = new Color32(0x2B, 0x0F, 0x04, 0xFF);
        public static readonly Color ScrubstoneChosen = new Color(1.32f, 1.22f, 1.06f, 1f);
        public static readonly Color ScrubstoneChosenHot = new Color(1.38f, 1.26f, 1.08f, 1f);
        public static readonly Color ScrubstoneRoad = new Color(1.58f, 1.42f, 1.12f, 1f);
        public static readonly Color ScrubstoneRoadInk = new Color32(0x3A, 0x14, 0x06, 0xFF);

        const string PlatePath = "Ui/Locked/ui_button_plate_";
        const string WidePath = "Ui/Buttons/wide_";
        const string ScrubstonePath = "Ui/Buttons/ui_button_scrubstone";
        const float NativeHeight = 112f;
        const float WideNative = 128f;
        const float ScrubstoneNative = 166f;

        static Sprite normal;
        static Sprite hover;
        static Sprite pressed;
        static Sprite disabled;
        static Sprite selected;
        static Sprite wideNormal;
        static Sprite wideHover;
        static Sprite widePressed;
        static Sprite wideDisabled;
        static Sprite wideSelected;
        static Sprite scrubstone;

        public static void ApplyWide(Button button)
        {
            Apply(button);
        }

        public static void ApplyWidePlates(Button button)
        {
            ApplyWideFace(button);
        }

        public static void ApplyCompact(Button button)
        {
            Apply(button);
        }

        public static void Fit(Button button)
        {
            if (button == null)
                return;
            Image image = button.GetComponent<Image>();
            if (image == null)
                return;
            float native = NativeHeight;
            if (image.sprite == Scrubstone())
                native = ScrubstoneNative;
            else if (image.sprite == WidePlate("normal") || image.sprite == WidePlate("hover")
                || image.sprite == WidePlate("pressed") || image.sprite == WidePlate("disabled")
                || image.sprite == WidePlate("selected"))
                native = WideNative;
            image.pixelsPerUnitMultiplier = native / HeightOf(button);
        }

        public static void ApplyScrubstone(Button button)
        {
            if (button == null)
                return;
            Image image = button.GetComponent<Image>();
            if (image == null)
                image = button.gameObject.AddComponent<Image>();
            Sprite face = Scrubstone();
            image.sprite = face;
            image.type = Image.Type.Sliced;
            image.preserveAspect = false;
            image.color = Color.white;
            image.pixelsPerUnitMultiplier = ScrubstoneNative / HeightOf(button);
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.12f, 1.08f, 1.02f, 1f);
            colors.pressedColor = new Color(0.78f, 0.74f, 0.70f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.62f, 0.60f, 0.58f, 0.85f);
            colors.fadeDuration = 0.05f;
            button.colors = colors;
            button.spriteState = new SpriteState();
            Navigation nav = button.navigation;
            nav.mode = Navigation.Mode.None;
            button.navigation = nav;
            TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null)
            {
                label.font = FrontArt.Display();
                label.color = ScrubstoneInk;
                label.outlineColor = ScrubstoneOutline;
                label.outlineWidth = 0.18f;
                label.enableAutoSizing = true;
                label.fontSizeMin = 12f;
                label.fontSizeMax = Mathf.Max(12f, label.fontSize);
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.overflowMode = TextOverflowModes.Overflow;
                RectTransform textRt = label.rectTransform;
                textRt.anchorMin = Vector2.zero;
                textRt.anchorMax = Vector2.one;
                textRt.offsetMin = new Vector2(10f, 3f);
                textRt.offsetMax = new Vector2(-10f, -3f);
                LayoutElement textFit = label.GetComponent<LayoutElement>();
                if (textFit != null)
                    textFit.ignoreLayout = true;
            }

            ButtonPlate plate = button.GetComponent<ButtonPlate>();
            if (plate == null)
                plate = button.gameObject.AddComponent<ButtonPlate>();
            plate.BindScrubstone(button, image, face);
            UiClicks.Hook(button);
        }

        static Sprite Scrubstone()
        {
            return scrubstone = scrubstone != null ? scrubstone : Load(ScrubstonePath);
        }

        public static void SetChosen(Button button, bool chosen)
        {
            if (button == null)
                return;
            ButtonPlate plate = button.GetComponent<ButtonPlate>();
            if (plate == null)
                return;
            plate.SetChosen(chosen);
        }

        public static void SetRoadPick(Button button, bool chosen)
        {
            if (button == null)
                return;
            ButtonPlate plate = button.GetComponent<ButtonPlate>();
            if (plate == null)
                return;
            plate.SetRoadPick(chosen);
        }

        public static void Refresh(Button button)
        {
            if (button == null)
                return;
            ButtonPlate plate = button.GetComponent<ButtonPlate>();
            if (plate != null)
                plate.Paint();
        }

        static void Apply(Button button)
        {
            ApplyFace(button, false);
        }

        static void ApplyWideFace(Button button)
        {
            ApplyFace(button, true);
        }

        static void ApplyFace(Button button, bool wide)
        {
            if (button == null)
                return;
            Image image = button.GetComponent<Image>();
            if (image == null)
                image = button.gameObject.AddComponent<Image>();
            Sprite face = wide ? WidePlate("normal") : Plate("normal");
            image.sprite = face;
            image.type = Image.Type.Sliced;
            image.preserveAspect = false;
            image.color = Color.white;
            image.pixelsPerUnitMultiplier = (wide ? WideNative : NativeHeight) / HeightOf(button);
            button.targetGraphic = image;
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                highlightedSprite = wide ? WidePlate("hover") : Plate("hover"),
                pressedSprite = wide ? WidePlate("pressed") : Plate("pressed"),
                disabledSprite = wide ? WidePlate("disabled") : Plate("disabled"),
                selectedSprite = wide ? WidePlate("selected") : Plate("selected"),
            };
            Navigation nav = button.navigation;
            nav.mode = Navigation.Mode.None;
            button.navigation = nav;
            ButtonPlate plate = button.GetComponent<ButtonPlate>();
            if (plate == null)
                plate = button.gameObject.AddComponent<ButtonPlate>();
            plate.Bind(button, image, face, wide ? WidePlate("selected") : Plate("selected"));
            UiClicks.Hook(button);
        }

        static float HeightOf(Button button)
        {
            LayoutElement element = button.GetComponent<LayoutElement>();
            if (element != null && element.preferredHeight > 1f)
                return element.preferredHeight;
            RectTransform rect = button.GetComponent<RectTransform>();
            if (rect != null && Mathf.Abs(rect.sizeDelta.y) > 1f)
                return Mathf.Abs(rect.sizeDelta.y);
            return NativeHeight;
        }

        static Sprite WidePlate(string face)
        {
            if (face == "hover")
                return wideHover = wideHover != null ? wideHover : Load(WidePath + "hover");
            if (face == "pressed")
                return widePressed = widePressed != null ? widePressed : Load(WidePath + "pressed");
            if (face == "disabled")
                return wideDisabled = wideDisabled != null ? wideDisabled : Load(WidePath + "disabled");
            if (face == "selected")
                return wideSelected = wideSelected != null ? wideSelected : Load(WidePath + "selected");
            return wideNormal = wideNormal != null ? wideNormal : Load(WidePath + "normal");
        }

        static Sprite Plate(string face)
        {
            if (face == "hover")
                return hover = hover != null ? hover : Load(PlatePath + "hover");
            if (face == "pressed")
                return pressed = pressed != null ? pressed : Load(PlatePath + "pressed");
            if (face == "disabled")
                return disabled = disabled != null ? disabled : Load(PlatePath + "disabled");
            if (face == "selected")
                return selected = selected != null ? selected : Load(PlatePath + "selected");
            return normal = normal != null ? normal : Load(PlatePath + "normal");
        }

        static Sprite Load(string path)
        {
            return Resources.Load<Sprite>(path);
        }
    }
}
