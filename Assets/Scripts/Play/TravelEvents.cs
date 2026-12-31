using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Caravans.Play
{
    // Live road events from data/config/travel_events.json and travel_event_odds.json.
    public static class TravelEvents
    {
        static bool loaded;
        static readonly List<EncounterCard> cards = new List<EncounterCard>();
        static TravelOddsFile odds;
        static TravelSegmentsFile segments;

        public static void ForgetLoaded()
        {
            loaded = false;
            cards.Clear();
            odds = null;
            segments = null;
        }

        public static void EnsureLoaded()
        {
            if (loaded)
                return;
            cards.Clear();
            TravelEventsFile file = Read<TravelEventsFile>("travel_events.json");
            if (file == null || file.events == null)
                throw new InvalidOperationException("travel_events.json did not parse.");
            if (file.schemaVersion != 3)
                throw new InvalidOperationException("travel_events.json schemaVersion must be 3.");
            for (int i = 0; i < file.events.Length; i++)
            {
                EncounterCard card = file.events[i];
                if (card == null || string.IsNullOrEmpty(card.id))
                    continue;
                CheckCard(card);
                cards.Add(card);
            }

            odds = Read<TravelOddsFile>("travel_event_odds.json");
            if (odds == null || odds.rows == null)
                throw new InvalidOperationException("travel_event_odds.json did not parse.");
            if (odds.schemaVersion != 2)
                throw new InvalidOperationException("travel_event_odds.json schemaVersion must be 2.");
            segments = Read<TravelSegmentsFile>("travel_segments.json");
            loaded = true;
        }

        public static EncounterCard Find(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            EnsureLoaded();
            for (int i = 0; i < cards.Count; i++)
            {
                if (cards[i].id == id)
                    return cards[i];
            }

            return null;
        }

        public static int BadShiftCap
        {
            get
            {
                EnsureLoaded();
                return odds.badShiftCap > 0 ? odds.badShiftCap : 90;
            }
        }

        public static bool HasChart(PlaceId from, PlaceId to)
        {
            return Ordered(from, to) != null;
        }

        public static bool StaysInOneBiome(PlaceId from, PlaceId to)
        {
            TravelSegmentsFile.Segment[] order = Ordered(from, to);
            if (order == null || order.Length == 0)
                return true;
            string first = null;
            for (int i = 0; i < order.Length; i++)
            {
                TravelSegmentsFile.Segment segment = order[i];
                if (segment == null)
                    continue;
                string terrain = segment.terrain ?? "";
                if (first == null)
                    first = terrain;
                else if (!string.Equals(terrain, first, StringComparison.Ordinal))
                    return false;
            }

            return true;
        }

        public static string Biome(PlaceId from, PlaceId to, float fraction)
        {
            string terrain;
            string near;
            string[] places;
            if (!Locate(from, to, fraction, out terrain, out near, out places))
                return "";
            return terrain ?? "";
        }

        public static float BiomeEnd(PlaceId from, PlaceId to, float fraction)
        {
            TravelSegmentsFile.Segment[] order = Ordered(from, to);
            if (order == null || order.Length == 0)
                return 1f;
            if (fraction < 0f)
                fraction = 0f;
            float acc = 0f;
            for (int i = 0; i < order.Length; i++)
            {
                TravelSegmentsFile.Segment segment = order[i];
                if (segment == null)
                    continue;
                acc += segment.sharePercent / 100f;
                if (fraction < acc - 0.0000001f || i == order.Length - 1)
                    return acc > 1f ? 1f : acc;
            }

            return 1f;
        }

        public static float WeatherFlipOdds
        {
            get
            {
                EnsureLoaded();
                return odds.weatherFlipOdds > 0f ? odds.weatherFlipOdds : 1f;
            }
        }

        public static float BiomeChangeOdds
        {
            get
            {
                EnsureLoaded();
                return odds.biomeChangeOdds > 0f ? odds.biomeChangeOdds : 0.5f;
            }
        }

        public static float TransitionShare
        {
            get
            {
                EnsureLoaded();
                return odds.transitionShare > 0f ? odds.transitionShare : 0.5f;
            }
        }

        public static float RivalMeetingOdds
        {
            get
            {
                EnsureLoaded();
                return odds.rivalMeetingOdds > 0f ? odds.rivalMeetingOdds : 1f;
            }
        }

        public static string Near(PlaceId from, PlaceId to, float fraction)
        {
            string terrain;
            string near;
            string[] places;
            if (!Locate(from, to, fraction, out terrain, out near, out places))
                return "";
            return near ?? "";
        }

        public static string[] NearPlaces(PlaceId from, PlaceId to, float fraction)
        {
            string terrain;
            string near;
            string[] places;
            if (!Locate(from, to, fraction, out terrain, out near, out places))
                return new string[0];
            if (places != null && places.Length > 0)
                return places;
            if (string.IsNullOrEmpty(near))
                return new string[0];
            return new string[] { near };
        }

        public static bool NextCrossing(PlaceId from, PlaceId to, float fraction, HashSet<int> crossed, out int index, out float boundary, out string fromTerrain, out string toTerrain)
        {
            index = -1;
            boundary = 0f;
            fromTerrain = "";
            toTerrain = "";
            TravelSegmentsFile.Segment[] order = Ordered(from, to);
            if (order == null)
                return false;
            float acc = 0f;
            string prev = null;
            for (int i = 0; i < order.Length; i++)
            {
                TravelSegmentsFile.Segment segment = order[i];
                if (segment == null)
                    continue;
                float end = acc + segment.sharePercent / 100f;
                string terrain = segment.terrain ?? "";
                if (prev != null && !string.Equals(terrain, prev, StringComparison.Ordinal))
                {
                    bool seen = crossed != null && crossed.Contains(i);
                    if (!seen)
                    {
                        index = i;
                        boundary = acc;
                        fromTerrain = prev;
                        toTerrain = terrain;
                        return true;
                    }
                }

                prev = terrain;
                acc = end;
            }

            return false;
        }

        public static int BadShift(string weather)
        {
            EnsureLoaded();
            int shift = RowShift("weather", weather);
            if (shift < 0)
                shift = 0;
            return shift;
        }

        public static bool ScriptedReplacement(PlaceId from, PlaceId to, Func<string, bool> hasFlag, out string id)
        {
            EnsureLoaded();
            id = null;
            for (int i = 0; i < cards.Count; i++)
            {
                EncounterCard card = cards[i];
                if (card == null || card.draw == null)
                    continue;
                if (!string.Equals(card.draw.trigger, "scripted", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(card.status, "scripted", StringComparison.OrdinalIgnoreCase))
                    continue;
                string flag = !string.IsNullOrEmpty(card.draw.requireFlag) ? card.draw.requireFlag : card.requireFlag;
                if (string.IsNullOrEmpty(flag) || hasFlag == null || !hasFlag(flag))
                    continue;
                string[] roads = card.draw.requireRoads != null && card.draw.requireRoads.Length > 0
                    ? card.draw.requireRoads
                    : card.requireRoads;
                if (!RoadOk(roads, from, to))
                    continue;
                id = card.id;
                return true;
            }

            return false;
        }

        public static EncounterCard DrawBiome(PlaceId from, PlaceId to, string biome, string fromTerrain, string toTerrain, string[] nearPlaces, Func<string, bool> hasFlag, Func<string, bool> cargoOk, HashSet<string> drawn, System.Random random, int mountTier = 0)
        {
            EnsureLoaded();
            return Draw("biome", from, to, biome, fromTerrain, toTerrain, null, nearPlaces, hasFlag, cargoOk, drawn, random, true, mountTier);
        }

        public static EncounterCard DrawWeather(PlaceId from, PlaceId to, WeatherKind weather, string biome, string[] nearPlaces, Func<string, bool> hasFlag, Func<string, bool> cargoOk, HashSet<string> drawn, System.Random random, int mountTier = 0)
        {
            EnsureLoaded();
            return Draw("weather", from, to, biome, null, null, weather.ToString().ToLowerInvariant(), nearPlaces, hasFlag, cargoOk, drawn, random, false, mountTier);
        }

        public static EncounterCard DrawRival(PlaceId from, PlaceId to, string biome, string[] nearPlaces, Func<string, bool> hasFlag, Func<string, bool> cargoOk, HashSet<string> drawn, System.Random random, int mountTier = 0)
        {
            EnsureLoaded();
            return Draw("rival", from, to, biome, null, null, null, nearPlaces, hasFlag, cargoOk, drawn, random, false, mountTier);
        }

        public static int SegmentCount(PlaceId from, PlaceId to)
        {
            TravelSegmentsFile.Segment[] order = Ordered(from, to);
            if (order == null || order.Length == 0)
                return 1;
            return order.Length;
        }

        public static string SegmentTerrain(PlaceId from, PlaceId to, int index)
        {
            TravelSegmentsFile.Segment[] order = Ordered(from, to);
            if (order == null || order.Length == 0)
                return RoadGraph.IsSea(from, to) ? "Coast" : "Dry Scrub";
            if (index < 0)
                index = 0;
            if (index >= order.Length)
                index = order.Length - 1;
            TravelSegmentsFile.Segment segment = order[index];
            return segment == null || string.IsNullOrEmpty(segment.terrain) ? "Dry Scrub" : segment.terrain;
        }

        public static float SegmentShare(PlaceId from, PlaceId to, int index)
        {
            TravelSegmentsFile.Segment[] order = Ordered(from, to);
            if (order == null || order.Length == 0)
                return 1f;
            if (index < 0 || index >= order.Length || order[index] == null)
                return 0f;
            return order[index].sharePercent / 100f;
        }

        public static int SegmentIndex(PlaceId from, PlaceId to, float fraction)
        {
            TravelSegmentsFile.Segment[] order = Ordered(from, to);
            if (order == null || order.Length == 0)
                return 0;
            if (fraction < 0f)
                fraction = 0f;
            float acc = 0f;
            for (int i = 0; i < order.Length; i++)
            {
                TravelSegmentsFile.Segment segment = order[i];
                if (segment == null)
                    continue;
                acc += segment.sharePercent / 100f;
                if (fraction < acc - 0.0000001f || i == order.Length - 1)
                    return i;
            }

            return order.Length - 1;
        }

        static EncounterCard Draw(string trigger, PlaceId from, PlaceId to, string biome, string fromTerrain, string toTerrain, string weatherName, string[] nearPlaces, Func<string, bool> hasFlag, Func<string, bool> cargoOk, HashSet<string> drawn, System.Random random, bool crossing, int mountTier)
        {
            if (random == null)
                random = new System.Random();
            bool transitionsOnly = false;
            bool poolOnly = false;
            if (crossing && string.Equals(trigger, "biome", StringComparison.OrdinalIgnoreCase)
                && HasTransition(from, to, fromTerrain, toTerrain, hasFlag, cargoOk, drawn, mountTier))
            {
                if (random.NextDouble() < TransitionShare)
                    transitionsOnly = true;
                else
                    poolOnly = true;
            }

            var ready = new List<EncounterCard>();
            var weights = new List<float>();
            float sum = 0f;
            for (int i = 0; i < cards.Count; i++)
            {
                EncounterCard card = cards[i];
                if (!string.Equals(card.status, "live", StringComparison.OrdinalIgnoreCase))
                    continue;
                TravelDraw draw = card.draw;
                if (draw == null || string.IsNullOrEmpty(draw.trigger))
                    continue;
                if (!string.Equals(draw.trigger, trigger, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (drawn != null && drawn.Contains(card.id))
                    continue;
                bool transitionCard = draw.transitions != null && draw.transitions.Length > 0;
                if (string.Equals(trigger, "biome", StringComparison.OrdinalIgnoreCase))
                {
                    if (crossing)
                    {
                        bool match = transitionCard && TransitionOk(draw, fromTerrain, toTerrain);
                        bool pool = !transitionCard && BiomePool(draw.biomes, biome);
                        if (transitionsOnly)
                        {
                            if (!match)
                                continue;
                        }
                        else if (poolOnly)
                        {
                            if (!pool)
                                continue;
                        }
                        else if (!match && !pool)
                            continue;
                    }
                    else
                    {
                        if (transitionCard)
                            continue;
                        if (!BiomePool(draw.biomes, biome))
                            continue;
                    }
                }
                else if (string.Equals(trigger, "weather", StringComparison.OrdinalIgnoreCase))
                {
                    if (!Listed(draw.weather, weatherName))
                        continue;
                    if (draw.biomes != null && draw.biomes.Length > 0 && !BiomePool(draw.biomes, biome))
                        continue;
                }
                else if (string.Equals(trigger, "rival", StringComparison.OrdinalIgnoreCase))
                {
                    if (draw.biomes != null && draw.biomes.Length > 0 && !BiomePool(draw.biomes, biome))
                        continue;
                }

                if (draw.nearPlaces != null && draw.nearPlaces.Length > 0 && !AnyListed(draw.nearPlaces, nearPlaces))
                    continue;
                if (!RoadOk(draw.requireRoads, from, to))
                    continue;
                if (!string.IsNullOrEmpty(draw.requireFlag) && (hasFlag == null || !hasFlag(draw.requireFlag)))
                    continue;
                if (!string.IsNullOrEmpty(draw.blockFlag) && hasFlag != null && hasFlag(draw.blockFlag))
                    continue;
                if (!CargoOk(draw.requiresCargoTypes, cargoOk))
                    continue;
                if (!EncounterCards.MountFits(card.mountTier, mountTier))
                    continue;

                float weight = draw.weight > 0f ? draw.weight : 1f;
                ready.Add(card);
                weights.Add(weight);
                sum += weight;
            }

            if (ready.Count == 0 || sum <= 0f)
                return null;
            double roll = random.NextDouble() * sum;
            float acc = 0f;
            for (int i = 0; i < ready.Count; i++)
            {
                acc += weights[i];
                if (roll < acc)
                    return ready[i];
            }

            return ready[ready.Count - 1];
        }

        static void CheckCard(EncounterCard card)
        {
            string agent = card.agent ?? "";
            if (!string.Equals(agent, "smuggler", StringComparison.Ordinal)
                && !string.Equals(agent, "haggler", StringComparison.Ordinal)
                && !string.Equals(agent, "survivalist", StringComparison.Ordinal)
                && !string.Equals(agent, "none", StringComparison.Ordinal))
                throw new InvalidOperationException(card.id + " agent must be smuggler, haggler, survivalist, or none.");
            if (card.mountTier < 0 || card.mountTier > 3)
                throw new InvalidOperationException(card.id + " mountTier must be empty or 1, 2, or 3.");
            if (card.choices == null || card.choices.Length != 3)
                throw new InvalidOperationException(card.id + " needs three choices.");
            for (int c = 0; c < 3; c++)
            {
                EncounterChoice choice = card.choices[c];
                if (choice == null || choice.apCost != c)
                    throw new InvalidOperationException(card.id + " choices must cost 0, 1, then 2 AP.");
            }
        }

        static bool CargoOk(string[] types, Func<string, bool> cargoOk)
        {
            if (types == null || types.Length == 0)
                return true;
            if (cargoOk == null)
                return false;
            for (int i = 0; i < types.Length; i++)
            {
                if (cargoOk(types[i]))
                    return true;
            }

            return false;
        }

        static bool BiomePool(string[] biomes, string biome)
        {
            if (biomes == null || biomes.Length == 0)
                return false;
            for (int i = 0; i < biomes.Length; i++)
            {
                if (string.Equals(biomes[i], "any", StringComparison.OrdinalIgnoreCase))
                    return true;
                if (!string.IsNullOrEmpty(biome) && string.Equals(biomes[i], biome, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        static bool Listed(string[] list, string value)
        {
            if (list == null || list.Length == 0)
                return false;
            for (int i = 0; i < list.Length; i++)
            {
                if (string.Equals(list[i], "any", StringComparison.OrdinalIgnoreCase))
                    return true;
                if (!string.IsNullOrEmpty(value) && string.Equals(list[i], value, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        static bool AnyListed(string[] listed, string[] have)
        {
            if (have == null)
                return false;
            for (int i = 0; i < have.Length; i++)
            {
                if (Contains(listed, have[i]))
                    return true;
            }

            return false;
        }

        static bool Contains(string[] list, string value)
        {
            if (list == null || string.IsNullOrEmpty(value))
                return false;
            for (int i = 0; i < list.Length; i++)
            {
                if (string.Equals(list[i], value, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        static bool RoadOk(string[] roads, PlaceId a, PlaceId b)
        {
            if (roads == null || roads.Length == 0)
                return true;
            for (int i = 0; i < roads.Length; i++)
            {
                PlaceId left;
                PlaceId right;
                if (!TryRoad(roads[i], out left, out right))
                    continue;
                if ((left == a && right == b) || (left == b && right == a))
                    return true;
            }

            return false;
        }

        static bool TryRoad(string road, out PlaceId a, out PlaceId b)
        {
            a = PlaceId.Kharun;
            b = PlaceId.Kharun;
            if (string.IsNullOrEmpty(road))
                return false;
            int dash = road.IndexOf('-');
            if (dash <= 0 || dash >= road.Length - 1)
                return false;
            return Enum.TryParse(road.Substring(0, dash), false, out a)
                && Enum.TryParse(road.Substring(dash + 1), false, out b);
        }

        static bool HasTransition(PlaceId from, PlaceId to, string fromTerrain, string toTerrain, Func<string, bool> hasFlag, Func<string, bool> cargoOk, HashSet<string> drawn, int mountTier)
        {
            for (int i = 0; i < cards.Count; i++)
            {
                EncounterCard card = cards[i];
                if (!string.Equals(card.status, "live", StringComparison.OrdinalIgnoreCase))
                    continue;
                TravelDraw draw = card.draw;
                if (draw == null || !string.Equals(draw.trigger, "biome", StringComparison.OrdinalIgnoreCase))
                    continue;
                if (draw.transitions == null || draw.transitions.Length == 0)
                    continue;
                if (drawn != null && drawn.Contains(card.id))
                    continue;
                if (!TransitionOk(draw, fromTerrain, toTerrain))
                    continue;
                if (!RoadOk(draw.requireRoads, from, to))
                    continue;
                if (!string.IsNullOrEmpty(draw.requireFlag) && (hasFlag == null || !hasFlag(draw.requireFlag)))
                    continue;
                if (!string.IsNullOrEmpty(draw.blockFlag) && hasFlag != null && hasFlag(draw.blockFlag))
                    continue;
                if (!CargoOk(draw.requiresCargoTypes, cargoOk))
                    continue;
                if (!EncounterCards.MountFits(card.mountTier, mountTier))
                    continue;
                return true;
            }

            return false;
        }

        static bool TransitionOk(TravelDraw draw, string fromTerrain, string toTerrain)
        {
            if (draw.transitions == null)
                return false;
            for (int i = 0; i < draw.transitions.Length; i++)
            {
                TravelTransition pair = draw.transitions[i];
                if (pair == null)
                    continue;
                if (string.Equals(pair.from, fromTerrain, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(pair.to, toTerrain, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        static bool Locate(PlaceId from, PlaceId to, float fraction, out string terrain, out string near, out string[] places)
        {
            terrain = "";
            near = "";
            places = null;
            TravelSegmentsFile.Segment[] order = Ordered(from, to);
            if (order == null || order.Length == 0)
                return false;
            if (fraction < 0f)
                fraction = 0f;
            if (fraction > 1f)
                fraction = 1f;
            float acc = 0f;
            for (int i = 0; i < order.Length; i++)
            {
                TravelSegmentsFile.Segment segment = order[i];
                if (segment == null)
                    continue;
                acc += segment.sharePercent / 100f;
                if (fraction < acc - 0.0000001f || i == order.Length - 1)
                {
                    terrain = segment.terrain ?? "";
                    near = segment.near ?? "";
                    places = segment.nearPlaces;
                    return true;
                }
            }

            return false;
        }

        static TravelSegmentsFile.Segment[] Ordered(PlaceId from, PlaceId to)
        {
            EnsureLoaded();
            if (segments == null || segments.routes == null)
                return null;
            string left = from.ToString();
            string right = to.ToString();
            for (int i = 0; i < segments.routes.Length; i++)
            {
                TravelSegmentsFile.Route route = segments.routes[i];
                if (route == null || !route.travelScene || route.segments == null || route.segments.Length == 0)
                    continue;
                bool forward = Same(route.from, left) && Same(route.to, right);
                bool back = Same(route.from, right) && Same(route.to, left);
                if (!forward && !back)
                    continue;
                if (forward)
                    return route.segments;
                var copy = new TravelSegmentsFile.Segment[route.segments.Length];
                for (int s = 0; s < copy.Length; s++)
                    copy[s] = route.segments[route.segments.Length - 1 - s];
                return copy;
            }

            return null;
        }

        static bool Same(string road, string place)
        {
            return string.Equals(road, place, StringComparison.OrdinalIgnoreCase);
        }

        static int RowShift(string group, string key)
        {
            TravelOddsRow row = Row(group, key);
            return row == null ? 0 : row.badShift;
        }

        static TravelOddsRow Row(string group, string key)
        {
            if (odds == null || odds.rows == null || string.IsNullOrEmpty(key))
                return null;
            for (int i = 0; i < odds.rows.Length; i++)
            {
                TravelOddsRow row = odds.rows[i];
                if (row == null)
                    continue;
                if (string.Equals(row.group, group, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(row.key, key, StringComparison.OrdinalIgnoreCase))
                    return row;
            }

            return null;
        }

        static T Read<T>(string file) where T : class
        {
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "data", "config", file));
            if (!File.Exists(path))
                throw new FileNotFoundException(file + " was not found.", path);
            string text = File.ReadAllText(path);
            if (!string.IsNullOrEmpty(text) && text[0] == '\uFEFF')
                text = text.Substring(1);
            return JsonUtility.FromJson<T>(text);
        }

        [Serializable]
        class TravelEventsFile
        {
            public int schemaVersion;
            public EncounterCard[] events;
        }

        [Serializable]
        class TravelOddsFile
        {
            public int schemaVersion;
            public float weatherFlipOdds;
            public float biomeChangeOdds;
            public float transitionShare;
            public float rivalMeetingOdds;
            public int badShiftCap;
            public TravelOddsRow[] rows;
        }

        [Serializable]
        class TravelOddsRow
        {
            public string group;
            public string key;
            public float odds;
            public int badShift;
        }
    }
}
