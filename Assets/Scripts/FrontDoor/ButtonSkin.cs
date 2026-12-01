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

        const string PlatePath = "Ui/Locked/ui_button_plate_";
        const float NativeHeight = 112f;

        static Sprite normal;
        static Sprite hover;
        static Sprite pressed;
        static Sprite disabled;
        static Sprite selected;

        public static void ApplyWide(Button button)
        {
            Apply(button);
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
            image.pixelsPerUnitMultiplier = NativeHeight / HeightOf(button);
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
            if (button == null)
                return;
            Image image = button.GetComponent<Image>();
            if (image == null)
                image = button.gameObject.AddComponent<Image>();
            Sprite face = Plate("normal");
            image.sprite = face;
            image.type = Image.Type.Sliced;
            image.preserveAspect = false;
            image.color = Color.white;
            image.pixelsPerUnitMultiplier = NativeHeight / HeightOf(button);
            button.targetGraphic = image;
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                highlightedSprite = Plate("hover"),
                pressedSprite = Plate("pressed"),
                disabledSprite = Plate("disabled"),
                selectedSprite = Plate("selected"),
            };
            Navigation nav = button.navigation;
            nav.mode = Navigation.Mode.None;
            button.navigation = nav;
            ButtonPlate plate = button.GetComponent<ButtonPlate>();
            if (plate == null)
                plate = button.gameObject.AddComponent<ButtonPlate>();
            plate.Bind(button, image, face, Plate("selected"));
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
