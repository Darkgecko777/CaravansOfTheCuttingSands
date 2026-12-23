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
        const float JuiceRise = 48f;
        const float JuiceStack = 40f;
        const int JuiceCap = 5;
        const float ProfitLife = 1.4f;
        static readonly Color JuiceBuy = new Color32(0xCC, 0x6B, 0x5C, 0xFF);

        sealed class JuicePop
        {
            public RectTransform Rect;
            public TextMeshProUGUI Text;
            public Vector2 Base;
            public int Anchor;
            public int Stack;
            public float Age;
        }

        readonly List<JuicePop> juicePops = new List<JuicePop>();
        RectTransform playRoot;
        RectTransform profitRoot;
        Image profitBack;
        TextMeshProUGUI profitText;
        float profitAge;
        bool profitLive;
        Page juicePage = Page.None;
        PlazaSpot juiceSpot = PlazaSpot.Gates;
        bool juiceTraveling;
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
            if (profitRoot != null)
                profitRoot.gameObject.SetActive(false);
#if UNITY_EDITOR
            juiceHold = -1f;
#endif
        }

        void ShowBuyJuice(int coin, Vector2 anchor, int anchorId)
        {
            if (coin <= 0)
                return;
            SpawnJuice("\u2212" + coin, JuiceBuy, anchor, anchorId, false);
        }

        void ShowSaleJuice(int coin, Vector2 anchor, int anchorId)
        {
            if (coin <= 0)
                return;
            SpawnJuice("+" + coin, FrontUi.GoldBright, anchor, anchorId, true);
        }

        void ShowProfitLine(int profit, Vector2 anchor)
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
            profitRoot.anchoredPosition = anchor;
            profitAge = 0f;
            profitLive = true;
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

        void SpawnJuice(string label, Color color, Vector2 anchor, int anchorId, bool rightEnd)
        {
            RectTransform host = JuiceHost();
            if (host == null)
                return;
            int live = 0;
            for (int i = 0; i < juicePops.Count; i++)
            {
                if (juicePops[i].Anchor == anchorId)
                    live++;
            }

            if (live >= JuiceCap)
            {
                int oldest = -1;
                for (int i = 0; i < juicePops.Count; i++)
                {
                    if (juicePops[i].Anchor != anchorId)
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
                if (juicePops[i].Anchor == anchorId)
                    juicePops[i].Stack++;
            }

            TextMeshProUGUI text = Body(host, UiType.Header, rightEnd ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.Center);
            text.font = FrontArt.Bold();
            text.fontSize = UiType.Header - 8f;
            text.color = color;
            text.text = label;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            var rect = text.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = rightEnd ? new Vector2(1f, 0.5f) : new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(180f, 40f);
            rect.SetAsLastSibling();
            var pop = new JuicePop
            {
                Rect = rect,
                Text = text,
                Base = anchor,
                Anchor = anchorId,
                Stack = 0,
                Age = 0f
            };
            juicePops.Add(pop);
            juicePage = page;
            juiceSpot = plazaSpot;
            juiceTraveling = session != null && session.Traveling;
            PaintJuicePop(pop);
        }

        void PaintJuicePop(JuicePop pop)
        {
            float t = Mathf.Clamp01(pop.Age / JuiceLife);
            float ease = 1f - (1f - t) * (1f - t);
            float y = pop.Base.y + pop.Stack * JuiceStack + ease * JuiceRise;
            pop.Rect.anchoredPosition = new Vector2(pop.Base.x, y);
            float fadeStart = JuiceLife * 0.6f;
            float alpha = 1f;
            if (pop.Age > fadeStart)
                alpha = 1f - Mathf.Clamp01((pop.Age - fadeStart) / (JuiceLife - fadeStart));
            Color color = pop.Text.color;
            color.a = alpha;
            pop.Text.color = color;
            pop.Rect.SetAsLastSibling();
        }

        void EnsureProfit()
        {
            RectTransform host = JuiceHost();
            if (profitRoot != null || host == null)
                return;
            profitRoot = Child(host, "ProfitReadout");
            profitRoot.anchorMin = new Vector2(0.5f, 0.5f);
            profitRoot.anchorMax = new Vector2(0.5f, 0.5f);
            profitRoot.pivot = new Vector2(0.5f, 0f);
            profitRoot.sizeDelta = new Vector2(360f, 52f);
            var back = Child(profitRoot, "Back");
            profitBack = ImageOn(back, new Color(0.08f, 0.06f, 0.04f, 0.88f), false);
            Stretch(back);
            profitText = Body(profitRoot, UiType.Header, TextAlignmentOptions.Center);
            Stretch(profitText.rectTransform);
            profitText.raycastTarget = false;
            profitText.textWrappingMode = TextWrappingModes.NoWrap;
            profitRoot.gameObject.SetActive(false);
        }

        void PaintProfit()
        {
            if (profitRoot == null)
                return;
            float t = Mathf.Clamp01(profitAge / ProfitLife);
            float scale = 1f;
            if (profitAge < 0.18f)
            {
                float u = profitAge / 0.18f;
                scale = Mathf.Lerp(1.25f, 1f, u);
            }

            if (page == Page.Market && tradeStripFit != null)
                profitRoot.anchoredPosition = JuiceAbove(tradeStripFit.GetComponent<RectTransform>());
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

        Vector2 JuicePoint(RectTransform rect, bool rightEnd)
        {
            RectTransform host = JuiceHost();
            if (rect == null || host == null)
                return Vector2.zero;
            Vector3 world;
            if (rightEnd)
            {
                var corners = new Vector3[4];
                rect.GetWorldCorners(corners);
                world = (corners[2] + corners[3]) * 0.5f;
            }
            else
                world = rect.TransformPoint(rect.rect.center);

            Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, world);
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(host, screen, null, out local);
            return local;
        }

        Vector2 JuiceAbove(RectTransform rect)
        {
            RectTransform host = JuiceHost();
            if (rect == null || host == null)
                return Vector2.zero;
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            Vector3 world = (corners[1] + corners[2]) * 0.5f;
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, world);
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(host, screen, null, out local);
            local.y += 8f;
            return local;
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
