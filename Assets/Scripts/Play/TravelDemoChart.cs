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

        // One terrain. Chart segments meet at a hard edge, so the span is never live and the weight stays 0.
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

        // The terrain a zone pick is showing. Null while the road follows the chart.
        public string PendingTerrain
        {
            get { return TerrainOverride; }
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
            RebuildProps();
        }

        public void SetForward(bool forward)
        {
            if (Forward == forward)
                return;
            Forward = forward;
            RebuildProps();
        }

        // Match a travel-scene road in either direction. A miss leaves the chart where it was.
        public bool TrySelectLeg(PlaceId from, PlaceId to)
        {
            if (Routes == null || Routes.Length == 0)
                return false;
            string start = from.ToString().ToLowerInvariant();
            string end = to.ToString().ToLowerInvariant();
            for (int i = 0; i < Routes.Length; i++)
            {
                TravelSegmentsFile.Route route = Routes[i];
                if (route == null || string.IsNullOrEmpty(route.from) || string.IsNullOrEmpty(route.to))
                    continue;
                bool forward = route.from == start && route.to == end;
                bool back = route.from == end && route.to == start;
                if (!forward && !back)
                    continue;
                if (!forward)
                    SetForward(false);
                else
                    SetForward(true);
                if (RouteIndex != i)
                    SelectRoute(i);
                return true;
            }

            return false;
        }

        public void SetOverride(string terrain)
        {
            if (terrain == "Chart")
                terrain = null;
            TerrainOverride = string.IsNullOrEmpty(terrain) ? null : terrain;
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

        public string SegmentTerrain(float distance)
        {
            return SegmentAt(distance);
        }

        public Span SpanAt(float routeX)
        {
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

        // The blend is gone. Every sample stays on from.
        public float WeightAt(float routeX)
        {
            return routeX * 0f;
        }

        public struct Leg
        {
            public string terrain;
            public float start;
            public float end;
        }

        public float Progress(float distance)
        {
            float length = WorldLength;
            if (length <= 0.0001f)
                return 0f;
            return Mathf.Repeat(distance, length) / length;
        }

        public void Legs(List<Leg> into)
        {
            if (into == null)
                return;
            into.Clear();
            if (!string.IsNullOrEmpty(TerrainOverride))
            {
                Leg held;
                held.terrain = TerrainOverride;
                held.start = 0f;
                held.end = 1f;
                into.Add(held);
                return;
            }

            FillOrder();
            float total = ShareTotal();
            float cursor = 0f;
            for (int i = 0; i < order.Count; i++)
            {
                float share = Mathf.Max(0, order[i].sharePercent) / total;
                Leg leg;
                leg.terrain = NameOf(order[i].terrain);
                leg.start = cursor;
                leg.end = cursor + share;
                into.Add(leg);
                cursor = leg.end;
            }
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
            string here = SegmentAt(routeX);
            Span span;
            span.from = here;
            span.to = here;
            span.startX = routeX;
            span.width = 0f;
            span.live = false;
            return span;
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
            if (segments != null && segments.Length > 0)
            {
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

            if (order.Count > 0)
                return;
            var whole = new TravelSegmentsFile.Segment();
            whole.sharePercent = 100;
            whole.terrain = TerrainForTown(Forward ? Route.from : Route.to);
            order.Add(whole);
        }

        public static string TerrainForTown(PlaceId place)
        {
            return TerrainForTown(place.ToString().ToLowerInvariant());
        }

        public static string TerrainForTown(string place)
        {
            switch (place)
            {
                case "kharun":
                case "ghorath":
                    return "Dry Scrub";
                case "kaleth":
                case "moraq":
                case "southmark":
                case "zamath":
                    return "Dune Sea";
                case "ashar":
                case "draven":
                case "torvern":
                case "thalor":
                case "highmark":
                    return "Highlands";
                case "brineford":
                case "westmark":
                case "ridgewatch":
                case "kethra":
                case "veythar":
                    return "Badlands";
                case "ghul":
                case "neth":
                case "rukh":
                    return "Coast";
                case "sorel":
                    return "Salt Flats";
                default:
                    return "Dune Sea";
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
