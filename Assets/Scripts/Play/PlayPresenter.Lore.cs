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
        const float LoreList = 0.34f;
        const float LoreEdge = 8f;
        const float LorePad = 28f;
        const float LoreGoldBlend = 0.35f;

        static readonly Color LoreIdle = new Color(0f, 0f, 0f, 0.02f);
        static readonly Color LoreTabOn = new Color(0.45f, 0.32f, 0.18f, 0.28f);
        static readonly Color LoreLocked = new Color(0.28f, 0.20f, 0.12f, 0.22f);
        static readonly Color LorePage = new Color(241f / 255f, 218f / 255f, 187f / 255f, 1f);
        static readonly Color LoreEdgeInk = new Color(0.08f, 0.055f, 0.04f, 1f);
        static readonly Color LoreFrameInk = new Color(0.35f, 0.24f, 0.16f, 1f);
        static readonly Color LoreMadeInk = new Color(200f / 255f, 146f / 255f, 62f / 255f, 1f);
        static readonly Color LoreNeededInk = new Color(138f / 255f, 154f / 255f, 107f / 255f, 1f);
        // Selected row: the palestone face blended with the warm game gold.
        static readonly Color LoreSelectedFill = new Color(
            LorePage.r + (FrontUi.GoldDim.r - LorePage.r) * LoreGoldBlend,
            LorePage.g + (FrontUi.GoldDim.g - LorePage.g) * LoreGoldBlend,
            LorePage.b + (FrontUi.GoldDim.b - LorePage.b) * LoreGoldBlend,
            1f);

        bool loreOpen;
        bool lorePlaces;
        int lorePick;
        int loreRowsFor = -1;
        int loreReveal = -2;
        float loreBodyWidth = -1f;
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
        TextMeshProUGUI loreOrigin;
        TextMeshProUGUI loreTier;
        RectTransform loreBodyHost;
        LayoutElement loreBodyFit;
        TextMeshProUGUI loreBody;
        RectTransform lorePlate;
        RawImage lorePlateImage;
        AspectRatioFitter lorePlateFit;
        RectTransform loreFacts;
        TextMeshProUGUI loreMade;
        TextMeshProUGUI loreNeeded;
        TextMeshProUGUI loreContraband;
        TextMeshProUGUI loreKeeps;
        readonly List<Button> loreRowButtons = new List<Button>();
        readonly List<TextMeshProUGUI> loreRowLabels = new List<TextMeshProUGUI>();
        readonly List<Image> loreRowMarks = new List<Image>();
        GameObject loreNoticeRoot;
        CanvasGroup loreNoticeGroup;
        TextMeshProUGUI loreNoticeName;
        bool loreNoticePlace;
        int loreNoticeId;
        float loreNoticeLeft;
        bool loreNoticeHold;

        void BuildLore(RectTransform root)
        {
            loreRoot = Child(root, "LoreBook");
            loreRoot.anchorMin = Vector2.zero;
            loreRoot.anchorMax = Vector2.one;
            loreRoot.offsetMin = new Vector2(UiType.Gap, DockHeight + UiType.Gap);
            loreRoot.offsetMax = new Vector2(-UiType.Gap, -(TopBarHeight + UiType.Gap));
            LorePageOn(loreRoot);
            RaiseCanvas(loreRoot.gameObject, 18);

            var list = Child(loreRoot, "List");
            list.anchorMin = Vector2.zero;
            list.anchorMax = new Vector2(LoreList, 1f);
            list.offsetMin = new Vector2(LorePad, LorePad);
            list.offsetMax = new Vector2(-12f, -LorePad);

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
            rows.padding = new RectOffset(4, 8, 4, 8);
            rows.childControlWidth = true;
            rows.childControlHeight = true;
            rows.childForceExpandWidth = true;
            rows.childForceExpandHeight = false;
            var fitter = loreRows.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            loreScroll.content = loreRows;

            var rule = Child(loreRoot, "Rule");
            rule.anchorMin = new Vector2(LoreList, 0f);
            rule.anchorMax = new Vector2(LoreList, 1f);
            rule.pivot = new Vector2(0.5f, 0.5f);
            rule.sizeDelta = new Vector2(2f, -(LorePad * 2f));
            var ruleImage = rule.gameObject.AddComponent<Image>();
            ruleImage.sprite = quad;
            ruleImage.color = new Color(FrontUi.LogHeader.r, FrontUi.LogHeader.g, FrontUi.LogHeader.b, 0.45f);
            ruleImage.raycastTarget = false;

            var entry = Child(loreRoot, "Entry");
            entry.anchorMin = new Vector2(LoreList, 0f);
            entry.anchorMax = Vector2.one;
            entry.offsetMin = new Vector2(20f, LorePad);
            entry.offsetMax = new Vector2(-LorePad, -LorePad);
            var column = entry.gameObject.AddComponent<VerticalLayoutGroup>();
            column.spacing = 10f;
            column.padding = new RectOffset(8, 4, 4, 4);
            column.childAlignment = TextAnchor.UpperLeft;
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;

            var titleHost = Child(entry, "Title");
            var titleFit = titleHost.gameObject.AddComponent<LayoutElement>();
            titleFit.preferredHeight = 48f;
            titleFit.minHeight = 48f;
            var titleRow = titleHost.gameObject.AddComponent<HorizontalLayoutGroup>();
            titleRow.spacing = 16f;
            titleRow.childAlignment = TextAnchor.MiddleLeft;
            titleRow.childControlWidth = true;
            titleRow.childControlHeight = true;
            titleRow.childForceExpandWidth = false;
            titleRow.childForceExpandHeight = true;
            loreTitle = Body(titleHost, UiType.Header, TextAlignmentOptions.MidlineLeft);
            loreTitle.font = FrontArt.Display();
            loreTitle.fontStyle = FontStyles.Normal;
            loreTitle.color = FrontUi.LogHeader;
            loreTitle.textWrappingMode = TextWrappingModes.NoWrap;
            loreTitle.overflowMode = TextOverflowModes.Ellipsis;
            loreOrigin = Body(titleHost, UiType.Small, TextAlignmentOptions.MidlineLeft);
            loreOrigin.font = FrontArt.Display();
            loreOrigin.fontStyle = FontStyles.Normal;
            loreOrigin.color = FrontUi.LogSecondary;
            loreOrigin.textWrappingMode = TextWrappingModes.NoWrap;
            loreOrigin.overflowMode = TextOverflowModes.Overflow;
            loreOrigin.gameObject.SetActive(false);

            loreTierHost = Child(entry, "Tier");
            var tierFit = loreTierHost.gameObject.AddComponent<LayoutElement>();
            tierFit.preferredHeight = 32f;
            tierFit.minHeight = 32f;
            loreTier = Body(loreTierHost, UiType.Small, TextAlignmentOptions.TopLeft);
            Stretch(loreTier.rectTransform);
            loreTier.color = FrontUi.LogSecondary;

            lorePlate = Child(entry, "Plate");
            var plateFit = lorePlate.gameObject.AddComponent<LayoutElement>();
            plateFit.preferredHeight = 280f;
            plateFit.minHeight = 280f;
            plateFit.flexibleWidth = 1f;
            RoleBar(lorePlate, true, true, LoreFrameInk);
            RoleBar(lorePlate, true, false, LoreFrameInk);
            RoleBar(lorePlate, false, true, LoreFrameInk);
            RoleBar(lorePlate, false, false, LoreFrameInk);
            var picture = Child(lorePlate, "Picture");
            Stretch(picture);
            picture.offsetMin = new Vector2(12f, 12f);
            picture.offsetMax = new Vector2(-12f, -12f);
            var icon = Child(picture, "Icon");
            Stretch(icon);
            lorePlateImage = icon.gameObject.AddComponent<RawImage>();
            lorePlateImage.raycastTarget = false;
            lorePlateImage.color = Color.white;
            lorePlateFit = icon.gameObject.AddComponent<AspectRatioFitter>();
            lorePlateFit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            lorePlateFit.aspectRatio = 1f;
            lorePlate.gameObject.SetActive(false);

            loreBodyHost = Child(entry, "Body");
            loreBodyFit = loreBodyHost.gameObject.AddComponent<LayoutElement>();
            loreBodyFit.flexibleHeight = 1f;
            loreBodyFit.minHeight = 48f;
            loreBody = Body(loreBodyHost, UiType.Body, TextAlignmentOptions.TopLeft);
            loreBody.font = FrontArt.Regular();
            loreBody.fontStyle = FontStyles.Normal;
            Stretch(loreBody.rectTransform);
            loreBody.color = FrontUi.LogBody;

            loreFacts = Child(entry, "Facts");
            var factsFit = loreFacts.gameObject.AddComponent<LayoutElement>();
            factsFit.flexibleWidth = 1f;
            var factsColumn = loreFacts.gameObject.AddComponent<VerticalLayoutGroup>();
            factsColumn.spacing = 8f;
            factsColumn.childAlignment = TextAnchor.UpperLeft;
            factsColumn.childControlWidth = true;
            factsColumn.childControlHeight = true;
            factsColumn.childForceExpandWidth = true;
            factsColumn.childForceExpandHeight = false;
            BuildLoreFactsHead(loreFacts);
            var madeRow = LoreFactRow(loreFacts, "MadeRow");
            loreMade = LoreFactLine(madeRow, "Made");
            loreNeeded = LoreFactLine(madeRow, "Needed");
            var keepRow = LoreFactRow(loreFacts, "KeepRow");
            loreContraband = LoreFactLine(keepRow, "Contraband");
            loreKeeps = LoreFactLine(keepRow, "Keeps");
            loreFacts.gameObject.SetActive(false);

            loreRoot.gameObject.SetActive(false);
        }

        void BuildLoreNotice(RectTransform root)
        {
            var card = Child(root, "LoreNotice");
            card.anchorMin = new Vector2(1f, 1f);
            card.anchorMax = new Vector2(1f, 1f);
            card.pivot = new Vector2(1f, 1f);
            card.anchoredPosition = new Vector2(-24f, -(TopBarHeight + 16f));
            card.sizeDelta = new Vector2(520f, 96f);
            var rim = card.gameObject.AddComponent<Image>();
            rim.sprite = quad;
            rim.color = LoreEdgeInk;
            rim.raycastTarget = true;
            var button = card.gameObject.AddComponent<Button>();
            button.targetGraphic = rim;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = Color.white;
            colors.fadeDuration = 0.05f;
            button.colors = colors;
            button.onClick.AddListener(OpenLoreFromNotice);

            var face = Child(card, "Face");
            Stretch(face);
            face.offsetMin = new Vector2(LoreEdge, LoreEdge);
            face.offsetMax = new Vector2(-LoreEdge, -LoreEdge);
            var raw = face.gameObject.AddComponent<RawImage>();
            raw.raycastTarget = false;
            Sprite slate = Resources.Load<Sprite>("Ui/Locked/ui_palestone_slate");
            if (slate != null && slate.texture != null)
            {
                raw.texture = slate.texture;
                raw.uvRect = PalestoneFace(slate);
                raw.color = Color.white;
            }
            else
                raw.color = LorePage;

            var mark = Child(face, "Mark");
            mark.anchorMin = Vector2.zero;
            mark.anchorMax = new Vector2(0f, 1f);
            mark.pivot = new Vector2(0f, 0.5f);
            mark.sizeDelta = new Vector2(5f, 0f);
            mark.anchoredPosition = Vector2.zero;
            var markImage = mark.gameObject.AddComponent<Image>();
            markImage.sprite = quad;
            markImage.color = UiType.Umber;
            markImage.raycastTarget = false;

            var title = Body(card, UiType.Small, TextAlignmentOptions.BottomLeft);
            title.color = LoreMadeInk;
            title.text = "New Lore Added";
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.overflowMode = TextOverflowModes.Ellipsis;
            var titleRt = title.rectTransform;
            titleRt.anchorMin = new Vector2(0f, 0.5f);
            titleRt.anchorMax = new Vector2(1f, 1f);
            titleRt.offsetMin = new Vector2(LoreEdge + 16f, 0f);
            titleRt.offsetMax = new Vector2(-16f, -8f);

            loreNoticeName = Body(card, UiType.Small, TextAlignmentOptions.TopLeft);
            loreNoticeName.color = FrontUi.LogHeader;
            loreNoticeName.textWrappingMode = TextWrappingModes.NoWrap;
            loreNoticeName.overflowMode = TextOverflowModes.Ellipsis;
            var nameRt = loreNoticeName.rectTransform;
            nameRt.anchorMin = Vector2.zero;
            nameRt.anchorMax = new Vector2(1f, 0.5f);
            nameRt.offsetMin = new Vector2(LoreEdge + 16f, 8f);
            nameRt.offsetMax = new Vector2(-16f, 0f);

            loreNoticeGroup = card.gameObject.AddComponent<CanvasGroup>();
            loreNoticeGroup.alpha = 1f;
            loreNoticeRoot = card.gameObject;
            RaiseCanvas(loreNoticeRoot, 24);
            loreNoticeRoot.SetActive(false);
        }

        void ConsiderLoreNotice()
        {
            if (loreNoticeRoot == null)
                return;
            if (loreOpen)
            {
                HideLoreNotice();
                return;
            }

            if (loreNoticeHold)
                return;
            if (loreNoticeLeft > 0f)
            {
                float step = Time.unscaledDeltaTime;
#if UNITY_EDITOR
                step = Caravans.FrontDoor.TrailerClock.Delta(step);
#endif
                loreNoticeLeft -= step;
                if (loreNoticeGroup != null)
                {
                    float fade = loreNoticeLeft < 0.8f ? Mathf.Clamp01(loreNoticeLeft / 0.8f) : 1f;
                    loreNoticeGroup.alpha = fade;
                }

                if (loreNoticeLeft <= 0f)
                    HideLoreNotice();
                return;
            }

#if UNITY_EDITOR
            if (shotHidesHover)
                return;
#endif
            if (session == null || !session.TryTakeLoreAdded(out bool place, out int id))
                return;
            ShowLoreNotice(place, id, false);
        }

        void ShowLoreNotice(bool place, int id, bool hold)
        {
            if (loreNoticeRoot == null || loreNoticeName == null)
                return;
            loreNoticePlace = place;
            loreNoticeId = id;
            loreNoticeName.text = place
                ? PlaceLoreTitle((PlaceId)id)
                : GoodLoreTitle((GoodId)id);
            loreNoticeHold = hold;
            loreNoticeLeft = 4.5f;
            if (loreNoticeGroup != null)
                loreNoticeGroup.alpha = 1f;
            loreNoticeRoot.SetActive(true);
        }

        void HideLoreNotice()
        {
            loreNoticeHold = false;
            loreNoticeLeft = 0f;
            if (loreNoticeGroup != null)
                loreNoticeGroup.alpha = 1f;
            if (loreNoticeRoot != null)
                loreNoticeRoot.SetActive(false);
        }

        void OpenLoreFromNotice()
        {
            if (session == null)
                return;
            logbookOpen = false;
            loreOpen = true;
            lorePlaces = loreNoticePlace;
            lorePick = loreNoticeId;
            loreRowsFor = -1;
            loreBodyWidth = -1f;
            HideLoreNotice();
            Redraw();
        }

        void LorePageOn(RectTransform root)
        {
            var rim = Child(root, "Rim");
            Stretch(rim);
            var rimImage = rim.gameObject.AddComponent<Image>();
            rimImage.sprite = quad;
            rimImage.color = LoreEdgeInk;
            rimImage.raycastTarget = true;

            var face = Child(root, "Face");
            Stretch(face);
            face.offsetMin = new Vector2(LoreEdge, LoreEdge);
            face.offsetMax = new Vector2(-LoreEdge, -LoreEdge);
            var raw = face.gameObject.AddComponent<RawImage>();
            raw.raycastTarget = false;
            Sprite slate = Resources.Load<Sprite>("Ui/Locked/ui_palestone_slate");
            if (slate != null && slate.texture != null)
            {
                raw.texture = slate.texture;
                raw.uvRect = PalestoneFace(slate);
                raw.color = Color.white;
            }
            else
                raw.color = LorePage;
        }

        static Rect PalestoneFace(Sprite slate)
        {
            Rect tex = slate.textureRect;
            Vector4 border = slate.border;
            float width = Mathf.Max(1f, slate.texture.width);
            float height = Mathf.Max(1f, slate.texture.height);
            float x = tex.x + border.x;
            float y = tex.y + border.y;
            float w = Mathf.Max(1f, tex.width - border.x - border.z);
            float h = Mathf.Max(1f, tex.height - border.y - border.w);
            return new Rect(x / width, y / height, w / width, h / height);
        }

        void BuildLoreFactsHead(RectTransform parent)
        {
            var head = Child(parent, "Head");
            var headFit = head.gameObject.AddComponent<LayoutElement>();
            headFit.preferredHeight = 32f;
            headFit.minHeight = 32f;
            var row = head.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 12f;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = true;
            var label = Body(head, UiType.Small, TextAlignmentOptions.MidlineLeft);
            label.font = FrontArt.Bold();
            label.fontStyle = FontStyles.Normal;
            label.color = FrontUi.LogHeader;
            label.text = "TRADE FACTS";
            label.textWrappingMode = TextWrappingModes.NoWrap;
            var ruleHost = Child(head, "Rule");
            var ruleFit = ruleHost.gameObject.AddComponent<LayoutElement>();
            ruleFit.flexibleWidth = 1f;
            ruleFit.minHeight = 28f;
            var line = Child(ruleHost, "Line");
            line.anchorMin = new Vector2(0f, 0.5f);
            line.anchorMax = new Vector2(1f, 0.5f);
            line.pivot = new Vector2(0.5f, 0.5f);
            line.sizeDelta = new Vector2(0f, 2f);
            line.anchoredPosition = Vector2.zero;
            var ruleImage = line.gameObject.AddComponent<Image>();
            ruleImage.sprite = quad;
            ruleImage.color = new Color(FrontUi.LogHeader.r, FrontUi.LogHeader.g, FrontUi.LogHeader.b, 0.45f);
            ruleImage.raycastTarget = false;
        }

        RectTransform LoreFactRow(RectTransform parent, string name)
        {
            var row = Child(parent, name);
            var fit = row.gameObject.AddComponent<LayoutElement>();
            fit.preferredHeight = 72f;
            fit.minHeight = 56f;
            fit.flexibleWidth = 1f;
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 28f;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            return row;
        }

        TextMeshProUGUI LoreFactLine(RectTransform row, string name)
        {
            var host = Child(row, name);
            var element = host.gameObject.AddComponent<LayoutElement>();
            element.flexibleWidth = 1f;
            element.minHeight = 48f;
            TextMeshProUGUI text = Body(host, UiType.Small, TextAlignmentOptions.TopLeft);
            text.font = FrontArt.Regular();
            text.fontStyle = FontStyles.Normal;
            text.color = FrontUi.LogBody;
            Stretch(text.rectTransform);
            return text;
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
            loreBodyWidth = -1f;
            Redraw();
        }

        void PickLoreRow(int index)
        {
            lorePick = index;
            loreBodyWidth = -1f;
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
            bool fresh = loreRowsFor != tab || loreRowButtons.Count != count;
            if (fresh)
            {
                ClearChildren(loreRows);
                loreRowButtons.Clear();
                loreRowLabels.Clear();
                loreRowMarks.Clear();
                for (int i = 0; i < count; i++)
                {
                    int captured = i;
                    TextMeshProUGUI label;
                    Button button = LorePress(loreRows, "Row" + i, () => PickLoreRow(captured), out label);
                    loreRowButtons.Add(button);
                    loreRowLabels.Add(label);
                    loreRowMarks.Add(LoreMark(button));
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
            if (fresh || loreReveal != lorePick)
            {
                RevealLorePick();
                loreReveal = lorePick;
            }
        }

        void RevealLorePick()
        {
            if (loreScroll == null || loreScroll.viewport == null || loreRows == null)
                return;
            if (lorePick < 0 || lorePick >= loreRowButtons.Count || loreRowButtons[lorePick] == null)
                return;
            Canvas.ForceUpdateCanvases();
            float contentHeight = loreRows.rect.height;
            float viewHeight = loreScroll.viewport.rect.height;
            if (contentHeight <= viewHeight + 1f)
            {
                loreScroll.verticalNormalizedPosition = 1f;
                return;
            }

            var row = (RectTransform)loreRowButtons[lorePick].transform;
            Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(loreRows, row);
            float fromTop = loreRows.rect.yMax - bounds.max.y;
            float rowBottom = fromTop + bounds.size.y;
            if (fromTop >= 0f && rowBottom <= viewHeight)
            {
                loreScroll.verticalNormalizedPosition = 1f;
                return;
            }

            float offset = 0f;
            if (rowBottom > viewHeight)
                offset = rowBottom - viewHeight + 8f;
            if (fromTop < offset)
                offset = Mathf.Max(0f, fromTop - 8f);
            float span = Mathf.Max(1f, contentHeight - viewHeight);
            loreScroll.verticalNormalizedPosition = 1f - Mathf.Clamp01(offset / span);
        }

        void FitLoreColumn()
        {
            if (!loreOpen || lorePlaces || loreBodyFit == null || loreBody == null || loreBodyHost == null)
                return;
            if (!loreBodyHost.gameObject.activeInHierarchy)
                return;
            float width = loreBody.rectTransform.rect.width;
            if (width < 8f)
            {
                if (loreBodyWidth < -1.5f)
                    return;
                Canvas.ForceUpdateCanvases();
                loreBodyWidth = -2f;
                width = loreBody.rectTransform.rect.width;
                if (width < 8f)
                    return;
            }

            if (Mathf.Abs(width - loreBodyWidth) < 0.5f)
                return;
            loreBody.ForceMeshUpdate();
            loreBodyFit.preferredHeight = Mathf.Max(UiType.Body, Mathf.Ceil(loreBody.preferredHeight));
            loreBodyWidth = width;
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
            PaintLoreFace(loreGoodsTab, lorePlaces ? LoreIdle : LoreTabOn);
            PaintLoreFace(lorePlacesTab, lorePlaces ? LoreTabOn : LoreIdle);
        }

        void PaintLoreRow(int index)
        {
            bool selected = index == lorePick;
            TextMeshProUGUI label = loreRowLabels[index];
            label.color = FrontUi.LogBody;
            bool locked = false;
            if (lorePlaces)
                label.text = PlaceLoreTitle((PlaceId)index);
            else
            {
                GoodId good = (GoodId)index;
                locked = !session.LoreGoodOpen(good);
                label.text = locked ? "Not yet bought" : GoodLoreTitle(good);
            }

            if (selected)
                PaintLoreFace(loreRowButtons[index], LoreSelectedFill);
            else if (locked)
                PaintLoreFace(loreRowButtons[index], LoreLocked);
            else
                PaintLoreFace(loreRowButtons[index], LoreIdle);
            if (index < loreRowMarks.Count && loreRowMarks[index] != null)
                loreRowMarks[index].gameObject.SetActive(selected);
        }

        void PaintLoreEntry()
        {
            if (lorePlaces)
            {
                HideLoreGoodsChrome();
                PaintPlaceEntry((PlaceId)lorePick);
                loreBodyFit.flexibleHeight = 1f;
                loreBodyFit.minHeight = 160f;
                loreBodyHost.gameObject.SetActive(true);
                return;
            }

            loreBodyFit.flexibleHeight = 0f;
            loreBodyFit.minHeight = 0f;
            GoodId good = (GoodId)lorePick;
            bool open = session.LoreGoodOpen(good);
            loreTitle.text = open ? GoodLoreTitle(good) : "Not yet bought";
            loreTitle.color = open ? FrontUi.LogHeader : FrontUi.LogBody;
            loreTierHost.gameObject.SetActive(false);
            if (!open)
            {
                HideLoreGoodsChrome();
                loreBody.text = "";
                loreBodyHost.gameObject.SetActive(false);
                return;
            }

            string origin = LoreOrigin(good);
            bool tagged = !string.IsNullOrEmpty(origin);
            loreOrigin.gameObject.SetActive(tagged);
            if (tagged)
                loreOrigin.text = origin;
            LoreBookFile.Good row = GameConfig.LoreGood(good);
            loreBody.text = row == null || string.IsNullOrEmpty(row.text) ? "" : row.text;
            loreBodyHost.gameObject.SetActive(loreBody.text.Length > 0);
            ShowLorePlate(good);
            ShowLoreFacts(good);
            loreBodyWidth = -1f;
        }

        void HideLoreGoodsChrome()
        {
            if (loreOrigin != null)
                loreOrigin.gameObject.SetActive(false);
            if (lorePlate != null)
                lorePlate.gameObject.SetActive(false);
            if (loreFacts != null)
                loreFacts.gameObject.SetActive(false);
        }

        void ShowLorePlate(GoodId good)
        {
            Texture2D texture = Resources.Load<Texture2D>("Goods/" + good);
            bool show = texture != null && lorePlate != null;
            lorePlate.gameObject.SetActive(show);
            if (!show)
                return;
            lorePlateImage.texture = texture;
            lorePlateImage.color = Color.white;
            lorePlateFit.aspectRatio = texture.width / (float)Mathf.Max(texture.height, 1);
        }

        void ShowLoreFacts(GoodId good)
        {
            loreFacts.gameObject.SetActive(true);
            loreMade.text = LoreFactLabel("Made at:", LoreMadeInk) + " " + LoreMadeAt(good);
            loreNeeded.text = LoreFactLabel("Needed at:", LoreNeededInk) + " " + LoreNeededAt(good);
            loreContraband.text = "Contraband: " + LoreContrabandAt(good);
            loreKeeps.text = "Keeps: " + LoreKeepsLine(good);
        }

        static string LoreFactLabel(string label, Color color)
        {
            return "<color=#" + ColorUtility.ToHtmlStringRGB(color) + ">" + label + "</color>";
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

        static string LoreOrigin(GoodId good)
        {
            if (good == GoodId.Water || good == GoodId.SeaWater || good == GoodId.Rations)
                return null;
            int count = 0;
            PlaceId found = PlaceId.Kharun;
            for (int i = 0; i < WorldIds.PlaceCount; i++)
            {
                var place = (PlaceId)i;
                if (!EconomyCatalog.IsProducer(place, good))
                    continue;
                count++;
                found = place;
            }

            if (count != 1)
                return null;
            return CaravanSession.PlaceName(found);
        }

        static string LoreMadeAt(GoodId good)
        {
            var names = new List<string>();
            for (int i = 0; i < WorldIds.PlaceCount; i++)
            {
                var place = (PlaceId)i;
                if (EconomyCatalog.IsProducer(place, good))
                    names.Add(CaravanSession.PlaceName(place));
            }

            if (names.Count == 0)
                return "\u2014";
            return string.Join(", ", names);
        }

        static string LoreNeededAt(GoodId good)
        {
            var parts = new List<string>();
            Recipe[] recipes = EconomyRates.Recipes;
            for (int i = 0; i < recipes.Length; i++)
            {
                Recipe recipe = recipes[i];
                bool used = recipe.InputA == good || (recipe.HasSecond && recipe.InputB == good);
                if (!used)
                    continue;
                parts.Add(CaravanSession.PlaceName(recipe.Place)
                    + " (worked into "
                    + CaravanSession.GoodName(recipe.Output)
                    + ")");
            }

            if (parts.Count == 0)
                return "\u2014";
            return string.Join("; ", parts);
        }

        static string LoreContrabandAt(GoodId good)
        {
            var names = new List<string>();
            for (int i = 0; i < WorldIds.PlaceCount; i++)
            {
                var place = (PlaceId)i;
                if (EconomyCatalog.IsContraband(place, good))
                    names.Add(CaravanSession.PlaceName(place));
            }

            if (names.Count == 0)
                return "nowhere";
            return string.Join(", ", names);
        }

        static string LoreKeepsLine(GoodId good)
        {
            string tip = EconomyCatalog.DecayTip(good);
            if (string.IsNullOrEmpty(tip))
                return "\u2014";
            int split = tip.IndexOf('\n');
            if (split < 0 || split >= tip.Length - 1)
                return "\u2014";
            return tip.Substring(split + 1);
        }

        static void PaintLoreFace(Button button, Color color)
        {
            if (button == null)
                return;
            Image face = button.targetGraphic as Image;
            if (face != null)
                face.color = color;
        }

        Image LoreMark(Button button)
        {
            var go = new GameObject("Mark", typeof(RectTransform));
            go.transform.SetParent(button.transform, false);
            go.transform.SetSiblingIndex(0);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.sizeDelta = new Vector2(5f, 0f);
            rect.anchoredPosition = Vector2.zero;
            var image = go.AddComponent<Image>();
            image.sprite = quad;
            image.color = UiType.Umber;
            image.raycastTarget = false;
            go.SetActive(false);
            return image;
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
            labelRt.offsetMin = new Vector2(16f, 0f);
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
            lorePick = places ? (int)PlaceId.Kharun : (int)GoodId.LivingLumber;
            loreRowsFor = -1;
            loreBodyWidth = -1f;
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
                && loreTitle.text == "Living Lumber"
                && loreOrigin != null
                && loreOrigin.gameObject.activeSelf
                && loreOrigin.text == "Zamath"
                && loreBody.text.Contains("The knots weep sap.");
        }
#endif
    }
}
