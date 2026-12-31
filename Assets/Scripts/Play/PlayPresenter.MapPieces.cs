using System;
using System.Collections.Generic;
using System.Text;
using Caravans.FrontDoor;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Caravans.Play
{
    public sealed partial class PlayPresenter
    {
        enum LandmarkDepart
        {
            None,
            Gate,
            Final,
            Return
        }

        GameObject tavernBoard;
        RectTransform tavernRows;
        ScrollRect tavernScroll;
        RectTransform mapFooter;
        readonly List<Button> tavernBuys = new List<Button>();
        string tavernCopy = string.Empty;
        bool tavernFocusMap;
        bool tavernFocusRumours;
        bool leafOpen;
        int leafPiece;
        RectTransform leafRoot;
        RectTransform leafPanel;
        TextMeshProUGUI leafTitle;
        TextMeshProUGUI leafByline;
        TextMeshProUGUI leafBody;
        const float LeafLineWidth = 944f;
        const float LeafPanelWidth = 1040f;
        Button sarnRoadButton;
        bool sarnRoadLit;
        LandmarkDepart landmarkDepart;
        RectTransform endRoot;
        RectTransform endRows;
        RectTransform endCredits;
        ScrollRect endScroll;
        TextMeshProUGUI endTitleText;
        TextMeshProUGUI endBodyText;
        Button endTitleButton;
        Image jumpVeil;
        JumpFadePhase jumpPhase;
        float jumpTime;
        Action jumpCommit;
        bool eventWasEnabled = true;

        enum JumpFadePhase
        {
            None,
            In,
            Hold,
            Out
        }

        void BuildTavernBoard(RectTransform spot)
        {
            var board = Child(spot, "MapBoard");
            Stretch(board, 16f);
            FrameSheet(board, false);
            var scrollRt = Child(board, "Scroll");
            Stretch(scrollRt, 8f);
            var scroll = scrollRt.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 24f;
            var viewport = Child(scrollRt, "Viewport");
            Stretch(viewport);
            var viewportImage = viewport.gameObject.AddComponent<Image>();
            viewportImage.sprite = quad;
            viewportImage.color = new Color(1f, 1f, 1f, 0.01f);
            viewportImage.raycastTarget = true;
            var mask = viewport.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = false;
            var content = Child(viewport, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, 0f);
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 4f;
            layout.padding = new RectOffset(12, 12, 8, 8);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport;
            scroll.content = content;
            tavernRows = content;
            tavernBoard = board.gameObject;
            tavernScroll = scroll;
        }

        void BuildEndScreen(RectTransform root)
        {
            endRoot = Child(root, "EndScreen");
            Stretch(endRoot);
            RaiseCanvas(endRoot.gameObject, 70);
            FrontUi.WoodSheet(endRoot);
            var layout = endRoot.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8f;
            int wood = (int)UiType.WoodEdge;
            layout.padding = new RectOffset(wood, wood, wood, wood);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            endTitleText = Body(endRoot, UiType.Header, TextAlignmentOptions.Center);
            endTitleText.color = FrontUi.Gold;
            endTitleText.gameObject.AddComponent<LayoutElement>().preferredHeight = 52f;
            var scrollRt = Child(endRoot, "Scroll");
            var scrollFit = scrollRt.gameObject.AddComponent<LayoutElement>();
            scrollFit.flexibleHeight = 1f;
            scrollFit.minHeight = 120f;
            endScroll = scrollRt.gameObject.AddComponent<ScrollRect>();
            endScroll.horizontal = false;
            endScroll.vertical = true;
            endScroll.movementType = ScrollRect.MovementType.Clamped;
            endScroll.scrollSensitivity = 24f;
            var viewport = Child(scrollRt, "Viewport");
            Stretch(viewport);
            var viewportImage = viewport.gameObject.AddComponent<Image>();
            viewportImage.sprite = quad;
            viewportImage.color = new Color(1f, 1f, 1f, 0.01f);
            viewportImage.raycastTarget = true;
            var mask = viewport.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = false;
            var content = Child(viewport, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, 0f);
            var contentLayout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            contentLayout.spacing = 16f;
            contentLayout.childAlignment = TextAnchor.UpperCenter;
            contentLayout.childControlWidth = true;
            contentLayout.childControlHeight = true;
            contentLayout.childForceExpandWidth = true;
            contentLayout.childForceExpandHeight = false;
            var contentFit = content.gameObject.AddComponent<ContentSizeFitter>();
            contentFit.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            contentFit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            endScroll.viewport = viewport;
            endScroll.content = content;
            endRows = Child(content, "Ledger");
            var rows = endRows.gameObject.AddComponent<VerticalLayoutGroup>();
            rows.spacing = 6f;
            rows.childAlignment = TextAnchor.UpperCenter;
            rows.childControlWidth = true;
            rows.childControlHeight = true;
            rows.childForceExpandWidth = true;
            rows.childForceExpandHeight = false;
            endCredits = Child(content, "Credits");
            var credits = endCredits.gameObject.AddComponent<VerticalLayoutGroup>();
            credits.spacing = 4f;
            credits.padding = new RectOffset(12, 12, 8, 8);
            credits.childAlignment = TextAnchor.UpperCenter;
            credits.childControlWidth = true;
            credits.childControlHeight = true;
            credits.childForceExpandWidth = true;
            credits.childForceExpandHeight = false;
            var creditsFit = endCredits.gameObject.AddComponent<LayoutElement>();
            creditsFit.flexibleHeight = 0f;
            AttachSlimScrollbar(endScroll);
            endBodyText = Body(endRoot, UiType.Small, TextAlignmentOptions.TopLeft);
            endBodyText.gameObject.SetActive(false);
            var slot = Child(endRoot, "TitleButton");
            slot.gameObject.AddComponent<LayoutElement>().preferredHeight = 80f;
            endTitleButton = BarSeal(slot, "Return to the title", ReturnFromLedger);
            var buttonRt = endTitleButton.GetComponent<RectTransform>();
            buttonRt.anchorMin = buttonRt.anchorMax = new Vector2(0.5f, 0.5f);
            buttonRt.pivot = new Vector2(0.5f, 0.5f);
            buttonRt.anchoredPosition = Vector2.zero;
            ResizePlate(endTitleButton, 360f, 64f);
            endRoot.gameObject.SetActive(false);
        }

        void ReturnFromLedger()
        {
            GameMusic.StopForTitle();
            PlaySfx.StopForTitle();
            RoadAmbience.StopForTitle();
            Gate.ReturnToTitle();
        }

        void RefreshMapChrome()
        {
            bool kharun = session != null && session.Dock == PlaceId.Kharun && !session.Traveling;
            bool city = session != null && EconomyCatalog.IsCity(session.Dock) && !session.Traveling;
            PlaceTavernKit(kharun);
            if (tavernBoard != null)
                tavernBoard.SetActive(city);
            if (city)
                RebuildTavernRows();
            else
                RebuildAwayAgents();
            if (endRoot != null)
            {
                bool show = session != null && session.EndScreenUp && !introOpen;
                bool was = endRoot.gameObject.activeSelf;
                endRoot.gameObject.SetActive(show);
                if (show)
                {
                    PaintEndScreen();
                    if (!was && endScroll != null)
                        endScroll.verticalNormalizedPosition = 1f;
                }
            }
        }

        void RebuildTavernRows()
        {
            if (tavernRows == null || session == null)
                return;
            for (int i = tavernBuys.Count - 1; i >= 0; i--)
            {
                if (tavernBuys[i] != null)
                    buttons.Remove(tavernBuys[i]);
            }

            tavernBuys.Clear();
            ClearChildren(tavernRows);
            ClearMapFooter();
            Canvas.ForceUpdateCanvases();
            var copy = new StringBuilder();
            AppendAgentRows(copy);

            int piece = session.MapPieceAtDock();
            if (piece <= 0)
            {
                tavernCopy = copy.ToString();
                if (tavernRows != null)
                    LayoutRebuilder.ForceRebuildLayoutImmediate(tavernRows);
                Canvas.ForceUpdateCanvases();
                PlaceTavernScroll();
                return;
            }

            TextMeshProUGUI header = Body(tavernRows, UiType.Body, TextAlignmentOptions.Center);
            header.gameObject.name = "MapHeader";
            header.color = FrontUi.Gold;
            header.text = "Sarn Heirlooms";
            header.gameObject.AddComponent<LayoutElement>().preferredHeight = 36f;
            copy.Append('\n');
            copy.Append(header.text);
            string seller = session.MapPieceSeller(piece);
            if (!string.IsNullOrEmpty(seller))
            {
                TextMeshProUGUI sellerLine = Body(tavernRows, UiType.Small, TextAlignmentOptions.Center);
                sellerLine.gameObject.name = "MapSeller";
                sellerLine.color = Ink;
                sellerLine.text = seller;
                sellerLine.richText = false;
                sellerLine.textWrappingMode = TextWrappingModes.Normal;
                sellerLine.overflowMode = TextOverflowModes.Overflow;
                sellerLine.gameObject.AddComponent<LayoutElement>().preferredHeight = CaptionHeight(sellerLine, seller);
                copy.Append('\n');
                copy.Append(seller);
            }

            var row = Child(tavernRows, "Piece" + piece);
            var layout = row.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 0f;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            bool owned = session.MapPieceOwned(piece);
            bool onSale = session.MapPieceOnSale(piece);
            string title = session.MapPieceName(piece);
            string status;
            if (owned)
                status = "Owned";
            else if (onSale)
                status = session.MapPieceListPrice(piece) + " coin";
            else
                status = string.Empty;
            TextMeshProUGUI line = Body(row, UiType.Small, TextAlignmentOptions.MidlineLeft);
            line.color = Ink;
            string full = title + "  ·  " + status;
            line.text = full;
            line.textWrappingMode = TextWrappingModes.Normal;
            line.overflowMode = TextOverflowModes.Overflow;
            line.gameObject.AddComponent<LayoutElement>().preferredHeight = CaptionHeight(line, full);
            copy.Append('\n');
            copy.Append(full);
            string caption = session.MapPieceCaption(piece);
            TextMeshProUGUI cap = Body(row, UiType.Small, TextAlignmentOptions.TopLeft);
            cap.gameObject.name = "Caption";
            cap.color = Ink;
            cap.text = caption;
            cap.richText = false;
            cap.textWrappingMode = TextWrappingModes.Normal;
            cap.overflowMode = TextOverflowModes.Ellipsis;
            cap.gameObject.AddComponent<LayoutElement>().preferredHeight = CaptionHeight(cap, caption);
            copy.Append('\n');
            copy.Append(caption);
            int shown = piece;
            if (owned && session.CanReadMapLeaf(shown))
            {
                Button read = TradeSeal(MapFooter(), "Read the heirloom", () => OpenMapLeaf(shown));
                TextMeshProUGUI readText = read.GetComponentInChildren<TextMeshProUGUI>();
                float readWidth = 130f;
                if (readText != null)
                    readWidth = Mathf.Max(130f, readText.GetPreferredValues("Read the heirloom").x + 48f);
                ResizePlate(read, readWidth, 64f);
                LayoutElement readPlate = read.GetComponent<LayoutElement>();
                readPlate.minWidth = readWidth;
                readPlate.preferredWidth = readWidth;
                readPlate.flexibleWidth = 0f;
                readPlate.minHeight = 64f;
                readPlate.preferredHeight = 64f;
                readPlate.flexibleHeight = 0f;
                read.GetComponent<RectTransform>().sizeDelta = new Vector2(readWidth, 64f);
                PaintTrade(read);
                tavernBuys.Add(read);
                copy.Append("Read the heirloom");
            }

            if (onSale)
            {
                Button buy = TradeSeal(MapFooter(), "Buy", () => BuyShownPiece(shown));
                ResizePlate(buy, 130f, 64f);
                LayoutElement buyPlate = buy.GetComponent<LayoutElement>();
                buyPlate.minWidth = 130f;
                buyPlate.preferredWidth = 130f;
                buyPlate.flexibleWidth = 0f;
                buyPlate.minHeight = 64f;
                buyPlate.preferredHeight = 64f;
                buyPlate.flexibleHeight = 0f;
                int ask = session.MapPieceAsk(shown);
                bool canBuy = session.Coin >= ask && ask >= 0;
                PaintLock(buy, canBuy, "Buy", ask >= 0 ? "Need " + ask + " coin" : "Cannot buy");
                PaintTrade(buy);
                tavernBuys.Add(buy);
                copy.Append(buy.interactable ? "\nBuy" : "\nBuy grey");
            }

            FinishMapFooter();
            tavernCopy = copy.ToString();
            if (tavernRows != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(tavernRows);
            Canvas.ForceUpdateCanvases();
            PlaceTavernScroll();
        }

        float CaptionHeight(TextMeshProUGUI label, string copy)
        {
            float width = MapTextWidth();
            float line = UiType.Small * 1.3f;
            float height = label != null ? label.GetPreferredValues(copy, width, 0f).y : 0f;
            float chars = Mathf.Max(width / (UiType.Small * 0.5f), 12f);
            float guess = Mathf.Max(line, Mathf.Ceil(Mathf.Max(copy == null ? 1 : copy.Length, 1) / chars) * line);
            if (height < line)
                height = guess;
            return height + 6f;
        }

        float MapTextWidth()
        {
            const float pad = 24f;
            if (tavernRows != null && tavernRows.rect.width > 80f)
                return tavernRows.rect.width - pad;
            if (tavernBoard != null)
            {
                float width = tavernBoard.GetComponent<RectTransform>().rect.width - 16f - pad;
                if (width > 80f)
                    return width;
            }

            return 360f;
        }

        RectTransform MapFooter()
        {
            if (mapFooter != null)
                return mapFooter;
            var board = tavernBoard.GetComponent<RectTransform>();
            mapFooter = Child(board, "MapAction");
            var layout = mapFooter.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 8, 8);
            layout.childAlignment = TextAnchor.LowerLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            return mapFooter;
        }

        void ClearMapFooter()
        {
            if (tavernBoard != null)
                DropNamed(tavernBoard.transform, "MapAction");
            mapFooter = null;
            if (tavernScroll != null)
                ResetScrollInset(tavernScroll.transform as RectTransform, 8f);
        }

        void FinishMapFooter()
        {
            if (mapFooter == null || tavernScroll == null || tavernBoard == null)
                return;
            LayoutRebuilder.ForceRebuildLayoutImmediate(mapFooter);
            float height = LayoutUtility.GetPreferredHeight(mapFooter);
            if (height < 48f)
                height = 80f;
            SeatFooter(mapFooter, tavernScroll.transform as RectTransform, 8f, height);
            Transform edge = tavernBoard.transform.Find("Edge");
            if (edge != null)
                edge.SetAsLastSibling();
        }

#if UNITY_EDITOR
        bool RumourHeaderOpen()
        {
            if (tavernRows == null)
                return false;
            for (int i = 0; i < tavernRows.childCount; i++)
            {
                Transform child = tavernRows.GetChild(i);
                if (child.name == "RumourHeader")
                    return child.gameObject.activeInHierarchy;
            }

            return false;
        }
#endif

        void PlaceTavernScroll()
        {
            if (tavernScroll == null)
                return;
            if ((!tavernFocusMap && !tavernFocusRumours) || tavernRows == null)
            {
                tavernScroll.verticalNormalizedPosition = 1f;
                return;
            }

            string headerName = tavernFocusRumours ? "RumourHeader" : "MapHeader";
            RectTransform header = null;
            for (int i = 0; i < tavernRows.childCount; i++)
            {
                if (tavernRows.GetChild(i).name == headerName)
                {
                    header = tavernRows.GetChild(i) as RectTransform;
                    break;
                }
            }

            if (header == null || tavernScroll.viewport == null)
            {
                tavernScroll.verticalNormalizedPosition = 1f;
                return;
            }

            float top = -header.anchoredPosition.y - header.rect.height * (1f - header.pivot.y);
            float max = tavernRows.rect.height - tavernScroll.viewport.rect.height;
            if (max <= 1f)
                tavernScroll.verticalNormalizedPosition = 1f;
            else
                tavernScroll.verticalNormalizedPosition = 1f - Mathf.Clamp01(top / max);
        }

        void BuildMapLeaf(RectTransform root)
        {
            leafRoot = Child(root, "MapLeaf");
            Stretch(leafRoot);
            RaiseCanvas(leafRoot.gameObject, 54);
            ImageOn(leafRoot, UiType.Backdrop, true);

            leafPanel = Child(leafRoot, "Panel");
            leafPanel.anchorMin = leafPanel.anchorMax = new Vector2(0.5f, 0.5f);
            leafPanel.pivot = new Vector2(0.5f, 0.5f);
            leafPanel.anchoredPosition = Vector2.zero;
            leafPanel.sizeDelta = new Vector2(LeafPanelWidth, 640f);
            FrameSheet(leafPanel, true);
            var layout = leafPanel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(48, 48, 36, 36);
            layout.spacing = 16f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            leafTitle = LeafLine(leafPanel, "Title", UiType.Header, TextAlignmentOptions.Center);
            leafTitle.color = FrontUi.Gold;
            leafByline = LeafLine(leafPanel, "Byline", UiType.Body, TextAlignmentOptions.Center);
            leafBody = LeafLine(leafPanel, "Body", UiType.Body, TextAlignmentOptions.TopLeft);
            var closeHost = Child(leafPanel, "Close");
            var closeFit = closeHost.gameObject.AddComponent<LayoutElement>();
            closeFit.preferredWidth = LeafLineWidth;
            closeFit.preferredHeight = 72f;
            closeFit.minHeight = 72f;
            var closeRow = closeHost.gameObject.AddComponent<HorizontalLayoutGroup>();
            closeRow.childAlignment = TextAnchor.MiddleCenter;
            closeRow.childControlWidth = false;
            closeRow.childControlHeight = false;
            closeRow.childForceExpandWidth = false;
            closeRow.childForceExpandHeight = false;
            StackButton(closeHost, "Close", CloseMapLeaf);
            leafRoot.gameObject.SetActive(false);
        }

        TextMeshProUGUI LeafLine(RectTransform parent, string name, float size, TextAlignmentOptions align)
        {
            var host = Child(parent, name);
            var element = host.gameObject.AddComponent<LayoutElement>();
            element.preferredWidth = LeafLineWidth;
            element.preferredHeight = size * 1.4f;
            element.minHeight = element.preferredHeight;
            TextMeshProUGUI label = Body(host, size, align);
            label.color = Ink;
            label.richText = false;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.overflowMode = TextOverflowModes.Overflow;
            Shade(label);
            Stretch(label.rectTransform);
            return label;
        }

        void OpenMapLeaf(int oneBased)
        {
            if (session == null || !session.CanReadMapLeaf(oneBased))
                return;
            leafPiece = oneBased;
            leafOpen = true;
            Redraw();
        }

        void CloseMapLeaf()
        {
            leafOpen = false;
            Redraw();
        }

        bool ShowMapLeaf()
        {
            if (!leafOpen || session == null)
                return false;
            if (session.Traveling || introOpen || optionsOpen || logbookOpen || loreOpen || WantTavernEntry())
                return false;
            if (session.EndScreenUp || session.RestPending || hintOpen || swiftOpen)
                return false;
            if (page != Page.Plaza || plazaSpot != PlazaSpot.Tavern)
                return false;
            return session.CanReadMapLeaf(leafPiece);
        }

        void ApplyMapLeaf()
        {
            if (leafOpen && (session == null || session.Traveling || page != Page.Plaza || plazaSpot != PlazaSpot.Tavern || !session.CanReadMapLeaf(leafPiece)))
                leafOpen = false;
            bool show = ShowMapLeaf();
            if (leafRoot == null)
                return;
            leafRoot.gameObject.SetActive(show);
            if (!show)
                return;
            PaintMapLeaf();
            leafRoot.SetAsLastSibling();
        }

        void PaintMapLeaf()
        {
            string title;
            string byline;
            string body;
            if (session == null || !session.TryMapLeaf(leafPiece, out title, out byline, out body))
                return;
            SetLeafLine(leafTitle, title, UiType.Header);
            SetLeafLine(leafByline, byline, UiType.Body);
            SetLeafLine(leafBody, body, UiType.Body);
            if (leafTitle != null)
                leafTitle.color = FrontUi.Gold;
            FitLeafPanel();
            if (leafPanel != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(leafPanel);
        }

        void SetLeafLine(TextMeshProUGUI label, string copy, float size)
        {
            if (label == null)
                return;
            if (copy == null)
                copy = string.Empty;
            label.text = copy;
            float height = label.GetPreferredValues(copy, LeafLineWidth, 0f).y;
            float line = size * 1.35f;
            float guess = Mathf.Max(line, Mathf.Ceil(Mathf.Max(copy.Length, 1) / 52f) * line);
            if (height < guess * 0.6f)
                height = guess;
            var host = label.transform.parent as RectTransform;
            LayoutElement element = host != null ? host.GetComponent<LayoutElement>() : null;
            if (element == null)
                return;
            element.preferredWidth = LeafLineWidth;
            element.preferredHeight = height + 6f;
            element.minHeight = element.preferredHeight;
        }

        void FitLeafPanel()
        {
            if (leafPanel == null)
                return;
            float height = 72f;
            int shown = 0;
            for (int i = 0; i < leafPanel.childCount; i++)
            {
                var child = leafPanel.GetChild(i) as RectTransform;
                if (child == null || !child.gameObject.activeSelf)
                    continue;
                LayoutElement element = child.GetComponent<LayoutElement>();
                if (element == null || element.preferredHeight < 0f)
                    continue;
                height += element.preferredHeight;
                shown++;
            }

            if (shown > 1)
                height += 16f * (shown - 1);
            leafPanel.sizeDelta = new Vector2(LeafPanelWidth, height);
        }

        void ReadMapLeafKeys()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
                return;
            bool dismiss = keyboard.enterKey.wasPressedThisFrame
                || keyboard.numpadEnterKey.wasPressedThisFrame
                || keyboard.spaceKey.wasPressedThisFrame
                || keyboard.escapeKey.wasPressedThisFrame;
            if (dismiss)
                CloseMapLeaf();
        }

        void RebuildAwayAgents()
        {
            if (awayAgents == null)
                return;
            ClearTavernBuys();
            ClearChildren(awayAgents);
            Canvas.ForceUpdateCanvases();
            var copy = new StringBuilder();
            int rows = 0;
            if (session != null && !session.Traveling)
            {
                rows += AppendAgentRow(awayAgents, copy, "Smuggler", "makes the 1 AP choice free on its cards, and lowers the gate inspection.", true);
                rows += AppendAgentRow(awayAgents, copy, "Haggler", "cuts the spread from 8% to 5% each way.", true);
                rows += AppendAgentRow(awayAgents, copy, "Survivalist", "covers ration, water, and weather cards.", true);
            }

            var fit = awayAgents.GetComponent<LayoutElement>();
            if (fit != null)
            {
                float height = 0f;
                int shown = 0;
                for (int i = 0; i < awayAgents.childCount; i++)
                {
                    LayoutElement rowFit = awayAgents.GetChild(i).GetComponent<LayoutElement>();
                    if (rowFit == null || rowFit.preferredHeight < 0f)
                        continue;
                    height += rowFit.preferredHeight;
                    shown++;
                }

                if (shown > 1)
                    height += 4f * (shown - 1);
                fit.preferredHeight = height;
                fit.minHeight = height;
            }

            awayAgents.gameObject.SetActive(rows > 0);
            tavernCopy = copy.ToString();
        }

        void ClearTavernBuys()
        {
            for (int i = tavernBuys.Count - 1; i >= 0; i--)
            {
                if (tavernBuys[i] != null)
                    buttons.Remove(tavernBuys[i]);
            }

            tavernBuys.Clear();
        }

        void AppendAgentRows(StringBuilder copy)
        {
            if (awayAgents != null)
                awayAgents.gameObject.SetActive(false);
            TextMeshProUGUI header = Body(tavernRows, UiType.Body, TextAlignmentOptions.Center);
            header.color = FrontUi.Gold;
            header.text = "Agents";
            header.gameObject.AddComponent<LayoutElement>().preferredHeight = 32f;
            copy.Append(header.text);
            AppendAgentRow(tavernRows, copy, "Smuggler", "makes the 1 AP choice free on its cards, and lowers the gate inspection.", true);
            AppendAgentRow(tavernRows, copy, "Haggler", "cuts the spread from 8% to 5% each way.", true);
            AppendAgentRow(tavernRows, copy, "Survivalist", "covers ration, water, and weather cards.", true);
        }

        int AppendAgentRow(RectTransform parent, StringBuilder copy, string role, string effect, bool kharun)
        {
            bool hired = session.AgentHired(role);
            bool offered = string.Equals(session.TavernOfferRole(), role, System.StringComparison.Ordinal);
            if (!hired && !offered)
                return 0;
            var row = Child(parent, role);
            var layout = row.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8f;
            layout.padding = new RectOffset(0, 0, 2, 2);
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            float rowWidth = AgentRowWidth(parent);
            int cost = session.AgentHireCost(role);
            int wage = session.AgentWage(role);
            TextMeshProUGUI text = Body(row, UiType.Small, TextAlignmentOptions.TopLeft);
            text.color = Ink;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.text = hired
                ? role + "  ·  " + effect + "\nWage " + wage + " coin at dawn"
                : role + "  ·  " + effect;
            float textHeight = text.GetPreferredValues(text.text, rowWidth, 0f).y;
            float line = UiType.Small * 1.3f;
            if (textHeight < line)
                textHeight = line;
            textHeight += 4f;
            var textFit = text.gameObject.AddComponent<LayoutElement>();
            textFit.minWidth = 0f;
            textFit.preferredWidth = rowWidth;
            textFit.flexibleWidth = 0f;
            textFit.minHeight = textHeight;
            textFit.preferredHeight = textHeight;
            var rowFit = row.gameObject.AddComponent<LayoutElement>();
            rowFit.minWidth = 0f;
            rowFit.preferredWidth = rowWidth;
            rowFit.flexibleWidth = 0f;
            rowFit.minHeight = textHeight + 8f + 64f + 4f;
            rowFit.preferredHeight = rowFit.minHeight;
            copy.Append('\n');
            copy.Append(text.text);
            string shown = role;
            if (hired)
                AddAgentPlate(row, copy, "Dismiss", true, () => DismissShownAgent(shown));
            else
            {
                bool live = session.CanHireAgent(shown) && session.Coin >= cost;
                string hireReady = "HIRE · " + cost + " coin";
                string hireLock = HireLock(shown, cost);
                AddAgentPlate(row, copy, live ? hireReady : hireLock, live, () => HireShownAgent(shown));
            }

            return 1;
        }

        float AgentRowWidth(RectTransform parent)
        {
            if (parent != null && parent.rect.width > 80f)
                return parent.rect.width;
            if (parent == awayAgents && tavernKit != null && tavernKit.rect.width > 80f)
                return tavernKit.rect.width - 64f;
            return MapTextWidth();
        }

        void AddAgentPlate(RectTransform row, StringBuilder copy, string label, bool live, UnityEngine.Events.UnityAction action)
        {
            Button plate = TradeSeal(row, label, action);
            plate.interactable = live;
            TextMeshProUGUI plateText = plate.GetComponentInChildren<TextMeshProUGUI>();
            if (plateText != null)
            {
                plateText.textWrappingMode = TextWrappingModes.Normal;
                plateText.overflowMode = TextOverflowModes.Truncate;
                plateText.enableAutoSizing = true;
                plateText.fontSizeMin = 12f;
            }

            float labelWidth = plateText != null ? plateText.GetPreferredValues(label).x : 0f;
            float width = Mathf.Max(130f, labelWidth + 48f);
            ResizePlate(plate, width, 64f);
            LayoutElement fit = plate.GetComponent<LayoutElement>();
            fit.minWidth = width;
            fit.preferredWidth = width;
            fit.flexibleWidth = 0f;
            fit.minHeight = 64f;
            fit.preferredHeight = 64f;
            fit.flexibleHeight = 0f;
            var plateRect = plate.GetComponent<RectTransform>();
            plateRect.sizeDelta = new Vector2(width, 64f);
            if (plateText != null)
            {
                LayoutElement textFit = plateText.GetComponent<LayoutElement>();
                if (textFit != null)
                {
                    textFit.minWidth = 0f;
                    textFit.preferredWidth = labelWidth;
                    textFit.flexibleWidth = 0f;
                }
            }

            PaintTrade(plate);
            tavernBuys.Add(plate);
            copy.Append(live ? "\n" + label : "\n" + label + " grey");
        }

        string HireLock(string role, int cost)
        {
            if (!session.CanHireAgent(role))
                return "Both agent slots are full";
            if (session.Coin < cost)
                return "Need " + cost + " coin";
            return "Cannot hire";
        }

        void HireShownAgent(string role)
        {
            session.TryHireAgent(role);
            Redraw();
        }

        void DismissShownAgent(string role)
        {
            session.TryDismissAgent(role);
            Redraw();
        }

        void BuyShownPiece(int oneBased)
        {
            int owned = session.OwnedMapPieces;
            session.TryBuyMapPiece(oneBased);
            if (session.OwnedMapPieces == 1 && owned == 0)
                geshSarnFirst = true;
            if (session.MapJourneyUnlocked && owned < session.OwnedMapPieces)
                geshSarnAll = true;
            Redraw();
        }

        void PaintEndScreen()
        {
            if (endTitleText != null)
                endTitleText.text = session.EndTitle;
            if (endBodyText != null)
                endBodyText.text = session.EndLedger();
            if (endTitleButton != null)
            {
                TextMeshProUGUI label = endTitleButton.GetComponentInChildren<TextMeshProUGUI>();
                if (label != null)
                {
                    label.text = session.EndButtonLabel;
                    label.color = Ink;
                }
            }

            float keep = endScroll != null ? endScroll.verticalNormalizedPosition : 1f;
            RebuildEndRows();
            RebuildEndCredits();
            Canvas.ForceUpdateCanvases();
            RebuildEndCredits();
            if (endScroll != null)
                endScroll.verticalNormalizedPosition = keep;
        }

        void RebuildEndCredits()
        {
            if (endCredits == null)
                return;
            ClearChildren(endCredits);
            EndScreenFile file = GameConfig.EndScreen;
            if (file == null || string.IsNullOrEmpty(file.credits))
                return;
            string[] lines = file.credits.Replace("\r\n", "\n").Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string text = lines[i];
                if (string.IsNullOrEmpty(text))
                {
                    RectTransform gap = Child(endCredits, "Gap");
                    var gapFit = gap.gameObject.AddComponent<LayoutElement>();
                    gapFit.preferredHeight = 16f;
                    gapFit.minHeight = 16f;
                    continue;
                }

                bool header = CreditHeader(file.creditHeaders, text);
                TextMeshProUGUI line = Body(endCredits, header ? UiType.Header : UiType.Body, TextAlignmentOptions.Center);
                line.color = Ink;
                line.text = text;
                line.textWrappingMode = TextWrappingModes.Normal;
                line.overflowMode = TextOverflowModes.Overflow;
            }
        }

        static bool CreditHeader(string[] headers, string text)
        {
            if (headers == null || string.IsNullOrEmpty(text))
                return false;
            for (int i = 0; i < headers.Length; i++)
            {
                if (headers[i] == text)
                    return true;
            }

            return false;
        }

        void RebuildEndRows()
        {
            if (endRows == null || session == null)
                return;
            ClearChildren(endRows);
            EndScreenFile file = GameConfig.EndScreen;
            if (file != null && file.lines != null)
            {
                for (int i = 0; i < file.lines.Length; i++)
                    LedgerLine(file.lines[i], false);
            }

            if (file != null && !string.IsNullOrEmpty(file.footer))
                LedgerLine(file.footer, false);
            if (file != null && !string.IsNullOrEmpty(file.statsHeading))
                LedgerLine(file.statsHeading, true);
            if (file == null || file.stats == null)
                return;
            for (int i = 0; i < file.stats.Length; i++)
            {
                EndScreenFile.Stat stat = file.stats[i];
                if (stat == null || string.IsNullOrEmpty(stat.key))
                    continue;
                LedgerStat(stat.label, session.EndStat(stat.key));
            }
        }

        void LedgerLine(string text, bool heading)
        {
            TextMeshProUGUI line = Body(endRows, heading ? UiType.Body : UiType.Small, TextAlignmentOptions.Center);
            line.color = heading ? FrontUi.Gold : Ink;
            line.text = text;
            line.textWrappingMode = TextWrappingModes.Normal;
            line.gameObject.AddComponent<LayoutElement>().preferredHeight = heading ? 40f : 32f;
        }

        void LedgerStat(string label, string value)
        {
            const float valueWidth = 760f;
            RectTransform row = Child(endRows, "Stat");
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 16f;
            layout.padding = new RectOffset(24, 24, 2, 2);
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            TextMeshProUGUI name = Body(row, UiType.Small, TextAlignmentOptions.MidlineLeft);
            name.color = Ink;
            name.text = label;
            name.textWrappingMode = TextWrappingModes.Normal;
            var nameFit = name.gameObject.AddComponent<LayoutElement>();
            nameFit.flexibleWidth = 1f;
            TextMeshProUGUI figure = Body(row, UiType.Small, TextAlignmentOptions.MidlineRight);
            figure.color = Ink;
            figure.text = value;
            figure.textWrappingMode = TextWrappingModes.Normal;
            figure.overflowMode = TextOverflowModes.Overflow;
            float textH = figure.GetPreferredValues(value, valueWidth, 0f).y;
            if (textH < 32f)
                textH = 32f;
            textH = Mathf.Ceil(textH);
            var rowFit = row.gameObject.AddComponent<LayoutElement>();
            rowFit.preferredHeight = textH + 4f;
            rowFit.minHeight = textH + 4f;
            nameFit.preferredHeight = textH;
            var figureFit = figure.gameObject.AddComponent<LayoutElement>();
            figureFit.preferredWidth = valueWidth;
            figureFit.minWidth = valueWidth;
            figureFit.preferredHeight = textH;
            figureFit.minHeight = textH;
        }

        void ShowRestCard()
        {
            if (supplyGoButton != null)
                supplyGoButton.gameObject.SetActive(false);
            cardTitle.font = FrontArt.Display();
            cardBody.font = FrontArt.Regular();
            cardTitle.color = FrontUi.Gold;
            cardBody.color = Ink;
            cardBody.textWrappingMode = TextWrappingModes.Normal;
            cardTitle.text = session.RestTitle;
            string scene = session.RestScene;
            if (!session.MapJourneyUnlocked)
                scene += "\n\n" + session.RestEmbarkLockLine;
            cardBody.text = scene;
            dawnButton.gameObject.SetActive(false);
            duskButton.gameObject.SetActive(false);
            confirmPaceButton.gameObject.SetActive(false);
            backPaceButton.gameObject.SetActive(false);
            campButton.gameObject.SetActive(false);
            continueButton.gameObject.SetActive(false);
            if (encounterChoiceA != null)
                encounterChoiceA.gameObject.SetActive(true);
            if (encounterChoiceB != null)
                encounterChoiceB.gameObject.SetActive(true);
            if (encounterChoiceC != null)
                encounterChoiceC.gameObject.SetActive(false);
            SetChoiceLabel(encounterChoiceA, session.RestEmbarkLabel);
            SetChoiceLabel(encounterChoiceB, session.RestReturnLabel);
            FitEncounterCard(true, true);
        }

        void PressRoadChoice(int index)
        {
            if (session.RestPending)
            {
                if (index == 0)
                    PressRestEmbark();
                else
                    PressRestReturn();
                return;
            }

            session.ChooseEncounter(index);
        }

        void PressRestEmbark()
        {
            if (!session.RestPending || !session.MapJourneyUnlocked)
                return;
            SupplyForecast forecast = session.ForecastFinal(session.ChosenPace);
            if (forecast.Red || forecast.Amber)
            {
                landmarkDepart = LandmarkDepart.Final;
                OpenDeparture(forecast, false);
                return;
            }

            session.TryStartFinalRun();
            Redraw();
        }

        void PressRestReturn()
        {
            if (!session.RestPending)
                return;
            SupplyForecast forecast = session.ForecastReturn(session.ChosenPace);
            if (forecast.Red || forecast.Amber)
            {
                landmarkDepart = LandmarkDepart.Return;
                OpenDeparture(forecast, false);
                return;
            }

            JumpFade(() => session.TryStartReturn());
        }

        void EnsureSarnRoad(int sibling)
        {
            if (session == null || !session.MapJourneyAtGate || gatesColumn == null)
                return;
            sarnRoadButton = RoadRow(gatesColumn, "The road to Sarn's Rest", AskSarnRoad);
            sarnRoadButton.transform.SetSiblingIndex(sibling);
        }

        void ClearSarnRoad()
        {
            if (sarnRoadButton != null)
            {
                buttons.Remove(sarnRoadButton);
                DestroyImmediate(sarnRoadButton.gameObject);
                sarnRoadButton = null;
            }

            sarnRoadLit = false;
        }

        void AskSarnRoad()
        {
            if (session == null || !session.CanTakeRoad() || !session.MapJourneyAtGate)
                return;
            sarnRoadLit = true;
            roadLit = false;
            Redraw();
        }

        void PlaceSarnRoad(RectTransform host, int sibling)
        {
            if (sarnRoadButton == null || host == null)
                return;
            sarnRoadButton.transform.SetParent(host, false);
            sarnRoadButton.transform.SetSiblingIndex(sibling);
        }

        bool TryDrawLandmarkRoute()
        {
            if (routeRoot == null || session == null)
                return false;
            Vector2 from;
            Vector2 to;
            bool show = false;
            if (session.OnMapRoute(out from, out to))
                show = true;
            else if (sarnRoadLit && !session.Traveling && session.MapJourneyAtGate)
            {
                from = session.GateMapPoint();
                to = session.RestMapPoint();
                show = true;
            }

            if (!show)
                return false;
            routeRoot.gameObject.SetActive(true);
            if (routeMark != null)
                routeMark.gameObject.SetActive(false);
            int count = DrawRouteTrail(new[] { from, to }, RouteInkAlpha());
            HideRouteDotsFrom(count);
            return true;
        }

        void EmbarkSarnRoad()
        {
            if (!sarnRoadLit || session == null || !session.CanTakeRoad() || !session.MapJourneyAtGate)
                return;
            SupplyForecast forecast = session.ForecastGate(draftPace);
            if (forecast.Red || forecast.Amber)
            {
                landmarkDepart = LandmarkDepart.Gate;
                OpenDeparture(forecast, false);
                return;
            }

            CommitEmbark();
        }

        bool CommitLandmark()
        {
            LandmarkDepart kind = landmarkDepart;
            bool sarn = sarnRoadLit && kind == LandmarkDepart.None;
            if (kind == LandmarkDepart.None && !sarn)
                return false;
            roadLit = false;
            sarnRoadLit = false;
            lookingAtMap = false;
            departureOpen = false;
            landmarkDepart = LandmarkDepart.None;
            if (kind == LandmarkDepart.Final)
            {
                session.TryStartFinalRun();
                return true;
            }

            JumpFade(() =>
            {
                if (kind == LandmarkDepart.Return)
                    session.TryStartReturn();
                else
                    session.TryStartGateRoad();
            });
            return true;
        }

        void BuildJumpFade(RectTransform root)
        {
            jumpVeil = ImageOn(Child(root, "JumpFade"), new Color(0f, 0f, 0f, 0f), true);
            Stretch(jumpVeil.rectTransform);
            RaiseCanvas(jumpVeil.gameObject, 80);
            jumpVeil.gameObject.SetActive(false);
        }

        void JumpFade(Action commit)
        {
#if UNITY_EDITOR
            if (trailerLive)
            {
                if (commit != null)
                    commit();
                Redraw();
                return;
            }
#endif
            if (jumpVeil == null || jumpPhase != JumpFadePhase.None)
            {
                if (jumpPhase == JumpFadePhase.None && commit != null)
                {
                    commit();
                    Redraw();
                }

                return;
            }
            jumpCommit = commit;
            jumpPhase = JumpFadePhase.In;
            jumpTime = 0f;
            jumpVeil.gameObject.SetActive(true);
            jumpVeil.raycastTarget = true;
            SetJumpAlpha(0f);
            BlockJumpInput(true);
        }

        bool TickJumpFade()
        {
            if (jumpPhase == JumpFadePhase.None)
                return false;
            float step = Time.unscaledDeltaTime;
#if UNITY_EDITOR
            step = Caravans.FrontDoor.TrailerClock.Delta(step);
#endif
            if (step < 0f)
                step = 0f;
            if (step > 0.1f)
                step = 0.1f;
            jumpTime += step;
            if (jumpPhase == JumpFadePhase.In)
            {
                float along = jumpTime / 0.5f;
                if (along < 1f)
                {
                    SetJumpAlpha(along);
                    return true;
                }

                SetJumpAlpha(1f);
                if (jumpCommit != null)
                    jumpCommit();
                jumpCommit = null;
                Redraw();
                jumpPhase = JumpFadePhase.Hold;
                jumpTime = 0f;
                return true;
            }

            if (jumpPhase == JumpFadePhase.Hold)
            {
                SetJumpAlpha(1f);
                if (jumpTime < 0.2f)
                    return true;
                jumpPhase = JumpFadePhase.Out;
                jumpTime = 0f;
                return true;
            }

            float fade = jumpTime / 0.5f;
            if (fade < 1f)
            {
                SetJumpAlpha(1f - fade);
                return true;
            }

            SetJumpAlpha(0f);
            jumpVeil.raycastTarget = false;
            jumpVeil.gameObject.SetActive(false);
            jumpPhase = JumpFadePhase.None;
            jumpTime = 0f;
            BlockJumpInput(false);
            return false;
        }

        void SetJumpAlpha(float alpha)
        {
            if (jumpVeil == null)
                return;
            if (alpha < 0f)
                alpha = 0f;
            if (alpha > 1f)
                alpha = 1f;
            jumpVeil.color = new Color(0f, 0f, 0f, alpha);
        }

        void BlockJumpInput(bool block)
        {
            EventSystem system = EventSystem.current;
            if (system == null)
                return;
            if (block)
            {
                eventWasEnabled = system.enabled;
                system.enabled = false;
                return;
            }

            system.enabled = eventWasEnabled;
        }

        string LandmarkDeparturePlace(PlaceId fallback)
        {
            if (landmarkDepart == LandmarkDepart.Return)
                return CaravanSession.PlaceName(PlaceId.Westmark);
            if (landmarkDepart == LandmarkDepart.Gate || landmarkDepart == LandmarkDepart.Final)
                return "Sarn's Rest";
            return CaravanSession.PlaceName(fallback);
        }
    }
}
