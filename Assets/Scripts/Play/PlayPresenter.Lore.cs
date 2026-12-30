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
        const float LoreList = 0.32f;
        const float LoreEdge = 8f;
        const float LorePad = 36f;
        const float LoreRowHeight = 52f;
        const float LoreRowGap = 6f;
        const float LoreRowPadTop = 6f;
        const float LoreTabs = 64f;
        const float LoreListTail = 8f;

        static readonly Color LoreIdle = new Color(0f, 0f, 0f, 0.02f);
        static readonly Color LoreTabOn = new Color(0.45f, 0.32f, 0.18f, 0.28f);
        static readonly Color LoreLocked = new Color(0.28f, 0.20f, 0.12f, 0.22f);
        static readonly Color LorePage = new Color(241f / 255f, 218f / 255f, 187f / 255f, 1f);
        static readonly Color LoreEdgeInk = new Color(0.08f, 0.055f, 0.04f, 1f);
        static readonly Color LoreFrameInk = new Color(0.35f, 0.24f, 0.16f, 1f);
        static readonly Color LoreMadeInk = new Color(200f / 255f, 146f / 255f, 62f / 255f, 1f);
        static readonly Color LoreFactInk = FrontUi.LogHeader;
        static readonly Color LoreHouseKharun = new Color32(0x6B, 0x4A, 0x1E, 0xFF);
        static readonly Color LoreHouseZamath = new Color32(0x52, 0x33, 0x2B, 0xFF);
        static readonly Color LoreHouseThalor = new Color32(0x3B, 0x4A, 0x54, 0xFF);
        static readonly Color LoreHouseVeythar = new Color32(0x2F, 0x4F, 0x4F, 0xFF);
        static readonly Color LoreHouseGhorath = new Color32(0x6E, 0x2C, 0x24, 0xFF);
        static readonly Color LoreSelectedFill = new Color(0.75f, 0.62f, 0.32f, 0.38f);

        bool loreOpen;
        int loreTab;
        int lorePick;
        int loreRowsFor = -1;
        int loreReveal = -2;
        float loreBodyWidth = -1f;
        Button loreButton;
        RectTransform loreRoot;
        RectTransform loreList;
        Button loreGoodsTab;
        Button lorePlacesTab;
        Button loreMountsTab;
        TextMeshProUGUI loreGoodsLabel;
        TextMeshProUGUI lorePlacesLabel;
        TextMeshProUGUI loreMountsLabel;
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
        Image loreMountImage;
        Image loreMountRider;
        AspectRatioFitter lorePlateFit;
        RectTransform loreFacts;
        TextMeshProUGUI loreMade;
        TextMeshProUGUI loreNeeded;
        TextMeshProUGUI loreContraband;
        TextMeshProUGUI loreKeeps;
        readonly List<Button> loreRowButtons = new List<Button>();
        readonly List<TextMeshProUGUI> loreRowLabels = new List<TextMeshProUGUI>();
        readonly List<Image> loreRowMarks = new List<Image>();
        readonly Rect[] loreContentUv = new Rect[WorldIds.GoodCount];
        readonly bool[] loreContentReady = new bool[WorldIds.GoodCount];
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
            PlaceBook(loreRoot);
            LorePageOn(loreRoot);
            RaiseCanvas(loreRoot.gameObject, 18);
            BookCloseButton(loreRoot, CloseBooks);

            loreList = Child(loreRoot, "List");
            loreList.anchorMin = Vector2.zero;
            loreList.anchorMax = new Vector2(LoreList, 1f);
            loreList.offsetMin = new Vector2(LorePad, LorePad);
            loreList.offsetMax = new Vector2(-12f, -(LorePad + BookClose));
            var list = loreList;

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
            loreGoodsTab = LorePress(tabs, "GoodsTab", () => ChooseLoreTab(0), out loreGoodsLabel);
            lorePlacesTab = LorePress(tabs, "PlacesTab", () => ChooseLoreTab(1), out lorePlacesLabel);
            loreMountsTab = LorePress(tabs, "MountsTab", () => ChooseLoreTab(2), out loreMountsLabel);
            loreGoodsLabel.text = "Goods";
            lorePlacesLabel.text = "Places";
            loreMountsLabel.text = "Mounts";
            loreGoodsLabel.alignment = TextAlignmentOptions.Center;
            lorePlacesLabel.alignment = TextAlignmentOptions.Center;
            loreMountsLabel.alignment = TextAlignmentOptions.Center;

            var scrollRt = Child(list, "Scroll");
            scrollRt.anchorMin = Vector2.zero;
            scrollRt.anchorMax = Vector2.one;
            scrollRt.offsetMin = Vector2.zero;
            scrollRt.offsetMax = new Vector2(0f, -LoreTabs);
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
            rows.spacing = LoreRowGap;
            rows.padding = new RectOffset(4, 8, (int)LoreRowPadTop, (int)LoreListTail);
            rows.childControlWidth = true;
            rows.childControlHeight = true;
            rows.childForceExpandWidth = true;
            rows.childForceExpandHeight = false;
            var fitter = loreRows.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            loreScroll.content = loreRows;
            AttachSlimScrollbar(loreScroll);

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
            entry.offsetMax = new Vector2(-(LorePad + BookClose), -(LorePad + BookClose));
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
            plateFit.preferredHeight = 340f;
            plateFit.minHeight = 340f;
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
            var mountIcon = Child(picture, "Mount");
            Stretch(mountIcon);
            loreMountImage = mountIcon.gameObject.AddComponent<Image>();
            loreMountImage.preserveAspect = true;
            loreMountImage.raycastTarget = false;
            loreMountImage.color = Color.white;
            var rider = Child(mountIcon, "Rider");
            Stretch(rider);
            loreMountRider = rider.gameObject.AddComponent<Image>();
            loreMountRider.preserveAspect = true;
            loreMountRider.raycastTarget = false;
            loreMountRider.color = Color.white;
            loreMountImage.gameObject.SetActive(false);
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
            factsColumn.spacing = 4f;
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

            Transform close = loreRoot.Find("Close");
            if (close != null)
                close.SetAsLastSibling();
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
            UiClicks.Hook(button);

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
            bool wasOpen = logbookOpen || loreOpen;
            logbookOpen = false;
            loreOpen = true;
            loreTab = loreNoticePlace ? 1 : 0;
            lorePick = loreNoticeId;
            loreRowsFor = -1;
            loreBodyWidth = -1f;
            HideLoreNotice();
            HoldBookPause();
            if (!wasOpen)
                PlaySfx.PlayBookOpen();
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
                raw.color = LorePage;
            }
            else
                raw.color = LorePage;
            FitLoreFace();
        }

        void FitLoreFace()
        {
            if (loreRoot == null)
                return;
            Transform face = loreRoot.Find("Face");
            if (face == null)
                return;
            RawImage raw = face.GetComponent<RawImage>();
            RectTransform faceRect = face as RectTransform;
            if (raw == null || faceRect == null || raw.texture == null)
                return;
            float faceW = faceRect.rect.width;
            float faceH = faceRect.rect.height;
            if (faceW < 1f || faceH < 1f)
                return;
            Sprite slate = Resources.Load<Sprite>("Ui/Locked/ui_palestone_slate");
            if (slate == null || slate.texture == null)
                return;
            raw.uvRect = CoverPalestone(PalestoneFace(slate), slate.texture, faceW / faceH);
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

        static Rect CoverPalestone(Rect cream, Texture texture, float faceAspect)
        {
            float texW = Mathf.Max(1f, texture.width);
            float texH = Mathf.Max(1f, texture.height);
            float creamW = cream.width * texW;
            float creamH = cream.height * texH;
            float creamAspect = creamW / Mathf.Max(creamH, 1f);
            if (faceAspect > creamAspect)
            {
                float usedH = creamW / Mathf.Max(faceAspect, 0.01f);
                float y = cream.y + (creamH - usedH) * 0.5f / texH;
                return new Rect(cream.x, y, cream.width, usedH / texH);
            }

            float usedW = creamH * faceAspect;
            float x = cream.x + (creamW - usedW) * 0.5f / texW;
            return new Rect(x, cream.y, usedW / texW, cream.height);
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
            fit.preferredHeight = 32f;
            fit.minHeight = 26f;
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
            element.minHeight = 26f;
            TextMeshProUGUI text = Body(host, UiType.Small, TextAlignmentOptions.TopLeft);
            text.font = FrontArt.Regular();
            text.fontStyle = FontStyles.Normal;
            text.color = FrontUi.LogBody;
            Stretch(text.rectTransform);
            return text;
        }

        void ToggleLore()
        {
            if (loreOpen)
            {
                CloseBooks();
                return;
            }

            bool wasOpen = logbookOpen;
            logbookOpen = false;
            loreOpen = true;
            HoldBookPause();
            if (wasOpen)
                PlaySfx.PlayBookClose();
            PlaySfx.PlayBookOpen();
            Redraw();
        }

        void ChooseLoreTab(int tab)
        {
            if (loreTab == tab)
                return;
            loreTab = tab;
            lorePick = 0;
            loreRowsFor = -1;
            loreBodyWidth = -1f;
            Redraw();
        }

        void PickLoreRow(int index)
        {
            lorePick = index;
            loreBodyWidth = -1f;
            PlayLorePick();
            Redraw();
        }

        void PlayLorePick()
        {
            if (session == null)
                return;
            if (loreTab == 2)
            {
                if (session.LoreMountOpen(lorePick))
                    PlaySfx.PlayMount(MountCatalog.Representative(lorePick + 1));
                return;
            }

            if (loreTab != 0)
                return;
            GoodId good = (GoodId)lorePick;
            if (session.LoreGoodOpen(good))
                PlaySfx.PlayGood(good);
        }

        void RebuildLore()
        {
            if (!loreOpen || loreRows == null || session == null)
                return;
            int count = LoreRowCount();
            if (lorePick < 0 || lorePick >= count)
                lorePick = 0;
            int tab = loreTab;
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
            if (!loreOpen || loreTab == 1 || loreBodyFit == null || loreBody == null || loreBodyHost == null)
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

        void FitLoreFacts()
        {
            if (!loreOpen || loreTab != 0 || loreFacts == null || !loreFacts.gameObject.activeInHierarchy)
                return;
            FitFactPair(loreMade, loreNeeded);
            FitFactPair(loreContraband, loreKeeps);
        }

        void FitFactPair(TextMeshProUGUI left, TextMeshProUGUI right)
        {
            float a = FactHeight(left);
            float b = FactHeight(right);
            if (a <= 0f || b <= 0f || left == null)
                return;
            float height = Mathf.Ceil(Mathf.Max(a, b)) + 2f;
            var row = left.transform.parent != null ? left.transform.parent.parent as RectTransform : null;
            if (row == null)
                return;
            LayoutElement fit = row.GetComponent<LayoutElement>();
            if (fit == null || Mathf.Abs(fit.preferredHeight - height) < 0.5f)
                return;
            fit.preferredHeight = height;
            fit.minHeight = height;
        }

        static float FactHeight(TextMeshProUGUI text)
        {
            if (text == null)
                return 0f;
            float width = text.rectTransform.rect.width;
            if (width < 8f && text.transform.parent is RectTransform host)
                width = host.rect.width;
            if (width < 8f)
                return 0f;
            return Mathf.Max(UiType.Small, text.GetPreferredValues(text.text, width, 0f).y);
        }

        void FitLoreList()
        {
            if (!loreOpen || loreScroll == null || loreList == null)
                return;
            float room = loreList.rect.height - LoreTabs;
            float first = LoreRowPadTop + LoreRowHeight;
            if (room < first)
                return;
            float stride = LoreRowHeight + LoreRowGap;
            int extra = Mathf.FloorToInt((room - first) / stride);
            float fitted = first + extra * stride;
            float lift = room - fitted;
            if (lift < LoreListTail && fitted - stride >= first)
            {
                fitted -= stride;
                lift = room - fitted;
            }

            var scrollRt = (RectTransform)loreScroll.transform;
            Vector2 min = scrollRt.offsetMin;
            if (Mathf.Abs(min.y - lift) < 0.5f)
                return;
            scrollRt.offsetMin = new Vector2(min.x, lift);
            RevealLorePick();
        }

        Rect LoreContentUv(GoodId good, Texture2D texture)
        {
            int index = (int)good;
            if (index >= 0 && index < loreContentReady.Length && loreContentReady[index])
                return loreContentUv[index];
            Rect uv = MeasureContentUv(texture);
            if (index >= 0 && index < loreContentUv.Length)
            {
                loreContentUv[index] = uv;
                loreContentReady[index] = true;
            }

            return uv;
        }

        static Rect MeasureContentUv(Texture2D texture)
        {
            var full = new Rect(0f, 0f, 1f, 1f);
            if (texture == null)
                return full;
            int w = texture.width;
            int h = texture.height;
            if (w < 2 || h < 2)
                return full;
            Color32[] pixels = ReadPlatePixels(texture, w, h);
            if (pixels == null || pixels.Length != w * h)
                return full;
            int minX = w;
            int minY = h;
            int maxX = -1;
            int maxY = -1;
            for (int y = 0; y < h; y++)
            {
                int row = y * w;
                for (int x = 0; x < w; x++)
                {
                    if (pixels[row + x].a <= 16)
                        continue;
                    if (x < minX)
                        minX = x;
                    if (y < minY)
                        minY = y;
                    if (x > maxX)
                        maxX = x;
                    if (y > maxY)
                        maxY = y;
                }
            }

            if (maxX < minX || maxY < minY)
                return full;
            minX = Mathf.Max(0, minX - 2);
            minY = Mathf.Max(0, minY - 2);
            maxX = Mathf.Min(w - 1, maxX + 2);
            maxY = Mathf.Min(h - 1, maxY + 2);
            return new Rect(
                minX / (float)w,
                minY / (float)h,
                (maxX - minX + 1) / (float)w,
                (maxY - minY + 1) / (float)h);
        }

        static Color32[] ReadPlatePixels(Texture2D texture, int w, int h)
        {
            if (texture.isReadable)
                return texture.GetPixels32();
            RenderTexture previous = RenderTexture.active;
            RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
            Texture2D copy = null;
            try
            {
                Graphics.Blit(texture, rt);
                RenderTexture.active = rt;
                copy = new Texture2D(w, h, TextureFormat.RGBA32, false);
                copy.ReadPixels(new Rect(0f, 0f, w, h), 0, 0);
                copy.Apply(false, false);
                return copy.GetPixels32();
            }
            catch (UnityException)
            {
                return null;
            }
            finally
            {
                RenderTexture.active = previous;
                if (rt != null)
                    RenderTexture.ReleaseTemporary(rt);
                if (copy != null)
                    UnityEngine.Object.Destroy(copy);
            }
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
            if (loreMountsTab != null)
                loreMountsTab.interactable = live;
            for (int i = 0; i < loreRowButtons.Count; i++)
            {
                if (loreRowButtons[i] != null)
                    loreRowButtons[i].interactable = live;
            }
        }

        void PaintLoreTabs()
        {
            if (loreGoodsLabel != null)
                loreGoodsLabel.color = loreTab == 0 ? FrontUi.LogHeader : FrontUi.LogSecondary;
            if (lorePlacesLabel != null)
                lorePlacesLabel.color = loreTab == 1 ? FrontUi.LogHeader : FrontUi.LogSecondary;
            if (loreMountsLabel != null)
                loreMountsLabel.color = loreTab == 2 ? FrontUi.LogHeader : FrontUi.LogSecondary;
            PaintLoreFace(loreGoodsTab, loreTab == 0 ? LoreTabOn : LoreIdle);
            PaintLoreFace(lorePlacesTab, loreTab == 1 ? LoreTabOn : LoreIdle);
            PaintLoreFace(loreMountsTab, loreTab == 2 ? LoreTabOn : LoreIdle);
        }

        void PaintLoreRow(int index)
        {
            bool selected = index == lorePick;
            TextMeshProUGUI label = loreRowLabels[index];
            label.color = FrontUi.LogBody;
            bool locked = false;
            if (loreTab == 1)
                label.text = PlaceLoreTitle((PlaceId)index);
            else if (loreTab == 2)
            {
                locked = !session.LoreMountOpen(index);
                label.text = locked ? "Not yet owned" : MountLoreTitle(index);
            }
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
            if (loreTab == 1)
            {
                HideLoreGoodsChrome();
                PaintPlaceEntry((PlaceId)lorePick);
                loreBodyFit.flexibleHeight = 1f;
                loreBodyFit.minHeight = 160f;
                loreBodyHost.gameObject.SetActive(true);
                return;
            }

            if (loreTab == 2)
            {
                PaintMountEntry(lorePick);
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

            bool tagged = TryLoreOrigin(good, out PlaceId origin);
            loreOrigin.gameObject.SetActive(tagged);
            if (tagged)
            {
                loreOrigin.text = CaravanSession.PlaceName(origin);
                loreOrigin.color = LoreOriginInk(origin);
            }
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
            if (loreMountImage != null)
                loreMountImage.gameObject.SetActive(false);
            if (lorePlateImage != null)
                lorePlateImage.gameObject.SetActive(true);
            if (loreFacts != null)
                loreFacts.gameObject.SetActive(false);
        }

        void ShowLorePlate(GoodId good)
        {
            Texture2D texture = Resources.Load<Texture2D>("LoreGoods/" + good);
            if (texture == null)
                texture = Resources.Load<Texture2D>("Goods/" + good);
            bool show = texture != null && lorePlate != null;
            lorePlate.gameObject.SetActive(show);
            if (!show)
                return;
            if (loreMountImage != null)
                loreMountImage.gameObject.SetActive(false);
            lorePlateImage.gameObject.SetActive(true);
            lorePlateImage.texture = texture;
            lorePlateImage.color = Color.white;
            Rect uv = LoreContentUv(good, texture);
            lorePlateImage.uvRect = uv;
            float pixelW = uv.width * texture.width;
            float pixelH = uv.height * texture.height;
            lorePlateFit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            lorePlateFit.aspectRatio = pixelW / Mathf.Max(pixelH, 1f);
        }

        void ShowLoreFacts(GoodId good)
        {
            loreFacts.gameObject.SetActive(true);
            loreMade.text = LoreFactLabel("Made at:", LoreFactInk) + " " + LoreMadeAt(good);
            loreNeeded.text = LoreFactLabel("Needed at:", LoreFactInk) + " " + LoreNeededAt(good);
            loreContraband.text = LoreFactLabel("Contraband:", LoreFactInk) + " " + LoreContrabandAt(good);
            loreKeeps.text = LoreFactLabel("Keeps:", LoreFactInk) + " " + LoreKeepsLine(good);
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

        int LoreRowCount()
        {
            if (loreTab == 1)
                return WorldIds.PlaceCount;
            if (loreTab == 2)
                return 3;
            return WorldIds.GoodCount;
        }

        static string MountLoreTitle(int index)
        {
            if (index >= 2)
                return "Pincer beast";
            if (index == 1)
                return "Duzhu";
            return "Thrask";
        }

        void PaintMountEntry(int index)
        {
            HideLoreGoodsChrome();
            bool open = session.LoreMountOpen(index);
            loreTitle.text = open ? MountLoreTitle(index) : "Not yet owned";
            loreTitle.color = open ? FrontUi.LogHeader : FrontUi.LogBody;
            loreTierHost.gameObject.SetActive(false);
            if (!open)
            {
                loreBody.text = "";
                loreBodyHost.gameObject.SetActive(false);
                return;
            }

            string type = GameConfig.MountLoreType(index);
            loreBody.text = GameConfig.MountTypeLore(type);
            loreBodyHost.gameObject.SetActive(loreBody.text.Length > 0);
            loreBodyFit.flexibleHeight = 1f;
            loreBodyFit.minHeight = 48f;
            ShowLoreMountPlate(MountCatalog.Representative(index + 1));
            loreBodyWidth = -1f;
        }

        void ShowLoreMountPlate(string id)
        {
            Sprite sprite = Resources.Load<Sprite>(MapTokens.ResourcePath(MapTokens.BareSpriteName(id)));
            bool show = sprite != null && lorePlate != null && loreMountImage != null;
            lorePlate.gameObject.SetActive(show);
            if (!show)
                return;
            if (lorePlateImage != null)
                lorePlateImage.gameObject.SetActive(false);
            loreMountImage.gameObject.SetActive(true);
            loreMountImage.sprite = sprite;
            loreMountImage.color = Color.white;
            Sprite riderSprite = Resources.Load<Sprite>(MapTokens.ResourcePath(MapTokens.RiderSpriteName(id, "player")));
            if (loreMountRider != null)
            {
                loreMountRider.sprite = riderSprite;
                loreMountRider.enabled = riderSprite != null;
            }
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

        static bool TryLoreOrigin(GoodId good, out PlaceId place)
        {
            place = PlaceId.Kharun;
            if (good == GoodId.Water || good == GoodId.SeaWater || good == GoodId.Rations)
                return false;
            int count = 0;
            for (int i = 0; i < WorldIds.PlaceCount; i++)
            {
                var candidate = (PlaceId)i;
                if (!EconomyCatalog.IsProducer(candidate, good))
                    continue;
                count++;
                place = candidate;
            }

            return count == 1;
        }

        static Color LoreOriginInk(PlaceId place)
        {
            if (!EconomyCatalog.IsCity(place))
                return FrontUi.LogBody;
            switch (EconomyCatalog.CityHouse(place))
            {
                case HouseId.Kharun:
                    return LoreHouseKharun;
                case HouseId.Zamath:
                    return LoreHouseZamath;
                case HouseId.Thalor:
                    return LoreHouseThalor;
                case HouseId.Veythar:
                    return LoreHouseVeythar;
                default:
                    return LoreHouseGhorath;
            }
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
                return "none";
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
                    + ", worked into "
                    + CaravanSession.GoodName(recipe.Output));
            }

            if (parts.Count == 0)
                return "none";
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
                return "none";
            int split = tip.IndexOf('\n');
            if (split < 0 || split >= tip.Length - 1)
                return "none";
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
            UiClicks.Hook(button);
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.92f, 0.92f, 0.92f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(1f, 1f, 1f, 0.45f);
            colors.fadeDuration = 0.05f;
            button.colors = colors;
            var element = go.AddComponent<LayoutElement>();
            element.preferredHeight = LoreRowHeight;
            element.minHeight = LoreRowHeight;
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
    }
}
