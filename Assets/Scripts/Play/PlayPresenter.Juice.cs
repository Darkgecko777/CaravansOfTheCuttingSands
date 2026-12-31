using System.Collections.Generic;
using Caravans.FrontDoor;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Caravans.Play
{
    public sealed partial class PlayPresenter
    {
        const float JuiceLife = 0.9f;
        const float JuiceRise = 16f;
        const float QuietJuiceRise = 8f;
        const float JuiceGap = 8f;
        const float JuiceBackHigh = 34f;
        const float JuiceBandNeed = 56f;
        const int JuiceCap = 3;
        const float ProfitLife = 1.4f;
        const float ProfitHigh = 52f;
        const float SaleJuiceDrop = 150f;
        const int SaleJuiceSort = 30;
        static readonly Color JuiceBuy = new Color32(0xCC, 0x6B, 0x5C, 0xFF);
        static readonly Color JuiceBack = new Color(0.08f, 0.06f, 0.04f, 0.88f);

        sealed class JuicePop
        {
            public RectTransform Rect;
            public Image Back;
            public TextMeshProUGUI Text;
            public int Stack;
            public float Width;
            public float Age;
            public bool Quiet;
            public GoodId QuietGood;
            public bool Sale;
        }

        readonly List<JuicePop> juicePops = new List<JuicePop>();
        RectTransform playRoot;
        RectTransform saleLayer;
        RectTransform profitRoot;
        Image profitBack;
        TextMeshProUGUI profitText;
        float profitAge;
        bool profitLive;
        bool profitQuiet;
        GoodId profitQuietGood;
        Page juicePage = Page.None;
        PlazaSpot juiceSpot = PlazaSpot.Gates;
        bool juiceTraveling;
        Vector2 quietJuiceAnchor;
        Vector2 quietProfitAnchor;
        float quietJuiceRiseHeld;
        bool quietJuiceAnchorLive;
        GoodId quietJuiceAnchorGood;
#if UNITY_EDITOR
        float juiceHold = -1f;
#endif

        void TickJuice()
        {
            bool traveling = session != null && session.Traveling;
            if (page != juicePage || plazaSpot != juiceSpot || traveling != juiceTraveling)
            {
                ClearJuice();
                juicePage = page;
                juiceSpot = plazaSpot;
                juiceTraveling = traveling;
            }

            float step = Time.unscaledDeltaTime;
#if UNITY_EDITOR
            step = TrailerClock.Delta(step);
            if (juiceHold >= 0f)
                step = 0f;
#endif
            for (int i = juicePops.Count - 1; i >= 0; i--)
            {
                JuicePop pop = juicePops[i];
                if (pop.Rect == null)
                {
                    juicePops.RemoveAt(i);
                    continue;
                }

#if UNITY_EDITOR
                if (juiceHold >= 0f)
                    pop.Age = juiceHold;
                else
#endif
                    pop.Age += step;
                if (pop.Age >= JuiceLife)
                {
                    Destroy(pop.Rect.gameObject);
                    juicePops.RemoveAt(i);
                    continue;
                }

                PaintJuicePop(pop);
            }

            if (!profitLive || profitRoot == null)
                return;
#if UNITY_EDITOR
            if (juiceHold >= 0f)
                profitAge = juiceHold;
            else
#endif
                profitAge += step;
            if (profitAge >= ProfitLife)
            {
                profitRoot.gameObject.SetActive(false);
                profitLive = false;
                return;
            }

            PaintProfit();
        }

        void ClearJuice()
        {
            for (int i = 0; i < juicePops.Count; i++)
            {
                if (juicePops[i].Rect != null)
                    Destroy(juicePops[i].Rect.gameObject);
            }

            juicePops.Clear();
            profitLive = false;
            quietJuiceAnchorLive = false;
            if (profitRoot != null)
                profitRoot.gameObject.SetActive(false);
#if UNITY_EDITOR
            juiceHold = -1f;
#endif
        }

        void ShowBuyJuice(int coin)
        {
            ShowBuyJuice(coin, false, default);
        }

        void ShowBuyJuice(int coin, GoodId quietGood)
        {
            ShowBuyJuice(coin, true, quietGood);
        }

        void ShowBuyJuice(int coin, bool quiet, GoodId quietGood)
        {
            if (coin <= 0)
                return;
            SpawnJuice("\u2212" + coin, JuiceBuy, quiet, quietGood, false);
        }

        void ShowSaleJuice(int coin)
        {
            ShowSaleJuice(coin, false, default);
        }

        void ShowSaleJuice(int coin, GoodId quietGood)
        {
            ShowSaleJuice(coin, true, quietGood);
        }

        void ShowSaleJuice(int coin, bool quiet, GoodId quietGood)
        {
            if (coin <= 0)
                return;
            SpawnJuice("+" + coin, FrontUi.GoldBright, quiet, quietGood, true);
        }

        void ShowProfitLine(int profit)
        {
            ShowProfitLine(profit, false, default);
        }

        void ShowProfitLine(int profit, GoodId quietGood)
        {
            ShowProfitLine(profit, true, quietGood);
        }

        void ShowProfitLine(int profit, bool quiet, GoodId quietGood)
        {
            EnsureProfit();
            if (profitRoot == null)
                return;
            string line;
            Color color;
            if (profit > 0)
            {
                line = "+" + profit + " profit";
                color = FrontUi.GoldBright;
            }
            else if (profit < 0)
            {
                line = "\u2212" + (-profit) + " loss";
                color = JuiceBuy;
            }
            else
            {
                line = "Broke even";
                color = Ink;
            }

            profitText.text = line;
            profitText.color = color;
            FitProfitPlate();
            profitAge = 0f;
            profitLive = true;
            profitQuiet = quiet;
            profitQuietGood = quietGood;
            juicePage = page;
            juiceSpot = plazaSpot;
            juiceTraveling = session != null && session.Traveling;
            profitRoot.gameObject.SetActive(true);
            profitRoot.SetAsLastSibling();
            PaintProfit();
        }

        RectTransform JuiceHost()
        {
            if (playRoot == null)
                return null;
            var safe = playRoot.Find("SafeArea") as RectTransform;
            return safe != null ? safe : playRoot;
        }

        RectTransform SaleJuiceHost()
        {
            EnsureSaleLayer();
            return saleLayer;
        }

        void EnsureSaleLayer()
        {
            if (saleLayer != null || playRoot == null)
                return;
            saleLayer = Child(playRoot, "SaleJuice");
            Stretch(saleLayer);
            var canvas = saleLayer.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = SaleJuiceSort;
            canvas.additionalShaderChannels = ExtraChannels();
            var group = saleLayer.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
        }

        bool CoinJuiceOrigin(out Vector2 origin)
        {
            origin = Vector2.zero;
            RectTransform host = SaleJuiceHost();
            if (host == null || coinIcon == null || coinText == null)
                return false;
            Vector2 iconCorner;
            Vector2 textCorner;
            if (!HostCornerOn(host, coinIcon, 0, out iconCorner))
                return false;
            if (!HostCornerOn(host, coinText.rectTransform, 0, out textCorner))
                return false;
            float y = iconCorner.y < textCorner.y ? iconCorner.y : textCorner.y;
            origin = new Vector2(iconCorner.x, y);
            return true;
        }

        void KeepSaleOnScreen(RectTransform rect, ref float x, float width)
        {
            RectTransform host = SaleJuiceHost();
            if (host == null || rect == null)
                return;
            float half = host.rect.width * 0.5f;
            float margin = 8f;
            float minX = -half + margin;
            float maxX = half - margin - width;
            if (maxX < minX)
                maxX = minX;
            if (x < minX)
                x = minX;
            if (x > maxX)
                x = maxX;
        }

        void SpawnJuice(string label, Color color, bool quiet, GoodId quietGood, bool sale)
        {
            RectTransform host = sale ? SaleJuiceHost() : JuiceHost();
            if (host == null)
                return;
            int live = 0;
            for (int i = 0; i < juicePops.Count; i++)
            {
                if (SameJuiceLane(juicePops[i], quiet, quietGood, sale))
                    live++;
            }

            if (live >= JuiceCap)
            {
                int oldest = -1;
                for (int i = 0; i < juicePops.Count; i++)
                {
                    if (!SameJuiceLane(juicePops[i], quiet, quietGood, sale))
                        continue;
                    oldest = i;
                    break;
                }

                if (oldest >= 0)
                {
                    if (juicePops[oldest].Rect != null)
                        Destroy(juicePops[oldest].Rect.gameObject);
                    juicePops.RemoveAt(oldest);
                }
            }

            for (int i = 0; i < juicePops.Count; i++)
            {
                if (SameJuiceLane(juicePops[i], quiet, quietGood, sale))
                    juicePops[i].Stack++;
            }

            var root = Child(host, "JuicePop");
            root.anchorMin = new Vector2(0.5f, 0.5f);
            root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0f, 0f);
            var backRect = Child(root, "Back");
            Image back = ImageOn(backRect, JuiceBack, false);
            Stretch(backRect);
            TextMeshProUGUI text = Body(root, UiType.Header, TextAlignmentOptions.Center);
            text.font = FrontArt.Bold();
            text.fontSize = UiType.Header - 8f;
            text.color = color;
            text.text = label;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(8f, 0f);
            text.rectTransform.offsetMax = new Vector2(-8f, 0f);
            float width = text.GetPreferredValues(label, 240f, 0f).x + 16f;
            if (width < 48f)
                width = 48f;
            root.sizeDelta = new Vector2(width, JuiceBackHigh);
            root.SetAsLastSibling();
            var pop = new JuicePop
            {
                Rect = root,
                Back = back,
                Text = text,
                Stack = 0,
                Width = width,
                Age = 0f,
                Quiet = quiet,
                QuietGood = quietGood,
                Sale = sale
            };
            juicePops.Add(pop);
            juicePage = page;
            juiceSpot = plazaSpot;
            juiceTraveling = session != null && session.Traveling;
            PaintJuicePop(pop);
        }

        static bool SameJuiceLane(JuicePop pop, bool quiet, GoodId quietGood, bool sale)
        {
            if (pop.Sale != sale || pop.Quiet != quiet)
                return false;
            return !quiet || pop.QuietGood == quietGood;
        }

        void PaintJuicePop(JuicePop pop)
        {
            float t = Mathf.Clamp01(pop.Age / JuiceLife);
            float ease = 1f - (1f - t) * (1f - t);
            Vector2 origin;
            float rise;
            float x;
            float y;
            if (pop.Sale)
            {
                if (!CoinJuiceOrigin(out origin))
                    origin = Vector2.zero;
                x = origin.x + JuiceShift(pop);
                y = origin.y - JuiceBackHigh - ease * SaleJuiceDrop;
                KeepSaleOnScreen(pop.Rect, ref x, pop.Width);
            }
            else
            {
                bool placed = JuiceOrigin(pop.Quiet, pop.QuietGood, out origin, out rise);
                if (!placed)
                    origin = Vector2.zero;
                x = origin.x + JuiceShift(pop);
                y = origin.y + ease * rise;
            }

            pop.Rect.anchoredPosition = new Vector2(x, y);
            if (!pop.Sale)
                KeepBelowTopBar(pop.Rect);
            float fadeStart = JuiceLife * 0.6f;
            float alpha = 1f;
            if (pop.Age > fadeStart)
                alpha = 1f - Mathf.Clamp01((pop.Age - fadeStart) / (JuiceLife - fadeStart));
            Color color = pop.Text.color;
            color.a = alpha;
            pop.Text.color = color;
            if (pop.Back != null)
            {
                Color back = JuiceBack;
                back.a = JuiceBack.a * alpha;
                pop.Back.color = back;
            }

            pop.Rect.SetAsLastSibling();
        }

        float JuiceShift(JuicePop pop)
        {
            float shift = 0f;
            for (int i = 0; i < juicePops.Count; i++)
            {
                JuicePop other = juicePops[i];
                if (other == pop || !SameJuiceLane(other, pop.Quiet, pop.QuietGood, pop.Sale))
                    continue;
                if (other.Stack < pop.Stack)
                    shift += other.Width + JuiceGap;
            }

            return shift;
        }

        void EnsureProfit()
        {
            RectTransform host = SaleJuiceHost();
            if (profitRoot != null || host == null)
                return;
            profitRoot = Child(host, "ProfitReadout");
            profitRoot.anchorMin = new Vector2(0.5f, 0.5f);
            profitRoot.anchorMax = new Vector2(0.5f, 0.5f);
            profitRoot.pivot = new Vector2(0f, 0f);
            profitRoot.sizeDelta = new Vector2(360f, ProfitHigh);
            var back = Child(profitRoot, "Back");
            profitBack = ImageOn(back, JuiceBack, false);
            Stretch(back);
            profitText = Body(profitRoot, UiType.Header + 8f, TextAlignmentOptions.Center);
            Stretch(profitText.rectTransform);
            profitText.raycastTarget = false;
            profitText.textWrappingMode = TextWrappingModes.NoWrap;
            profitRoot.gameObject.SetActive(false);
        }

        void FitProfitPlate()
        {
            if (profitRoot == null || profitText == null)
                return;
            float width = profitText.GetPreferredValues(profitText.text, 480f, 0f).x + 24f;
            if (width < 120f)
                width = 120f;
            profitRoot.sizeDelta = new Vector2(width, ProfitHigh);
        }

        void PaintProfit()
        {
            if (profitRoot == null)
                return;
            float scale = 1f;
            if (profitAge < 0.18f)
            {
                float u = profitAge / 0.18f;
                scale = Mathf.Lerp(1.1f, 1f, u);
            }

            Vector2 origin;
            if (CoinJuiceOrigin(out origin))
            {
                float t = Mathf.Clamp01(profitAge / ProfitLife);
                float ease = 1f - (1f - t) * (1f - t);
                float left = origin.x;
                for (int i = 0; i < juicePops.Count; i++)
                {
                    if (juicePops[i].Sale)
                        left += juicePops[i].Width + JuiceGap;
                }

                float y = origin.y - ProfitHigh - ease * SaleJuiceDrop;
                KeepSaleOnScreen(profitRoot, ref left, profitRoot.sizeDelta.x);
                profitRoot.pivot = new Vector2(0f, 0f);
                profitRoot.anchoredPosition = new Vector2(left, y);
            }

            profitRoot.localScale = new Vector3(scale, scale, 1f);
            float fadeStart = ProfitLife * 0.7f;
            float alpha = 1f;
            if (profitAge > fadeStart)
                alpha = 1f - Mathf.Clamp01((profitAge - fadeStart) / (ProfitLife - fadeStart));
            Color text = profitText.color;
            text.a = alpha;
            profitText.color = text;
            Color back = profitBack.color;
            back.a = 0.88f * alpha;
            profitBack.color = back;
            profitRoot.SetAsLastSibling();
        }

        bool JuiceOrigin(bool quiet, GoodId quietGood, out Vector2 origin, out float rise)
        {
            origin = Vector2.zero;
            rise = 0f;
            if (quiet)
            {
                RectTransform row = QuietJuiceRow(quietGood);
                if (row != null)
                {
                    if (quietRows != null)
                        LayoutRebuilder.ForceRebuildLayoutImmediate(quietRows);
                    Vector2 left;
                    if (HostCorner(row, 0, out left))
                    {
                        origin = left;
                        rise = QuietJuiceRise;
                        quietJuiceAnchor = left;
                        quietJuiceRiseHeld = rise;
                        quietJuiceAnchorLive = true;
                        quietJuiceAnchorGood = quietGood;
                        Vector2 right;
                        if (HostCorner(row, 3, out right))
                            quietProfitAnchor = right;
                        return true;
                    }
                }

                // The sale redraw replaces the deal row, including the empty-sheet line.
                // Keep the last band so the coin still rises from where the sale was.
                if (quietJuiceAnchorLive && quietJuiceAnchorGood == quietGood)
                {
                    origin = quietJuiceAnchor;
                    rise = quietJuiceRiseHeld;
                    return true;
                }

                return false;
            }

            if (page != Page.Market || wagonColumn == null || tradeStripFit == null)
                return false;
            LayoutRebuilder.ForceRebuildLayoutImmediate(wagonColumn);
            var strip = tradeStripFit.GetComponent<RectTransform>();
            if (MarketJuiceTight())
            {
                Vector2 titleLeft;
                if (wagonTitle != null && HostCorner(wagonTitle.rectTransform, 1, out titleLeft))
                {
                    origin = titleLeft;
                    rise = 0f;
                    return true;
                }

                Vector2 columnLeft;
                if (!HostCorner(wagonColumn, 1, out columnLeft))
                    return false;
                origin = columnLeft;
                rise = 0f;
                return true;
            }

            Vector2 stripLeft;
            if (!HostCorner(strip, 0, out stripLeft))
                return false;
            origin = new Vector2(stripLeft.x, stripLeft.y - JuiceBackHigh - JuiceRise);
            rise = JuiceRise;
            return true;
        }

        bool MarketJuiceTight()
        {
            if (wagonColumn == null || tradeStripFit == null)
                return false;
            var strip = tradeStripFit.GetComponent<RectTransform>();
            Vector2 stripBottom;
            Vector2 wagonBottom;
            if (!HostCorner(strip, 0, out stripBottom) || !HostCorner(wagonColumn, 0, out wagonBottom))
                return false;
            return stripBottom.y - wagonBottom.y < JuiceBandNeed;
        }

        RectTransform QuietJuiceRow(GoodId id)
        {
            if (quietRows == null)
                return null;
            Transform host = quietRows.Find(id.ToString());
            if (host == null)
                return null;
            return host.Find("Juice") as RectTransform;
        }

        bool HostCorner(RectTransform rect, int corner, out Vector2 local)
        {
            return HostCornerOn(JuiceHost(), rect, corner, out local);
        }

        bool HostCornerOn(RectTransform host, RectTransform rect, int corner, out Vector2 local)
        {
            local = Vector2.zero;
            if (rect == null || host == null)
                return false;
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            Vector3 world = corners[corner];
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, world);
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(host, screen, null, out local);
        }

        // The market sheets run up under the top bar, so a plate that starts on the caravan title would hide there.
        void KeepBelowTopBar(RectTransform rect)
        {
            if (rect == null || topBar == null)
                return;
            Vector2 barBottom;
            Vector2 plateTop;
            if (!HostCorner(topBar, 0, out barBottom) || !HostCorner(rect, 1, out plateTop))
                return;
            float limit = barBottom.y - 4f;
            if (plateTop.y <= limit)
                return;
            Vector2 pos = rect.anchoredPosition;
            pos.y -= plateTop.y - limit;
            rect.anchoredPosition = pos;
        }

        void NoteSaleProfit(ref int profit, ref bool known)
        {
            if (session.LastSoldBasis <= 0)
            {
                known = false;
                return;
            }

            profit += session.LastSoldNet - session.LastSoldBasis;
        }

#if UNITY_EDITOR
        internal void HoldJuice(float age)
        {
            juiceHold = age;
            TickJuice();
        }

        internal int JuicePopCount
        {
            get { return juicePops.Count; }
        }

        internal bool ProfitLineUp
        {
            get { return profitLive; }
        }
#endif
    }
}
