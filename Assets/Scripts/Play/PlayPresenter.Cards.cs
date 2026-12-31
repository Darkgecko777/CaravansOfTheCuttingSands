using Caravans.FrontDoor;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Caravans.Play
{
    public sealed partial class PlayPresenter
    {
        RectTransform introPanel;
        RectTransform tavernEntryScroll;
        ScrollRect tavernEntryScrollRect;
        RectTransform tavernEntryScrollContent;
        LayoutElement tavernEntryScrollFit;
        RectTransform introScroll;
        ScrollRect introScrollRect;
        RectTransform introScrollContent;
        LayoutElement introScrollFit;
        RectTransform hintScroll;
        ScrollRect hintScrollRect;
        RectTransform hintScrollContent;
        LayoutElement hintScrollFit;
        RectTransform inspectionScroll;
        ScrollRect inspectionScrollRect;
        RectTransform inspectionScrollContent;
        LayoutElement inspectionScrollFit;

        float OverlayBandMax()
        {
            return 1080f - TopBarHeight - DockHeight - BarGap * 2f;
        }

        float OverlayBandLift()
        {
            return (DockHeight - TopBarHeight) * 0.5f;
        }

        RectTransform BuildCardScroll(
            RectTransform panel,
            out ScrollRect scroll,
            out RectTransform content,
            out LayoutElement fit)
        {
            var host = Child(panel, "BodyScroll");
            fit = host.gameObject.AddComponent<LayoutElement>();
            fit.preferredWidth = 0f;
            fit.flexibleWidth = 1f;
            fit.preferredHeight = 72f;
            fit.minHeight = 24f;
            scroll = host.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 24f;
            var view = Child(host, "Viewport");
            Stretch(view);
            var viewImage = view.gameObject.AddComponent<Image>();
            viewImage.color = Color.clear;
            viewImage.raycastTarget = true;
            view.gameObject.AddComponent<RectMask2D>();
            content = Child(view, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = new Vector2(0f, 72f);
            content.anchoredPosition = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 16f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            scroll.viewport = view;
            scroll.content = content;
            return host;
        }

        void FitBandCard(
            RectTransform panel,
            float width,
            bool townBodyCard,
            RectTransform scrollHost,
            ScrollRect scroll,
            RectTransform content,
            LayoutElement scrollFit)
        {
            if (panel == null)
                return;

            var fitter = panel.GetComponent<ContentSizeFitter>();
            if (fitter != null)
                fitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

            float maxH = OverlayBandMax();
            if (townBodyCard && townBody != null && townBody.rect.height > 8f)
                maxH = Mathf.Min(maxH, townBody.rect.height);

            float contentH = MeasureScrollContent(content);
            if (scrollFit != null)
            {
                scrollFit.preferredHeight = contentH;
                scrollFit.minHeight = contentH;
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
            float chrome = MeasureCardChrome(panel, scrollHost);
            float need = chrome + contentH;
            bool scrollOn = need > maxH + 0.5f;
            float panelH = scrollOn ? maxH : need;
            if (panelH < UiType.CardMinH)
                panelH = Mathf.Min(UiType.CardMinH, maxH);

            if (scrollOn && scrollFit != null)
            {
                float room = Mathf.Max(24f, maxH - chrome);
                scrollFit.preferredHeight = room;
                scrollFit.minHeight = room;
            }

            panel.sizeDelta = new Vector2(width, panelH);
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.pivot = new Vector2(0.5f, 0.5f);
            panel.anchoredPosition = townBodyCard ? Vector2.zero : new Vector2(0f, OverlayBandLift());
            LayoutRebuilder.ForceRebuildLayoutImmediate(panel);

            if (content != null)
            {
                content.sizeDelta = new Vector2(0f, contentH);
                content.anchoredPosition = Vector2.zero;
            }

            ShowCardScrollBar(scroll, scrollHost, scrollOn);
            if (scroll != null)
            {
                scroll.vertical = scrollOn;
                scroll.verticalNormalizedPosition = 1f;
            }
        }

        float MeasureScrollContent(RectTransform content)
        {
            if (content == null)
                return 0f;
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            float height = LayoutUtility.GetPreferredHeight(content);
            if (height < 8f)
            {
                var layout = content.GetComponent<VerticalLayoutGroup>();
                height = layout != null ? layout.padding.vertical : 0f;
                int shown = 0;
                for (int i = 0; i < content.childCount; i++)
                {
                    var child = content.GetChild(i) as RectTransform;
                    if (child == null || !child.gameObject.activeSelf)
                        continue;
                    var element = child.GetComponent<LayoutElement>();
                    if (element == null || element.ignoreLayout || element.preferredHeight < 0f)
                        continue;
                    height += element.preferredHeight;
                    shown++;
                }

                if (shown > 1 && layout != null)
                    height += layout.spacing * (shown - 1);
            }

            return Mathf.Max(8f, height);
        }

        float MeasureCardChrome(RectTransform panel, RectTransform scrollHost)
        {
            var layout = panel.GetComponent<VerticalLayoutGroup>();
            float height = layout != null ? layout.padding.vertical : 0f;
            int shown = 0;
            for (int i = 0; i < panel.childCount; i++)
            {
                var child = panel.GetChild(i) as RectTransform;
                if (child == null || !child.gameObject.activeSelf)
                    continue;
                shown++;
                if (child == scrollHost)
                    continue;
                var element = child.GetComponent<LayoutElement>();
                if (element != null && !element.ignoreLayout && element.preferredHeight >= 0f)
                    height += element.preferredHeight;
                else
                    height += LayoutUtility.GetPreferredHeight(child);
            }

            if (shown > 1 && layout != null)
                height += layout.spacing * (shown - 1);
            return height;
        }

        void ShowCardScrollBar(ScrollRect scroll, RectTransform host, bool scrollOn)
        {
            if (scroll == null || host == null)
                return;
            if (host.Find("Bar") == null)
                AttachSlimScrollbar(scroll);
            Transform bar = host.Find("Bar");
            if (bar != null)
                bar.gameObject.SetActive(scrollOn);
            if (scroll.viewport != null)
            {
                scroll.viewport.offsetMin = Vector2.zero;
                scroll.viewport.offsetMax = scrollOn
                    ? new Vector2(-(SlimScroll + SlimScrollGap), 0f)
                    : Vector2.zero;
            }

            scroll.verticalScrollbarVisibility = scrollOn
                ? ScrollRect.ScrollbarVisibility.Permanent
                : ScrollRect.ScrollbarVisibility.AutoHide;
        }

        void FitTavernEntry()
        {
            FitBandCard(
                tavernEntryPanel,
                980f,
                true,
                tavernEntryScroll,
                tavernEntryScrollRect,
                tavernEntryScrollContent,
                tavernEntryScrollFit);
        }

        void FitIntroCard()
        {
            FitBandCard(
                introPanel,
                860f,
                false,
                introScroll,
                introScrollRect,
                introScrollContent,
                introScrollFit);
        }

        void FitHintCard()
        {
            FitBandCard(
                hintPanel,
                820f,
                false,
                hintScroll,
                hintScrollRect,
                hintScrollContent,
                hintScrollFit);
        }

        void FitInspectionCard()
        {
            FitBandCard(
                inspectionPanel,
                820f,
                false,
                inspectionScroll,
                inspectionScrollRect,
                inspectionScrollContent,
                inspectionScrollFit);
        }

        float GatesPlateLabelSize()
        {
            if (scoutMarketButton != null)
            {
                TextMeshProUGUI scout = scoutMarketButton.GetComponentInChildren<TextMeshProUGUI>();
                if (scout != null && scout.fontSize > 1f)
                    return scout.fontSize;
            }

            return UiType.Body;
        }

        void PinGatesRoadLabel(Button button)
        {
            if (button == null)
                return;
            TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>();
            if (label == null)
                return;
            float size = GatesPlateLabelSize();
            label.enableAutoSizing = false;
            label.fontSize = size;
            label.fontSizeMin = size;
            label.fontSizeMax = size;
            label.overflowMode = TextOverflowModes.Overflow;
            float width = label.rectTransform.rect.width;
            if (width < 8f)
            {
                RectTransform plate = button.transform as RectTransform;
                width = plate != null ? Mathf.Max(8f, plate.rect.width - 20f) : 8f;
            }

            float need = label.GetPreferredValues(label.text ?? string.Empty).x;
            label.textWrappingMode = need > width + 0.5f
                ? TextWrappingModes.Normal
                : TextWrappingModes.NoWrap;
        }

        void PinGatesRoadLabels()
        {
            for (int i = 0; i < neighborRoads.Count; i++)
                PinGatesRoadLabel(neighborRoads[i]);
            PinGatesRoadLabel(sarnRoadButton);
        }

        void FitGatesColumn()
        {
            if (gatesColumn == null)
                return;
            var layout = gatesColumn.GetComponent<VerticalLayoutGroup>();
            if (layout == null)
                return;
            layout.spacing = 1f;
            layout.padding = new RectOffset(8, 8, 2, 2);
            LayoutRebuilder.ForceRebuildLayoutImmediate(gatesColumn);
            float have = gatesColumn.rect.height;
            if (have < 8f)
                return;
            float need = LayoutUtility.GetPreferredHeight(gatesColumn);
            if (need <= have + 0.5f)
                return;
            layout.spacing = 0f;
            LayoutRebuilder.ForceRebuildLayoutImmediate(gatesColumn);
            need = LayoutUtility.GetPreferredHeight(gatesColumn);
            if (need <= have + 0.5f)
                return;
            layout.padding = new RectOffset(8, 8, 0, 0);
            LayoutRebuilder.ForceRebuildLayoutImmediate(gatesColumn);
        }
    }
}
