using System;
using UnityEngine;

namespace Caravans.Play
{
    public static class Climate
    {
        public const int KindCount = 5;

        public static void Odds(string biome, int day, float[] dest)
        {
            if (dest == null || dest.Length < KindCount)
                throw new ArgumentException("Climate odds need five slots.");
            ClimateFile file = GameConfig.Climate;
            ClimateBiome row = Find(file, biome);
            dest[0] = row != null ? row.clear : 20f;
            dest[1] = row != null ? row.heat : 20f;
            dest[2] = row != null ? row.wind : 20f;
            dest[3] = row != null ? row.sandstorm : 20f;
            dest[4] = row != null ? row.fog : 20f;
            ApplySeason(file, day, dest);
            Renormalise(dest);
            FloorClear(file, dest);
        }

        public static WeatherKind Roll(string biome, int day, RunRandom random, out bool heavy)
        {
            float[] odds = new float[KindCount];
            Odds(biome, day, odds);
            WeatherKind kind = Pick(odds, random, WeatherKind.Clear, false);
            heavy = kind != WeatherKind.Clear && random != null && random.NextDouble() >= GameConfig.Climate.lightChance;
            if (kind == WeatherKind.Clear)
                heavy = false;
            return kind;
        }

        public static WeatherKind Forecast(WeatherKind actual, string biome, int day, RunRandom random)
        {
            ClimateFile file = GameConfig.Climate;
            if (random == null || random.NextDouble() < file.forecastAccuracy)
                return actual;
            float[] odds = new float[KindCount];
            Odds(biome, day, odds);
            odds[(int)actual] = 0f;
            Renormalise(odds);
            return Pick(odds, random, actual == WeatherKind.Clear ? WeatherKind.Heat : WeatherKind.Clear, true);
        }

        public static float SeverityScale(bool heavy)
        {
            ClimateFile file = GameConfig.Climate;
            return heavy ? file.heavyScale : file.lightScale;
        }

        public static float ScaleExtra(float factor, bool heavy)
        {
            if (factor <= 1f)
                return factor;
            return 1f + (factor - 1f) * SeverityScale(heavy);
        }

        public static string SeasonName(int day)
        {
            ClimateFile file = GameConfig.Climate;
            int month = MonthIndex(day);
            int hot = file != null ? file.hotMonths : 3;
            int windy = file != null ? file.windyMonths : 3;
            if (month < hot)
                return "Hot";
            if (month < hot + windy)
                return "Windy";
            return "Cool";
        }

        public static string Name(WeatherKind kind)
        {
            switch (kind)
            {
                case WeatherKind.Heat:
                    return "Heat";
                case WeatherKind.Wind:
                    return "Wind";
                case WeatherKind.Sandstorm:
                    return "Sandstorm";
                case WeatherKind.Fog:
                    return "Fog";
                default:
                    return "Clear";
            }
        }

        static ClimateBiome Find(ClimateFile file, string biome)
        {
            if (file == null || file.biomes == null || string.IsNullOrEmpty(biome))
                return null;
            for (int i = 0; i < file.biomes.Length; i++)
            {
                ClimateBiome row = file.biomes[i];
                if (row != null && string.Equals(row.biome, biome, StringComparison.OrdinalIgnoreCase))
                    return row;
            }

            return file.biomes.Length > 0 ? file.biomes[0] : null;
        }

        static void ApplySeason(ClimateFile file, int day, float[] odds)
        {
            int month = MonthIndex(day);
            if (month < file.hotMonths)
            {
                odds[1] *= file.hotHeat;
                return;
            }

            if (month < file.hotMonths + file.windyMonths)
            {
                odds[2] *= file.windyWind;
                odds[3] *= file.windySandstorm;
                return;
            }

            odds[4] *= file.coolFog;
            odds[1] *= file.coolHeat;
        }

        static void FloorClear(ClimateFile file, float[] odds)
        {
            float floor = file.clearFloor;
            if (floor < 0f)
                floor = 0f;
            if (floor > 100f)
                floor = 100f;
            if (odds[0] + 0.0001f >= floor)
                return;
            float rest = odds[1] + odds[2] + odds[3] + odds[4];
            odds[0] = floor;
            float keep = 100f - floor;
            if (rest <= 0.0001f)
            {
                odds[1] = 0f;
                odds[2] = 0f;
                odds[3] = 0f;
                odds[4] = 0f;
                return;
            }

            float scale = keep / rest;
            odds[1] *= scale;
            odds[2] *= scale;
            odds[3] *= scale;
            odds[4] *= scale;
        }

        static void Renormalise(float[] odds)
        {
            float sum = 0f;
            for (int i = 0; i < KindCount; i++)
            {
                if (odds[i] < 0f)
                    odds[i] = 0f;
                sum += odds[i];
            }

            if (sum <= 0.0001f)
            {
                odds[0] = 100f;
                for (int i = 1; i < KindCount; i++)
                    odds[i] = 0f;
                return;
            }

            float scale = 100f / sum;
            for (int i = 0; i < KindCount; i++)
                odds[i] *= scale;
        }

        static WeatherKind Pick(float[] odds, RunRandom random, WeatherKind fallback, bool allowZero)
        {
            float sum = 0f;
            for (int i = 0; i < KindCount; i++)
                sum += odds[i];
            if (sum <= 0.0001f)
                return fallback;
            double roll = (random != null ? random.NextDouble() : 0.0) * sum;
            float acc = 0f;
            for (int i = 0; i < KindCount; i++)
            {
                acc += odds[i];
                if (roll < acc || (allowZero && i == KindCount - 1))
                    return (WeatherKind)i;
            }

            return (WeatherKind)(KindCount - 1);
        }

        static int MonthIndex(int day)
        {
            if (day < 1)
                day = 1;
            return ((day - 1) % 240) / 30;
        }
    }
}
