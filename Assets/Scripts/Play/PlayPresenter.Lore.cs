using System.Collections.Generic;
using System.Text;
using Caravans.FrontDoor;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Caravans.Play
{
    public sealed partial class PlayPresenter
    {
        const string LoreVisitLine = "Visit the tavern here again to learn more.";

        static readonly Color LoreIdle = new Color(0f, 0f, 0f, 0.02f);
        static readonly Color LoreSelected = new Color(0.45f, 0.32f, 0.18f, 0.28f);
        static readonly Color LoreLocked = new Color(0.28f, 0.20f, 0.12f, 0.22f);
        static readonly Color LoreLockedSelected = new Color(0.36f, 0.26f, 0.16f, 0.38f);

        bool loreOpen;
        bool lorePlaces;
        int lorePick;
        int loreRowsFor = -1;
        Button loreButton;
        RectTransform loreRoot;
        Button loreGoodsTab;
        Button lorePlacesTab;
        TextMeshProUGUI loreGoodsLabel;
        TextMeshProUGUI lorePlacesLabel;
        ScrollRect loreScroll;
        RectTransform loreRows;
        RectTransform loreTierHost;
        TextMeshProUGUI loreTitle;
        TextMeshProUGUI loreTier;
        TextMeshProUGUI loreBody;
        readonly List<Button> loreRowButtons = new List<Button>();
        readonly List<TextMeshProUGUI> loreRowLabels = new List<TextMeshProUGUI>();

        void BuildLore(RectTransform root)
        {
            loreRoot = Child(root, "LoreBook");
            loreRoot.anchorMin = Vector2.zero;
            loreRoot.anchorMax = Vector2.one;
            loreRoot.offsetMin = new Vector2(UiType.Gap, DockHeight + UiType.Gap);
            loreRoot.offsetMax = new Vector2(-UiType.Gap, -(TopBarHeight + UiType.Gap));
            DocumentOn(loreRoot, true);
            RaiseCanvas(loreRoot.gameObject, 18);

            var list = Child(loreRoot, "List");
            list.anchorMin = Vector2.zero;
            list.anchorMax = new Vector2(0.4f, 1f);
            // The palestone border is 48. The list stays inside that edge.
            list.offsetMin = new Vector2(48f, 48f);
            list.offsetMax = new Vector2(-16f, -48f);

            var tabs = Child(list, "Tabs");
            tabs.anchorMin = new Vector2(0f, 1f);
            tabs.anchorMax = Vector2.one;
            tabs.pivot = new Vector2(0.5f, 1f);
            tabs.sizeDelta = new Vector2(0f, 52f);
            var tabRow = tabs.gameObject.AddComponent<HorizontalLayoutGroup>();
            tabRow.spacing = 8f;
            tabRow.childAlignment = TextAnchor.MiddleCenter;
            tabRow.childControlWidth = true;
            tabRow.childControlHeight = true;
            tabRow.childForceExpandWidth = true;
            tabRow.childForceExpandHeight = true;
            loreGoodsTab = LorePress(tabs, "GoodsTab", () => ChooseLoreTab(false), out loreGoodsLabel);
            lorePlacesTab = LorePress(tabs, "PlacesTab", () => ChooseLoreTab(true), out lorePlacesLabel);
            loreGoodsLabel.text = "Goods";
            lorePlacesLabel.text = "Places";
            loreGoodsLabel.alignment = TextAlignmentOptions.Center;
            lorePlacesLabel.alignment = TextAlignmentOptions.Center;

            var scrollRt = Child(list, "Scroll");
            scrollRt.anchorMin = Vector2.zero;
            scrollRt.anchorMax = Vector2.one;
            // Child starts at 100 by 100. Set both offsets or the viewport hangs off the page.
            scrollRt.offsetMin = Vector2.zero;
            scrollRt.offsetMax = new Vector2(0f, -60f);
            loreScroll = scrollRt.gameObject.AddComponent<ScrollRect>();
            loreScroll.horizontal = false;
            loreScroll.vertical = true;
            loreScroll.movementType = ScrollRect.MovementType.Clamped;
            loreScroll.scrollSensitivity = 28f;

            var viewport = Child(scrollRt, "Viewport");
            Stretch(viewport);
            var viewportImage = viewport.gameObject.AddComponent<Image>();
            viewportImage.sprite = quad;
            viewportImage.color = new Color(0f, 0f, 0f, 0.01f);
            viewportImage.raycastTarget = true;
            viewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            loreScroll.viewport = viewport;

            loreRows = Child(viewport, "Rows");
            loreRows.anchorMin = new Vector2(0f, 1f);
            loreRows.anchorMax = new Vector2(1f, 1f);
            loreRows.pivot = new Vector2(0.5f, 1f);
            loreRows.anchoredPosition = Vector2.zero;
            loreRows.sizeDelta = new Vector2(0f, 0f);
            var rows = loreRows.gameObject.AddComponent<VerticalLayoutGroup>();
            rows.spacing = 4f;
            rows.padding = new RectOffset(8, 8, 4, 8);
            rows.childControlWidth = true;
            rows.childControlHeight = true;
            rows.childForceExpandWidth = true;
            rows.childForceExpandHeight = false;
            var fitter = loreRows.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            loreScroll.content = loreRows;

            var rule = Child(loreRoot, "Rule");
            rule.anchorMin = new Vector2(0.4f, 0f);
            rule.anchorMax = new Vector2(0.4f, 1f);
            rule.pivot = new Vector2(0.5f, 0.5f);
            rule.sizeDelta = new Vector2(2f, -56f);
            var ruleImage = rule.gameObject.AddComponent<Image>();
            ruleImage.sprite = quad;
            ruleImage.color = new Color(FrontUi.LogHeader.r, FrontUi.LogHeader.g, FrontUi.LogHeader.b, 0.45f);
            ruleImage.raycastTarget = false;

            var entry = Child(loreRoot, "Entry");
            entry.anchorMin = new Vector2(0.4f, 0f);
            entry.anchorMax = Vector2.one;
            entry.offsetMin = new Vector2(24f, 28f);
            entry.offsetMax = new Vector2(-32f, -28f);
            var column = entry.gameObject.AddComponent<VerticalLayoutGroup>();
            column.spacing = 8f;
            column.padding = new RectOffset(8, 8, 8, 8);
            column.childAlignment = TextAnchor.UpperLeft;
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;

            var titleHost = Child(entry, "Title");
            var titleFit = titleHost.gameObject.AddComponent<LayoutElement>();
            titleFit.preferredHeight = 48f;
            titleFit.minHeight = 48f;
            loreTitle = Body(titleHost, UiType.Header, TextAlignmentOptions.TopLeft);
            Stretch(loreTitle.rectTransform);
            loreTitle.color = FrontUi.LogHeader;

            loreTierHost = Child(entry, "Tier");
            var tierFit = loreTierHost.gameObject.AddComponent<LayoutElement>();
            tierFit.preferredHeight = 32f;
            tierFit.minHeight = 32f;
            loreTier = Body(loreTierHost, UiType.Small, TextAlignmentOptions.TopLeft);
            Stretch(loreTier.rectTransform);
            loreTier.color = FrontUi.LogSecondary;

            var bodyHost = Child(entry, "Body");
            var bodyFit = bodyHost.gameObject.AddComponent<LayoutElement>();
            bodyFit.flexibleHeight = 1f;
            bodyFit.minHeight = 160f;
            loreBody = Body(bodyHost, UiType.Body, TextAlignmentOptions.TopLeft);
            Stretch(loreBody.rectTransform);
            loreBody.color = FrontUi.LogBody;
            loreRoot.gameObject.SetActive(false);
        }

        void ToggleLore()
        {
            loreOpen = !loreOpen;
            if (loreOpen)
                logbookOpen = false;
            Redraw();
        }

        void ChooseLoreTab(bool places)
        {
            if (lorePlaces == places)
                return;
            lorePlaces = places;
            lorePick = 0;
            loreRowsFor = -1;
            Redraw();
        }

        void PickLoreRow(int index)
        {
            lorePick = index;
            Redraw();
        }

        void RebuildLore()
        {
            if (!loreOpen || loreRows == null || session == null)
                return;
            int count = lorePlaces ? WorldIds.PlaceCount : WorldIds.GoodCount;
            if (lorePick < 0 || lorePick >= count)
                lorePick = 0;
            int tab = lorePlaces ? 1 : 0;
            if (loreRowsFor != tab || loreRowButtons.Count != count)
            {
                ClearChildren(loreRows);
                loreRowButtons.Clear();
                loreRowLabels.Clear();
                for (int i = 0; i < count; i++)
                {
                    int captured = i;
                    TextMeshProUGUI label;
                    Button button = LorePress(loreRows, "Row" + i, () => PickLoreRow(captured), out label);
                    loreRowButtons.Add(button);
                    loreRowLabels.Add(label);
                }

                loreRowsFor = tab;
                Canvas.ForceUpdateCanvases();
                if (loreScroll != null)
                    loreScroll.verticalNormalizedPosition = 1f;
            }

            for (int i = 0; i < count; i++)
                PaintLoreRow(i);
            PaintLoreTabs();
            PaintLoreEntry();
        }

        void ApplyLoreInput()
        {
            bool live = loreOpen && !introOpen && !hintOpen && !swiftOpen && !optionsOpen;
            if (session != null && (session.EndScreenUp || session.RestPending))
                live = false;
            if (cardRoot != null && cardRoot.gameObject.activeSelf)
                live = false;
            if (loreGoodsTab != null)
                loreGoodsTab.interactable = live;
            if (lorePlacesTab != null)
                lorePlacesTab.interactable = live;
            for (int i = 0; i < loreRowButtons.Count; i++)
            {
                if (loreRowButtons[i] != null)
                    loreRowButtons[i].interactable = live;
            }
        }

        void PaintLoreTabs()
        {
            if (loreGoodsLabel != null)
                loreGoodsLabel.color = lorePlaces ? FrontUi.LogSecondary : FrontUi.LogHeader;
            if (lorePlacesLabel != null)
                lorePlacesLabel.color = lorePlaces ? FrontUi.LogHeader : FrontUi.LogSecondary;
            PaintLoreFace(loreGoodsTab, lorePlaces ? LoreIdle : LoreSelected);
            PaintLoreFace(lorePlacesTab, lorePlaces ? LoreSelected : LoreIdle);
        }

        void PaintLoreRow(int index)
        {
            bool selected = index == lorePick;
            TextMeshProUGUI label = loreRowLabels[index];
            if (lorePlaces)
            {
                label.text = PlaceLoreTitle((PlaceId)index);
                label.color = selected ? FrontUi.LogHeader : FrontUi.LogBody;
                PaintLoreFace(loreRowButtons[index], selected ? LoreSelected : LoreIdle);
                return;
            }

            GoodId good = (GoodId)index;
            bool open = session.LoreGoodOpen(good);
            label.text = open ? GoodLoreTitle(good) : "Not yet bought";
            label.color = open
                ? (selected ? FrontUi.LogHeader : FrontUi.LogBody)
                : FrontUi.LogSecondary;
            if (!open)
                PaintLoreFace(loreRowButtons[index], selected ? LoreLockedSelected : LoreLocked);
            else
                PaintLoreFace(loreRowButtons[index], selected ? LoreSelected : LoreIdle);
        }

        void PaintLoreEntry()
        {
            if (lorePlaces)
            {
                PaintPlaceEntry((PlaceId)lorePick);
                return;
            }

            GoodId good = (GoodId)lorePick;
            bool open = session.LoreGoodOpen(good);
            loreTitle.text = open ? GoodLoreTitle(good) : "Not yet bought";
            loreTitle.color = open ? FrontUi.LogHeader : FrontUi.LogSecondary;
            loreTierHost.gameObject.SetActive(false);
            LoreBookFile.Good row = open ? GameConfig.LoreGood(good) : null;
            loreBody.text = row == null || string.IsNullOrEmpty(row.text) ? "" : row.text;
        }

        void PaintPlaceEntry(PlaceId place)
        {
            LoreBookFile.Place row = GameConfig.LorePlace(place);
            loreTitle.text = PlaceLoreTitle(place);
            loreTitle.color = FrontUi.LogHeader;
            int tier = GameConfig.LoreTier(session.TavernVisits(place));
            loreTierHost.gameObject.SetActive(tier >= 1);
            if (tier >= 1)
                loreTier.text = "Tier " + tier + " of 3";
            loreBody.text = PlaceLoreBody(row, tier);
        }

        static string GoodLoreTitle(GoodId good)
        {
            LoreBookFile.Good row = GameConfig.LoreGood(good);
            if (row != null && !string.IsNullOrEmpty(row.title))
                return row.title;
            return CaravanSession.GoodName(good);
        }

        static string PlaceLoreTitle(PlaceId place)
        {
            LoreBookFile.Place row = GameConfig.LorePlace(place);
            if (row != null && !string.IsNullOrEmpty(row.title))
                return row.title;
            return CaravanSession.PlaceName(place);
        }

        static string PlaceLoreBody(LoreBookFile.Place row, int tier)
        {
            var text = new StringBuilder();
            if (tier >= 1)
                AppendLoreParagraph(text, row == null ? null : row.tier1);
            if (tier >= 2)
                AppendLoreParagraph(text, row == null ? null : row.tier2);
            if (tier >= 3)
                AppendLoreParagraph(text, row == null ? null : row.tier3);
            if (tier < 3)
                AppendLoreParagraph(text, LoreVisitLine);
            return text.ToString();
        }

        static void AppendLoreParagraph(StringBuilder text, string paragraph)
        {
            if (string.IsNullOrEmpty(paragraph))
                return;
            if (text.Length > 0)
                text.Append("\n\n");
            text.Append(paragraph);
        }

        static void PaintLoreFace(Button button, Color color)
        {
            if (button == null)
                return;
            Image face = button.targetGraphic as Image;
            if (face != null)
                face.color = color;
        }

        Button LorePress(RectTransform parent, string name, UnityAction action, out TextMeshProUGUI label)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.sprite = quad;
            image.color = LoreIdle;
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.92f, 0.92f, 0.92f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(1f, 1f, 1f, 0.45f);
            colors.fadeDuration = 0.05f;
            button.colors = colors;
            var element = go.AddComponent<LayoutElement>();
            element.preferredHeight = 48f;
            element.minHeight = 48f;
            element.flexibleWidth = 1f;
            label = Body(go.GetComponent<RectTransform>(), UiType.LogRow, TextAlignmentOptions.MidlineLeft);
            label.color = FrontUi.LogBody;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            var labelRt = label.rectTransform;
            labelRt.anchorMin = Vector2.zero;
            labelRt.anchorMax = Vector2.one;
            labelRt.offsetMin = new Vector2(12f, 0f);
            labelRt.offsetMax = new Vector2(-12f, 0f);
            return button;
        }

#if UNITY_EDITOR
        bool ShotLoreBook(bool places)
        {
            ShotClearOverlays();
            if (session.Traveling || session.Dock != PlaceId.Kharun)
                session.ShotDockAt(PlaceId.Kharun);
            page = Page.Market;
            session.ShotDressLore();
            logbookOpen = false;
            loreOpen = true;
            lorePlaces = places;
            lorePick = places ? (int)PlaceId.Kharun : (int)GoodId.ShimmersteelJars;
            loreRowsFor = -1;
            FinishShot();
            if (!loreOpen || loreRoot == null || !loreRoot.gameObject.activeSelf || loreBody == null)
                return false;
            if (places)
            {
                return loreTier != null
                    && loreTierHost != null
                    && loreTierHost.gameObject.activeSelf
                    && loreTier.text == "Tier 2 of 3"
                    && loreBody.text.Contains("Visit the tavern here again");
            }

            return loreTitle != null
                && loreTitle.text == "Shimmersteel Jars"
                && loreBody.text.Contains("thick-walled");
        }
#endif
    }
}
