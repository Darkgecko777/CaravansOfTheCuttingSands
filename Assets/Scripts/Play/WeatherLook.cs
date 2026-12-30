using Caravans.FrontDoor;
using UnityEngine;

namespace Caravans.Play
{
    public static class WeatherLook
    {
        public struct Weights
        {
            public float Heat;
            public float Wind;
            public float Sandstorm;
            public float Fog;
        }

        struct Palette
        {
            public Color SandstormGrade;
            public Color HeatGrade;
            public Color WindGrade;
            public Color FogGrade;
            public float SandstormGradeStrength;
            public float HeatGradeStrength;
            public float WindGradeStrength;
            public float FogGradeStrength;
            public Color SandstormHaze;
            public Color HeatHaze;
            public Color WindHaze;
            public Color FogHaze;
            public float SandstormHazeAlpha;
            public float HeatHazeAlpha;
            public float WindHazeAlpha;
            public float FogHazeAlpha;
            public float HazeCenterRatio;
            public Color MassSandstorm;
            public Color MassHeat;
            public Color MassWind;
            public Color MassFog;
            public float MassSandstormAlpha;
            public float MassHeatAlpha;
            public float MassWindAlpha;
            public float MassFogAlpha;
            public float FogBankNearSpeed;
            public float FogBankMidSpeed;
            public float FogBankFarSpeed;
            public float MassCore;
            public float NoiseScale;
            public float NoiseStrength;
            public Color RoadStormSky;
            public float RoadStormSkyAlpha;
            public Color RoadStormHaze;
            public float RoadStormHazeAlpha;
            public float RoadStormGroundKeep;
            public float RoadStormGustFloor;
            public Color RoadGrain;
            public float RoadWindGrainFade;
            public float RoadFogHazeAlpha;
            public float RoadFogBankAlpha;
            public float RoadFogFigureTint;
            public float RoadFogFarTint;
            public float RoadStormFigureTint;
            public float RoadStormFarTint;
            public float FogPulseSeconds;
            public float FogPulseMin;
            public float FogPulseMax;
        }

        static bool ready;
        static Palette palette;

        public static void Validate(WeatherLookFile file)
        {
            if (file == null)
                throw new System.InvalidOperationException("weather_look.json did not parse.");
            if (file.schemaVersion != 1)
                throw new System.InvalidOperationException("weather_look.json schemaVersion must be 1.");

            Range(file.fadeSeconds, 0.5f, 1f, "fadeSeconds");
            Range(file.sandstormHazeAlpha, 0f, 0.6f, "sandstormHazeAlpha");
            Range(file.heatHazeAlpha, 0f, 0.6f, "heatHazeAlpha");
            Range(file.windHazeAlpha, 0f, 0.6f, "windHazeAlpha");
            Range(file.fogHazeAlpha, 0f, 0.6f, "fogHazeAlpha");
            Range(file.massSandstormAlpha, 0f, 0.45f, "massSandstormAlpha");
            Range(file.massHeatAlpha, 0f, 0.45f, "massHeatAlpha");
            Range(file.massWindAlpha, 0f, 0.45f, "massWindAlpha");
            Range(file.massFogAlpha, 0f, 0.45f, "massFogAlpha");
            Range(file.fogBankNearSpeed, 0.01f, 0.5f, "fogBankNearSpeed");
            Range(file.fogBankMidSpeed, 0.01f, 0.5f, "fogBankMidSpeed");
            Range(file.fogBankFarSpeed, 0.01f, 0.5f, "fogBankFarSpeed");
            Range(file.sandstormGradeStrength, 0f, 1f, "sandstormGradeStrength");
            Range(file.heatGradeStrength, 0f, 1f, "heatGradeStrength");
            Range(file.windGradeStrength, 0f, 1f, "windGradeStrength");
            Range(file.fogGradeStrength, 0f, 1f, "fogGradeStrength");
            Range(file.noiseStrength, 0f, 1f, "noiseStrength");
            Range(file.roadStormSkyAlpha, 0f, 0.9f, "roadStormSkyAlpha");
            Range(file.roadStormHazeAlpha, 0f, 0.8f, "roadStormHazeAlpha");
            Range(file.roadStormGroundKeep, 0f, 1f, "roadStormGroundKeep");
            Range(file.roadStormGustFloor, 0.2f, 1f, "roadStormGustFloor");
            Range(file.roadWindGrainFade, 0f, 1f, "roadWindGrainFade");
            Range(file.roadFogHazeAlpha, 0f, 0.6f, "roadFogHazeAlpha");
            Range(file.roadFogBankAlpha, 0f, 0.7f, "roadFogBankAlpha");
            Range(file.roadFogFigureTint, 0.35f, 0.45f, "roadFogFigureTint");
            Range(file.roadFogFarTint, file.roadFogFigureTint, 0.55f, "roadFogFarTint");
            Range(file.roadStormFigureTint, 0.12f, 0.30f, "roadStormFigureTint");
            Range(file.roadStormFarTint, file.roadStormFigureTint, 0.36f, "roadStormFarTint");
            Range(file.fogPulseSeconds, 20f, 120f, "fogPulseSeconds");
            Range(file.fogPulseMin, 0.2f, 1f, "fogPulseMin");
            Range(file.fogPulseMax, file.fogPulseMin, 1f, "fogPulseMax");

            float largestHaze = file.sandstormHazeAlpha;
            if (file.heatHazeAlpha > largestHaze)
                largestHaze = file.heatHazeAlpha;
            if (file.windHazeAlpha > largestHaze)
                largestHaze = file.windHazeAlpha;
            if (file.fogHazeAlpha > largestHaze)
                largestHaze = file.fogHazeAlpha;
            if (file.hazeCenterRatio * largestHaze > 0.15f)
                throw new System.InvalidOperationException("weather_look.json hazeCenterRatio exceeds the centre cap.");

            Hex(file.sandstormGrade, "sandstormGrade");
            Hex(file.sandstormHaze, "sandstormHaze");
            Hex(file.heatGrade, "heatGrade");
            Hex(file.heatHaze, "heatHaze");
            Hex(file.windGrade, "windGrade");
            Hex(file.windHaze, "windHaze");
            Hex(file.fogGrade, "fogGrade");
            Hex(file.fogHaze, "fogHaze");
            Hex(file.massSandstorm, "massSandstorm");
            Hex(file.massHeat, "massHeat");
            Hex(file.massWind, "massWind");
            Hex(file.massFog, "massFog");
            Hex(file.roadStormSky, "roadStormSky");
            Hex(file.roadStormHaze, "roadStormHaze");
            Hex(file.roadGrainColour, "roadGrainColour");
        }

        public static WeatherKind Target(bool onRoad, WeatherKind local)
        {
            return onRoad ? local : WeatherKind.Clear;
        }

        public static Weights Snap(WeatherKind target)
        {
            return new Weights
            {
                Heat = target == WeatherKind.Heat ? 1f : 0f,
                Wind = target == WeatherKind.Wind ? 1f : 0f,
                Sandstorm = target == WeatherKind.Sandstorm ? 1f : 0f,
                Fog = target == WeatherKind.Fog ? 1f : 0f
            };
        }

        public static Weights Step(Weights current, WeatherKind target, float dt, float fadeSeconds)
        {
            if (fadeSeconds <= 0f)
                return Snap(target);
            float step = dt / fadeSeconds;
            return new Weights
            {
                Heat = Mathf.MoveTowards(current.Heat, target == WeatherKind.Heat ? 1f : 0f, step),
                Wind = Mathf.MoveTowards(current.Wind, target == WeatherKind.Wind ? 1f : 0f, step),
                Sandstorm = Mathf.MoveTowards(current.Sandstorm, target == WeatherKind.Sandstorm ? 1f : 0f, step),
                Fog = Mathf.MoveTowards(current.Fog, target == WeatherKind.Fog ? 1f : 0f, step)
            };
        }

        public static Color MapGrade(Color sun, Weights weights)
        {
            EnsurePalette();
            Color grade = Color.white;
            grade *= Color.Lerp(Color.white, palette.SandstormGrade, palette.SandstormGradeStrength * weights.Sandstorm);
            grade *= Color.Lerp(Color.white, palette.HeatGrade, palette.HeatGradeStrength * weights.Heat);
            grade *= Color.Lerp(Color.white, palette.WindGrade, palette.WindGradeStrength * weights.Wind);
            grade *= Color.Lerp(Color.white, palette.FogGrade, palette.FogGradeStrength * weights.Fog);
            return sun * grade;
        }

        public static Color HazeColour(Weights weights)
        {
            EnsurePalette();
            float heat = palette.HeatHazeAlpha * weights.Heat;
            float wind = palette.WindHazeAlpha * weights.Wind;
            float storm = palette.SandstormHazeAlpha * weights.Sandstorm;
            float fog = palette.FogHazeAlpha * weights.Fog;
            float sum = heat + wind + storm + fog;
            if (sum <= 0f)
                return new Color(1f, 1f, 1f, 0f);
            Color rgb = (palette.HeatHaze * heat + palette.WindHaze * wind + palette.SandstormHaze * storm + palette.FogHaze * fog) / sum;
            rgb.a = sum > 0.6f ? 0.6f : sum;
            return rgb;
        }

        public static float HazeCenterAlpha(Weights weights)
        {
            EnsurePalette();
            return palette.HazeCenterRatio * HazeColour(weights).a;
        }

        public static Color MassColour(WeatherKind kind)
        {
            EnsurePalette();
            switch (kind)
            {
                case WeatherKind.Heat:
                    return WithAlpha(palette.MassHeat, palette.MassHeatAlpha);
                case WeatherKind.Wind:
                    return WithAlpha(palette.MassWind, palette.MassWindAlpha);
                case WeatherKind.Sandstorm:
                    return WithAlpha(palette.MassSandstorm, palette.MassSandstormAlpha);
                case WeatherKind.Fog:
                    return WithAlpha(palette.MassFog, palette.MassFogAlpha);
                default:
                    return new Color(1f, 1f, 1f, 0f);
            }
        }

        public static float FogBankSpeed(int layer)
        {
            EnsurePalette();
            if (layer <= 0)
                return palette.FogBankNearSpeed;
            if (layer == 1)
                return palette.FogBankMidSpeed;
            return palette.FogBankFarSpeed;
        }

        public static Color FogWashColour()
        {
            EnsurePalette();
            return palette.MassFog;
        }

        public static Color RoadStormSkyColour()
        {
            EnsurePalette();
            return palette.RoadStormSky;
        }

        public static float RoadStormSkyAlpha()
        {
            EnsurePalette();
            return palette.RoadStormSkyAlpha;
        }

        public static Color RoadStormHazeColour()
        {
            EnsurePalette();
            return palette.RoadStormHaze;
        }

        public static float RoadStormHazeAlpha()
        {
            EnsurePalette();
            return palette.RoadStormHazeAlpha;
        }

        public static float RoadStormGust(float gust)
        {
            EnsurePalette();
            return Mathf.Lerp(palette.RoadStormGustFloor, 1f, Mathf.Clamp01(gust));
        }

        public static float RoadWindGrainFade()
        {
            EnsurePalette();
            return palette.RoadWindGrainFade;
        }

        public static Color RoadGrainColour()
        {
            EnsurePalette();
            return palette.RoadGrain;
        }

        public static float RoadFogHazeAlpha()
        {
            EnsurePalette();
            return palette.RoadFogHazeAlpha;
        }

        public static float RoadFogBankAlpha()
        {
            EnsurePalette();
            return palette.RoadFogBankAlpha;
        }

        public static float RoadFogFigureTint(float nearness)
        {
            EnsurePalette();
            return Mathf.Lerp(palette.RoadFogFarTint, palette.RoadFogFigureTint, Mathf.Clamp01(nearness));
        }

        public static float RoadStormFigureTint(float nearness)
        {
            EnsurePalette();
            return Mathf.Lerp(palette.RoadStormFarTint, palette.RoadStormFigureTint, Mathf.Clamp01(nearness));
        }

        public static float FogPulse(float time)
        {
            EnsurePalette();
            float seconds = Mathf.Max(1f, palette.FogPulseSeconds);
            float wave = 0.5f + 0.5f * Mathf.Sin(time * (Mathf.PI * 2f) / seconds);
            return Mathf.Lerp(palette.FogPulseMin, palette.FogPulseMax, wave);
        }

        public static float MassDiameter(float radius, float sheetHeight)
        {
            return 2f * radius * sheetHeight;
        }

        public static Texture2D BuildHazeTexture(int seed)
        {
            EnsurePalette();
            const int width = 256;
            const int height = 144;
            var texture = NewTexture(width, height);
            var pixels = new Color32[width * height];
            float halfHeight = height * 0.5f;
            float centreX = width * 0.5f;
            float centreY = height * 0.5f;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float px = x + 0.5f;
                    float py = y + 0.5f;
                    // d = 1 is the vision circle: distance from the centre in half-heights, x scaled by the aspect.
                    float dx = (px - centreX) / halfHeight;
                    float dy = (py - centreY) / halfHeight;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float v = Mathf.SmoothStep(0.45f, 1.5f, d);
                    float n = Noise(px / width, py / height, seed);
                    float alpha = Mathf.Lerp(palette.HazeCenterRatio, 1f, v) * n;
                    pixels[y * width + x] = White(alpha);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return texture;
        }

        public static Texture2D BuildMassTexture(int seed)
        {
            EnsurePalette();
            const int size = 128;
            var texture = NewTexture(size, size);
            var pixels = new Color32[size * size];
            float radius = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) - radius;
                    float dy = (y + 0.5f) - radius;
                    float t = Mathf.Sqrt(dx * dx + dy * dy) / radius;
                    float radial = 1f - Mathf.SmoothStep(palette.MassCore, 1f, t);
                    float n = Noise((x + 0.5f) / size, (y + 0.5f) / size, seed + 1);
                    pixels[y * size + x] = White(radial * n);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return texture;
        }

        public static Texture2D BuildFogBankTexture(int seed)
        {
            EnsurePalette();
            const int width = 256;
            const int height = 128;
            var texture = NewTexture(width, height);
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float v = (y + 0.5f) / height;
                float fadeY = Edge(0f, 0.22f, v) * Edge(0f, 0.30f, 1f - v);
                float ground = Mathf.Lerp(1f, 0.42f, v);
                for (int x = 0; x < width; x++)
                {
                    float u = (x + 0.5f) / width;
                    float fadeX = Edge(0f, 0.24f, u) * Edge(0f, 0.24f, 1f - u);
                    float n = SmoothNoise.Sample(u * 2.15f + 0.41f, v * 1.35f + 0.27f, seed + 3);
                    float n2 = SmoothNoise.Sample(u * 4.05f + 1.17f, v * 2.05f + 0.63f, seed + 11);
                    float mix = (n * 0.5f + 0.5f) * 0.66f + (n2 * 0.5f + 0.5f) * 0.34f;
                    float patch = Edge(0.30f, 0.64f, mix);
                    float alpha = fadeX * fadeY * ground * patch;
                    pixels[y * width + x] = White(alpha);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return texture;
        }

        public static Texture2D BuildWindWispTexture()
        {
            const int width = 128;
            const int height = 40;
            var texture = NewTexture(width, height);
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float ny = ((y + 0.5f) / height) * 2f - 1f;
                float across = Mathf.Exp(-ny * ny * 3.6f);
                for (int x = 0; x < width; x++)
                {
                    float nx = ((x + 0.5f) / width) * 2f - 1f;
                    float along = 1f - nx * nx;
                    along *= along;
                    float grit = 0.82f + 0.18f * (SmoothNoise.Sample(x * 0.11f, y * 0.17f, 4765691) * 0.5f + 0.5f);
                    pixels[y * width + x] = White(along * across * grit);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return texture;
        }

        public static Texture2D BuildStormSkyTexture()
        {
            EnsurePalette();
            const int width = 4;
            const int height = 64;
            var texture = NewTexture(width, height);
            var pixels = new Color32[width * height];
            float keep = palette.RoadStormGroundKeep;
            for (int y = 0; y < height; y++)
            {
                float v = (y + 0.5f) / height;
                float sky = Mathf.SmoothStep(0.18f, 0.48f, v);
                float alpha = Mathf.Lerp(keep, 1f, sky);
                Color32 pixel = White(alpha);
                for (int x = 0; x < width; x++)
                    pixels[y * width + x] = pixel;
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return texture;
        }

        internal static void Forget()
        {
            ready = false;
        }

        static void EnsurePalette()
        {
            if (ready)
                return;
            WeatherLookFile file = GameConfig.WeatherLook;
            palette = new Palette
            {
                SandstormGrade = Parse(file.sandstormGrade),
                HeatGrade = Parse(file.heatGrade),
                WindGrade = Parse(file.windGrade),
                FogGrade = Parse(file.fogGrade),
                SandstormGradeStrength = file.sandstormGradeStrength,
                HeatGradeStrength = file.heatGradeStrength,
                WindGradeStrength = file.windGradeStrength,
                FogGradeStrength = file.fogGradeStrength,
                SandstormHaze = Parse(file.sandstormHaze),
                HeatHaze = Parse(file.heatHaze),
                WindHaze = Parse(file.windHaze),
                FogHaze = Parse(file.fogHaze),
                SandstormHazeAlpha = file.sandstormHazeAlpha,
                HeatHazeAlpha = file.heatHazeAlpha,
                WindHazeAlpha = file.windHazeAlpha,
                FogHazeAlpha = file.fogHazeAlpha,
                HazeCenterRatio = file.hazeCenterRatio,
                MassSandstorm = Parse(file.massSandstorm),
                MassHeat = Parse(file.massHeat),
                MassWind = Parse(file.massWind),
                MassFog = Parse(file.massFog),
                MassSandstormAlpha = file.massSandstormAlpha,
                MassHeatAlpha = file.massHeatAlpha,
                MassWindAlpha = file.massWindAlpha,
                MassFogAlpha = file.massFogAlpha,
                FogBankNearSpeed = file.fogBankNearSpeed,
                FogBankMidSpeed = file.fogBankMidSpeed,
                FogBankFarSpeed = file.fogBankFarSpeed,
                MassCore = file.massCore,
                NoiseScale = file.noiseScale,
                NoiseStrength = file.noiseStrength,
                RoadStormSky = Parse(file.roadStormSky),
                RoadStormSkyAlpha = file.roadStormSkyAlpha,
                RoadStormHaze = Parse(file.roadStormHaze),
                RoadStormHazeAlpha = file.roadStormHazeAlpha,
                RoadStormGroundKeep = file.roadStormGroundKeep,
                RoadStormGustFloor = file.roadStormGustFloor,
                RoadGrain = Parse(file.roadGrainColour),
                RoadWindGrainFade = file.roadWindGrainFade,
                RoadFogHazeAlpha = file.roadFogHazeAlpha,
                RoadFogBankAlpha = file.roadFogBankAlpha,
                RoadFogFigureTint = file.roadFogFigureTint,
                RoadFogFarTint = file.roadFogFarTint,
                RoadStormFigureTint = file.roadStormFigureTint,
                RoadStormFarTint = file.roadStormFarTint,
                FogPulseSeconds = file.fogPulseSeconds,
                FogPulseMin = file.fogPulseMin,
                FogPulseMax = file.fogPulseMax
            };
            ready = true;
        }

        static float Noise(float u, float v, int seed)
        {
            float sum = 0f;
            float amp = 1f;
            float freq = palette.NoiseScale;
            float norm = 0f;
            for (int octave = 0; octave < 3; octave++)
            {
                sum += amp * SmoothNoise.Sample(u * freq, v * freq, seed);
                norm += amp;
                amp *= 0.5f;
                freq *= 2f;
            }

            float fbm = norm <= 0f ? 0f : sum / norm;
            float n = 1f - palette.NoiseStrength * 0.5f * (1f + fbm);
            if (n < 0f)
                return 0f;
            if (n > 1f)
                return 1f;
            return n;
        }

        static Texture2D NewTexture(int width, int height)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            texture.hideFlags = HideFlags.HideAndDontSave;
            return texture;
        }

        static float Edge(float from, float to, float value)
        {
            float t = Mathf.Clamp01((value - from) / Mathf.Max(0.0001f, to - from));
            return t * t * (3f - 2f * t);
        }

        static Color32 White(float alpha)
        {
            int a = Mathf.RoundToInt(Mathf.Clamp01(alpha) * 255f);
            return new Color32(255, 255, 255, (byte)a);
        }

        static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        static Color Parse(string hex)
        {
            Color color;
            ColorUtility.TryParseHtmlString(hex, out color);
            color.a = 1f;
            return color;
        }

        static void Range(float value, float min, float max, string field)
        {
            if (value < min || value > max)
                throw new System.InvalidOperationException("weather_look.json " + field + " is outside " + min + " to " + max + ".");
        }

        static void Hex(string hex, string field)
        {
            Color color;
            if (!ColorUtility.TryParseHtmlString(hex, out color))
                throw new System.InvalidOperationException("weather_look.json " + field + " is not a colour.");
        }
    }
}
