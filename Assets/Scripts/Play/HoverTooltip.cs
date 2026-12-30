using Caravans.FrontDoor;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Caravans.Play
{
    // Hover copy sits below the pointer. A pinned tip stays on the item. A mask on the item does not clip it.
    public sealed class HoverTooltip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        const float Width = 280f;
        const float PointerGap = 24f;
        const float PanelMargin = 12f;
        const float HoverWait = 1f;

        // Screenshot capture leaves the pinned line up and ignores the pointer.
        public static bool SuppressPointer;

        // Enter Play Mode keeps statics when domain reload is off. Capture must not leave this set.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetPointerSuppression()
        {
            SuppressPointer = false;
        }

        string body = "";
        bool pinned;
        bool over;
        bool waiting;
        float hoverAt;
#if UNITY_EDITOR
        // Trailer remake, editor-only. Capture hides pointer tips. This one stays under the row.
        bool forceUnder;
#endif
        RectTransform tip;
        TextMeshProUGUI label;
        RectTransform beside;

        public void SetText(string value)
        {
            body = value ?? "";
            if (label != null)
                label.text = body;
        }

        public void SetBeside(RectTransform panel)
        {
            beside = panel;
        }

        public void ShowPinned(bool on)
        {
            pinned = on;
            Apply();
        }

#if UNITY_EDITOR
        // Trailer remake, editor-only. Shows this row's tip under the row while pointer tips stay hidden.
        public void ShowUnderHost()
        {
            forceUnder = true;
            Apply();
        }
#endif

        public void OnPointerEnter(PointerEventData eventData)
        {
            over = true;
            waiting = true;
            hoverAt = Time.unscaledTime;
            Apply();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            over = false;
            waiting = false;
            Apply();
        }

        void OnDisable()
        {
            over = false;
            waiting = false;
#if UNITY_EDITOR
            forceUnder = false;
#endif
            if (tip != null)
                tip.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if (tip != null)
                Destroy(tip.gameObject);
        }

        void Update()
        {
            if (!waiting || !over)
                return;
            if (Time.unscaledTime - hoverAt < HoverWait)
                return;
            waiting = false;
            Apply();
        }

        void LateUpdate()
        {
            if (tip == null || !tip.gameObject.activeSelf)
                return;
            bool held = pinned;
#if UNITY_EDITOR
            held = held || forceUnder;
#endif
            if (SuppressPointer && !held)
            {
                tip.gameObject.SetActive(false);
                return;
            }

            Place();
        }

        void Apply()
        {
            bool held = pinned;
#if UNITY_EDITOR
            held = held || forceUnder;
#endif
            bool ready = held || (over && !waiting && !SuppressPointer);
            bool show = isActiveAndEnabled && ready && !string.IsNullOrEmpty(body);
            if (!show)
            {
                if (tip != null)
                    tip.gameObject.SetActive(false);
                return;
            }

            Ensure();
            label.text = body;
            tip.gameObject.SetActive(true);
            Place();
        }

        void Ensure()
        {
            if (tip != null)
                return;

            Canvas hostCanvas = GetComponentInParent<Canvas>();
            Transform parent = hostCanvas != null ? hostCanvas.rootCanvas.transform : transform;
            var go = new GameObject("HoverTip", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            tip = go.GetComponent<RectTransform>();
            tip.anchorMin = new Vector2(0.5f, 0.5f);
            tip.anchorMax = new Vector2(0.5f, 0.5f);
            tip.pivot = new Vector2(0.5f, 0f);
            tip.sizeDelta = new Vector2(Width, 72f);
            var ignore = go.AddComponent<UnityEngine.UI.LayoutElement>();
            ignore.ignoreLayout = true;
            UnityEngine.UI.Image sheet = FrontUi.FrameSheet(tip);
            sheet.raycastTarget = false;

            var canvas = go.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 80;

            var textGo = new GameObject("Line", typeof(RectTransform));
            textGo.transform.SetParent(tip, false);
            var textRt = textGo.GetComponent<RectTransform>();
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = new Vector2(12f, 8f);
            textRt.offsetMax = new Vector2(-12f, -8f);
            label = textGo.AddComponent<TextMeshProUGUI>();
            label.font = FrontArt.Regular();
            label.fontSize = UiType.Small;
            label.color = UiType.Cream;
            label.richText = true;
            label.alignment = TextAlignmentOptions.TopLeft;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.overflowMode = TextOverflowModes.Overflow;
            label.raycastTarget = false;
            label.text = body;
            go.SetActive(false);
        }

        void Place()
        {
            if (tip == null || label == null)
                return;
            float height = label.GetPreferredValues(body, Width - 24f, 0f).y + 20f;
            if (height < 48f)
                height = 48f;
            tip.sizeDelta = new Vector2(Width, height);

            Canvas root = tip.GetComponentInParent<Canvas>();
            if (root != null)
                root = root.rootCanvas;
            var panel = root != null ? (RectTransform)root.transform : tip.parent as RectTransform;
            if (beside != null)
                PlaceBeside(panel, root, height);
            else if (pinned)
                PlaceOnItem(panel, root, height);
#if UNITY_EDITOR
            else if (forceUnder)
                PlaceUnderScreen(panel, root, height, HostCenterScreen(root));
#endif
            else
                PlaceUnderPointer(panel, root, height);
            tip.SetAsLastSibling();
        }

        void PlaceOnItem(RectTransform panel, Canvas root, float height)
        {
            var host = (RectTransform)transform;
            Vector3 top = host.TransformPoint(new Vector3(host.rect.center.x, host.rect.yMax, 0f));
            Camera camera = EventCamera(root);
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(camera, top);
            Vector2 local;
            if (panel != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(panel, screen, camera, out local))
            {
                local.y += 8f;
                if (local.y + height > panel.rect.yMax - 12f)
                {
                    Vector3 bottom = host.TransformPoint(new Vector3(host.rect.center.x, host.rect.yMin, 0f));
                    Vector2 belowScreen = RectTransformUtility.WorldToScreenPoint(camera, bottom);
                    Vector2 below;
                    if (RectTransformUtility.ScreenPointToLocalPointInRectangle(panel, belowScreen, camera, out below))
                        local.y = below.y - 8f - height;
                }

                float half = tip.sizeDelta.x * 0.5f;
                float min = panel.rect.xMin + half + 12f;
                float max = panel.rect.xMax - half - 12f;
                if (local.x < min)
                    local.x = min;
                if (local.x > max)
                    local.x = max;
                float floor = panel.rect.yMin + 12f;
                if (local.y < floor)
                    local.y = floor;
                tip.anchoredPosition = local;
            }
        }

        void PlaceBeside(RectTransform panel, Canvas root, float height)
        {
            if (panel == null || beside == null)
                return;
            Camera camera = EventCamera(root);
            Vector3[] corners = new Vector3[4];
            beside.GetWorldCorners(corners);
            Vector2 right = RectTransformUtility.WorldToScreenPoint(camera, (corners[2] + corners[3]) * 0.5f);
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(panel, right, camera, out local))
                return;

            var host = (RectTransform)transform;
            Vector3 hostMid = host.TransformPoint(new Vector3(host.rect.center.x, host.rect.center.y, 0f));
            Vector2 hostScreen = RectTransformUtility.WorldToScreenPoint(camera, hostMid);
            Vector2 hostLocal;
            float y = local.y;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(panel, hostScreen, camera, out hostLocal))
                y = hostLocal.y - height * 0.5f;

            float half = tip.sizeDelta.x * 0.5f;
            float x = local.x + 12f + half;
            float min = panel.rect.xMin + half + PanelMargin;
            float max = panel.rect.xMax - half - PanelMargin;
            if (x < min)
                x = min;
            if (x > max)
                x = max;
            float floor = panel.rect.yMin + PanelMargin;
            float ceil = panel.rect.yMax - PanelMargin - height;
            if (y < floor)
                y = floor;
            if (y > ceil)
                y = ceil;
            tip.pivot = new Vector2(0.5f, 0f);
            tip.anchoredPosition = new Vector2(x, y);
        }

        void PlaceUnderPointer(RectTransform panel, Canvas root, float height)
        {
            PlaceUnderScreen(panel, root, height, PointerScreen());
        }

        void PlaceUnderScreen(RectTransform panel, Canvas root, float height, Vector2 screen)
        {
            if (panel == null)
                return;
            Camera camera = EventCamera(root);
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(panel, screen, camera, out local))
                return;

            float bottom = local.y - PointerGap - height;
            float floor = panel.rect.yMin + PanelMargin;
            if (bottom < floor)
                bottom = local.y + PointerGap;
            float ceil = panel.rect.yMax - PanelMargin - height;
            if (bottom > ceil)
                bottom = ceil;
            if (bottom < floor)
                bottom = floor;

            float half = tip.sizeDelta.x * 0.5f;
            float min = panel.rect.xMin + half + PanelMargin;
            float max = panel.rect.xMax - half - PanelMargin;
            float x = local.x;
            if (x < min)
                x = min;
            if (x > max)
                x = max;
            tip.anchoredPosition = new Vector2(x, bottom);
        }

#if UNITY_EDITOR
        Vector2 HostCenterScreen(Canvas root)
        {
            var host = (RectTransform)transform;
            Vector3 world = host.TransformPoint(new Vector3(host.rect.center.x, host.rect.center.y, 0f));
            return RectTransformUtility.WorldToScreenPoint(EventCamera(root), world);
        }
#endif

        static Vector2 PointerScreen()
        {
            if (Mouse.current != null)
                return Mouse.current.position.ReadValue();
            return Input.mousePosition;
        }

        static Camera EventCamera(Canvas canvas)
        {
            if (canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                return null;
            return canvas.worldCamera;
        }
    }
}
