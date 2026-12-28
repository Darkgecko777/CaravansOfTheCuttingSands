using Caravans.FrontDoor;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Caravans.Play
{
    public sealed partial class PlayPresenter
    {
        const float TownBottom = 24f;
        const float ArrivalHold = 1.5f;
        const float ArrivalFade = 0.4f;

        RectTransform marketPanel;
        RectTransform caravanPanel;
        RectTransform arrivalRoot;
        RawImage arrivalImage;
        TextMeshProUGUI arrivalName;
        CanvasGroup arrivalGroup;
        bool arrivalOpen;
        bool arrivalWaiting;
        bool arrivalFading;
        float arrivalLeft;
        PlaceId arrivalPlace;

        RectTransform rumourRoot;
        TextMeshProUGUI rumourBody;
        bool rumourOpen;
        bool rumourClosedThisFrame;

        static void PlaceOnDock(RectTransform rect, float x0, float y0, float x1, float y1)
        {
            if (rect == null)
                return;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(x0, 1080f - y1);
            rect.offsetMax = new Vector2(x1 - 1920f, -(y0 - TopBarHeight));
        }

        static void PlaceOnBody(RectTransform rect, float x0, float y0, float x1, float y1)
        {
            if (rect == null)
                return;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(x0, 1056f - y1);
            rect.offsetMax = new Vector2(x1 - 1920f, -(y0 - TopBarHeight));
        }

        static void PlaceOnScreen(RectTransform rect, float x0, float y0, float x1, float y1)
        {
            if (rect == null)
                return;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(x0, 1080f - y1);
            rect.offsetMax = new Vector2(x1 - 1920f, -y0);
        }

        void LayoutTown()
        {
            if (session == null || session.Traveling)
                return;
            PlaceOnBody(gatesColumn, 170f, 388f, 620f, 1056f);
            if (marketPanel != null)
                PlaceOnBody(marketPanel, 170f, 104f, 1380f, 1056f);
            if (caravanPanel != null)
                PlaceOnBody(caravanPanel, 1400f, 256f, 1900f, 1056f);
            PlaceTavernKit(session.Dock == PlaceId.Kharun);
            PlaceStables();
            PlaceSpeaker();
        }

        void PlaceSpeaker()
        {
            if (speakerRoot == null)
                return;
            string screen = SpeakerScreen();
            if (screen == "gates")
            {
                PlaceOnScreen(speakerRoot, 170f, 104f, 620f, 376f);
                PlaceSpeakerParts(160f, 0f, 0f, 160f, 160f, 172f, 8f, 278f, 144f, 0f, 172f, 450f, 100f);
            }
            else if (screen == "market")
            {
                PlaceOnScreen(speakerRoot, 1400f, 104f, 1900f, 244f);
                PlaceSpeakerParts(140f, 0f, 0f, 140f, 140f, 152f, 0f, 348f, 48f, 152f, 50f, 348f, 90f);
            }
            else if (screen == "tavern")
            {
                PlaceOnScreen(speakerRoot, 170f, 104f, 600f, 264f);
                PlaceSpeakerParts(160f, 0f, 0f, 160f, 160f, 172f, 0f, 258f, 48f, 172f, 50f, 258f, 110f);
            }
            else if (screen == "stables")
            {
                PlaceOnScreen(speakerRoot, 600f, 120f, 1880f, 270f);
                PlaceSpeakerParts(150f, 0f, 0f, 150f, 150f, 166f, 0f, 1114f, 48f, 166f, 50f, 1114f, 100f);
            }
        }

        void PlaceSpeakerParts(float portrait, float px, float py, float pw, float ph, float nx, float ny, float nw, float nh, float tx, float ty, float tw, float th)
        {
            Transform frame = speakerRoot.Find("Content/Frame");
            Transform names = speakerRoot.Find("Content/Names");
            if (frame is RectTransform frameRt)
            {
                frameRt.anchorMin = new Vector2(0f, 1f);
                frameRt.anchorMax = new Vector2(0f, 1f);
                frameRt.pivot = new Vector2(0f, 1f);
                frameRt.anchoredPosition = new Vector2(px, -py);
                frameRt.sizeDelta = new Vector2(pw, ph);
                Transform window = frameRt.Find("Window");
                if (window is RectTransform windowRt)
                {
                    float inset = Mathf.Max(8f, portrait * 0.08f);
                    windowRt.offsetMin = new Vector2(inset, inset);
                    windowRt.offsetMax = new Vector2(-inset, -inset);
                }
            }

            if (names is RectTransform namesRt)
            {
                namesRt.anchorMin = new Vector2(0f, 1f);
                namesRt.anchorMax = new Vector2(0f, 1f);
                namesRt.pivot = new Vector2(0f, 1f);
                namesRt.anchoredPosition = new Vector2(nx, -ny);
                namesRt.sizeDelta = new Vector2(nw, nh);
            }

            bool compact = nh < 80f;
            if (speakerName != null)
            {
                speakerName.enableAutoSizing = false;
                speakerName.fontSize = compact ? 20f : 26f;
                speakerName.alignment = TextAlignmentOptions.MidlineLeft;
                speakerName.textWrappingMode = TextWrappingModes.NoWrap;
                speakerName.overflowMode = TextOverflowModes.Overflow;
                var nameFit = speakerName.GetComponent<LayoutElement>();
                if (nameFit != null)
                {
                    nameFit.minHeight = compact ? 28f : 40f;
                    nameFit.preferredHeight = nameFit.minHeight;
                }

                speakerName.ForceMeshUpdate();
            }

            if (speakerRole != null)
            {
                speakerRole.enableAutoSizing = false;
                speakerRole.fontSize = compact ? 16f : 18f;
                speakerRole.alignment = TextAlignmentOptions.MidlineLeft;
                speakerRole.textWrappingMode = TextWrappingModes.NoWrap;
                speakerRole.overflowMode = TextOverflowModes.Ellipsis;
                var roleFit = speakerRole.GetComponent<LayoutElement>();
                if (roleFit != null)
                {
                    roleFit.minHeight = compact ? 20f : 22f;
                    roleFit.preferredHeight = roleFit.minHeight;
                }
            }

            if (speakerBody != null)
            {
                var talk = speakerBody.rectTransform;
                talk.anchorMin = new Vector2(0f, 1f);
                talk.anchorMax = new Vector2(0f, 1f);
                talk.pivot = new Vector2(0f, 1f);
                talk.anchoredPosition = new Vector2(tx, -ty);
                talk.sizeDelta = new Vector2(tw, th);
                speakerBody.textWrappingMode = TextWrappingModes.Normal;
                speakerBody.overflowMode = TextOverflowModes.Ellipsis;
                speakerBody.maxVisibleLines = 3;
                speakerBody.enableAutoSizing = true;
                speakerBody.fontSizeMin = 16f;
                speakerBody.fontSizeMax = 22f;
                speakerBody.alignment = TextAlignmentOptions.TopLeft;
                speakerBody.ForceMeshUpdate();
                for (int size = 22; size >= 16 && speakerBody.textInfo.lineCount > 3; size--)
                {
                    speakerBody.enableAutoSizing = false;
                    speakerBody.fontSize = size;
                    speakerBody.ForceMeshUpdate();
                }
            }

            if (speakerPortrait != null && speakerPortrait.sprite != null)
                FitPortrait(speakerPortrait.sprite);
        }

        void BuildArrival(RectTransform root)
        {
            arrivalRoot = Child(root, "Arrival");
            Stretch(arrivalRoot);
            RaiseCanvas(arrivalRoot.gameObject, 54);
            arrivalGroup = arrivalRoot.gameObject.AddComponent<CanvasGroup>();
            arrivalImage = arrivalRoot.gameObject.AddComponent<RawImage>();
            arrivalImage.raycastTarget = true;
            var plate = Child(arrivalRoot, "NamePlate");
            plate.anchorMin = new Vector2(0.5f, 0f);
            plate.anchorMax = new Vector2(0.5f, 0f);
            plate.pivot = new Vector2(0.5f, 0f);
            plate.anchoredPosition = new Vector2(0f, 72f);
            plate.sizeDelta = new Vector2(720f, 88f);
            var plateImage = plate.gameObject.AddComponent<Image>();
            plateImage.sprite = quad;
            plateImage.color = new Color(0.08f, 0.05f, 0.03f, 0.88f);
            plateImage.raycastTarget = false;
            arrivalName = Body(plate, UiType.Header, TextAlignmentOptions.Center);
            arrivalName.font = FrontArt.Display();
            arrivalName.color = Ink;
            Stretch(arrivalName.rectTransform, 8f);
            arrivalRoot.gameObject.SetActive(false);
        }

        void BeginArrivalCard()
        {
            if (session == null)
                return;
            Texture2D city = CityGround(session.Dock);
            if (city == null)
                return;
            if (introOpen)
            {
                arrivalWaiting = true;
                arrivalPlace = session.Dock;
                return;
            }

            ShowArrivalCard(session.Dock, city);
        }

        void ShowArrivalCard(PlaceId place, Texture2D city)
        {
            if (arrivalRoot == null || city == null)
                return;
            arrivalPlace = place;
            arrivalWaiting = false;
            arrivalOpen = true;
            arrivalFading = false;
            arrivalLeft = ArrivalHold;
            arrivalImage.texture = city;
            arrivalImage.color = Color.white;
            arrivalName.text = CaravanSession.PlaceName(place);
            arrivalGroup.alpha = 1f;
            arrivalRoot.gameObject.SetActive(true);
            arrivalRoot.SetAsLastSibling();
        }

        bool TickArrival()
        {
            if (arrivalWaiting && !introOpen && session != null)
            {
                Texture2D city = CityGround(arrivalPlace);
                if (city != null)
                    ShowArrivalCard(arrivalPlace, city);
                else
                    arrivalWaiting = false;
            }

            if (!arrivalOpen || arrivalRoot == null)
                return false;

            if (!arrivalFading && ArrivalSkipped())
                arrivalFading = true;

            float step = Time.unscaledDeltaTime;
            if (!arrivalFading)
            {
                arrivalLeft -= step;
                if (arrivalLeft <= 0f)
                    arrivalFading = true;
            }
            else
            {
                arrivalGroup.alpha = Mathf.MoveTowards(arrivalGroup.alpha, 0f, step / ArrivalFade);
                if (arrivalGroup.alpha <= 0.01f)
                {
                    arrivalOpen = false;
                    arrivalFading = false;
                    arrivalRoot.gameObject.SetActive(false);
                    return false;
                }
            }

            return true;
        }

        bool ArrivalSkipped()
        {
            Mouse mouse = Mouse.current;
            if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame))
                return true;
            Keyboard keyboard = Keyboard.current;
            return keyboard != null && keyboard.anyKey.wasPressedThisFrame;
        }

        void BuildRumourPopup(RectTransform root)
        {
            rumourRoot = Child(root, "RumourPopup");
            Stretch(rumourRoot);
            RaiseCanvas(rumourRoot.gameObject, 64);
            var backdrop = Child(rumourRoot, "Backdrop");
            Stretch(backdrop);
            ImageOn(backdrop, UiType.Backdrop, true);
            var panel = Child(rumourRoot, "Panel");
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.pivot = new Vector2(0.5f, 0.5f);
            panel.sizeDelta = new Vector2(820f, 280f);
            FrameSheet(panel, true);
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(48, 48, 36, 36);
            layout.spacing = 16f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            TextMeshProUGUI header = Body(panel, UiType.Header, TextAlignmentOptions.Center);
            header.font = FrontArt.Display();
            header.color = FrontUi.Gold;
            header.text = "Rumour";
            header.gameObject.AddComponent<LayoutElement>().preferredHeight = 48f;
            rumourBody = Body(panel, UiType.Body, TextAlignmentOptions.Center);
            rumourBody.color = Ink;
            rumourBody.textWrappingMode = TextWrappingModes.Normal;
            rumourBody.gameObject.AddComponent<LayoutElement>().preferredHeight = 96f;
            Button close = StackButton(panel, "Close", CloseRumourPopup);
            close.GetComponent<LayoutElement>().preferredHeight = 56f;
            rumourRoot.gameObject.SetActive(false);
        }

        void OpenRumourPopup()
        {
            if (rumourRoot == null || session == null)
                return;
            rumourBody.text = session.RumourBoardLine(0) ?? "";
            rumourOpen = true;
            rumourRoot.gameObject.SetActive(true);
            rumourRoot.SetAsLastSibling();
        }

        void CloseRumourPopup()
        {
            rumourOpen = false;
            rumourClosedThisFrame = true;
            if (rumourRoot != null)
                rumourRoot.gameObject.SetActive(false);
        }

        void ReadRumourKeys()
        {
            if (!rumourOpen || introOpen)
                return;
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
                return;
            if (keyboard.enterKey.wasPressedThisFrame
                || keyboard.numpadEnterKey.wasPressedThisFrame
                || keyboard.escapeKey.wasPressedThisFrame
                || keyboard.spaceKey.wasPressedThisFrame)
                CloseRumourPopup();
        }

        bool RumourPopupUp()
        {
            return rumourOpen;
        }
    }
}
