using System;

namespace Caravans.Play
{
    [Serializable]
    public class ClimateFile
    {
        public int schemaVersion;
        public float forecastAccuracy;
        public float forecastLikelyHours;
        public float lightChance;
        public float heavyChance;
        public float lightScale;
        public float heavyScale;
        public float clearFloor;
        public float hotHeat;
        public float windyWind;
        public float windySandstorm;
        public float coolFog;
        public float coolHeat;
        public int hotMonths;
        public int windyMonths;
        public ClimateBiome[] biomes;
    }
}
