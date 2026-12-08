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
        readonly List<Button> stablesBuys = new List<Button>();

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
            TextMeshProUGUI line = Body(stablesKit, UiType.Body, TextAlignmentOptions.Center);
            line.color = Ink;
            line.text = "Mounts for the road.";
            line.gameObject.AddComponent<LayoutElement>().preferredHeight = 80f;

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
            layout.spacing = 8f;
            layout.padding = new RectOffset(16, 16, 12, 12);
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
            PlaceStables();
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
                return;
            PlaceStables();
            for (int i = stablesBuys.Count - 1; i >= 0; i--)
            {
                if (stablesBuys[i] != null)
                    buttons.Remove(stablesBuys[i]);
            }

            stablesBuys.Clear();
            ClearChildren(stablesRows);
            ResolvedCaravans file = GameConfig.Mounts;
            if (file == null || file.rows == null)
                return;
            for (int i = 0; i < file.rows.Length; i++)
            {
                ResolvedCaravans.Row row = file.rows[i];
                if (row == null || !StableRowShown(row.id))
                    continue;
                string id = row.id;
                var host = Child(stablesRows, id);
                var layout = host.gameObject.AddComponent<VerticalLayoutGroup>();
                layout.spacing = 2f;
                layout.childAlignment = TextAnchor.UpperLeft;
                layout.childControlWidth = true;
                layout.childControlHeight = true;
                layout.childForceExpandWidth = true;
                layout.childForceExpandHeight = false;
                host.gameObject.AddComponent<LayoutElement>().preferredHeight = session.MountOwned(id) ? 96f : 168f;
                TextMeshProUGUI title = Body(host, UiType.Body, TextAlignmentOptions.MidlineLeft);
                title.color = FrontUi.Gold;
                title.text = session.MountTitle(id);
                title.gameObject.AddComponent<LayoutElement>().preferredHeight = 36f;
                TextMeshProUGUI facts = Body(host, UiType.Small, TextAlignmentOptions.MidlineLeft);
                facts.color = Ink;
                facts.text = StableFacts(row);
                facts.textWrappingMode = TextWrappingModes.Normal;
                facts.gameObject.AddComponent<LayoutElement>().preferredHeight = 56f;
                if (session.MountOwned(id))
                {
                    TextMeshProUGUI owned = Body(host, UiType.Small, TextAlignmentOptions.MidlineLeft);
                    owned.color = Ink;
                    owned.text = "Owned";
                    owned.gameObject.AddComponent<LayoutElement>().preferredHeight = 32f;
                    continue;
                }

                int price = row.price < 0 ? 0 : row.price;
                var rowBar = Child(host, "BuyRow");
                var barLayout = rowBar.gameObject.AddComponent<HorizontalLayoutGroup>();
                barLayout.childAlignment = TextAnchor.MiddleRight;
                barLayout.childControlWidth = true;
                barLayout.childControlHeight = true;
                barLayout.childForceExpandWidth = false;
                barLayout.childForceExpandHeight = false;
                rowBar.gameObject.AddComponent<LayoutElement>().preferredHeight = 64f;
                var gap = Child(rowBar, "Gap");
                gap.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                Button buy = TradeSeal(rowBar, "Buy", () => BuyStable(id));
                ResizePlate(buy, 130f, 64f);
                buy.interactable = session.Coin >= price;
                PaintTrade(buy);
                stablesBuys.Add(buy);
            }
        }

        void BuyStable(string id)
        {
            if (session == null || !session.TryBuyMount(id))
                return;
            if (travelDemo != null)
                travelDemo.SetMountTier(session.MerchantMountTier);
            Redraw();
        }

        static bool StableRowShown(string id)
        {
            return id == "standard" || id == "duzhu" || id == "duzhu+2" || id == "pincer";
        }

        static string StableFacts(ResolvedCaravans.Row row)
        {
            string speed = row.speed.ToString("0.00", CultureInfo.InvariantCulture);
            string water = row.dailyWater.ToString("0.#", CultureInfo.InvariantCulture);
            string food = row.dailyRations.ToString("0.#", CultureInfo.InvariantCulture);
            int price = row.price < 0 ? 0 : row.price;
            return price + " coin · speed " + speed
                + "\ncargo " + row.cargoSpace + " / " + row.cargoWeight
                + " · " + water + " L and " + food + " kg a day";
        }
    }
}
