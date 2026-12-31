using System.Globalization;
using UnityEngine;

namespace Caravans.Play
{
    public sealed partial class CaravanSession
    {
        const int MaxRoadSegments = 3;

        struct RoadOutlook
        {
            public PlaceId Dest;
            public int Segments;
            public WeatherKind Kind0;
            public WeatherKind Kind1;
            public WeatherKind Kind2;
            public bool Heavy0;
            public bool Heavy1;
            public bool Heavy2;
            public WeatherKind Forecast;
        }

        readonly RoadOutlook[] outlooks = new RoadOutlook[8];
        int outlookCount;
        readonly WeatherKind[] legKinds = new WeatherKind[MaxRoadSegments];
        readonly bool[] legHeavies = new bool[MaxRoadSegments];
        int legSegments;
        int weatherSegment;
        bool pinClearWeather;
        float trailerStormHour = -1f;
        bool trailerStormHeavy;

        public bool LegHeavy { get; private set; }

        public WeatherKind WeatherAt(Vector2 topLeft)
        {
            if (Traveling)
                return LegWeather;
            return WeatherKind.Clear;
        }

        public WeatherKind WeatherAlongRoad()
        {
            if (Traveling)
                return LegWeather;
            return WeatherKind.Clear;
        }

        public WeatherKind WeatherForecast(PlaceId dest)
        {
            if (Traveling)
                return LegWeather;
            RoadOutlook row;
            if (TryOutlook(dest, out row))
                return row.Kind0;
            return WeatherKind.Clear;
        }

        public WeatherKind PredictedWeather(PlaceId dest)
        {
            RoadOutlook row;
            if (TryOutlook(dest, out row))
                return row.Forecast;
            return WeatherKind.Clear;
        }

        public string OutlookLine()
        {
            return Describe(WeatherAlongRoad(), "Ahead: ", "The leg takes longer.");
        }

        public string OutlookLine(PlaceId dest)
        {
            return Describe(WeatherForecast(dest), "Ahead: ", "The leg takes longer.");
        }

        public string LegWeatherLine()
        {
            return Describe(LegWeather, "On this leg: ", "It takes longer.");
        }

        public string GatesWeatherLine(PlaceId dest)
        {
            WeatherKind kind = PredictedWeather(dest);
            float hours = ForecastHours(dest, ChosenPace);
            string word = hours + 0.0001f < GameConfig.Climate.forecastLikelyHours ? "likely" : "uncertain";
            return "Forecast: " + Climate.Name(kind).ToLowerInvariant() + " " + word;
        }

        public string GatesChangeLine(PlaceId dest)
        {
            PlaceId from = Traveling ? travelFrom : Dock;
            if (TravelEvents.SegmentCount(from, dest) < 3)
                return string.Empty;
            string mid = TravelEvents.SegmentTerrain(from, dest, 1);
            if (string.IsNullOrEmpty(mid))
                return string.Empty;
            return "It may change once you reach the " + mid + ".";
        }

        public string GatesTravelLine(PlaceId dest)
        {
            float hours = ForecastHours(dest, ChosenPace);
            if (hours <= 0.0001f)
                return "Travel time: at once";
            if (hours < EconomyRates.DayHours)
            {
                int whole = Mathf.Max(1, Mathf.RoundToInt(hours));
                return "Travel time: about " + whole + (whole == 1 ? " hour" : " hours");
            }

            int days = Mathf.Max(1, Mathf.RoundToInt(hours / EconomyRates.DayHours));
            return "Travel time: about " + days + (days == 1 ? " day" : " days");
        }

        public string GatesRationTip(PlaceId dest)
        {
            SupplyForecast forecast = ForecastRoad(dest, ChosenPace);
            int need = Mathf.Max(0, Mathf.RoundToInt(forecast.RationNeed));
            int carry = Mathf.Max(0, Mathf.RoundToInt(forecast.SupplyRations));
            return "Rations: about " + need + " kg for this leg. You carry " + carry + " kg.";
        }

        public string GatesWeatherTip(PlaceId dest)
        {
            WeatherKind kind = PredictedWeather(dest);
            string line = HurtLine(kind);
            string carried = CarriedHurt(kind);
            if (string.IsNullOrEmpty(carried))
                return line;
            return line + " You carry " + carried + ".";
        }

        public float VisionRadius()
        {
            return TravelScale.VisionRadius(Hour, WeatherAt(CaravanPoint));
        }

        internal void DebugSetWeather(WeatherKind kind, bool heavy)
        {
            if (!Traveling)
                return;
            ApplyLegWeather(kind, heavy && kind != WeatherKind.Clear);
            CatchWeather();
            Touch();
        }

        internal void DebugRerollWeather()
        {
            if (!Traveling)
                return;
            string biome = CurrentLegBiome();
            bool heavy;
            WeatherKind kind = Climate.Roll(biome, Day, weatherRandom, out heavy);
            ApplyLegWeather(kind, heavy);
            CatchWeather();
            Touch();
        }

        internal void DebugRerollForecasts()
        {
            if (Traveling)
                return;
            for (int i = 0; i < outlookCount; i++)
            {
                RoadOutlook row = outlooks[i];
                string biome = TravelEvents.SegmentTerrain(Dock, row.Dest, 0);
                row.Forecast = Climate.Forecast(row.Kind0, biome, Day, weatherRandom);
                outlooks[i] = row;
            }

            Touch();
        }

        void RollDockWeather()
        {
            if (pinClearWeather)
            {
                PinClearOutlooks();
                return;
            }

            outlookCount = 0;
            System.Collections.Generic.IReadOnlyList<PlaceId> roads = RoadsOut();
            for (int i = 0; i < roads.Count && outlookCount < outlooks.Length; i++)
                outlooks[outlookCount++] = RollOutlook(Dock, roads[i]);
        }

        void PinClearOutlooks()
        {
            pinClearWeather = true;
            outlookCount = 0;
            System.Collections.Generic.IReadOnlyList<PlaceId> roads = RoadsOut();
            for (int i = 0; i < roads.Count && outlookCount < outlooks.Length; i++)
            {
                PlaceId dest = roads[i];
                int segments = TravelEvents.SegmentCount(Dock, dest);
                if (segments > MaxRoadSegments)
                    segments = MaxRoadSegments;
                outlooks[outlookCount++] = new RoadOutlook
                {
                    Dest = dest,
                    Segments = segments,
                    Kind0 = WeatherKind.Clear,
                    Kind1 = WeatherKind.Clear,
                    Kind2 = WeatherKind.Clear,
                    Forecast = WeatherKind.Clear
                };
            }
        }

        RoadOutlook RollOutlook(PlaceId from, PlaceId dest)
        {
            int segments = TravelEvents.SegmentCount(from, dest);
            if (segments < 1)
                segments = 1;
            if (segments > MaxRoadSegments)
                segments = MaxRoadSegments;
            var row = new RoadOutlook { Dest = dest, Segments = segments };
            for (int s = 0; s < segments; s++)
            {
                bool heavy;
                WeatherKind kind = Climate.Roll(TravelEvents.SegmentTerrain(from, dest, s), Day, weatherRandom, out heavy);
                SetOutlookSegment(ref row, s, kind, heavy);
            }

            string first = TravelEvents.SegmentTerrain(from, dest, 0);
            row.Forecast = Climate.Forecast(row.Kind0, first, Day, weatherRandom);
            return row;
        }

        void BeginLegWeather(PlaceId dest)
        {
            trailerStormHour = -1f;
            RoadOutlook row;
            if (!TryOutlook(dest, out row))
                row = RollOutlook(Dock, dest);
            legSegments = row.Segments;
            for (int s = 0; s < MaxRoadSegments; s++)
            {
                WeatherKind kind;
                bool heavy;
                GetOutlookSegment(row, s, out kind, out heavy);
                legKinds[s] = kind;
                legHeavies[s] = heavy;
            }

            weatherSegment = 0;
            ApplyLegWeather(legKinds[0], legHeavies[0]);
        }

        void BeginMapLegWeather()
        {
            trailerStormHour = -1f;
            bool heavy = false;
            WeatherKind kind = pinClearWeather
                ? WeatherKind.Clear
                : Climate.Roll("Badlands", Day, weatherRandom, out heavy);
            legSegments = 1;
            legKinds[0] = kind;
            legHeavies[0] = heavy;
            weatherSegment = 0;
            ApplyLegWeather(kind, heavy);
        }

        void CatchLegWeather()
        {
            if (!Traveling || mapLeg != MapLegKind.None)
                return;
            int now = TravelEvents.SegmentIndex(travelFrom, travelTo, LegProgress);
            if (now == weatherSegment)
                return;
            if (now < 0)
                now = 0;
            if (now >= legSegments)
                now = legSegments - 1;
            weatherSegment = now;
            ApplyLegWeather(legKinds[now], legHeavies[now]);
        }

        void CatchTrailerStorm()
        {
            if (trailerStormHour < 0f || !Traveling)
                return;
            if (LegTravelHours + 0.0001f < trailerStormHour)
                return;
            trailerStormHour = -1f;
            ApplyLegWeather(WeatherKind.Sandstorm, trailerStormHeavy);
            int n = legSegments;
            if (n < 1)
                n = 1;
            if (n > MaxRoadSegments)
                n = MaxRoadSegments;
            for (int s = 0; s < n; s++)
            {
                legKinds[s] = WeatherKind.Sandstorm;
                legHeavies[s] = trailerStormHeavy;
            }
        }

        float HoursUntilLegWeather()
        {
            if (mapLeg != MapLegKind.None || !TravelEvents.HasChart(travelFrom, travelTo))
                return float.PositiveInfinity;
            int here = TravelEvents.SegmentIndex(travelFrom, travelTo, LegProgress);
            if (here != weatherSegment)
                return 0f;
            int now = weatherSegment;
            if (now + 1 >= legSegments)
                return float.PositiveInfinity;
            return HoursUntilSegment(now + 1);
        }

        WeatherKind WeatherOnLeg(float fraction)
        {
            if (!Traveling)
                return WeatherKind.Clear;
            if (mapLeg != MapLegKind.None || legSegments <= 1)
                return LegWeather;
            int index = TravelEvents.SegmentIndex(travelFrom, travelTo, fraction);
            if (index < 0)
                index = 0;
            if (index >= legSegments)
                index = legSegments - 1;
            return legKinds[index];
        }

        bool HeavyOnLeg(float fraction)
        {
            if (!Traveling)
                return false;
            if (mapLeg != MapLegKind.None || legSegments <= 1)
                return LegHeavy;
            int index = TravelEvents.SegmentIndex(travelFrom, travelTo, fraction);
            if (index < 0)
                index = 0;
            if (index >= legSegments)
                index = legSegments - 1;
            return legHeavies[index] && legKinds[index] != WeatherKind.Clear;
        }

        float HoursUntilSegment(int segment)
        {
            float start = 0f;
            for (int i = 0; i < segment; i++)
                start += TravelEvents.SegmentShare(travelFrom, travelTo, i);
            if (LegProgress + 0.0000001f >= start)
                return 0f;
            float distance = (start - LegProgress) * edgeLength;
            return HoursForDistance(distance);
        }

        float HoursUntilTrailerStorm()
        {
            if (trailerStormHour < 0f)
                return float.PositiveInfinity;
            float left = trailerStormHour - LegTravelHours;
            return left < 0f ? 0f : left;
        }

        void ApplyLegWeather(WeatherKind kind, bool heavy)
        {
            LegWeather = kind;
            LegHeavy = heavy && kind != WeatherKind.Clear;
            LegScale = TravelScale.TimeScale(LegWeather, LegHeavy);
            if (weatherSegment >= 0 && weatherSegment < MaxRoadSegments)
            {
                legKinds[weatherSegment] = LegWeather;
                legHeavies[weatherSegment] = LegHeavy;
            }
        }

        void RestoreSavedLegWeather(RunSave save)
        {
            bool missing = save == null || !save.legWeatherSet;
            int weather = save == null ? 0 : save.legWeather;
            bool heavy = save != null && save.legHeavy;
            RestoreLegWeather(weather, heavy, missing);
            if (save == null || missing)
                return;
            if (save.legSegments > 0)
            {
                legSegments = save.legSegments > MaxRoadSegments ? MaxRoadSegments : save.legSegments;
                weatherSegment = save.weatherSegment;
                if (weatherSegment < 0)
                    weatherSegment = 0;
                if (weatherSegment >= legSegments)
                    weatherSegment = legSegments - 1;
                legKinds[0] = ClampWeather(save.legKind0);
                legKinds[1] = ClampWeather(save.legKind1);
                legKinds[2] = ClampWeather(save.legKind2);
                legHeavies[0] = save.legHeavy0;
                legHeavies[1] = save.legHeavy1;
                legHeavies[2] = save.legHeavy2;
                ApplyLegWeather(LegWeather, LegHeavy);
            }

            trailerStormHour = save.trailerStormHour;
            LegScale = save.legScale > 0.000001f ? save.legScale : TravelScale.TimeScale(LegWeather, LegHeavy);
        }

        static WeatherKind ClampWeather(int weather)
        {
            if (weather < 0 || weather > (int)WeatherKind.Fog)
                return WeatherKind.Clear;
            return (WeatherKind)weather;
        }

        void RestoreLegWeather(int weather, bool heavy, bool missing)
        {
            if (missing || weather < 0 || weather > (int)WeatherKind.Fog)
            {
                bool rolledHeavy;
                WeatherKind kind = Climate.Roll(CurrentLegBiome(), Day, weatherRandom, out rolledHeavy);
                ApplyLegWeather(kind, rolledHeavy);
                RollRemainingSegments();
                return;
            }

            ApplyLegWeather((WeatherKind)weather, heavy);
            if (legSegments <= 0)
                RollRemainingSegments();
        }

        void RollRemainingSegments()
        {
            PlaceId from = travelFrom;
            PlaceId to = travelTo;
            int segments = mapLeg != MapLegKind.None ? 1 : TravelEvents.SegmentCount(from, to);
            if (segments < 1)
                segments = 1;
            if (segments > MaxRoadSegments)
                segments = MaxRoadSegments;
            legSegments = segments;
            weatherSegment = mapLeg != MapLegKind.None ? 0 : TravelEvents.SegmentIndex(from, to, LegProgress);
            for (int s = 0; s < segments; s++)
            {
                if (s == weatherSegment)
                {
                    legKinds[s] = LegWeather;
                    legHeavies[s] = LegHeavy;
                    continue;
                }

                bool heavy;
                string biome = mapLeg != MapLegKind.None ? "Badlands" : TravelEvents.SegmentTerrain(from, to, s);
                legKinds[s] = Climate.Roll(biome, Day, weatherRandom, out heavy);
                legHeavies[s] = heavy;
            }
        }

        float RoadHours(PlaceId from, PlaceId to, RoadPace pace)
        {
            float speed = Mathf.Max(0.01f, MoveSpeed(pace));
            float hours = RoadGraph.Hours(from, to);
            if (hours <= 0.0001f)
                return 0f;
            RoadOutlook row;
            if (!Traveling && TryOutlook(to, out row) && from == Dock)
                return hours * OutlookScale(row) / speed;
            if (Traveling && from == travelFrom && to == travelTo)
                return hours * RemainingScale() / speed;
            return hours * TravelScale.TimeScale(WeatherForecast(to), false) / speed;
        }

        float OutlookScale(RoadOutlook row)
        {
            float scale = 0f;
            int segments = row.Segments < 1 ? 1 : row.Segments;
            for (int s = 0; s < segments; s++)
            {
                WeatherKind kind;
                bool heavy;
                GetOutlookSegment(row, s, out kind, out heavy);
                float share = TravelEvents.SegmentShare(Dock, row.Dest, s);
                scale += share * TravelScale.TimeScale(kind, heavy);
            }

            return scale <= 0.0001f ? 1f : scale;
        }

        float RemainingScale()
        {
            if (legSegments <= 1)
                return Mathf.Max(0.01f, LegScale);
            float left = 1f - LegProgress;
            if (left <= 0.0001f)
                return Mathf.Max(0.01f, LegScale);
            float acc = 0f;
            float weighted = 0f;
            float start = 0f;
            for (int s = 0; s < legSegments; s++)
            {
                float share = TravelEvents.SegmentShare(travelFrom, travelTo, s);
                float end = start + share;
                float from = LegProgress > start ? LegProgress : start;
                float to = end;
                if (to > from)
                {
                    float piece = to - from;
                    weighted += piece * TravelScale.TimeScale(legKinds[s], legHeavies[s]);
                    acc += piece;
                }

                start = end;
            }

            if (acc <= 0.0001f)
                return Mathf.Max(0.01f, LegScale);
            return weighted / acc;
        }

        bool TryOutlook(PlaceId dest, out RoadOutlook row)
        {
            for (int i = 0; i < outlookCount; i++)
            {
                if (outlooks[i].Dest == dest)
                {
                    row = outlooks[i];
                    return true;
                }
            }

            row = default;
            return false;
        }

        string CurrentLegBiome()
        {
            if (mapLeg != MapLegKind.None)
                return "Badlands";
            string biome = RoadBiome(LegProgress);
            if (!string.IsNullOrEmpty(biome))
                return biome;
            return TravelEvents.SegmentTerrain(travelFrom, travelTo, 0);
        }

        static void SetOutlookSegment(ref RoadOutlook row, int segment, WeatherKind kind, bool heavy)
        {
            if (segment <= 0)
            {
                row.Kind0 = kind;
                row.Heavy0 = heavy;
            }
            else if (segment == 1)
            {
                row.Kind1 = kind;
                row.Heavy1 = heavy;
            }
            else
            {
                row.Kind2 = kind;
                row.Heavy2 = heavy;
            }
        }

        static void GetOutlookSegment(RoadOutlook row, int segment, out WeatherKind kind, out bool heavy)
        {
            if (segment <= 0)
            {
                kind = row.Kind0;
                heavy = row.Heavy0;
            }
            else if (segment == 1)
            {
                kind = row.Kind1;
                heavy = row.Heavy1;
            }
            else
            {
                kind = row.Kind2;
                heavy = row.Heavy2;
            }
        }

        static string HurtLine(WeatherKind kind)
        {
            string name = Climate.Name(kind);
            var parts = new System.Collections.Generic.List<string>();
            AddHurt(parts, "Spoils", kind);
            AddHurt(parts, "Cracks", kind);
            AddHurt(parts, "Fouls", kind);
            AddHurt(parts, "Damp", kind);
            if (parts.Count == 0)
                return name + " does not hurt cargo.";
            if (parts.Count == 1)
                return name + " hurts " + parts[0] + ".";
            string text = name + " hurts " + parts[0];
            for (int i = 1; i < parts.Count; i++)
            {
                if (i == parts.Count - 1)
                    text += " and " + parts[i];
                else
                    text += ", " + parts[i];
            }

            return text + ".";
        }

        static void AddHurt(System.Collections.Generic.List<string> parts, string type, WeatherKind kind)
        {
            float rate = WeatherFactor(type, kind);
            if (rate <= 0.0000001f)
                return;
            parts.Add(type + " goods");
        }

        string CarriedHurt(WeatherKind kind)
        {
            var names = new System.Collections.Generic.List<string>();
            for (int g = 0; g < WorldIds.GoodCount; g++)
            {
                GoodId id = (GoodId)g;
                if (CargoOf(id) <= 0)
                    continue;
                string type = EconomyCatalog.DecayTypeOf(id).ToString();
                if (WeatherFactor(type, kind) <= 0.0000001f)
                    continue;
                names.Add(GoodName(id));
            }

            if (names.Count == 0)
                return string.Empty;
            string text = names[0];
            for (int i = 1; i < names.Count; i++)
            {
                if (i == names.Count - 1)
                    text += " and " + names[i];
                else
                    text += ", " + names[i];
            }

            return text;
        }

        static float WeatherFactor(string type, WeatherKind kind)
        {
            DecayFile file = GameConfig.Decay;
            if (file == null || file.rows == null)
                return 0f;
            string key = type + "|" + kind;
            for (int i = 0; i < file.rows.Length; i++)
            {
                DecayRow row = file.rows[i];
                if (row != null && row.group == "weather" && row.key == key)
                    return row.value;
            }

            return 0f;
        }

        static string FactorLabel(float factor)
        {
            if (Mathf.Abs(factor - Mathf.Round(factor)) < 0.05f)
                return Mathf.RoundToInt(factor).ToString(CultureInfo.InvariantCulture);
            return factor.ToString("0.#", CultureInfo.InvariantCulture);
        }

        static string Describe(WeatherKind kind, string lead, string longer)
        {
            switch (kind)
            {
                case WeatherKind.Heat:
                    return lead + "heat. " + longer;
                case WeatherKind.Wind:
                    return lead + "wind. " + longer;
                case WeatherKind.Sandstorm:
                    return lead + "sandstorm. " + longer;
                case WeatherKind.Fog:
                    return lead + "fog. " + longer;
                default:
                    return lead + "clear.";
            }
        }

        void RollNpcRoadWeather(NpcCaravan npc)
        {
            int segments = TravelEvents.SegmentCount(npc.From, npc.To);
            if (segments < 1)
                segments = 1;
            if (segments > MaxRoadSegments)
                segments = MaxRoadSegments;
            npc.WeatherSegs = segments;
            npc.WeatherSeg = 0;
            npc.WeatherSet = true;
            for (int s = 0; s < MaxRoadSegments; s++)
            {
                if (s >= segments || pinClearWeather || npcWeatherRandom == null)
                {
                    npc.WeatherKinds[s] = WeatherKind.Clear;
                    npc.WeatherHeavies[s] = false;
                    continue;
                }

                bool heavy;
                string biome = TravelEvents.SegmentTerrain(npc.From, npc.To, s);
                npc.WeatherKinds[s] = Climate.Roll(biome, Day, npcWeatherRandom, out heavy);
                npc.WeatherHeavies[s] = heavy && npc.WeatherKinds[s] != WeatherKind.Clear;
            }
        }

        void CatchNpcWeather(NpcCaravan npc)
        {
            if (!npc.WeatherSet)
                RollNpcRoadWeather(npc);
            float progress = npc.EdgeLength <= 0.000001f ? 0f : npc.Distance / npc.EdgeLength;
            int now = TravelEvents.SegmentIndex(npc.From, npc.To, progress);
            if (now < 0)
                now = 0;
            if (npc.WeatherSegs > 0 && now >= npc.WeatherSegs)
                now = npc.WeatherSegs - 1;
            if (now >= MaxRoadSegments)
                now = MaxRoadSegments - 1;
            npc.WeatherSeg = now;
        }

        float NpcLegScale(NpcCaravan npc)
        {
            if (pinClearWeather || !npc.WeatherSet)
                return 1f;
            int seg = npc.WeatherSeg;
            if (seg < 0)
                seg = 0;
            if (seg >= MaxRoadSegments)
                seg = MaxRoadSegments - 1;
            return Mathf.Max(0.01f, TravelScale.TimeScale(npc.WeatherKinds[seg], npc.WeatherHeavies[seg]));
        }
    }
}
