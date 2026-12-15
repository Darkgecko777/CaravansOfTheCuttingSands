using System.Collections.Generic;
using Caravans.FrontDoor;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Caravans.Play
{
    public sealed partial class PlayPresenter
    {
        const int InspectionBackdropSort = 68;
        const int InspectionPanelSort = 70;
        const float InspectionLineWidth = 716f;
        const float QuietWidth = 540f;
        const float QuietGap = 16f;

        GameObject quietBoard;
        RectTransform quietRows;
        readonly List<Button> quietBuys = new List<Button>();

        bool inspectionOpen;
        bool inspectionClosedThisFrame;
        RectTransform inspectionRoot;
        RectTransform inspectionPanel;
        TextMeshProUGUI inspectionBody;

        bool GateNoticeUp()
        {
            return session != null && !string.IsNullOrEmpty(session.InspectionNotice);
        }

        void BuildQuietTrade(RectTransform tavern)
        {
            var board = Child(tavern, "QuietTrade");
            FrameSheet(board, true);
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
            layout.spacing = 8f;
            layout.padding = new RectOffset(16, 16, 12, 12);
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport;
            scroll.content = content;
            quietRows = content;
            quietBoard = board.gameObject;
        }

        void PlaceQuietTrade(bool kharun)
        {
            if (quietBoard == null)
                return;
            var board = quietBoard.GetComponent<RectTransform>();
            board.anchorMin = new Vector2(0f, 0f);
            board.anchorMax = new Vector2(0f, 1f);
            board.pivot = new Vector2(0f, 0.5f);
            board.anchoredPosition = Vector2.zero;
            if (kharun)
            {
                float left = FrameGap + 436f;
                board.offsetMin = new Vector2(left, FrameGap);
                board.offsetMax = new Vector2(left + QuietWidth, -FrameGap);
                return;
            }

            board.offsetMin = new Vector2(FrameGap, FrameGap);
            board.offsetMax = new Vector2(680f, -FrameGap);
        }

        void PaintQuietTrade()
        {
            if (quietRows == null)
                return;
            for (int i = quietBuys.Count - 1; i >= 0; i--)
            {
                if (quietBuys[i] != null)
                    buttons.Remove(quietBuys[i]);
            }

            quietBuys.Clear();
            ClearChildren(quietRows);
            bool show = session != null && !session.Traveling && page == Page.Plaza && plazaSpot == PlazaSpot.Tavern;
            if (quietBoard != null)
                quietBoard.SetActive(show);
            if (!show)
                return;

            bool kharun = session.Dock == PlaceId.Kharun;
            PlaceQuietTrade(kharun);
            TextMeshProUGUI header = Body(quietRows, UiType.Body, TextAlignmentOptions.Center);
            header.color = FrontUi.Gold;
            header.text = "Quiet trade";
            header.gameObject.AddComponent<LayoutElement>().preferredHeight = 36f;
            int offers = 0;
            for (int i = 0; i < WorldIds.GoodCount; i++)
            {
                var good = (GoodId)i;
                if (!EconomyCatalog.IsContraband(session.Dock, good))
                    continue;
                offers++;
                GoodId id = good;
                int sell = session.TavernSellPrice(id);
                var host = Child(quietRows, id.ToString());
                var layout = host.gameObject.AddComponent<VerticalLayoutGroup>();
                layout.spacing = 2f;
                layout.childAlignment = TextAnchor.UpperLeft;
                layout.childControlWidth = true;
                layout.childControlHeight = true;
                layout.childForceExpandWidth = true;
                layout.childForceExpandHeight = false;
                TextMeshProUGUI title = Body(host, UiType.Body, TextAlignmentOptions.MidlineLeft);
                title.color = FrontUi.Gold;
                title.text = EconomyCatalog.GoodName(id);
                title.gameObject.AddComponent<LayoutElement>().preferredHeight = 32f;
                TextMeshProUGUI offer = Body(host, UiType.Small, TextAlignmentOptions.TopLeft);
                offer.color = Ink;
                offer.text = CaravanSession.TavernOfferLine(id, sell);
                offer.textWrappingMode = TextWrappingModes.Normal;
                offer.gameObject.AddComponent<LayoutElement>().preferredHeight = 72f;
                var buyRow = Child(host, "BuyRow");
                var buyLayout = buyRow.gameObject.AddComponent<HorizontalLayoutGroup>();
                buyLayout.spacing = 12f;
                buyLayout.childAlignment = TextAnchor.MiddleRight;
                buyLayout.childControlWidth = true;
                buyLayout.childControlHeight = true;
                buyLayout.childForceExpandWidth = false;
                buyLayout.childForceExpandHeight = false;
                buyRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 64f;
                var gap = Child(buyRow, "Gap");
                gap.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                TextMeshProUGUI price = Body(buyRow, UiType.Small, TextAlignmentOptions.MidlineRight);
                price.color = Ink;
                price.text = sell + " coin";
                price.gameObject.AddComponent<LayoutElement>().preferredWidth = 120f;
                Button buy = TradeSeal(buyRow, "Buy", () => session.TryTavernBuy(id));
                ResizePlate(buy, 130f, 64f);
                buy.interactable = session.CanTavernBuy(id);
                PaintTrade(buy);
                quietBuys.Add(buy);
                if (session.CargoOf(id) <= 0)
                    continue;
                int pay = session.TavernBuyPrice(id);
                TextMeshProUGUI fromYou = Body(host, UiType.Small, TextAlignmentOptions.TopLeft);
                fromYou.color = Ink;
                fromYou.text = CaravanSession.TavernBuyLine(id, pay);
                fromYou.textWrappingMode = TextWrappingModes.Normal;
                fromYou.gameObject.AddComponent<LayoutElement>().preferredHeight = 56f;
                var sellRow = Child(host, "SellRow");
                var sellLayout = sellRow.gameObject.AddComponent<HorizontalLayoutGroup>();
                sellLayout.spacing = 12f;
                sellLayout.childAlignment = TextAnchor.MiddleRight;
                sellLayout.childControlWidth = true;
                sellLayout.childControlHeight = true;
                sellLayout.childForceExpandWidth = false;
                sellLayout.childForceExpandHeight = false;
                sellRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 64f;
                var sellGap = Child(sellRow, "Gap");
                sellGap.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                Button sellPlate = TradeSeal(sellRow, "Sell", () => session.TryTavernSell(id));
                ResizePlate(sellPlate, 130f, 64f);
                sellPlate.interactable = session.CanTavernSell(id);
                PaintTrade(sellPlate);
                quietBuys.Add(sellPlate);
            }

            if (offers == 0 && quietBoard != null)
                quietBoard.SetActive(false);
        }

        bool TavernListsContraband()
        {
            if (session == null || session.Traveling)
                return false;
            for (int i = 0; i < WorldIds.GoodCount; i++)
            {
                if (EconomyCatalog.IsContraband(session.Dock, (GoodId)i))
                    return true;
            }

            return false;
        }

        void BuildInspection(RectTransform root)
        {
            inspectionRoot = Child(root, "GateInspection");
            Stretch(inspectionRoot);
            var backdrop = Child(inspectionRoot, "Backdrop");
            Stretch(backdrop);
            RaiseCanvas(backdrop.gameObject, InspectionBackdropSort);
            ImageOn(backdrop, UiType.Backdrop, true);
            var sheetHost = Child(inspectionRoot, "Sheet");
            Stretch(sheetHost);
            RaiseCanvas(sheetHost.gameObject, InspectionPanelSort);
            inspectionPanel = Child(sheetHost, "Panel");
            inspectionPanel.anchorMin = inspectionPanel.anchorMax = new Vector2(0.5f, 0.5f);
            inspectionPanel.pivot = new Vector2(0.5f, 0.5f);
            inspectionPanel.anchoredPosition = new Vector2(0f, 160f);
            inspectionPanel.sizeDelta = new Vector2(820f, 360f);
            FrameSheet(inspectionPanel, true);
            var layout = inspectionPanel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(48, 48, 36, 36);
            layout.spacing = 16f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            inspectionBody = IntroLine(inspectionPanel, "The gate guards look through your packs.", UiType.Body, FrontArt.Regular(), FontStyles.Normal, InspectionLineWidth);
            FrontUi.MenuItem(inspectionPanel, "Continue", true, CloseInspection, InspectionLineWidth, 52f);
            FitInspectionPanel();
            inspectionRoot.gameObject.SetActive(false);
        }

        void ReadInspectionKeys()
        {
            if (!GateNoticeUp() || introOpen)
                return;
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
                return;
            bool dismiss = keyboard.enterKey.wasPressedThisFrame
                || keyboard.numpadEnterKey.wasPressedThisFrame
                || keyboard.spaceKey.wasPressedThisFrame
                || keyboard.escapeKey.wasPressedThisFrame;
            if (dismiss)
                CloseInspection();
        }

        void CloseInspection()
        {
            inspectionClosedThisFrame = true;
            inspectionOpen = false;
            if (session != null)
                session.DismissInspection();
            if (inspectionRoot != null)
                inspectionRoot.gameObject.SetActive(false);
        }

        void DismissInspectionForShot()
        {
            inspectionOpen = false;
            inspectionClosedThisFrame = false;
            if (session != null && !string.IsNullOrEmpty(session.InspectionNotice))
                session.DismissInspection();
            if (inspectionRoot != null)
                inspectionRoot.gameObject.SetActive(false);
        }

        void ApplyInspectionChrome()
        {
            if (inspectionRoot == null)
                return;
            bool show = GateNoticeUp() && !introOpen;
            inspectionOpen = show;
            inspectionRoot.gameObject.SetActive(show);
            if (!show)
                return;
            SetInspectionLine(session.InspectionNotice);
            FitInspectionPanel();
            inspectionRoot.SetAsLastSibling();
        }

        void SetInspectionLine(string copy)
        {
            if (inspectionBody == null)
                return;
            var host = inspectionBody.transform.parent as RectTransform;
            if (host == null)
                return;
            TextMeshProUGUI[] texts = host.GetComponentsInChildren<TextMeshProUGUI>(true);
            for (int i = 0; i < texts.Length; i++)
                texts[i].text = copy;
            float height = inspectionBody.GetPreferredValues(copy, InspectionLineWidth, 0f).y;
            float line = UiType.Body * 1.35f;
            if (height < line)
                height = line;
            var element = host.GetComponent<LayoutElement>();
            if (element != null)
            {
                element.preferredHeight = height + 4f;
                element.minHeight = element.preferredHeight;
            }
        }

        void FitInspectionPanel()
        {
            if (inspectionPanel == null)
                return;
            float height = 72f;
            int shown = 0;
            for (int i = 0; i < inspectionPanel.childCount; i++)
            {
                var child = inspectionPanel.GetChild(i) as RectTransform;
                if (child == null || !child.gameObject.activeSelf)
                    continue;
                var element = child.GetComponent<LayoutElement>();
                if (element == null || element.ignoreLayout || element.preferredHeight < 0f)
                    continue;
                height += element.preferredHeight;
                shown++;
            }

            if (shown > 1)
                height += 16f * (shown - 1);
            inspectionPanel.sizeDelta = new Vector2(820f, height);
        }
    }
}
