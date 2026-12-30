using Caravans.FrontDoor;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Caravans.Play
{
    public sealed partial class PlayPresenter
    {
        const float TownBottom = 0f;

        RectTransform marketPanel;
        RectTransform caravanPanel;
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
            rect.offsetMin = new Vector2(x0, y0);
            rect.offsetMax = new Vector2(x1, -y1);
        }

        static void FillBody(RectTransform rect, float x0, float x1)
        {
            PlaceOnBody(rect, x0, 0f, x1, 0f);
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

        bool townLayoutRetry;
        bool townLayoutArmed;

        void LayoutTown()
        {
            if (session == null || session.Traveling)
                return;
            Canvas.ForceUpdateCanvases();
            LayoutLocationBar();
            float bodyW = townBody != null && townBody.rect.width > 8f ? townBody.rect.width : 1920f - LocationGap * 2f;
            if (!townLayoutArmed)
            {
                townLayoutArmed = true;
                townLayoutRetry = true;
            }
            float travelH = 1080f - TopBarHeight;
            float midH = travelH - DockHeight - LocationGap * 2f;
            float mapW = Mathf.Max(8f, midH) * RoadPath.Aspect;
            float rowW = GatesPanelWidth + LocationGap + mapW;
            float rowLeft = Mathf.Max(0f, (bodyW - rowW) * 0.5f);
            FillBody(gatesColumn, rowLeft, rowLeft + GatesPanelWidth - bodyW);
            if (marketPanel != null)
                FillBody(marketPanel, 0f, -(CaravanPanelWidth + LocationGap));
            if (caravanPanel != null)
                FillBody(caravanPanel, bodyW - CaravanPanelWidth, 0f);
            PlaceTavernKit(session.Dock == PlaceId.Kharun);
            PlaceStables();
            PlaceSpeaker();
            if (gatesColumn != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(gatesColumn);
            if (locationBar != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(locationBar);
            LayoutLocationBar();
        }

        void LayoutLocationBar()
        {
            if (locationBar == null)
                return;
            Transform seals = locationBar.Find("Content/Seals");
            if (seals == null)
                return;
            var grid = seals.GetComponent<GridLayoutGroup>();
            var sealsRt = seals as RectTransform;
            if (grid == null || sealsRt == null)
                return;
            float w = sealsRt.rect.width;
            float h = sealsRt.rect.height;
            if (w < 8f || h < 8f)
                return;
            float cellW = (w - grid.padding.horizontal - grid.spacing.x) * 0.5f;
            float cellH = (h - grid.padding.vertical - grid.spacing.y) * 0.5f;
            grid.cellSize = new Vector2(Mathf.Max(8f, cellW), Mathf.Max(8f, cellH));
        }

        void PlaceSpeaker()
        {
            if (speakerRoot == null || locationBar == null)
                return;
            Transform content = locationBar.Find("Content");
            if (content is RectTransform contentRt)
            {
                speakerRoot.SetParent(contentRt, false);
                speakerRoot.anchorMin = new Vector2(0f, 0f);
                speakerRoot.anchorMax = new Vector2(0.60f, 1f);
                speakerRoot.pivot = new Vector2(0.5f, 0.5f);
                speakerRoot.offsetMin = Vector2.zero;
                speakerRoot.offsetMax = new Vector2(-8f, 0f);
            }

            float inner = speakerRoot.rect.height;
            float portrait = inner > 24f ? Mathf.Min(170f, inner - 16f) : 170f;
            PlaceSpeakerParts(portrait, 8f, 8f, portrait, portrait, portrait + 20f, 4f, 360f, 88f, portrait + 20f, 92f, 0f, 0f);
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
                namesRt.anchorMax = new Vector2(1f, 1f);
                namesRt.pivot = new Vector2(0f, 1f);
                namesRt.anchoredPosition = new Vector2(nx, -ny);
                namesRt.sizeDelta = new Vector2(-nx - 8f, nh);
            }

            if (speakerName != null)
            {
                speakerName.enableAutoSizing = false;
                speakerName.fontSize = 26f;
                speakerName.alignment = TextAlignmentOptions.MidlineLeft;
                speakerName.textWrappingMode = TextWrappingModes.NoWrap;
                speakerName.overflowMode = TextOverflowModes.Overflow;
                var nameFit = speakerName.GetComponent<LayoutElement>();
                if (nameFit != null)
                {
                    nameFit.minHeight = 36f;
                    nameFit.preferredHeight = 36f;
                }

                speakerName.ForceMeshUpdate();
            }

            if (speakerRole != null)
            {
                speakerRole.enableAutoSizing = false;
                speakerRole.fontSize = UiType.Small;
                speakerRole.alignment = TextAlignmentOptions.MidlineLeft;
                speakerRole.textWrappingMode = TextWrappingModes.NoWrap;
                speakerRole.overflowMode = TextOverflowModes.Overflow;
                var roleFit = speakerRole.GetComponent<LayoutElement>();
                if (roleFit != null)
                {
                    roleFit.minHeight = 28f;
                    roleFit.preferredHeight = 28f;
                }
            }

            if (speakerBody != null)
            {
                var talk = speakerBody.rectTransform;
                talk.anchorMin = new Vector2(0f, 0f);
                talk.anchorMax = new Vector2(1f, 1f);
                talk.pivot = new Vector2(0f, 1f);
                talk.offsetMin = new Vector2(tx, 4f);
                talk.offsetMax = new Vector2(-8f, -ty);
                speakerBody.textWrappingMode = TextWrappingModes.Normal;
                speakerBody.overflowMode = TextOverflowModes.Overflow;
                speakerBody.maxVisibleLines = 99999;
                speakerBody.enableAutoSizing = false;
                speakerBody.fontSize = UiType.Small;
                speakerBody.alignment = TextAlignmentOptions.TopLeft;
            }

            if (speakerPortrait != null && speakerPortrait.sprite != null)
                FitPortrait(speakerPortrait.sprite);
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
            rumourBody.text = session.RumourPopupLine() ?? "";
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
