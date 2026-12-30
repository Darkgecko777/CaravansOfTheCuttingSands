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
            float bodyW = townBody != null && townBody.rect.width > 8f ? townBody.rect.width : 1920f - LocationGap * 2f;
            float kitW = Mathf.Max(430f, bodyW - QuietPanelWidth - AgentsPanelWidth - LocationGap * 2f);
            FillBody(board, kitW + LocationGap, kitW + LocationGap + QuietPanelWidth - bodyW);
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
            ClearQuietFooter();
            bool show = session != null && !session.Traveling && page == Page.Plaza && plazaSpot == PlazaSpot.Tavern;
            if (quietBoard != null)
                quietBoard.SetActive(show);
            if (!show)
                return;

            bool kharun = session.Dock == PlaceId.Kharun;
            PlaceQuietTrade(kharun);
            Canvas.ForceUpdateCanvases();
            float textWidth = QuietTextWidth();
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
                title.gameObject.AddComponent<LayoutElement>().preferredHeight = 28f;
                TextMeshProUGUI offer = Body(host, UiType.Small, TextAlignmentOptions.TopLeft);
                offer.color = Ink;
                offer.text = CaravanSession.TavernOfferLine(id, sell);
                offer.textWrappingMode = TextWrappingModes.Normal;
                offer.overflowMode = TextOverflowModes.Overflow;
                var offerFit = offer.gameObject.AddComponent<LayoutElement>();
                offerFit.preferredHeight = WrappedLineHeight(offer, offer.text, textWidth);
                bool held = session.CargoOf(id) > 0;
                if (held)
                {
                    int pay = session.TavernBuyPrice(id);
                    TextMeshProUGUI fromYou = Body(host, UiType.Small, TextAlignmentOptions.TopLeft);
                    fromYou.color = Ink;
                    fromYou.text = CaravanSession.TavernBuyLine(id, pay);
                    fromYou.textWrappingMode = TextWrappingModes.Normal;
                    fromYou.overflowMode = TextOverflowModes.Overflow;
                    var fromFit = fromYou.gameObject.AddComponent<LayoutElement>();
                    fromFit.preferredHeight = WrappedLineHeight(fromYou, fromYou.text, textWidth);
                }

                var deal = Child(host, "Deal");
                var dealLayout = deal.gameObject.AddComponent<HorizontalLayoutGroup>();
                dealLayout.spacing = 8f;
                dealLayout.childAlignment = TextAnchor.MiddleLeft;
                dealLayout.childControlWidth = true;
                dealLayout.childControlHeight = true;
                dealLayout.childForceExpandWidth = false;
                dealLayout.childForceExpandHeight = false;
                deal.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;
                string priceText = sell + " coin";
                TextMeshProUGUI price = Body(deal, UiType.Small, TextAlignmentOptions.MidlineLeft);
                price.color = Ink;
                price.text = priceText;
                price.textWrappingMode = TextWrappingModes.NoWrap;
                price.overflowMode = TextOverflowModes.Overflow;
                float priceWidth = price.GetPreferredValues(priceText, 240f, 0f).x;
                if (priceWidth < 48f)
                    priceWidth = 48f;
                var priceFit = price.gameObject.AddComponent<LayoutElement>();
                priceFit.preferredWidth = Mathf.Ceil(priceWidth);
                priceFit.minWidth = priceFit.preferredWidth;
                priceFit.preferredHeight = 44f;
                priceFit.flexibleWidth = 0f;
                TextMeshProUGUI priceLabel = price;
                AddQuietPlate(deal, session.CanTavernBuy(id) ? "Buy" : QuietBuyLock(id), session.CanTavernBuy(id), () => PressQuietBuy(id, priceLabel));
                if (held)
                    AddQuietPlate(deal, session.CanTavernSell(id) ? "Sell" : QuietSellLock(id), session.CanTavernSell(id), () => PressQuietSell(id, priceLabel));
                var juice = Child(host, "Juice");
                var juiceFit = juice.gameObject.AddComponent<LayoutElement>();
                juiceFit.preferredHeight = 56f;
                juiceFit.minHeight = 56f;
                juiceFit.flexibleHeight = 0f;
            }

            if (offers == 0 && quietBoard != null)
                quietBoard.SetActive(false);
        }

        float QuietTextWidth()
        {
            const float pad = 32f;
            if (quietRows != null && quietRows.rect.width > 80f)
                return quietRows.rect.width - pad;
            if (quietBoard != null)
            {
                float width = quietBoard.GetComponent<RectTransform>().rect.width - 16f - pad;
                if (width > 80f)
                    return width;
            }

            return 480f;
        }

        static float WrappedLineHeight(TextMeshProUGUI label, string copy, float width)
        {
            float line = UiType.Small * 1.3f;
            float height = label != null ? label.GetPreferredValues(copy, width, 0f).y : 0f;
            if (height < line)
                height = line;
            return height + 6f;
        }

        void PressQuietBuy(GoodId id, TextMeshProUGUI price)
        {
            int coinBefore = session.Coin;
            if (!session.TryTavernBuy(id))
                return;
            ShowBuyJuice(coinBefore - session.Coin, id);
        }

        void PressQuietSell(GoodId id, TextMeshProUGUI price)
        {
            int coinBefore = session.Coin;
            if (!session.TryTavernSell(id))
                return;
            int gained = session.Coin - coinBefore;
            int profit = 0;
            bool known = true;
            NoteSaleProfit(ref profit, ref known);
            MarketSounds.PlaySale(gained);
            PlaySfx.PlayCoin();
            ShowSaleJuice(gained, id);
            if (known)
                ShowProfitLine(profit, id);
        }

        void AddQuietPlate(RectTransform parent, string label, bool live, UnityEngine.Events.UnityAction action)
        {
            Button plate = TradeSeal(parent, label, action);
            ResizePlate(plate, 130f, 44f);
            plate.interactable = live;
            TextMeshProUGUI plateText = plate.GetComponentInChildren<TextMeshProUGUI>();
            if (plateText != null)
            {
                plateText.textWrappingMode = TextWrappingModes.Normal;
                plateText.overflowMode = TextOverflowModes.Truncate;
                plateText.enableAutoSizing = true;
                plateText.fontSizeMin = 11f;
            }

            PaintTrade(plate);
            quietBuys.Add(plate);
        }

        string QuietBuyLock(GoodId id)
        {
            if (session.StockOf(session.Dock, id) <= 0)
                return "None for sale";
            int price = session.TavernSellPrice(id);
            if (session.Coin < price)
                return "Need " + price + " coin";
            if (session.CargoSpace() + EconomyCatalog.Space(id) > session.CargoSpaceCap)
                return "Cargo full";
            if (session.CargoWeight() + EconomyCatalog.Weight(id) > session.CargoWeightCap)
                return "Too heavy";
            return "Cannot buy";
        }

        string QuietSellLock(GoodId id)
        {
            if (session.CargoOf(id) <= 0)
                return "None held";
            return "Cannot sell";
        }

        void ClearQuietFooter()
        {
            if (quietBoard != null)
                DropNamed(quietBoard.transform, "OfferBuys");
            ResetScrollInset(QuietScroll(), 8f);
        }

        RectTransform QuietScroll()
        {
            if (quietBoard == null)
                return null;
            return quietBoard.transform.Find("Scroll") as RectTransform;
        }

        static void DropNamed(Transform parent, string name)
        {
            if (parent == null)
                return;
            Transform old = parent.Find(name);
            if (old != null)
                DestroyImmediate(old.gameObject);
        }

        static void ResetScrollInset(RectTransform scroll, float inset)
        {
            if (scroll == null)
                return;
            scroll.offsetMin = new Vector2(inset, inset);
            scroll.offsetMax = new Vector2(-inset, -inset);
        }

        static void SeatFooter(RectTransform footer, RectTransform scroll, float inset, float height)
        {
            footer.anchorMin = new Vector2(0f, 0f);
            footer.anchorMax = new Vector2(1f, 0f);
            footer.pivot = new Vector2(0.5f, 0f);
            footer.anchoredPosition = new Vector2(0f, inset);
            footer.sizeDelta = new Vector2(-inset * 2f, height);
            if (scroll == null)
                return;
            scroll.offsetMin = new Vector2(inset, inset + height);
            scroll.offsetMax = new Vector2(-inset, -inset);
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
