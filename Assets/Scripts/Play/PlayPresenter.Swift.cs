using Caravans.FrontDoor;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Caravans.Play
{
    public sealed partial class PlayPresenter
    {
        const int SwiftBackdropSort = 64;
        const int SwiftPanelSort = 66;
        const float SwiftLineWidth = 716f;

        bool swiftOpen;
        bool swiftClosedThisFrame;
        RectTransform swiftRoot;
        RectTransform swiftPanel;
        TextMeshProUGUI swiftHeaderLabel;
        TextMeshProUGUI swiftAllLabel;
        TextMeshProUGUI swiftDemandLabel;
        TextMeshProUGUI swiftSupplyLabel;

        void BuildSwift(RectTransform root)
        {
            swiftRoot = Child(root, "SandSwift");
            Stretch(swiftRoot);

            var backdrop = Child(swiftRoot, "Backdrop");
            Stretch(backdrop);
            RaiseCanvas(backdrop.gameObject, SwiftBackdropSort);
            ImageOn(backdrop, UiType.Backdrop, true);

            var sheetHost = Child(swiftRoot, "Sheet");
            Stretch(sheetHost);
            RaiseCanvas(sheetHost.gameObject, SwiftPanelSort);

            swiftPanel = Child(sheetHost, "Panel");
            swiftPanel.anchorMin = swiftPanel.anchorMax = new Vector2(0.5f, 0.5f);
            swiftPanel.pivot = new Vector2(0.5f, 0.5f);
            swiftPanel.anchoredPosition = new Vector2(0f, 160f);
            swiftPanel.sizeDelta = new Vector2(820f, 360f);
            FrameSheet(swiftPanel, true);
            var layout = swiftPanel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(48, 48, 36, 36);
            layout.spacing = 16f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            swiftHeaderLabel = IntroLine(swiftPanel, "Sand swift", UiType.Header, FrontArt.Display(), FontStyles.Normal, SwiftLineWidth);
            swiftAllLabel = IntroLine(swiftPanel, "All prices", UiType.Body, FrontArt.Regular(), FontStyles.Normal, SwiftLineWidth);
            swiftDemandLabel = IntroLine(swiftPanel, "Best sale", UiType.Body, FrontArt.Regular(), FontStyles.Normal, SwiftLineWidth);
            swiftSupplyLabel = IntroLine(swiftPanel, "Cheapest buy", UiType.Body, FrontArt.Regular(), FontStyles.Normal, SwiftLineWidth);
            IntroLine(swiftPanel, "Written in your logbook.", UiType.Body, FrontArt.Regular(), FontStyles.Normal, SwiftLineWidth);
            FrontUi.MenuItem(swiftPanel, "Close", true, CloseSwift, SwiftLineWidth, 52f);
            FitSwiftPanel();
            swiftRoot.gameObject.SetActive(false);
        }

        void ReadSwiftKeys()
        {
            if (!swiftOpen || introOpen)
                return;
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
                return;
            bool dismiss = keyboard.enterKey.wasPressedThisFrame
                || keyboard.numpadEnterKey.wasPressedThisFrame
                || keyboard.escapeKey.wasPressedThisFrame;
            if (dismiss)
                CloseSwift();
        }

        void OpenSwift()
        {
            if (session == null || swiftHeaderLabel == null)
                return;
            SetSwiftLine(swiftHeaderLabel, session.SwiftHeader);
            SetSwiftLine(swiftAllLabel, session.SwiftAllPrices);
            SetSwiftLine(swiftDemandLabel, session.SwiftBestSale);
            SetSwiftLine(swiftSupplyLabel, session.SwiftCheapestBuy);
            FitSwiftPanel();
            swiftOpen = true;
            Redraw();
        }

        void CloseSwift()
        {
            if (!swiftOpen && (swiftRoot == null || !swiftRoot.gameObject.activeSelf))
                return;
            swiftOpen = false;
            swiftClosedThisFrame = true;
            if (swiftRoot != null)
                swiftRoot.gameObject.SetActive(false);
            Redraw();
        }

        void DismissSwiftForShot()
        {
            swiftOpen = false;
            swiftClosedThisFrame = false;
            if (swiftRoot != null)
                swiftRoot.gameObject.SetActive(false);
        }

        static void SetSwiftLine(TextMeshProUGUI label, string copy)
        {
            if (label == null)
                return;
            var host = label.transform.parent as RectTransform;
            if (host == null)
                return;
            bool show = !string.IsNullOrEmpty(copy);
            host.gameObject.SetActive(show);
            if (!show)
                return;
            TextMeshProUGUI[] texts = host.GetComponentsInChildren<TextMeshProUGUI>(true);
            for (int i = 0; i < texts.Length; i++)
                texts[i].text = copy;
            float height = label.GetPreferredValues(copy, SwiftLineWidth, 0f).y;
            float line = UiType.Body * 1.35f;
            if (label.fontSize > UiType.Body)
                line = label.fontSize * 1.2f;
            if (height < line)
                height = line;
            var element = host.GetComponent<LayoutElement>();
            if (element != null)
            {
                element.preferredHeight = height + 4f;
                element.minHeight = element.preferredHeight;
            }
        }

        void FitSwiftPanel()
        {
            if (swiftPanel == null)
                return;
            float height = 72f;
            int shown = 0;
            for (int i = 0; i < swiftPanel.childCount; i++)
            {
                var child = swiftPanel.GetChild(i) as RectTransform;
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
            swiftPanel.sizeDelta = new Vector2(820f, height);
        }

        void ApplySwiftChrome()
        {
            if (swiftRoot == null)
                return;
            bool show = swiftOpen && !introOpen;
            swiftRoot.gameObject.SetActive(show);
            if (show)
                swiftRoot.SetAsLastSibling();
        }
    }
}
