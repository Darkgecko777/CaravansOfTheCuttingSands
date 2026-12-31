#if UNITY_EDITOR
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Caravans.FrontDoor
{
    // Capture-only overlay. Normal play never creates this.
    public sealed class TrailerCaption : MonoBehaviour
    {
        const float Fade = 0.25f;
        const float Hold = 2f;
        const float Size = 54f;
        const float Margin = 80f;
        const float Band = 280f;

        static TrailerCaption live;
        static string pendingShot = string.Empty;

        string[] lines = new string[0];
        float startAt;
        CanvasGroup group;
        TextMeshProUGUI label;
        RectTransform band;
        Texture2D gradient;

        public static void Begin(string shotId)
        {
            pendingShot = shotId ?? string.Empty;
            Ensure();
            if (live != null)
                live.Arm(pendingShot);
        }

        public static void Hide()
        {
            pendingShot = string.Empty;
            if (live != null)
                live.Clear();
        }

        static void Ensure()
        {
            if (live != null)
                return;
            var host = new GameObject("TrailerCaption", typeof(RectTransform));
            DontDestroyOnLoad(host);
            live = host.AddComponent<TrailerCaption>();
            live.Build();
        }

        void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 800;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>().enabled = false;

            var root = (RectTransform)transform;
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            band = FrontUi.Box(root, "Band", new Vector2(1920f, Band));

            band.anchorMin = new Vector2(0f, 0f);
            band.anchorMax = new Vector2(1f, 0f);
            band.pivot = new Vector2(0.5f, 0f);
            band.anchoredPosition = new Vector2(0f, 40f);
            band.sizeDelta = new Vector2(0f, Band);
            var image = band.gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            image.sprite = GradientSprite();
            image.type = Image.Type.Simple;
            image.color = Color.white;

            var textHost = FrontUi.Box(band, "Line", new Vector2(1920f - Margin * 2f, 80f));
            textHost.anchorMin = new Vector2(0.5f, 0.5f);
            textHost.anchorMax = new Vector2(0.5f, 0.5f);
            textHost.pivot = new Vector2(0.5f, 0.5f);
            textHost.anchoredPosition = Vector2.zero;
            textHost.sizeDelta = new Vector2(1920f - Margin * 2f, 80f);
            label = textHost.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = FrontArt.Bold();
            label.fontSize = Size;
            label.color = UiType.Cream;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.raycastTarget = false;
            group = band.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;
            band.gameObject.SetActive(false);
        }

        Sprite GradientSprite()
        {
            const int width = 256;
            const int height = 128;
            gradient = new Texture2D(width, height, TextureFormat.RGBA32, false);
            gradient.wrapMode = TextureWrapMode.Clamp;
            gradient.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float v = y / (height - 1f);
                float vertical = Mathf.Sin(v * Mathf.PI);
                vertical *= vertical;
                for (int x = 0; x < width; x++)
                {
                    float u = x / (width - 1f);
                    float horizontal = Mathf.Sin(u * Mathf.PI);
                    horizontal = Mathf.Pow(horizontal, 0.65f);
                    float alpha = vertical * horizontal * 0.78f;
                    pixels[y * width + x] = new Color32(8, 6, 4, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            gradient.SetPixels32(pixels);
            gradient.Apply(false, false);
            return Sprite.Create(gradient, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 100f);
        }

        void Arm(string shotId)
        {
            lines = LinesFor(shotId);
            startAt = shotId == "01_sandstorm_open" ? 0.15f : 1f;
            if (label != null)
                label.text = string.Empty;
            if (group != null)
                group.alpha = 0f;
            if (band != null)
                band.gameObject.SetActive(lines.Length > 0);
        }

        void Clear()
        {
            lines = new string[0];
            if (group != null)
                group.alpha = 0f;
            if (band != null)
                band.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            if (!TrailerClock.Active || lines == null || lines.Length == 0 || label == null || group == null)
                return;
            float now = TrailerClock.Frames / 60f;
            float span = Fade + Hold + Fade;
            float local = now - startAt;
            if (local < 0f)
            {
                group.alpha = 0f;
                return;
            }

            int index = (int)(local / span);
            if (index >= lines.Length)
            {
                group.alpha = 0f;
                return;
            }

            float t = local - index * span;
            float alpha;
            if (t < Fade)
                alpha = t / Fade;
            else if (t < Fade + Hold)
                alpha = 1f;
            else
                alpha = 1f - (t - Fade - Hold) / Fade;
            if (alpha < 0f)
                alpha = 0f;
            if (alpha > 1f)
                alpha = 1f;
            label.text = lines[index];
            FitLine();
            group.alpha = alpha;
        }

        void FitLine()
        {
            if (label == null)
                return;
            label.fontSize = Size;
            float width = 1920f - Margin * 2f;
            float preferred = label.GetPreferredValues(label.text, width, 80f).x;
            if (preferred <= width || preferred < 1f)
                return;
            label.fontSize = Mathf.Max(28f, Size * width / preferred);
        }

        static string[] LinesFor(string shotId)
        {
            switch (shotId)
            {
                case "01_sandstorm_open":
                    return new[] { "Cross the Cutting Sands." };
                case "02_title":
                    return new[] { "Every road has a price." };
                case "03_buy_kharun":
                    return new[] { "Buy where it's cheap." };
                case "04_road_to_draven":
                    return new[] { "Sell where it's scarce." };
                case "05_sell_draven":
                    return new[] { "Prices shift with every crate you move." };
                case "06_heat_water":
                    return new[] { "Heat drains your water." };
                case "07_storm_days":
                    return new[] { "Sandstorms cost you days." };
                case "08_event_choice":
                    return new[] { "Every event is a choice, and every choice costs something." };
                case "09_buy_contraband":
                    return new[] { "Some goods are banned." };
                case "10_tavern_sale":
                    return new[] { "Taverns pay well for them." };
                case "11_gate_inspection":
                    return new[] { "Gate guards check your cargo." };
                case "12_stables_upgrade":
                    return new[] { "Upgrade from thrask to duzhu to pincer." };
                case "13_hire_agent":
                    return new[] { "Hire agents." };
                case "14_map_rivals":
                    return new[] { "Rival caravans chase the same profits." };
                case "15_living_lumber":
                    return new[] { "A world of molt-skin, stone coin and living wood." };
                case "16_lore_book":
                    return new[] { "Every good has a story in the Lore Book." };
                case "18_sarn_tease":
                    return new[] { "Find the Sarn Heirlooms." };
                case "19_end_card":
                    return new[] { "Available now on Steam." };
                default:
                    return new string[0];
            }
        }

        void OnDestroy()
        {
            if (live == this)
                live = null;
            if (gradient != null)
                Destroy(gradient);
        }
    }
}
#endif
