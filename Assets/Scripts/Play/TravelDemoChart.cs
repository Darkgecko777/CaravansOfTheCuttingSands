using System;
using System.Collections.Generic;
using UnityEngine;

namespace Caravans.Play
{
    // The sandbox route. Live RoadGraph hours and RoadPace stay untouched.
    public sealed class TravelDemoChart
    {
        public const string DefaultRouteId = "brineford-moraq";

        public struct Mix
        {
            public string a;
            public string b;
            public float bWeight;
        }

        // One overlap in route units. Weight 0 is the left edge (from), weight 1 the right edge (to).
        public struct Span
        {
            public string from;
            public string to;
            public float startX;
            public float width;
            public bool live;
        }

        public struct PlacedProp
        {
            public string id;
            public float routeX;
            public string terrain;
        }

        readonly List<TravelSegmentsFile.Segment> order = new List<TravelSegmentsFile.Segment>();
        readonly List<PlacedProp> props = new List<PlacedProp>();
        bool zone;
        string zoneFrom;
        string zoneTo;
        string zoneTarget;
        float zoneStart;
        float zoneWidth;
        float transitionWidth = 1f;
        float viewWidth = 20f;

        public TravelSegmentsFile.Route[] Routes { get; private set; }
        public TravelKitsFile Kits { get; private set; }
        public int RouteIndex { get; private set; }
        public bool Forward { get; private set; }
        public string TerrainOverride { get; private set; }
        public int Seed { get; private set; }

        public TravelSegmentsFile.Route Route
        {
            get { return Routes[RouteIndex]; }
        }

        public float WorldLength
        {
            get { return Mathf.Max(12f, Route.hoursClearSteady * 8f); }
        }

        // The terrain a zone pick is heading for. Null while that pick is returning to the road.
        public string PendingTerrain
        {
            get
            {
                if (zone)
                    return zoneTarget;
                return TerrainOverride;
            }
        }

        public static TravelDemoChart Load()
        {
            TravelSegmentsFile file = GameConfig.ReadFile<TravelSegmentsFile>(
                "travel_segments.json", "schemaVersion", "routes");
            TravelKitsFile kits = GameConfig.ReadFile<TravelKitsFile>(
                "travel_kits.json", "terrains");
            if (file.schemaVersion != 2)
                Debug.LogWarning("Travel demo expected schemaVersion 2, read " + file.schemaVersion + ".");
            var chart = new TravelDemoChart();
            chart.Kits = kits;
            chart.Routes = Playable(file);
            if (chart.Routes.Length == 0)
                throw new InvalidOperationException("travel_segments.json has no travel scene.");
            chart.Seed = 112;
            chart.Forward = true;
            chart.SelectRoute(DefaultRouteId);
            return chart;
        }

        static TravelSegmentsFile.Route[] Playable(TravelSegmentsFile file)
        {
            if (file.routes == null)
                return new TravelSegmentsFile.Route[0];
            var kept = new List<TravelSegmentsFile.Route>();
            for (int i = 0; i < file.routes.Length; i++)
            {
                TravelSegmentsFile.Route route = file.routes[i];
                if (route == null || !route.travelScene)
                    continue;
                if (route.segments == null || route.segments.Length == 0)
                    continue;
                kept.Add(route);
            }

            return kept.ToArray();
        }

        public void SelectRoute(string id)
        {
            for (int i = 0; i < Routes.Length; i++)
            {
                if (Routes[i].id == id)
                {
                    SelectRoute(i);
                    return;
                }
            }

            SelectRoute(0);
        }

        public void SelectRoute(int index)
        {
            if (index < 0 || index >= Routes.Length)
                index = 0;
            RouteIndex = index;
            zone = false;
            RebuildProps();
        }

        public void SetForward(bool forward)
        {
            if (Forward == forward)
                return;
            Forward = forward;
            zone = false;
            RebuildProps();
        }

        public void SetOverride(string terrain)
        {
            zone = false;
            if (terrain == "Chart")
                terrain = null;
            TerrainOverride = string.IsNullOrEmpty(terrain) ? null : terrain;
        }

        public void SetTransitionWidth(float screens)
        {
            transitionWidth = screens > 0.01f ? screens : 1f;
        }

        // A zone pick at distance D. The overlap starts just off the right edge.
        public void BeginTransition(string terrain, float distance, float width, float screens)
        {
            if (width > 1f)
                viewWidth = width;
            SetTransitionWidth(screens);
            if (terrain == "Chart")
                terrain = null;
            string target = string.IsNullOrEmpty(terrain) ? null : terrain;
            float half = viewWidth * 0.5f;
            string from = TerrainAt(distance);
            string to = target ?? SegmentAt(distance);
            if (from == to)
            {
                SetOverride(target);
                return;
            }

            zone = true;
            zoneFrom = from;
            zoneTo = to;
            zoneTarget = target;
            zoneStart = distance + half;
            zoneWidth = transitionWidth * viewWidth;
        }

        // Ends a zone pick once the overlap has passed the left edge of the near layer.
        public void Advance(float distance, float width, float nearParallax)
        {
            if (width > 1f)
                viewWidth = width;
            if (!zone)
                return;
            float half = viewWidth * 0.5f;
            float parallax = nearParallax > 0.02f ? nearParallax : 1f;
            if (zoneStart + zoneWidth < distance - half / parallax)
            {
                zone = false;
                TerrainOverride = string.IsNullOrEmpty(zoneTarget) ? null : zoneTarget;
            }
        }

        public string TerrainAt(float distance)
        {
            Span span = SpanAt(distance);
            if (!span.live)
                return string.IsNullOrEmpty(span.from) ? "Dune Sea" : span.from;
            return WeightAt(distance) > 0.5f ? span.to : span.from;
        }

        public Mix At(float distance)
        {
            Span span = SpanAt(distance);
            Mix mix;
            mix.a = string.IsNullOrEmpty(span.from) ? "Dune Sea" : span.from;
            mix.b = span.live && !string.IsNullOrEmpty(span.to) ? span.to : mix.a;
            mix.bWeight = span.live ? WeightAt(distance) : 0f;
            return mix;
        }

        // Terrains whose overlap meets this layer. parallax converts the view edges into route units.
        public void Collect(float distance, float half, float parallax, List<string> into)
        {
            if (into == null)
                return;
            into.Clear();
            float speed = parallax > 0.02f ? parallax : 1f;
            float left = distance - half / speed;
            float right = distance + half / speed;
            float span = right - left;
            float step = span > 0.01f ? span / 8f : 1f;
            if (step < 0.25f)
                step = 0.25f;
            for (float x = left; x <= right + 0.001f; x += step)
                AddSpan(SpanAt(x), into);
            AddSpan(SpanAt(right), into);
        }

        public Span SpanAt(float routeX)
        {
            if (zone)
            {
                Span span;
                span.from = string.IsNullOrEmpty(zoneFrom) ? "Dune Sea" : zoneFrom;
                span.to = string.IsNullOrEmpty(zoneTo) ? span.from : zoneTo;
                span.startX = zoneStart;
                span.width = zoneWidth;
                span.live = span.from != span.to && span.width > 0.0001f;
                return span;
            }

            if (!string.IsNullOrEmpty(TerrainOverride))
            {
                Span held;
                held.from = TerrainOverride;
                held.to = TerrainOverride;
                held.startX = routeX;
                held.width = 0f;
                held.live = false;
                return held;
            }

            return ChartSpan(routeX);
        }

        // 0 is from, 1 is to. Smoothstep across the overlap. Outside it the sides are solid.
        public float WeightAt(float routeX)
        {
            Span span = SpanAt(routeX);
            if (!span.live || span.width <= 0.0001f)
                return 0f;
            float t = (routeX - span.startX) / span.width;
            if (t <= 0f)
                return 0f;
            if (t >= 1f)
                return 1f;
            return t * t * (3f - 2f * t);
        }

        public IReadOnlyList<PlacedProp> Props
        {
            get { return props; }
        }

        public void SetSeed(int seed)
        {
            Seed = seed;
        }

        public string RouteLabel(int index)
        {
            TravelSegmentsFile.Route route = Routes[index];
            string from = string.IsNullOrEmpty(route.fromName) ? route.from : route.fromName;
            string to = string.IsNullOrEmpty(route.toName) ? route.to : route.toName;
            return from + " to " + to;
        }

        public string DirectionLabel(bool forward)
        {
            string from = string.IsNullOrEmpty(Route.fromName) ? Route.from : Route.fromName;
            string to = string.IsNullOrEmpty(Route.toName) ? Route.to : Route.toName;
            if (!forward)
            {
                string swap = from;
                from = to;
                to = swap;
            }

            return from + " to " + to;
        }

        Span ChartSpan(float routeX)
        {
            FillOrder();
            float width = transitionWidth * viewWidth;
            if (width < 0.5f)
                width = viewWidth > 0.5f ? viewWidth : 20f;
            Span span;
            span.width = width;
            span.startX = routeX;
            if (order.Count == 0)
            {
                span.from = "Dune Sea";
                span.to = "Dune Sea";
                span.live = false;
                return span;
            }

            float length = WorldLength;
            float total = ShareTotal();
            float cursor = 0f;
            float best = float.MaxValue;
            float bestAt = 0f;
            string bestFrom = null;
            string bestTo = null;
            int count = order.Count;
            for (int i = 0; i < count; i++)
            {
                int prev = i == 0 ? count - 1 : i - 1;
                string from = NameOf(order[prev].terrain);
                string to = NameOf(order[i].terrain);
                if (from != to)
                    Consider(routeX, length, cursor, from, to, ref best, ref bestAt, ref bestFrom, ref bestTo);
                cursor += Mathf.Max(0, order[i].sharePercent) / total * length;
            }

            string here = SegmentAt(routeX);
            if (bestFrom == null || best > width * 0.5f)
            {
                span.from = here;
                span.to = here;
                span.live = false;
                return span;
            }

            span.from = bestFrom;
            span.to = bestTo;
            span.startX = bestAt - width * 0.5f;
            span.live = bestFrom != bestTo;
            return span;
        }

        static void Consider(
            float routeX,
            float length,
            float boundary,
            string from,
            string to,
            ref float best,
            ref float bestAt,
            ref string bestFrom,
            ref string bestTo)
        {
            if (length <= 0.01f)
                return;
            float cycles = Mathf.Round((routeX - boundary) / length);
            float at = boundary + cycles * length;
            float dist = Mathf.Abs(routeX - at);
            if (dist >= best)
                return;
            best = dist;
            bestAt = at;
            bestFrom = from;
            bestTo = to;
        }

        static void AddSpan(Span span, List<string> into)
        {
            AddName(span.from, into);
            if (span.live)
                AddName(span.to, into);
        }

        static void AddName(string terrain, List<string> into)
        {
            if (string.IsNullOrEmpty(terrain))
                return;
            for (int i = 0; i < into.Count; i++)
            {
                if (into[i] == terrain)
                    return;
            }

            into.Add(terrain);
        }

        void RebuildProps()
        {
            props.Clear();
            FillOrder();
            float total = ShareTotal();
            float length = WorldLength;
            string arrival = Forward ? Route.to : Route.from;
            float cursor = 0f;
            for (int i = 0; i < order.Count; i++)
            {
                TravelSegmentsFile.Segment segment = order[i];
                float span = segment.sharePercent / total * length;
                TravelSegmentsFile.Prop[] marks = segment.props;
                if (marks != null)
                {
                    int slot = 0;
                    for (int p = 0; p < marks.Length; p++)
                    {
                        TravelSegmentsFile.Prop prop = marks[p];
                        if (prop == null || string.IsNullOrEmpty(prop.id))
                            continue;
                        bool atArrival = prop.near == arrival;
                        float margin = Mathf.Max(1.2f, span * 0.16f);
                        float step = margin * 0.55f;
                        float along = margin * 0.35f + slot * step;
                        float x = atArrival ? cursor + span - along : cursor + along;
                        x = Mathf.Clamp(x, cursor + 0.4f, cursor + span - 0.4f);
                        PlacedProp placed;
                        placed.id = prop.id;
                        placed.routeX = x;
                        placed.terrain = segment.terrain;
                        props.Add(placed);
                        slot++;
                    }
                }

                cursor += span;
            }
        }

        string SegmentAt(float routeX)
        {
            FillOrder();
            if (order.Count == 0)
                return "Dune Sea";
            float length = WorldLength;
            float total = ShareTotal();
            float x = Mathf.Repeat(routeX, length);
            float cursor = 0f;
            for (int i = 0; i < order.Count; i++)
            {
                float next = cursor + Mathf.Max(0, order[i].sharePercent) / total * length;
                if (x < next || i == order.Count - 1)
                    return NameOf(order[i].terrain);
                cursor = next;
            }

            return "Dune Sea";
        }

        static string NameOf(string terrain)
        {
            return string.IsNullOrEmpty(terrain) ? "Dune Sea" : terrain;
        }

        void FillOrder()
        {
            order.Clear();
            TravelSegmentsFile.Segment[] segments = Route.segments;
            if (segments == null)
                return;
            if (Forward)
            {
                for (int i = 0; i < segments.Length; i++)
                {
                    if (segments[i] != null)
                        order.Add(segments[i]);
                }
            }
            else
            {
                for (int i = segments.Length - 1; i >= 0; i--)
                {
                    if (segments[i] != null)
                        order.Add(segments[i]);
                }
            }
        }

        float ShareTotal()
        {
            float total = 0f;
            for (int i = 0; i < order.Count; i++)
                total += Mathf.Max(0, order[i].sharePercent);
            if (total <= 0f)
                total = Mathf.Max(1, order.Count);
            return total;
        }
    }
}
