using System.Collections.Generic;
using System.Globalization;
using Caravans.FrontDoor;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Caravans.Play
{
    public sealed partial class PlayPresenter
    {
        RectTransform stablesKit;
        GameObject stablesBoard;
        RectTransform stablesRows;
        RectTransform stablesOwned;
        GameObject shedRoot;
        RectTransform shedRows;
        TextMeshProUGUI shedTotals;
        TextMeshProUGUI shedCoin;
        Button shedConfirm;
        readonly List<Button> stablesBuys = new List<Button>();
        readonly List<Button> shedToggles = new List<Button>();
        string pendingMount;
        bool[] shedMarks;
        int shedCargo = -1;

        void BuildStables(RectTransform spot)
        {
            stablesKit = Child(spot, "Kit");
            FrameSheet(stablesKit, true);
            var kitLayout = stablesKit.gameObject.AddComponent<VerticalLayoutGroup>();
            kitLayout.spacing = UiType.Space;
            kitLayout.padding = new RectOffset(32, 32, 32, 32);
            kitLayout.childAlignment = TextAnchor.UpperCenter;
            kitLayout.childControlWidth = true;
            kitLayout.childControlHeight = true;
            kitLayout.childForceExpandWidth = true;
            kitLayout.childForceExpandHeight = false;
            TextMeshProUGUI month = Body(stablesKit, UiType.Body, TextAlignmentOptions.Center);
            month.color = FrontUi.Gold;
            month.text = "New mounts come in each month.";
            month.gameObject.AddComponent<LayoutElement>().preferredHeight = 48f;
            stablesOwned = Child(stablesKit, "Owned");
            var ownedLayout = stablesOwned.gameObject.AddComponent<VerticalLayoutGroup>();
            ownedLayout.spacing = 4f;
            ownedLayout.childAlignment = TextAnchor.UpperCenter;
            ownedLayout.childControlWidth = true;
            ownedLayout.childControlHeight = true;
            ownedLayout.childForceExpandWidth = true;
            ownedLayout.childForceExpandHeight = false;

            var board = Child(spot, "MountBoard");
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
            layout.padding = new RectOffset(8, 8, 8, 8);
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
            stablesRows = content;
            stablesBoard = board.gameObject;
            BuildShed(spot);
            PlaceStables();
        }

        void BuildShed(RectTransform spot)
        {
            shedRoot = Child(spot, "Shed").gameObject;
            var root = shedRoot.GetComponent<RectTransform>();
            Stretch(root);
            ImageOn(root, UiType.Backdrop, true);
            var panel = Child(root, "Panel");
            panel.anchorMin = Vector2.zero;
            panel.anchorMax = Vector2.one;
            panel.offsetMin = new Vector2(160f, 12f);
            panel.offsetMax = new Vector2(-160f, -12f);
            FrameSheet(panel, true);
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8f;
            layout.padding = new RectOffset(24, 24, 16, 16);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            TextMeshProUGUI title = Body(panel, UiType.Body, TextAlignmentOptions.Center);
            title.color = FrontUi.Gold;
            title.text = "The cargo is too much for this mount.";
            title.gameObject.AddComponent<LayoutElement>().preferredHeight = 40f;

            var scrollRt = Child(panel, "Scroll");
            var scrollElement = scrollRt.gameObject.AddComponent<LayoutElement>();
            scrollElement.preferredHeight = 280f;
            scrollElement.flexibleHeight = 1f;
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
            shedRows = Child(viewport, "Content");
            shedRows.anchorMin = new Vector2(0f, 1f);
            shedRows.anchorMax = new Vector2(1f, 1f);
            shedRows.pivot = new Vector2(0.5f, 1f);
            shedRows.anchoredPosition = Vector2.zero;
            shedRows.sizeDelta = new Vector2(0f, 0f);
            var rows = shedRows.gameObject.AddComponent<VerticalLayoutGroup>();
            rows.spacing = 4f;
            rows.padding = new RectOffset(8, 8, 4, 4);
            rows.childControlWidth = true;
            rows.childControlHeight = true;
            rows.childForceExpandWidth = true;
            rows.childForceExpandHeight = false;
            var fit = shedRows.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport;
            scroll.content = shedRows;

            shedTotals = Body(panel, UiType.Small, TextAlignmentOptions.MidlineLeft);
            shedTotals.color = Ink;
            shedTotals.gameObject.AddComponent<LayoutElement>().preferredHeight = 32f;
            shedCoin = Body(panel, UiType.Small, TextAlignmentOptions.MidlineLeft);
            shedCoin.color = Ink;
            shedCoin.gameObject.AddComponent<LayoutElement>().preferredHeight = 32f;
            var bar = Child(panel, "Choices");
            var barLayout = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            barLayout.spacing = 16f;
            barLayout.childAlignment = TextAnchor.MiddleCenter;
            barLayout.childControlWidth = true;
            barLayout.childControlHeight = true;
            barLayout.childForceExpandWidth = false;
            barLayout.childForceExpandHeight = false;
            bar.gameObject.AddComponent<LayoutElement>().preferredHeight = 64f;
            shedConfirm = TradeSeal(bar, "Confirm", ConfirmShed);
            ResizePlate(shedConfirm, 130f, 64f);
            Button cancel = TradeSeal(bar, "Cancel", CloseShed);
            ResizePlate(cancel, 130f, 64f);
            shedRoot.SetActive(false);
        }

        void PlaceStables()
        {
            if (stablesKit == null)
                return;
            stablesKit.anchorMin = new Vector2(0f, 0f);
            stablesKit.anchorMax = new Vector2(0f, 1f);
            stablesKit.pivot = new Vector2(0f, 0.5f);
            stablesKit.anchoredPosition = Vector2.zero;
            stablesKit.offsetMin = new Vector2(FrameGap, FrameGap);
            stablesKit.offsetMax = new Vector2(FrameGap + 420f, -FrameGap);
            if (stablesBoard == null)
                return;
            var board = stablesBoard.GetComponent<RectTransform>();
            board.anchorMin = Vector2.zero;
            board.anchorMax = Vector2.one;
            board.pivot = new Vector2(0.5f, 0.5f);
            board.offsetMin = new Vector2(FrameGap + 436f, FrameGap);
            board.offsetMax = new Vector2(-FrameGap, -FrameGap);
        }

        void PaintStables()
        {
            if (stablesRows == null || session == null)
                return;
            if (page != Page.Plaza || plazaSpot != PlazaSpot.Stables)
            {
                CloseShed();
                return;
            }

            if (ShedOpen && session.CargoCount != shedCargo)
                CloseShed();
            PlaceStables();
            ForgetButtons(stablesBuys);
            ClearChildren(stablesRows);
            PaintOwned();
            PaintMountHeader();
            string[] offers = session.CityOfferIds();
            for (int i = 0; i < offers.Length; i++)
            {
                string id = offers[i];
                MountCatalog.Row row = MountCatalog.Find(id);
                if (row == null)
                    continue;
                PaintOffer(row);
            }

            if (ShedOpen)
                PaintShed();
        }

        void PaintOwned()
        {
            if (stablesOwned == null)
                return;
            ClearChildren(stablesOwned);
            MountCatalog.Row row = MountCatalog.Find(session.StableId);
            if (row == null)
                row = MountCatalog.Find(MountCatalog.StarterId);
            if (row == null)
                return;
            TextMeshProUGUI heading = Body(stablesOwned, UiType.Body, TextAlignmentOptions.Center);
            heading.color = FrontUi.Gold;
            heading.text = "Your mount";
            heading.gameObject.AddComponent<LayoutElement>().preferredHeight = 36f;
            MountPicture(stablesOwned, row.id);
            TextMeshProUGUI title = Body(stablesOwned, UiType.Body, TextAlignmentOptions.Center);
            title.color = FrontUi.Gold;
            title.text = string.IsNullOrEmpty(row.name) ? "" : row.name;
            title.gameObject.AddComponent<LayoutElement>().preferredHeight = 36f;
            AddFacts(stablesOwned, row, true);
        }

        const float ColIcon = 40f;
        const float ColName = 196f;
        const float ColPrice = 58f;
        const float ColSpeed = 66f;
        const float ColSpace = 66f;
        const float ColWeight = 72f;
        const float ColRation = 90f;
        const float ColWater = 90f;
        const float ColDaily = 122f;
        const float ColTrade = 360f;
        const float ColBuy = 130f;

        void PaintMountHeader()
        {
            RectTransform row = MountLedgerRow(stablesRows, "Head", 64f);
            MountIconSlot(row, null);
            MountCell(row, "Name", Quiet, ColName, 0f, TextAlignmentOptions.MidlineLeft, false);
            MountCell(row, "Price", Quiet, ColPrice, 0f, TextAlignmentOptions.MidlineRight, false);
            MountCell(row, "Speed", Quiet, ColSpeed, 0f, TextAlignmentOptions.MidlineRight, false);
            MountCell(row, "Cargo\nspace", Quiet, ColSpace, 0f, TextAlignmentOptions.MidlineRight, true);
            MountCell(row, "Cargo\nweight", Quiet, ColWeight, 0f, TextAlignmentOptions.MidlineRight, true);
            MountCell(row, "Ration\ncapacity", Quiet, ColRation, 0f, TextAlignmentOptions.MidlineRight, true);
            MountCell(row, "Water\ncapacity", Quiet, ColWater, 0f, TextAlignmentOptions.MidlineRight, true);
            MountCell(row, "Daily water\nand rations", Quiet, ColDaily, 0f, TextAlignmentOptions.MidlineRight, true);
            MountCell(row, "Trade-in", Quiet, ColTrade, 1f, TextAlignmentOptions.MidlineLeft, false);
            MountCell(row, "Buy", Quiet, ColBuy, 0f, TextAlignmentOptions.Center, false);
        }

        void PaintOffer(MountCatalog.Row row)
        {
            string id = row.id;
            RectTransform host = MountLedgerRow(stablesRows, id, 64f);
            MountIconSlot(host, id);
            string speed = row.speed.ToString("0.00", CultureInfo.InvariantCulture);
            string rations = row.rationKg.ToString("0.#", CultureInfo.InvariantCulture);
            string water = row.waterLitres.ToString("0.#", CultureInfo.InvariantCulture);
            string food = row.dailyRations.ToString("0.#", CultureInfo.InvariantCulture);
            string drink = row.dailyWater.ToString("0.#", CultureInfo.InvariantCulture);
            int price = row.price < 0 ? 0 : row.price;
            MountCell(host, string.IsNullOrEmpty(row.name) ? "" : row.name, Ink, ColName, 0f, TextAlignmentOptions.MidlineLeft, false);
            MountCell(host, price.ToString(CultureInfo.InvariantCulture), Ink, ColPrice, 0f, TextAlignmentOptions.MidlineRight, false);
            MountCell(host, speed, Ink, ColSpeed, 0f, TextAlignmentOptions.MidlineRight, false);
            MountCell(host, row.cargoSpace.ToString(CultureInfo.InvariantCulture), Ink, ColSpace, 0f, TextAlignmentOptions.MidlineRight, false);
            MountCell(host, row.cargoWeight.ToString(CultureInfo.InvariantCulture), Ink, ColWeight, 0f, TextAlignmentOptions.MidlineRight, false);
            MountCell(host, rations + " kg", Ink, ColRation, 0f, TextAlignmentOptions.MidlineRight, false);
            MountCell(host, water + " L", Ink, ColWater, 0f, TextAlignmentOptions.MidlineRight, false);
            MountCell(host, drink + " L\n" + food + " kg", Ink, ColDaily, 0f, TextAlignmentOptions.MidlineRight, true);
            MountCell(host, TradeLine(session.TradeIn(), session.MountCost(id)), Ink, ColTrade, 1f, TextAlignmentOptions.MidlineLeft, true);
            Button buy = TradeSeal(host, "Buy", () => BuyStable(id));
            ResizePlate(buy, ColBuy, 64f);
            buy.interactable = session.CanPayForMount(id);
            PaintTrade(buy);
            stablesBuys.Add(buy);
        }

        RectTransform MountLedgerRow(RectTransform parent, string name, float height)
        {
            RectTransform row = Child(parent, name);
            PinHeight(row, height, 0f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 4f;
            layout.padding = new RectOffset(2, 2, 0, 0);
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;
            return row;
        }

        void MountIconSlot(RectTransform row, string id)
        {
            RectTransform slot = Child(row, "Picture");
            var fit = slot.gameObject.AddComponent<LayoutElement>();
            fit.preferredWidth = ColIcon;
            fit.minWidth = ColIcon;
            fit.preferredHeight = 0f;
            fit.flexibleWidth = 0f;
            if (string.IsNullOrEmpty(id))
                return;
            Sprite sprite = Resources.Load<Sprite>(MapTokens.ResourcePath(MapTokens.BareSpriteName(id)));
            if (sprite == null)
                return;
            RectTransform picture = Child(slot, "Art");
            Stretch(picture);
            var image = picture.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            Sprite riderSprite = Resources.Load<Sprite>(MapTokens.ResourcePath(MapTokens.RiderSpriteName(id, "player")));
            if (riderSprite == null)
                return;
            RectTransform rider = Child(picture, "Rider");
            Stretch(rider);
            var riderImage = rider.gameObject.AddComponent<Image>();
            riderImage.sprite = riderSprite;
            riderImage.preserveAspect = true;
            riderImage.raycastTarget = false;
        }

        void MountCell(RectTransform row, string value, Color color, float width, float flex, TextAlignmentOptions align, bool wrap)
        {
            RectTransform box = Child(row, "Cell");
            var fit = box.gameObject.AddComponent<LayoutElement>();
            fit.preferredWidth = width;
            fit.minWidth = width;
            fit.flexibleWidth = flex;
            fit.preferredHeight = 0f;
            fit.minHeight = 0f;
            box.gameObject.AddComponent<RectMask2D>();
            TextMeshProUGUI text = Body(box, UiType.Small, align);
            Stretch(text.rectTransform);
            text.text = value ?? "";
            text.color = color;
            text.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
        }

        void BuyStable(string id)
        {
            if (session == null || ShedOpen)
                return;
            if (session.TryBuyMount(id))
            {
                if (travelDemo != null)
                    travelDemo.SetMountTier(session.MerchantMountTier);
                Redraw();
                return;
            }

            if (session.CanPayForMount(id) && !session.CargoFits(id))
                OpenShed(id);
        }

        void OpenShed(string id)
        {
            if (session == null || shedRoot == null)
                return;
            pendingMount = id;
            shedCargo = session.CargoCount;
            shedMarks = new bool[shedCargo];
            shedRoot.SetActive(true);
            shedRoot.transform.SetAsLastSibling();
            PaintShed();
        }

        void PaintShed()
        {
            if (!ShedOpen || session == null || shedRows == null)
                return;
            ForgetButtons(shedToggles);
            ClearChildren(shedRows);
            int count = session.CargoCount;
            if (shedMarks == null || shedMarks.Length != count)
            {
                CloseShed();
                return;
            }

            for (int i = 0; i < count; i++)
            {
                int index = i;
                var host = Child(shedRows, "Unit" + i);
                var layout = host.gameObject.AddComponent<HorizontalLayoutGroup>();
                layout.spacing = 12f;
                layout.childAlignment = TextAnchor.MiddleLeft;
                layout.childControlWidth = true;
                layout.childControlHeight = true;
                layout.childForceExpandWidth = false;
                layout.childForceExpandHeight = false;
                host.gameObject.AddComponent<LayoutElement>().preferredHeight = 64f;
                TextMeshProUGUI line = Body(host, UiType.Small, TextAlignmentOptions.MidlineLeft);
                line.color = Ink;
                line.text = UnitLine(index);
                line.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                Button toggle = TradeSeal(host, shedMarks[index] ? "Keep" : "Sell", () => ToggleShed(index));
                ResizePlate(toggle, 130f, 64f);
                PaintTrade(toggle);
                shedToggles.Add(toggle);
            }

            MountCatalog.Row row = MountCatalog.Find(pendingMount);
            int spaceCap = row != null ? row.cargoSpace : 0;
            int weightCap = row != null ? row.cargoWeight : 0;
            if (shedTotals != null)
                shedTotals.text = "Cargo space " + session.CargoSpaceKept(shedMarks) + " of " + spaceCap
                    + ". Cargo weight " + session.CargoWeightKept(shedMarks) + " of " + weightCap + ".";
            if (shedCoin != null)
                shedCoin.text = "Coin from these sales " + session.ShedCoin(shedMarks) + ".";
            if (shedConfirm != null)
            {
                shedConfirm.interactable = session.CargoFits(pendingMount, shedMarks);
                PaintTrade(shedConfirm);
            }
        }

        void ToggleShed(int index)
        {
            if (shedMarks == null || index < 0 || index >= shedMarks.Length)
                return;
            shedMarks[index] = !shedMarks[index];
            PaintShed();
        }

        void ConfirmShed()
        {
            if (session == null || string.IsNullOrEmpty(pendingMount))
                return;
            if (!session.TryCompleteMountBuy(pendingMount, shedMarks))
                return;
            CloseShed();
            if (travelDemo != null)
                travelDemo.SetMountTier(session.MerchantMountTier);
            Redraw();
        }

        void CloseShed()
        {
            pendingMount = null;
            shedMarks = null;
            shedCargo = -1;
            if (shedRoot != null)
                shedRoot.SetActive(false);
        }

        bool ShedOpen
        {
            get { return shedRoot != null && shedRoot.activeSelf; }
        }

        string UnitLine(int index)
        {
            GoodId good = session.CargoGoodAt(index);
            return CaravanSession.GoodName(good)
                + ". Space " + EconomyCatalog.Space(good)
                + ". Weight " + EconomyCatalog.Weight(good)
                + ". Sells for " + session.ShedCoinAt(index) + ".";
        }

        void MountPicture(RectTransform parent, string id)
        {
            Sprite sprite = Resources.Load<Sprite>(MapTokens.ResourcePath(MapTokens.BareSpriteName(id)));
            if (sprite == null)
                return;
            var rect = Child(parent, "Picture");
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            var element = rect.gameObject.AddComponent<LayoutElement>();
            element.preferredWidth = 112f;
            element.preferredHeight = 112f;
            element.minWidth = 112f;
            element.minHeight = 112f;
            Sprite riderSprite = Resources.Load<Sprite>(MapTokens.ResourcePath(MapTokens.RiderSpriteName(id, "player")));
            if (riderSprite == null)
                return;
            RectTransform rider = Child(rect, "Rider");
            Stretch(rider);
            var riderImage = rider.gameObject.AddComponent<Image>();
            riderImage.sprite = riderSprite;
            riderImage.preserveAspect = true;
            riderImage.raycastTarget = false;
        }

        void AddFacts(RectTransform parent, MountCatalog.Row row, bool wrap)
        {
            string speed = row.speed.ToString("0.00", CultureInfo.InvariantCulture);
            string rations = row.rationKg.ToString("0.#", CultureInfo.InvariantCulture);
            string water = row.waterLitres.ToString("0.#", CultureInfo.InvariantCulture);
            string food = row.dailyRations.ToString("0.#", CultureInfo.InvariantCulture);
            string drink = row.dailyWater.ToString("0.#", CultureInfo.InvariantCulture);
            int price = row.price < 0 ? 0 : row.price;
            Fact(parent, "Price " + price + ". Speed " + speed + ".", wrap);
            Fact(parent, "Cargo space " + row.cargoSpace + ". Cargo weight " + row.cargoWeight + ".", wrap);
            Fact(parent, "Ration capacity " + rations + " kg. Water capacity " + water + " L.", wrap);
            Fact(parent, "Daily water " + drink + " L. Daily rations " + food + " kg.", wrap);
        }

        void Fact(RectTransform parent, string text, bool wrap)
        {
            TextMeshProUGUI line = Body(parent, UiType.Small, TextAlignmentOptions.MidlineLeft);
            line.color = Ink;
            line.text = text;
            line.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            line.overflowMode = TextOverflowModes.Overflow;
            line.gameObject.AddComponent<LayoutElement>().preferredHeight = wrap ? 52f : 28f;
        }

        static string TradeLine(int tradeIn, int cost)
        {
            if (cost < 0)
                return "Trade-in " + tradeIn + ". The Stables pay " + (-cost) + ".";
            return "Trade-in " + tradeIn + ". You pay " + cost + ".";
        }

        void ForgetButtons(List<Button> list)
        {
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (list[i] != null)
                    buttons.Remove(list[i]);
            }

            list.Clear();
        }
    }
}
