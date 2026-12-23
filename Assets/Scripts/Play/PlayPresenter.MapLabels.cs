using Caravans.FrontDoor;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Caravans.Play
{
    public sealed partial class PlayPresenter
    {
        static readonly Color RouteGold = new Color(1f, 200f / 255f, 60f / 255f, 1f);
        static readonly Color RouteEdge = new Color(0.08f, 0.055f, 0.04f, 1f);
        static readonly Color PlaceLabelBack = new Color(0.07f, 0.045f, 0.025f, 0.82f);
        const float PaintedCap = 39f;
        const float NamePad = 16f;
        const int RestLabel = 20;

        // Painted name boxes on the 3840x2160 map, y from the top. Order matches PlaceId, then Sarn's Rest.
        static readonly Vector4[] PaintedNames =
        {
            new Vector4(1177f, 924f, 1357f, 962f),
            new Vector4(1357f, 350f, 1549f, 388f),
            new Vector4(570f, 1509f, 774f, 1548f),
            new Vector4(2772f, 227f, 2950f, 265f),
            new Vector4(3203f, 1974f, 3431f, 2011f),
            new Vector4(2354f, 1647f, 2570f, 1685f),
            new Vector4(3431f, 1030f, 3587f, 1068f),
            new Vector4(2404f, 1180f, 2565f, 1218f),
            new Vector4(2755f, 704f, 2975f, 742f),
            new Vector4(434f, 2070f, 572f, 2108f),
            new Vector4(168f, 799f, 357f, 837f),
            new Vector4(77f, 1293f, 194f, 1332f),
            new Vector4(432f, 280f, 554f, 317f),
            new Vector4(1358f, 1850f, 1463f, 1888f),
            new Vector4(225f, 669f, 496f, 708f),
            new Vector4(1172f, 1214f, 1354f, 1252f),
            new Vector4(799f, 1841f, 1085f, 1879f),
            new Vector4(1591f, 154f, 1820f, 191f),
            new Vector4(2180f, 883f, 2479f, 921f),
            new Vector4(2932f, 1024f, 3252f, 1062f),
            new Vector4(595f, 148f, 906f, 186f)
        };

        void BuildMapLabels()
        {
            if (mapRoot == null || mapSheet == null)
                return;

            placeLabelRoot = Child(mapRoot, "PlaceNames");
            placeLabelRoot.anchorMin = mapSheet.anchorMin;
            placeLabelRoot.anchorMax = mapSheet.anchorMax;
            placeLabelRoot.pivot = mapSheet.pivot;
            placeLabelRoot.sizeDelta = mapSheet.sizeDelta;
            placeLabelRoot.anchoredPosition = mapSheet.anchoredPosition;
            placeLabelRoot.SetAsLastSibling();

            TMP_FontAsset face = FrontArt.Display();
            if (face == null)
                face = font;

            for (int i = 0; i < PaintedNames.Length; i++)
            {
                string copy = i == RestLabel ? "Sarn's Rest" : EconomyCatalog.PlaceName((PlaceId)i);
                RectTransform backRt = Child(placeLabelRoot, copy);
                Image back = ImageOn(backRt, PlaceLabelBack, false);
                placeLabelBacks.Add(back);

                TextMeshProUGUI glow = MakeMapLabel(backRt, copy, face);
                glow.color = new Color(FrontUi.GoldBright.r, FrontUi.GoldBright.g, FrontUi.GoldBright.b, 0.45f);
                placeLabelGlows.Add(glow);

                TextMeshProUGUI label = MakeMapLabel(backRt, copy, face);
                placeLabels.Add(label);
            }
        }

        TextMeshProUGUI MakeMapLabel(RectTransform parent, string copy, TMP_FontAsset face)
        {
            var go = new GameObject("Name", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<TextMeshProUGUI>();
            text.font = face;
            text.text = copy;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
            text.extraPadding = true;
            Stretch(text.rectTransform);
            return text;
        }

        void FitPlaceLabelRoot()
        {
            if (placeLabelRoot == null || mapSheet == null)
                return;
            placeLabelRoot.anchorMin = mapSheet.anchorMin;
            placeLabelRoot.anchorMax = mapSheet.anchorMax;
            placeLabelRoot.pivot = mapSheet.pivot;
            placeLabelRoot.sizeDelta = mapSheet.sizeDelta;
            placeLabelRoot.anchoredPosition = mapSheet.anchoredPosition;
            placeLabelRoot.localScale = mapSheet.localScale;
            placeLabelRoot.localRotation = mapSheet.localRotation;
            placeLabelRoot.SetAsLastSibling();
        }

        void UpdateMapLabels()
        {
            if (placeLabelRoot == null || mapSheet == null || session == null)
                return;

            FitPlaceLabelRoot();
            Rect space = placeLabelRoot.rect;
            if (space.width < 2f || space.height < 2f)
                return;

            bool restHere = session.RestPending;
            bool onRoad = session.Traveling || session.CampPending || session.AwaitingPace || session.EncounterPending;
            bool herePlace = !restHere && !onRoad;
            PlaceId destPlace = session.Dock;
            bool destRest = false;
            bool hasDest = false;
            if (onRoad)
            {
                hasDest = true;
                Vector2 from;
                Vector2 to;
                if (session.OnMapRoute(out from, out to))
                {
                    destRest = session.LandmarkAheadName() == "Sarn's Rest";
                    if (!destRest)
                        destPlace = PlaceId.Westmark;
                }
                else
                    destPlace = session.LegDestination;
            }
            else if (choosingRoad || roadLit)
            {
                hasDest = true;
                destPlace = pendingDest;
            }
            else if (sarnRoadLit)
            {
                hasDest = true;
                destRest = true;
            }

            float cap = PaintedCap / RoadPath.MapHeight * space.height;
            float fontSize = Mathf.Max(8f, cap * 1.32f);
            for (int i = 0; i < placeLabels.Count; i++)
            {
                bool current = i == RestLabel ? restHere : herePlace && (PlaceId)i == session.Dock;
                bool dest = hasDest && (i == RestLabel ? destRest : !destRest && (PlaceId)i == destPlace);
                Color ink = current ? Color.white : dest ? FrontUi.GoldBright : UiType.Cream;
                PlaceOneLabel(i, space, fontSize, ink, dest && !current);
            }
        }

        void PlaceOneLabel(int index, Rect space, float fontSize, Color ink, bool glow)
        {
            Vector4 box = PaintedNames[index];
            float left = box.x - NamePad;
            float top = box.y - NamePad;
            float right = box.z + NamePad;
            float bottom = box.w + NamePad;
            float cx = (left + right) * 0.5f / RoadPath.MapWidth;
            float cy = (top + bottom) * 0.5f / RoadPath.MapHeight;
            float width = (right - left) / RoadPath.MapWidth * space.width;
            float height = (bottom - top) / RoadPath.MapHeight * space.height;

            TextMeshProUGUI label = placeLabels[index];
            label.fontSize = fontSize;
            label.color = ink;
            label.outlineWidth = 0.18f;
            label.outlineColor = new Color(0.06f, 0.04f, 0.02f, 0.9f);

            TextMeshProUGUI shine = placeLabelGlows[index];
            shine.fontSize = fontSize * 1.08f;
            shine.gameObject.SetActive(glow);
            if (glow)
            {
                shine.color = new Color(FrontUi.GoldBright.r, FrontUi.GoldBright.g, FrontUi.GoldBright.b, 0.4f);
                shine.outlineWidth = 0.28f;
                shine.outlineColor = new Color(FrontUi.GoldBright.r, FrontUi.GoldBright.g, FrontUi.GoldBright.b, 0.35f);
            }

            label.ForceMeshUpdate();
            Vector2 preferred = label.GetPreferredValues(label.text);
            width = Mathf.Max(width, preferred.x + fontSize * 0.45f);
            height = Mathf.Max(height, preferred.y + fontSize * 0.28f);

            var anchor = new Vector2(cx, 1f - cy);
            RectTransform back = placeLabelBacks[index].rectTransform;
            back.anchorMin = anchor;
            back.anchorMax = anchor;
            back.pivot = new Vector2(0.5f, 0.5f);
            back.anchoredPosition = Vector2.zero;
            back.sizeDelta = new Vector2(width, height);
            back.localScale = Vector3.one;
            back.localRotation = Quaternion.identity;
        }
    }
}
