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
        string selectedMount;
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
            stablesOwned = Child(stablesKit, "Owned");
            var ownedLayout = stablesOwned.gameObject.AddComponent<VerticalLayoutGroup>();
            ownedLayout.spacing = 4f;
            ownedLayout.childAlignment = TextAnchor.UpperCenter;
            ownedLayout.childControlWidth = true;
            ownedLayout.childControlHeight = true;
            ownedLayout.childForceExpandWidth = true;
            ownedLayout.childForceExpandHeight = false;
            TextMeshProUGUI month = Body(stablesKit, UiType.Body, TextAlignmentOptions.Center);
            month.color = FrontUi.Gold;
            month.text = "New mounts come in each month.";
            month.gameObject.AddComponent<LayoutElement>().preferredHeight = 48f;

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
            shedRoot = Child(stablesKit, "Shed").gameObject;
            var root = shedRoot.GetComponent<RectTransform>();
            var shedFit = shedRoot.AddComponent<LayoutElement>();
            shedFit.flexibleHeight = 1f;
            shedFit.minHeight = 180f;
            var panel = root;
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
            float bodyW = townBody != null && townBody.rect.width > 8f ? townBody.rect.width : 1920f - LocationGap * 2f;
            FillBody(stablesKit, 0f, StablesKitWidth - bodyW);
            if (stablesBoard == null)
                return;
            var board = stablesBoard.GetComponent<RectTransform>();
            FillBody(board, StablesKitWidth + LocationGap, 0f);
            var scroll = board.Find("Scroll") as RectTransform;
            if (scroll != null)
            {
                scroll.offsetMin = new Vector2(8f, 8f);
                scroll.offsetMax = new Vector2(-8f, -8f);
            }
        }

        void PaintStables()
        {
            if (stablesRows == null || session == null)
                return;
            if (page != Page.Plaza || plazaSpot != PlazaSpot.Stables)
            {
                CloseShed();
                selectedMount = null;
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
            bool picked = !string.IsNullOrEmpty(selectedMount);
            MountCatalog.Row row = picked ? MountCatalog.Find(selectedMount) : MountCatalog.Find(session.StableId);
            if (row == null)
                row = MountCatalog.Find(MountCatalog.StarterId);
            if (row == null)
                return;
            if (!picked)
            {
                TextMeshProUGUI heading = Body(stablesOwned, UiType.Body, TextAlignmentOptions.Center);
                heading.color = FrontUi.Gold;
                heading.text = "Your mount";
                heading.gameObject.AddComponent<LayoutElement>().preferredHeight = 36f;
            }

            MountPicture(stablesOwned, row.id);
            TextMeshProUGUI title = Body(stablesOwned, UiType.Body, TextAlignmentOptions.Center);
            title.color = FrontUi.Gold;
            title.text = MountDisplayName(row.name);
            title.gameObject.AddComponent<LayoutElement>().preferredHeight = 36f;
            if (picked)
            {
                TextMeshProUGUI type = Body(stablesOwned, UiType.Small, TextAlignmentOptions.Center);
                type.color = Ink;
                type.text = MountTypeName(row.id);
                type.gameObject.AddComponent<LayoutElement>().preferredHeight = 28f;
            }

            AddFacts(stablesOwned, row, true, !picked);
            PinMountTip(stablesOwned, row.id);
            if (picked)
            {
                TextMeshProUGUI trade = Body(stablesOwned, UiType.Small, TextAlignmentOptions.MidlineLeft);
                trade.color = Ink;
                trade.richText = true;
                trade.text = TradeLine(session.TradeIn(), session.MountCost(row.id));
                trade.textWrappingMode = TextWrappingModes.Normal;
                trade.overflowMode = TextOverflowModes.Overflow;
                trade.gameObject.AddComponent<LayoutElement>().preferredHeight = 52f;
            }
        }

        const float ColName = 220f;
        const float ColType = 140f;
        const float ColPrice = 80f;
        const float ColBuy = 130f;

        void PaintMountHeader()
        {
            RectTransform row = MountLedgerRow(stablesRows, "Head", 64f);
            MountCell(row, "Name", Quiet, ColName, 1f, TextAlignmentOptions.MidlineLeft, false);
            MountCell(row, "Type", Quiet, ColType, 0f, TextAlignmentOptions.MidlineLeft, false);
            MountCell(row, "Price", Quiet, ColPrice, 0f, TextAlignmentOptions.MidlineRight, false);
            MountCell(row, "Buy", Quiet, ColBuy, 0f, TextAlignmentOptions.Center, false);
        }

        void PaintOffer(MountCatalog.Row row)
        {
            string id = row.id;
            bool picked = selectedMount == id;
            RectTransform host = MountLedgerRow(stablesRows, id, 64f);
            var hit = host.gameObject.AddComponent<Image>();
            hit.color = picked
                ? new Color(FrontUi.Gold.r, FrontUi.Gold.g, FrontUi.Gold.b, 0.18f)
                : new Color(1f, 1f, 1f, 0.01f);
            hit.raycastTarget = true;
            var select = host.gameObject.AddComponent<Button>();
            select.targetGraphic = hit;
            select.transition = Selectable.Transition.None;
            select.onClick.AddListener(() => SelectMount(id));
            UiClicks.Hook(select);
            int price = row.price < 0 ? 0 : row.price;
            MountCell(host, MountDisplayName(row.name), picked ? FrontUi.Gold : Ink, ColName, 1f, TextAlignmentOptions.MidlineLeft, false);
            MountCell(host, MountTypeName(id), Ink, ColType, 0f, TextAlignmentOptions.MidlineLeft, false);
            MountCell(host, price.ToString(CultureInfo.InvariantCulture), FrontUi.GoldBright, ColPrice, 0f, TextAlignmentOptions.MidlineRight, false);
            Button buy = TradeSeal(host, "Buy", () => BuyStable(id));
            ResizePlate(buy, ColBuy, 64f);
            bool canPay = session.CanPayForMount(id);
            int need = session.MountCost(id);
            PaintLock(buy, canPay, "Buy", need > 0 ? "Need " + need + " coin" : "Cannot buy");
            PaintTrade(buy);
            stablesBuys.Add(buy);
            if (GameConfig.MountSold(id))
                PinMountTip(host, id);
        }

        static void PinMountTip(RectTransform host, string id)
        {
            if (host == null)
                return;
            var hit = host.GetComponent<Image>();
            if (hit == null)
            {
                hit = host.gameObject.AddComponent<Image>();
                hit.color = new Color(1f, 1f, 1f, 0.01f);
            }

            hit.raycastTarget = true;
            var tip = host.GetComponent<HoverTooltip>();
            if (tip == null)
                tip = host.gameObject.AddComponent<HoverTooltip>();
            tip.SetText(GameConfig.MountTip(id));
        }

        void SelectMount(string id)
        {
            selectedMount = id;
            PaintStables();
        }

        static string MountDisplayName(string name)
        {
            if (string.IsNullOrEmpty(name))
                return "";
            string[] parts = name.Split(' ');
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i].Length == 0)
                    continue;
                parts[i] = char.ToUpperInvariant(parts[i][0]) + parts[i].Substring(1);
            }

            return string.Join(" ", parts);
        }

        static string MountTypeName(string id)
        {
            int tier = MountCatalog.Tier(id);
            if (tier >= 3)
                return "Pincer beast";
            if (tier == 2)
                return "Duzhu";
            return "Thrask";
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
            text.raycastTarget = false;
            text.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
        }

        void BuyStable(string id)
        {
            if (session == null || ShedOpen)
                return;
            if (session.TryBuyMount(id))
            {
                selectedMount = null;
                PlaySfx.PlayMount(id);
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
                bool fits = session.CargoFits(pendingMount, shedMarks);
                PaintLock(shedConfirm, fits, "Confirm", "Cargo does not fit");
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
            bool sold = false;
            if (shedMarks != null)
            {
                for (int i = 0; i < shedMarks.Length; i++)
                {
                    if (!shedMarks[i])
                        sold = true;
                }
            }

            if (!session.TryCompleteMountBuy(pendingMount, shedMarks))
                return;
            if (sold)
                PlaySfx.PlayCoin();
            PlaySfx.PlayMount(pendingMount);
            selectedMount = null;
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

        void AddFacts(RectTransform parent, MountCatalog.Row row, bool wrap, bool owned)
        {
            string speed = row.speed.ToString("0.00", CultureInfo.InvariantCulture);
            string rations = row.rationKg.ToString("0.#", CultureInfo.InvariantCulture);
            string water = row.waterLitres.ToString("0.#", CultureInfo.InvariantCulture);
            string food = row.dailyRations.ToString("0.#", CultureInfo.InvariantCulture);
            string drink = row.dailyWater.ToString("0.#", CultureInfo.InvariantCulture);
            if (owned)
            {
                int sale = session != null ? session.TradeIn() : 0;
                if (sale > 0)
                    Fact(parent, "Sells for", sale.ToString(CultureInfo.InvariantCulture));
            }
            else
            {
                int price = row.price < 0 ? 0 : row.price;
                Fact(parent, "Price", price.ToString(CultureInfo.InvariantCulture));
            }

            Fact(parent, "Speed", speed);
            Fact(parent, "Cargo space", row.cargoSpace.ToString(CultureInfo.InvariantCulture));
            Fact(parent, "Cargo weight", row.cargoWeight.ToString(CultureInfo.InvariantCulture));
            Fact(parent, "Ration capacity", rations + " kg");
            Fact(parent, "Water capacity", water + " L");
            Fact(parent, "Daily water", drink + " L");
            Fact(parent, "Daily rations", food + " kg");
        }

        void Fact(RectTransform parent, string text, bool wrap)
        {
            Fact(parent, text, "");
        }

        void Fact(RectTransform parent, string label, string number)
        {
            TextMeshProUGUI line = Body(parent, UiType.Small, TextAlignmentOptions.MidlineLeft);
            line.color = Ink;
            line.richText = true;
            if (string.IsNullOrEmpty(number))
                line.text = label;
            else
                line.text = label + " <color=#" + ColorUtility.ToHtmlStringRGB(FrontUi.GoldBright) + ">" + number + "</color>";
            line.textWrappingMode = TextWrappingModes.NoWrap;
            line.overflowMode = TextOverflowModes.Overflow;
            line.gameObject.AddComponent<LayoutElement>().preferredHeight = 28f;
        }

        static string TradeLine(int tradeIn, int cost)
        {
            string gold = ColorUtility.ToHtmlStringRGB(FrontUi.GoldBright);
            if (cost < 0)
                return "Trade-in <color=#" + gold + ">" + tradeIn + "</color>. The Stables pay <color=#" + gold + ">" + (-cost) + "</color>.";
            return "Trade-in <color=#" + gold + ">" + tradeIn + "</color>. You pay <color=#" + gold + ">" + cost + "</color>.";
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
