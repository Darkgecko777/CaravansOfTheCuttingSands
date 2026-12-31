using System.Collections.Generic;
using Caravans.FrontDoor;
using UnityEngine;

namespace Caravans.Play
{
    // Side-on layers. Each layer is filled past the right edge before it can scroll into view.
    public sealed class TravelDemoView : MonoBehaviour
    {
        public const float Horizon = -1.35f;
        // Anchor for the near strips. The texture top sits here. The walkable crest is the traced alpha.
        public const float GroundLine = -1.55f;
        // Texture top above the ground line, in world units at near scale 1.
        // Contoured strips share an edge about 36px below that top. Feet follow the trace, not this line.
        const float NearCrest = 0.75f;
        public const float SandTop = GroundLine + NearCrest;
        // PlantCaravan sinks a quarter of the figure under the crest, behind the near strip.
        public static float WalkLane = SandTop - 0.66f;
        public const float CaravanX = -3.55f;

        const float FarParallax = 0.24f;
        const float MidParallax = 0.58f;
        const float NearParallax = 1.18f;
        // Landscape art is 100 pixels per unit, so the near strips sit at 1:1.
        const float NearScale = 1f;
        // The v2 strips loop exactly. An overlap or a flip reverses the light.
        const float NearOverlapPx = 0f;
        // Front-row bases start this far below the crest and stop this far above the strip bottom.
        const float FrontMargin = 0.42f;
        const float FrontBottomPad = 0.28f;
        const float PropBandJitter = 0.04f;
        const float PropSameGround = 0.3f;
        // Share of near props that peek over the crest from behind the strip.
        const float BackShare = 0.30f;
        // Buried under the lowest crest along the base, as a share of the host's on-screen height.
        const float MidDepthShare = 0.10f;
        const float BackDepthShare = 0.08f;
        // The visible base is narrower than the sprite box.
        const float BaseFootprint = 0.70f;
        const int FootSamples = 5;
        // Mid props sit on a gentle stretch of one dune, sunk into that crest.
        const float MidPropGap = 7.5f;
        const float GentleSpan = 0.45f;
        const float GentleSlope = 0.22f;
        const float TipSpan = 0.50f;
        const float TipDrop = 0.12f;
        const float GentleRun = 0.40f;
        static readonly float[] ContainShift = { 0f, 0.5f, -0.5f, 1f, -1f };
        const byte CrestAlpha = 32;
        // Tiles lead the props so a base at the right edge still has a crest under it.
        const float TileLead = 3f;
        // Clear padding plus the bottom fade, in sprite units at scale 1.
        const float FeatureFade = 0.36f;
        const float FarContact = -0.90f;
        // Bottoms in the kit are pixels down a 1080-tall frame. The camera is 10.8 units tall.
        const float FrameHeight = 1080f;
        // Painted skies are 1920×1080 at 100 pixels per unit, top at screen y0. The haze strip
        // is 360 tall and its top sits at screen y284 so row 150 meets the horizon at y434.
        const float SkyPpu = 100f;
        const float SkyHeightPx = 1080f;
        const float HazeHeightPx = 360f;
        const float HazeTopPx = 284f;
        // Near-sand and distant fills stop at the near-strip top. A higher top is a straight edge in the sky.
        const float FillBottom = -6.15f;
        // Distant land sits near 40% down a 5.4 view when the camera rests here.
        const float CameraY = -0.48f;
        const float SpawnMargin = 0.8f;
        const float PropMinGap = 0.6f;
        const float PropGapExtra = 1.9f;
        const float PropClusterGap = 0.15f;
        const float PropClusterExtra = 0.2f;
        // A couple of pixels at 100 px per world unit. One cycle per stride of near ground.
        const float BobHeight = 0.025f;
        const float StrideLength = 0.9f;
        // The near ground covers this share of the figure.
        const float MountSink = 0.25f;
        // Rival fade uses both visible widths plus this gap.
        const float PasserGap = 0.3f;
        // About a quarter of the 10.8-unit view for the thrask. The duzhu is 1.1 and the pincer 1.3.
        const float MountScreenShare = 0.24f;
        const string ThraskSprite = "Art/Travel/Avatar/avatar_t1_bird_02";
        const string RivalThraskSprite = "Art/Travel/Avatar/avatar_t1_bird_01";
        const string SmugglerEscortSprite = "Art/Travel/Avatar/avatar_agent_smuggler";
        const string HagglerEscortSprite = "Art/Travel/Avatar/avatar_agent_haggler";
        const string SurvivalistEscortSprite = "Art/Travel/Avatar/avatar_agent_survivalist";
        const float EscortHeightShare = 0.9f;
        const float EscortGapShare = 0.6f;
        const float EscortEdgePad = 0.25f;
        const string DuzhuSprite = "Art/Travel/Avatar/avatar_t1_duzhu_02";
        const string PincerSprite = "Art/Travel/Avatar/avatar_t1_pincer_01";
        const float MountViewHeight = 10.8f;
        // sky is -100 and the back plain is -30, both below these.
        const int FillOrder = -20;
        const int FarOrder = 0;
        const int MidOrder = 10;
        // Mid props draw in front of the mid dunes and behind the near strips.
        const int MidPropOrder = 20;
        const int PlainOrder = 12;
        const int PropOrder = 16;
        const int BackPropOrder = 40;
        // One lane behind the player. Shadow sits one order under the rival.
        const int PasserOrder = 46;
        const int PasserShadowOrder = 45;
        const int MountShadowOrder = 47;
        // Road avatars. Alpha bounds on a 512 px canvas at 195 px per unit.
        const float AvatarCanvasPx = 512f;
        const float AvatarPpu = 195f;
        const float ThraskAvatarTop = 2f;
        const float ThraskAvatarBottom = 501f;
        const float DuzhuAvatarTop = 3f;
        const float DuzhuAvatarBottom = 501f;
        const float PincerAvatarTop = 1f;
        const float PincerAvatarBottom = 500f;
        const int MountOrder = 48;
        // Edge to edge. TravelRoad keeps the slip up for this same span.
        public const float PasserSeconds = 7f;
        const int GroundOrder = 50;
        const int NearOrder = 56;
        // Sky haze sits above the back props and below the rival shadow.
        const int SkyHazeOrder = 42;
        // Front-row Y-sort starts above the near strips. Weather stays above the deepest base.
        const int NearPropBase = 64;
        const int HazeOrder = 300;
        const int RoadOrderCap = 310;
        const float MountFollow = 12f;
        const float FarRampSeconds = 0.3f;

        Camera cam;
        Transform sky;
        SpriteRenderer skyBack;
        SpriteRenderer skyFront;
        Sprite[] skySprites;
        Transform caravan;
        SpriteRenderer mountRenderer;
        SpriteRenderer mountShadow;
        SpriteRenderer escortGuard;
        SpriteRenderer escortHaggler;
        SpriteRenderer escortGuardShadow;
        SpriteRenderer escortHagglerShadow;
        bool escortGuardOn;
        bool escortHagglerOn;
        string escortFirstPath;
        string escortSecondPath;
        float escortGuardFeetY;
        float escortHagglerFeetY;
        bool escortGuardReady;
        bool escortHagglerReady;
        SpriteRenderer passer;
        SpriteRenderer passerRider;
        SpriteRenderer passerShadow;
        int passerIndex = -1;
        float passerT;
        bool passerOn;
        bool passerHold;
        bool passerFromAhead;
        int mountTierShown = -1;
        float mountY;
        float mountFeetY;
        bool mountReady;
        string shownTerrain;
        string[] artProps;
        Transform hazeRoot;
        SpriteRenderer hazeBack;
        SpriteRenderer hazeFront;
        Sprite[] hazeSprites;
        bool skyWarned;
        Transform sandRoot;
        SpriteRenderer sandFill;
        Transform backFillRoot;
        SpriteRenderer backFill;
        Color nearTint = StripSand;
        Material unlit;
        Material edge;
        MaterialPropertyBlock edgeBlock;
        readonly List<GroundStrip> grounds = new List<GroundStrip>();
        readonly List<GroundStrip> backs = new List<GroundStrip>();
        readonly List<LayerStream> streams = new List<LayerStream>();
        readonly List<PropLane> propLanes = new List<PropLane>();
        readonly List<PropPiece> midPool = new List<PropPiece>();
        readonly List<SpriteRenderer> props = new List<SpriteRenderer>();
        readonly List<float> propRouteX = new List<float>();
        int layoutKey = int.MinValue;
        int propKey = int.MinValue;
        float anchoredDistance = float.NaN;
        bool opened;
        bool fillWindow;
        bool refill;
        bool forceRefill;
        TravelDemoChart activeChart;
        float activeDistance;
        bool propPaired;
        readonly List<string> farKeep = new List<string>();
        readonly List<string> midKeep = new List<string>();
        readonly List<string> nearKeep = new List<string>();

        class GroundStrip
        {
            public string terrain;
            public Transform root;
            public SpriteRenderer renderer;
            public float tile;
            public float parallax = 1f;
            public float y = Horizon - 2.15f;
            public float bandHeight = 4.4f;
            public float scaleY = 1f;
            public Color lift = Color.white;
        }

        class Piece
        {
            public Transform root;
            public SpriteRenderer renderer;
            public float stripX;
            public float halfWidth;
            public float y;
            public float born = -1f;
            public SpriteRenderer reach;
            public readonly List<PropPiece> riders = new List<PropPiece>();
        }

        class LayerStream
        {
            public string terrain;
            public int layer;
            public float parallax;
            public int order;
            public Color lift;
            public float y;
            public float minGap;
            public float maxGap;
            public float minScale;
            public float maxScale;
            public float widest;
            public float cursor;
            public bool started;
            public System.Random rng;
            public string[] paths;
            public float scaleY;
            public bool tiles;
            public bool planted;
            public int tileVariant;
            public float tileWidth;
            public float tileStep;
            public float nearOverlapPx;
            public bool stepByWidth;
            public float gapExtra;
            public float overlapPx;
            public float overlapBelowPx;
            public float[] pathScale;
            public float fadePx;
            public float bottomPx;
            public bool explicitBottom;
            public string[] oncePerScreen;
            public string[] midPaths;
            public float midPropMin;
            public float midPropMax;
            public float midMinDepth;
            public readonly List<Piece> pieces = new List<Piece>();
            public readonly List<Piece> pool = new List<Piece>();
        }

        class PropPiece
        {
            public Transform root;
            public SpriteRenderer renderer;
            public SpriteRenderer lip;
            public SpriteRenderer shadow;
            public float stripX;
            public float halfWidth;
            public float depth;
            public float baseY;
            public float y;
            public float anchorX;
            public bool back;
            public float lipY;
            public float shadowY;
            public float shadowAlpha;
        }

        class PropLane
        {
            public string terrain;
            public string[] paths;
            public float speed;
            public float scaleMin;
            public float scaleMax;
            public float widest;
            public int seed;
            public bool lips;
            public float gapMin;
            public float gapExtra;
            public float backMinDepth;
            public int nextIndex;
            public float cursor;
            public bool started;
            public int clusterCursor;
            public int clusterGroup;
            public float lastSpan;
            public readonly List<float> placedY = new List<float>();
            public readonly List<float> placedRight = new List<float>();
            public readonly List<PropPiece> pieces = new List<PropPiece>();
            public readonly List<PropPiece> pool = new List<PropPiece>();
        }

        public void Build(Camera camera)
        {
            cam = camera;
            if (cam != null)
            {
                cam.orthographic = true;
                cam.orthographicSize = 5.4f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.transform.position = new Vector3(0f, CameraY, -10f);
            }

            skySprites = LoadSkySet("sky_");
            var skyObject = new GameObject("Sky");
            skyObject.transform.SetParent(transform, false);
            sky = skyObject.transform;
            skyBack = MakeBand(sky, "Back", -100);
            skyFront = MakeBand(sky, "Front", -99);

            var sandObject = new GameObject("SandFill");
            sandObject.transform.SetParent(transform, false);
            sandRoot = sandObject.transform;
            sandFill = sandObject.AddComponent<SpriteRenderer>();
            sandFill.sprite = TravelDemoSprites.Solid();
            sandFill.sortingOrder = FillOrder;
            UseSprite(sandFill);

            var backFillObject = new GameObject("BackFill");
            backFillObject.transform.SetParent(transform, false);
            backFillRoot = backFillObject.transform;
            backFill = backFillObject.AddComponent<SpriteRenderer>();
            backFill.sprite = TravelDemoSprites.Solid();
            backFill.sortingOrder = -4;
            UseSprite(backFill);
            backFillObject.SetActive(false);

            var caravanObject = new GameObject("Caravan");
            caravanObject.transform.SetParent(transform, false);
            caravan = caravanObject.transform;
            mountRenderer = caravanObject.AddComponent<SpriteRenderer>();
            mountRenderer.sprite = TravelDemoSprites.LoadOrNull(ThraskSprite);
            if (mountRenderer.sprite == null)
                mountRenderer.sprite = TravelDemoSprites.LoadOrNull("Travel/caravan");
            if (mountRenderer.sprite == null)
                mountRenderer.sprite = TravelDemoSprites.Caravan();
            mountRenderer.sortingOrder = RoadOrder(MountOrder);
            UseSprite(mountRenderer);
            mountShadow = MakeDisc("MountShadow", TravelDemoSprites.ContactShadow());
            escortGuard = MakeEscort("EscortGuard");
            escortHaggler = MakeEscort("EscortHaggler");
            escortGuardShadow = MakeDisc("EscortGuardShadow", TravelDemoSprites.ContactShadow());
            escortHagglerShadow = MakeDisc("EscortHagglerShadow", TravelDemoSprites.ContactShadow());
            HideEscort(escortGuard, escortGuardShadow);
            HideEscort(escortHaggler, escortHagglerShadow);
            PlantCaravan();

            hazeSprites = LoadSkySet("haze_strip_");
            var hazeObject = new GameObject("Haze");
            hazeObject.transform.SetParent(transform, false);
            hazeRoot = hazeObject.transform;
            hazeBack = MakeBand(hazeRoot, "Back", SkyHazeOrder);
            hazeFront = MakeBand(hazeRoot, "Front", SkyHazeOrder + 1);
        }

        public float Width
        {
            get { return ViewWidth(); }
        }

        public string ShownTerrain
        {
            get { return shownTerrain ?? ""; }
        }

        // Drop the scrolling layers and plant the new terrain the way a fresh start does.
        public void ResetTo(string terrain)
        {
            if (string.IsNullOrEmpty(terrain))
                terrain = "Dune Sea";
            shownTerrain = terrain;
            ClearGroundStrips();
            ClearBackStrips();
            ClearStreams();
            ClearProps();
            layoutKey = int.MinValue;
            propKey = int.MinValue;
            opened = false;
            forceRefill = true;
            if (sandRoot != null)
                sandRoot.gameObject.SetActive(false);
            if (backFillRoot != null)
                backFillRoot.gameObject.SetActive(false);
            PlantCaravan();
            escortGuardReady = false;
            escortHagglerReady = false;
        }

        void OnDestroy()
        {
            if (unlit != null)
                Destroy(unlit);
            if (edge != null)
                Destroy(edge);
            if (stormHazeTexture != null)
                Destroy(stormHazeTexture);
            if (stormSkyTexture != null)
                Destroy(stormSkyTexture);
            if (stormSkySprite != null)
                Destroy(stormSkySprite);
            if (stormGrainMesh != null)
                Destroy(stormGrainMesh);
            if (windGrainMesh != null)
                Destroy(windGrainMesh);
            if (fogBankTexture != null)
                Destroy(fogBankTexture);
            if (fogBankSprite != null)
                Destroy(fogBankSprite);
            if (windWispTexture != null)
                Destroy(windWispTexture);
            if (windWispSprite != null)
                Destroy(windWispSprite);
            foreach (KeyValuePair<EntityId, Sprite> pair in reachSprites)
            {
                if (pair.Value != null)
                    Destroy(pair.Value);
            }

            reachSprites.Clear();
        }

        const int StormOrder = 320;
        const int StormStreakCount = 9;
        const int FogBankCount = 4;
        Transform stormRoot;
        SpriteRenderer stormHaze;
        SpriteRenderer stormSky;
        SpriteRenderer weatherTint;
        SpriteRenderer[] stormStreaks;
        Texture2D stormHazeTexture;
        Texture2D stormSkyTexture;
        Sprite stormSkySprite;
        float stormShift;
        SandBedSim stormSim;
        SandBedSim windSim;
        Mesh stormGrainMesh;
        Mesh windGrainMesh;
        MeshRenderer stormGrains;
        MeshRenderer windGrains;
        Vector3[] stormGrainVerts;
        Vector3[] windGrainVerts;
        Color32[] stormGrainColors;
        Color32[] windGrainColors;
        Texture2D fogBankTexture;
        Sprite fogBankSprite;
        SpriteRenderer[] fogBanks;
        float[] fogBankShift;
        Texture2D windWispTexture;
        Sprite windWispSprite;
        float roadFog;
        float roadStorm;
        int fogWashFrame = -1;
        Color mountFogBase = Color.white;
        Color escortGuardFogBase = Color.white;
        Color escortHagglerFogBase = Color.white;
        Color passerFogBase = Color.white;
        Color passerRiderFogBase = Color.white;

        public void ShowCaptureStorm(float weight)
        {
            ShowRoadWeather(new WeatherLook.Weights { Sandstorm = Mathf.Clamp01(weight) }, Time.unscaledDeltaTime);
        }

        public void ShowRoadWeather(WeatherLook.Weights weights, float dt)
        {
            float storm = Mathf.Clamp01(weights.Sandstorm);
            float heat = Mathf.Clamp01(weights.Heat);
            float wind = Mathf.Clamp01(weights.Wind);
            float fog = Mathf.Clamp01(weights.Fog);
            roadFog = fog;
            roadStorm = storm;
            if (storm <= 0.001f && heat <= 0.001f && wind <= 0.001f && fog <= 0.001f)
            {
                if (stormRoot != null)
                    stormRoot.gameObject.SetActive(false);
                if (fogWashFrame != Time.frameCount)
                {
                    ApplyFogFigures();
                    fogWashFrame = Time.frameCount;
                }
                return;
            }

            EnsureRoadWeather();
            stormRoot.gameObject.SetActive(true);
            float width;
            float height;
            float cx;
            float cy;
            VisibleSpan(out width, out height, out cx, out cy);
            Vector2 hazeSize = stormHaze.sprite != null ? stormHaze.sprite.bounds.size : Vector2.one;
            Vector3 cover = new Vector3(
                width * 1.04f / Mathf.Max(0.01f, hazeSize.x),
                height * 1.04f / Mathf.Max(0.01f, hazeSize.y),
                1f);
            stormHaze.transform.localScale = cover;
            stormHaze.transform.position = new Vector3(cx, cy, 0f);
            if (stormSky != null)
            {
                Vector2 skySize = stormSky.sprite != null ? stormSky.sprite.bounds.size : Vector2.one;
                stormSky.transform.localScale = new Vector3(
                    width * 1.04f / Mathf.Max(0.01f, skySize.x),
                    height * 1.04f / Mathf.Max(0.01f, skySize.y),
                    1f);
                stormSky.transform.position = new Vector3(cx, cy, 0f);
            }

            weatherTint.transform.localScale = new Vector3(width * 1.04f, height * 1.04f, 1f);
            weatherTint.transform.position = new Vector3(cx, cy, 0f);

            float step = Mathf.Max(0f, dt);
            float stormGust = 1f;
            if (storm > 0.001f && stormSim != null)
            {
                TickRoadGrains(stormSim, step);
                stormGust = WeatherLook.RoadStormGust(stormSim.Gust);
            }

            float windGust = 1f;
            if (wind > 0.001f && storm <= 0.001f && windSim != null)
            {
                TickRoadGrains(windSim, step);
                windGust = WeatherLook.RoadStormGust(windSim.Gust);
            }

            float fogPulse = fog > 0.001f ? WeatherLook.FogPulse(Time.unscaledTime) : 1f;
            if (storm > 0.001f)
            {
                Color sky = WeatherLook.RoadStormSkyColour();
                float skyAlpha = WeatherLook.RoadStormSkyAlpha() * storm * stormGust;
                if (stormSky != null)
                {
                    stormSky.color = new Color(sky.r, sky.g, sky.b, skyAlpha);
                    stormSky.enabled = skyAlpha >= 0.002f;
                }

                Color haze = WeatherLook.RoadStormHazeColour();
                float hazeAlpha = WeatherLook.RoadStormHazeAlpha() * storm * stormGust;
                stormHaze.color = new Color(haze.r, haze.g, haze.b, hazeAlpha);
                stormHaze.enabled = hazeAlpha >= 0.002f;
            }
            else
            {
                if (stormSky != null)
                    stormSky.enabled = false;
                Color haze = WeatherLook.HazeColour(weights);
                if (fog > 0.001f)
                {
                    Color fogHaze = WeatherLook.FogWashColour();
                    haze = new Color(fogHaze.r, fogHaze.g, fogHaze.b, WeatherLook.RoadFogHazeAlpha() * fog * fogPulse);
                    stormHaze.transform.localScale = new Vector3(
                        width * 1.04f / Mathf.Max(0.01f, hazeSize.x),
                        height * 0.78f / Mathf.Max(0.01f, hazeSize.y),
                        1f);
                    stormHaze.transform.position = new Vector3(cx, cy - height * 0.12f, 0f);
                }

                stormHaze.color = haze;
                stormHaze.enabled = haze.a >= 0.002f && fog > 0.001f;
            }

            float tintAlpha = 0f;
            Color tint = Color.white;
            if (storm <= 0.001f)
            {
                if (fog >= heat && fog >= wind)
                {
                    tint = new Color(0.82f, 0.84f, 0.86f, 1f);
                    tintAlpha = Mathf.Min(0.08f, 0.08f * fog * fogPulse);
                }
                else if (heat >= wind)
                {
                    tint = new Color(1f, 0.86f, 0.55f, 1f);
                    tintAlpha = Mathf.Min(0.12f, 0.12f * heat);
                }
                else
                {
                    tint = new Color(0.82f, 0.88f, 0.95f, 1f);
                    tintAlpha = Mathf.Min(0.12f, 0.12f * wind);
                }
            }

            weatherTint.color = new Color(tint.r, tint.g, tint.b, tintAlpha);
            weatherTint.enabled = tintAlpha >= 0.002f;

            PaintWindStreaks(wind, storm, dt, width, height, cx, cy);

            if (storm > 0.001f)
                DrawRoadGrains(stormSim, stormGrainMesh, stormGrains, stormGrainVerts, stormGrainColors, storm * stormGust, width, height, cx, cy);
            else if (stormGrains != null)
                stormGrains.enabled = false;

            if (wind > 0.001f && storm <= 0.001f)
                DrawRoadGrains(windSim, windGrainMesh, windGrains, windGrainVerts, windGrainColors, wind * windGust * WeatherLook.RoadWindGrainFade(), width, height, cx, cy);
            else if (windGrains != null)
                windGrains.enabled = false;

            PaintFogBanks(fog * fogPulse, dt, width, height, cx, cy);
            KeepWeatherOnTop();
            if (fogWashFrame != Time.frameCount)
            {
                ApplyFogFigures();
                fogWashFrame = Time.frameCount;
            }
        }

        static void TickRoadGrains(SandBedSim sim, float dt)
        {
            if (sim == null)
                return;
            const float maxStep = 1f / 60f;
            float left = Mathf.Min(dt, 2f);
            while (left > 0.0001f)
            {
                float slice = left > maxStep ? maxStep : left;
                sim.Tick(slice);
                left -= slice;
            }
        }

        void DrawRoadGrains(
            SandBedSim sim,
            Mesh mesh,
            MeshRenderer renderer,
            Vector3[] vertices,
            Color32[] colors,
            float fade,
            float viewWidth,
            float viewHeight,
            float cx,
            float cy)
        {
            if (sim == null || mesh == null || renderer == null || cam == null)
                return;
            float scaleX = viewWidth / SandBedSim.ViewW;
            float scaleY = viewHeight / SandBedSim.ViewH;
            float scale = Mathf.Max(scaleX, scaleY);
            renderer.transform.SetParent(stormRoot, false);
            renderer.transform.position = new Vector3(cx, cy, cam.transform.position.z);
            renderer.transform.rotation = Quaternion.identity;
            renderer.transform.localScale = new Vector3(scale, scale, 1f);
            var origin = new Vector3(-SandBedSim.ViewW * 0.5f, -SandBedSim.ViewH * 0.5f, 1f);
            sim.Write(vertices, colors, origin, SandBedSim.ViewW * 0.5f, SandBedSim.ViewH * 0.5f, fade);
            LiftRoadGrainColours(colors);
            mesh.vertices = vertices;
            mesh.colors32 = colors;
            mesh.RecalculateBounds();
            renderer.enabled = fade >= 0.002f;
        }

        static void LiftRoadGrainColours(Color32[] colors)
        {
            if (colors == null)
                return;
            Color lift = WeatherLook.RoadGrainColour();
            byte r = (byte)(Mathf.Clamp01(lift.r) * 255f);
            byte g = (byte)(Mathf.Clamp01(lift.g) * 255f);
            byte b = (byte)(Mathf.Clamp01(lift.b) * 255f);
            for (int i = 0; i < colors.Length; i++)
            {
                colors[i].r = r;
                colors[i].g = g;
                colors[i].b = b;
            }
        }

        void EnsureRoadWeather()
        {
            if (stormRoot != null)
                return;
            var host = new GameObject("RoadWeather");
            host.transform.SetParent(transform, false);
            stormRoot = host.transform;
            stormSkyTexture = WeatherLook.BuildStormSkyTexture();
            stormSkySprite = Sprite.Create(
                stormSkyTexture,
                new Rect(0f, 0f, stormSkyTexture.width, stormSkyTexture.height),
                new Vector2(0.5f, 0.5f),
                100f);
            stormSkySprite.hideFlags = HideFlags.HideAndDontSave;
            var skyObject = new GameObject("StormSky");
            skyObject.transform.SetParent(stormRoot, false);
            stormSky = skyObject.AddComponent<SpriteRenderer>();
            stormSky.sprite = stormSkySprite;
            stormSky.sortingOrder = StormOrder;
            UseSprite(stormSky);
            stormSky.enabled = false;

            stormHazeTexture = WeatherLook.BuildHazeTexture(4765690);
            Sprite hazeSprite = Sprite.Create(
                stormHazeTexture,
                new Rect(0f, 0f, stormHazeTexture.width, stormHazeTexture.height),
                new Vector2(0.5f, 0.5f),
                100f);
            hazeSprite.hideFlags = HideFlags.HideAndDontSave;
            var hazeObject = new GameObject("Haze");
            hazeObject.transform.SetParent(stormRoot, false);
            stormHaze = hazeObject.AddComponent<SpriteRenderer>();
            stormHaze.sprite = hazeSprite;
            stormHaze.sortingOrder = StormOrder;
            UseSprite(stormHaze);

            var tintObject = new GameObject("Tint");
            tintObject.transform.SetParent(stormRoot, false);
            weatherTint = tintObject.AddComponent<SpriteRenderer>();
            weatherTint.sprite = TravelDemoSprites.Solid();
            weatherTint.sortingOrder = StormOrder - 1;
            UseSprite(weatherTint);

            windWispTexture = WeatherLook.BuildWindWispTexture();
            windWispSprite = Sprite.Create(
                windWispTexture,
                new Rect(0f, 0f, windWispTexture.width, windWispTexture.height),
                new Vector2(0.5f, 0.18f),
                100f);
            windWispSprite.hideFlags = HideFlags.HideAndDontSave;
            stormStreaks = new SpriteRenderer[StormStreakCount];
            for (int i = 0; i < StormStreakCount; i++)
            {
                var streakObject = new GameObject("Wisp");
                streakObject.transform.SetParent(stormRoot, false);
                var streak = streakObject.AddComponent<SpriteRenderer>();
                streak.sprite = windWispSprite;
                streak.sortingOrder = StormOrder + 1;
                UseSprite(streak);
                stormStreaks[i] = streak;
            }

            stormSim = SandBedSim.ForRoad(4765690);
            windSim = SandBedSim.ForWind(4765691);
            stormGrainMesh = BuildGrainMesh(stormSim.GrainCount, out stormGrainVerts, out stormGrainColors);
            windGrainMesh = BuildGrainMesh(windSim.GrainCount, out windGrainVerts, out windGrainColors);
            stormGrains = MakeGrainRenderer("StormGrains", stormGrainMesh, StormOrder + 2);
            windGrains = MakeGrainRenderer("WindGrains", windGrainMesh, StormOrder + 2);
            EnsureFogBanks();
            stormRoot.gameObject.SetActive(false);
        }

        void EnsureFogBanks()
        {
            if (fogBanks != null)
                return;
            fogBankTexture = WeatherLook.BuildFogBankTexture(GameConfig.WeatherLook.noiseSeed);
            fogBankSprite = Sprite.Create(
                fogBankTexture,
                new Rect(0f, 0f, fogBankTexture.width, fogBankTexture.height),
                new Vector2(0.5f, 0.5f),
                100f);
            fogBankSprite.hideFlags = HideFlags.HideAndDontSave;
            fogBanks = new SpriteRenderer[FogBankCount * 2];
            fogBankShift = new float[FogBankCount];
            for (int i = 0; i < fogBanks.Length; i++)
            {
                var host = new GameObject("FogBank");
                host.transform.SetParent(stormRoot, false);
                var renderer = host.AddComponent<SpriteRenderer>();
                renderer.sprite = fogBankSprite;
                renderer.sortingOrder = StormOrder + 3 + i / 2;
                UseSprite(renderer);
                renderer.enabled = false;
                fogBanks[i] = renderer;
            }
        }

        void PaintFogBanks(float fog, float dt, float width, float height, float cx, float cy)
        {
            if (fogBanks == null)
                return;
            bool show = fog > 0.001f && GameConfig.WeatherLook.showMasses;
            Color bank = WeatherLook.FogWashColour();
            float bankAlpha = WeatherLook.RoadFogBankAlpha();
            float bottom = cy - height * 0.5f;
            float[] bandY = { 0.12f, 0.24f, 0.38f, 0.54f };
            float[] bandH = { 0.46f, 0.34f, 0.26f, 0.22f };
            float[] bandA = { 1f, 0.82f, 0.48f, 0.30f };
            float step = Mathf.Max(0f, dt);
            float cover = width * 1.12f;
            for (int i = 0; i < FogBankCount; i++)
            {
                if (show)
                    fogBankShift[i] += WeatherLook.FogBankSpeed(i) * step;
                float wrap = Mathf.Repeat(fogBankShift[i], cover);
                for (int copy = 0; copy < 2; copy++)
                {
                    SpriteRenderer renderer = fogBanks[i * 2 + copy];
                    renderer.enabled = show;
                    if (!show)
                        continue;
                    Vector2 size = renderer.sprite != null ? renderer.sprite.bounds.size : Vector2.one;
                    renderer.transform.localScale = new Vector3(
                        cover / Mathf.Max(0.01f, size.x),
                        height * bandH[i] / Mathf.Max(0.01f, size.y),
                        1f);
                    float x = cx - cover + wrap + copy * cover;
                    renderer.transform.position = new Vector3(x, bottom + height * bandY[i], 0f);
                    renderer.color = new Color(bank.r, bank.g, bank.b, bankAlpha * bandA[i] * fog);
                }
            }
        }

        void KeepWeatherOnTop()
        {
            if (stormRoot != null)
                stormRoot.SetAsLastSibling();
            if (weatherTint != null)
                weatherTint.sortingOrder = StormOrder - 1;
            if (stormSky != null)
                stormSky.sortingOrder = StormOrder;
            if (stormHaze != null)
                stormHaze.sortingOrder = StormOrder;
            if (stormStreaks != null)
            {
                for (int i = 0; i < stormStreaks.Length; i++)
                {
                    if (stormStreaks[i] != null)
                        stormStreaks[i].sortingOrder = StormOrder + 1;
                }
            }

            if (stormGrains != null)
                stormGrains.sortingOrder = StormOrder + 2;
            if (windGrains != null)
                windGrains.sortingOrder = StormOrder + 2;
            if (fogBanks != null)
            {
                for (int i = 0; i < fogBanks.Length; i++)
                {
                    if (fogBanks[i] != null)
                        fogBanks[i].sortingOrder = StormOrder + 3 + i / 2;
                }
            }
        }

        void PaintWindStreaks(float wind, float storm, float dt, float width, float height, float cx, float cy)
        {
            if (stormStreaks == null)
                return;
            bool show = wind > 0.001f && storm <= 0.001f;
            if (!show)
            {
                for (int i = 0; i < stormStreaks.Length; i++)
                {
                    if (stormStreaks[i] != null)
                        stormStreaks[i].enabled = false;
                }

                return;
            }

            stormShift += Mathf.Max(0f, dt) * (1.6f + wind);
            Color sand = WeatherLook.RoadGrainColour();
            float left = cx - width * 0.5f;
            Vector2 wispSize = windWispSprite != null ? windWispSprite.bounds.size : Vector2.one;
            for (int i = 0; i < stormStreaks.Length; i++)
            {
                SpriteRenderer streak = stormStreaks[i];
                if (streak == null)
                    continue;
                float lane = (i + 0.5f) / stormStreaks.Length;
                float x = left + Mathf.Repeat(lane * width + stormShift * (0.55f + (i % 3) * 0.18f), width);
                float crest = CrestOrSand(x);
                float life = Mathf.Repeat(stormShift * (0.42f + (i % 3) * 0.07f) + i * 0.37f, 1f);
                float fade = life < 0.16f ? life / 0.16f : (life > 0.70f ? (1f - life) / 0.30f : 1f);
                float lift = 0.10f + 0.22f * life;
                float length = 1.12f + (i % 3) * 0.18f;
                float tall = 0.30f + (i % 2) * 0.08f;
                streak.enabled = fade > 0.04f;
                Color wisp = Color.Lerp(sand, Color.white, 0.48f);
                streak.color = new Color(wisp.r, wisp.g, wisp.b, (0.78f + 0.16f * wind) * fade);
                streak.transform.position = new Vector3(x, crest + lift, 0f);
                streak.transform.localRotation = Quaternion.Euler(0f, 0f, 10f + (i % 3) * 5f);
                streak.transform.localScale = new Vector3(
                    length / Mathf.Max(0.01f, wispSize.x),
                    tall / Mathf.Max(0.01f, wispSize.y),
                    1f);
            }
        }

        void ApplyFogFigures()
        {
            WashFigure(mountRenderer, mountFogBase, 1f);
            WashFigure(escortGuard, escortGuardFogBase, 0.78f);
            WashFigure(escortHaggler, escortHagglerFogBase, 0.70f);
            WashFigure(passer, passerFogBase, 0.55f);
            WashFigure(passerRider, passerRiderFogBase, 0.55f);
        }

        void WashFigure(SpriteRenderer figure, Color baseColour, float nearness)
        {
            if (figure == null || !figure.gameObject.activeSelf)
                return;
            Color solid = baseColour;
            solid.a = 1f;
            if (roadFog <= 0.001f && roadStorm <= 0.001f)
            {
                figure.color = solid;
                return;
            }

            Color weather;
            float amount;
            if (roadFog >= roadStorm)
            {
                weather = WeatherLook.FogWashColour();
                amount = WeatherLook.RoadFogFigureTint(nearness) * roadFog;
            }
            else
            {
                weather = WeatherLook.RoadStormHazeColour();
                amount = WeatherLook.RoadStormFigureTint(nearness) * roadStorm;
            }

            Color washed = Color.Lerp(solid, new Color(weather.r, weather.g, weather.b, 1f), amount);
            washed.a = 1f;
            figure.color = washed;
        }

        Mesh BuildGrainMesh(int quads, out Vector3[] vertices, out Color32[] colors)
        {
            vertices = new Vector3[quads * 4];
            colors = new Color32[quads * 4];
            var uvs = new Vector2[quads * 4];
            var triangles = new int[quads * 6];
            for (int i = 0; i < quads; i++)
            {
                int v = i * 4;
                int t = i * 6;
                uvs[v] = new Vector2(0f, 0f);
                uvs[v + 1] = new Vector2(1f, 0f);
                uvs[v + 2] = new Vector2(1f, 1f);
                uvs[v + 3] = new Vector2(0f, 1f);
                triangles[t] = v;
                triangles[t + 1] = v + 1;
                triangles[t + 2] = v + 2;
                triangles[t + 3] = v;
                triangles[t + 4] = v + 2;
                triangles[t + 5] = v + 3;
            }

            var mesh = new Mesh();
            mesh.name = "RoadSandGrains";
            mesh.MarkDynamic();
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.colors32 = colors;
            mesh.triangles = triangles;
            return mesh;
        }

        MeshRenderer MakeGrainRenderer(string name, Mesh mesh, int order)
        {
            var grainObject = new GameObject(name);
            grainObject.transform.SetParent(stormRoot, false);
            var filter = grainObject.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            var renderer = grainObject.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sharedMaterial = FrontArt.SandMaterial();
            renderer.sortingOrder = order;
            renderer.enabled = false;
            return renderer;
        }

        public void Show(TravelDemoChart chart, float distance, float hour, float scroll)
        {
            if (chart == null)
                return;
            // A discontinuous move, such as the still, fills again. Scroll gaps do not.
            bool jumped = !float.IsNaN(anchoredDistance) && Mathf.Abs(distance - anchoredDistance) > ViewWidth();
            refill = forceRefill || jumped;
            forceRefill = false;
            anchoredDistance = distance;
            activeChart = chart;
            activeDistance = distance;
            if (string.IsNullOrEmpty(shownTerrain))
                shownTerrain = chart.TerrainAt(distance);
            TravelDemoChart.Mix mix = SolidMix(shownTerrain);
            KeepShown();
            float nearSpeed = LayerSpeed(chart, mix, 2);
            nearTint = MixedFill(chart, mix, true, StripSand);
            Color day = DayTint(hour);
            ShowSky(hour);
            ShowSand(chart, mix, day);
            ShowBackFill(chart, mix, day);
            ShowGround(chart, mix, distance, day);
            ShowBack(chart, mix, distance, day);
            ShowBands(chart, mix, distance, day);
            ShowProps(chart, distance, day);
            ShowHaze(hour);
            TintCaravan(day, distance, scroll, nearSpeed);
            TickPasser();
            FadeEscorts();
            ApplyFogFigures();
            fogWashFrame = Time.frameCount;
            opened = true;
        }

        public bool PasserShown
        {
            get { return passerOn && passer != null && passer.gameObject.activeSelf && passer.sprite != null; }
        }

        public bool PasserFullyInView
        {
            get
            {
                if (!PasserShown)
                    return false;
                if (passer.color.a < 0.99f)
                    return false;
                float half = ViewWidth() * 0.5f;
                float x = passer.transform.position.x;
                return x > -half + 0.6f && x < half - 0.6f;
            }
        }

        public void StartPasser(int index, bool fromAhead)
        {
            passerIndex = index;
            passerFromAhead = fromAhead;
            passerT = 0f;
            passerOn = true;
            passerHold = false;
            PlacePasser();
        }

        public void HoldPasser(int index, bool fromAhead)
        {
            StartPasser(index, fromAhead);
            passerHold = true;
            passerT = PasserSeconds * 0.5f;
            PlacePasser();
        }

        public void StopPasser()
        {
            passerOn = false;
            passerHold = false;
            if (passer != null)
                passer.gameObject.SetActive(false);
            if (passerShadow != null)
                passerShadow.gameObject.SetActive(false);
        }

        void TickPasser()
        {
            if (!passerOn)
                return;
            if (!passerHold)
            {
                float step = Time.unscaledDeltaTime;
#if UNITY_EDITOR
                step = Caravans.FrontDoor.TrailerClock.Delta(step);
#endif
                passerT += step;
            }
            if (passerT >= PasserSeconds)
            {
                StopPasser();
                return;
            }

            PlacePasser();
        }

        void PlacePasser()
        {
            EnsurePasser();
            string mount;
            MapTokens.RivalLook(passerIndex, out mount, out _);
            int rivalTier = 1;
            string rivalType = MapTokens.RiderType(mount);
            if (rivalType == "duzhu")
                rivalTier = 2;
            else if (rivalType == "pincer_beast")
                rivalTier = 3;
            Sprite sprite = RivalSprite(rivalTier);
            passer.sprite = sprite;
            passer.color = Color.white;
            passerFogBase = Color.white;
            if (passerRider != null)
            {
                passerRider.sprite = null;
                passerRider.enabled = false;
                passerRiderFogBase = Color.white;
            }
            if (sprite == null)
            {
                passer.gameObject.SetActive(false);
                if (passerShadow != null)
                    passerShadow.gameObject.SetActive(false);
                return;
            }

            float u = PasserSeconds > 0.01f ? Mathf.Clamp01(passerT / PasserSeconds) : 1f;
            float half = ViewWidth() * 0.5f;
            float span = half + 0.8f;
            float x = passerFromAhead ? Mathf.Lerp(span, -span, u) : Mathf.Lerp(-span, span, u);
            if (passerHold)
            {
                float centre = cam != null ? cam.transform.position.x : 0f;
                x = centre + 3f;
            }

            int playerTier = mountTierShown < 1 ? 1 : mountTierShown;
            float height = PlayerWorldHeight();
            float playerVisiblePx = playerTier >= 3
                ? PincerAvatarBottom - PincerAvatarTop + 1f
                : playerTier == 2
                    ? DuzhuAvatarBottom - DuzhuAvatarTop + 1f
                    : ThraskAvatarBottom - ThraskAvatarTop + 1f;
            float rivalVisiblePx = rivalTier >= 3
                ? PincerAvatarBottom - PincerAvatarTop + 1f
                : rivalTier == 2
                    ? DuzhuAvatarBottom - DuzhuAvatarTop + 1f
                    : ThraskAvatarBottom - ThraskAvatarTop + 1f;
            float playerVisible = height * playerVisiblePx / AvatarCanvasPx;
            float targetVisible = playerVisible * TierHeight(rivalTier) / TierHeight(playerTier);
            float scale = rivalVisiblePx > 0.01f ? targetVisible * AvatarPpu / rivalVisiblePx : 1f;

            float rivalWidth = Mathf.Abs(sprite.bounds.size.x * scale);
            float rivalHeight = sprite.bounds.size.y * scale;
            float plant = CrestOrSand(x) - MountSink * rivalHeight;

            // Shrink the way LimitMount does when the figure would rise past the road picture.
            float viewH = cam != null && cam.orthographicSize > 0.01f ? cam.orthographicSize * 2f : MountViewHeight;
            float halfH = cam != null ? cam.orthographicSize : viewH * 0.5f;
            float camY = cam != null ? cam.transform.position.y : CameraY;
            float ceiling = camY + halfH;
            float localH = sprite.bounds.size.y;
            if (localH < 0.01f)
                localH = AvatarCanvasPx / AvatarPpu;
            float rise = localH * (1f - MountSink);
            if (rise > 0.0001f)
            {
                float room = ceiling - CrestOrSand(x);
                if (room > 0.0001f)
                {
                    float limit = room / rise;
                    if (limit < scale)
                    {
                        scale = limit;
                        rivalWidth = Mathf.Abs(sprite.bounds.size.x * scale);
                        rivalHeight = sprite.bounds.size.y * scale;
                        plant = CrestOrSand(x) - MountSink * rivalHeight;
                    }
                }
            }
            if (scale < 0.01f)
                scale = 0.01f;

            if (passerHold)
            {
                x = ClearHoldX(x, rivalWidth);
                rivalHeight = sprite.bounds.size.y * scale;
                plant = CrestOrSand(x) - MountSink * rivalHeight;
            }

            float canvasBottom = plant;
            float minY = sprite.bounds.min.y * scale;
            passer.transform.position = new Vector3(x, canvasBottom - minY, 0f);
            // Avatar art faces right. From ahead it flips to face left; from behind it stays unflipped.
            float face = passerFromAhead ? -1f : 1f;
            passer.transform.localScale = new Vector3(face * scale, scale, 1f);
            passerFogBase = Color.white;
            passer.color = passerFogBase;
            passer.sortingOrder = RoadOrder(PasserOrder);
            passer.gameObject.SetActive(true);
            PlaceContactShadow(passerShadow, x, rivalWidth, PasserOrder, 1f);
        }

        float ClearHoldX(float holdX, float rivalWidth)
        {
            float playerWidth = MountWorldWidth();
            float need = playerWidth * 0.5f + rivalWidth * 0.5f + PasserGap;
            if (Mathf.Abs(holdX - CaravanX) >= need)
                return holdX;
            float half = ViewWidth() * 0.5f;
            float right = CaravanX + need;
            if (right < half - 0.6f)
                return right;
            return CaravanX - need;
        }

        float PasserFade(float rivalX, float rivalWidth)
        {
            float playerWidth = MountWorldWidth();
            float touch = playerWidth * 0.5f + rivalWidth * 0.5f;
            float clear = touch + PasserGap;
            float dx = Mathf.Abs(rivalX - CaravanX);
            if (dx >= clear)
                return 1f;
            if (dx <= touch)
                return 0f;
            return (dx - touch) / PasserGap;
        }

        float MountWorldWidth()
        {
            if (mountRenderer != null && mountRenderer.sprite != null && caravan != null)
            {
                float shown = Mathf.Abs(mountRenderer.sprite.bounds.size.x * caravan.localScale.x);
                if (shown > 0.01f)
                    return shown;
            }

            return 1.2f;
        }

        static Sprite RivalSprite(int tier)
        {
            string path = tier >= 3
                ? PincerSprite
                : tier == 2
                    ? DuzhuSprite
                    : RivalThraskSprite;
            Sprite sprite = TravelDemoSprites.LoadOrNull(path);
            if (sprite == null && path != RivalThraskSprite)
                sprite = TravelDemoSprites.LoadOrNull(RivalThraskSprite);
            return sprite;
        }

        // The rival matches the mount that is on the road. Same lane, same height.
        float PlayerWorldHeight()
        {
            if (mountRenderer != null && mountRenderer.sprite != null && caravan != null)
            {
                float shown = mountRenderer.sprite.bounds.size.y * Mathf.Abs(caravan.localScale.y);
                if (shown > 0.01f)
                    return shown;
            }

            float viewH = cam != null && cam.orthographicSize > 0.01f ? cam.orthographicSize * 2f : MountViewHeight;
            int tier = mountTierShown < 1 ? 1 : mountTierShown;
            return viewH * MountScreenShare * TierHeight(tier);
        }

        void EnsurePasser()
        {
            if (passer != null)
                return;
            var host = new GameObject("Passer");
            host.transform.SetParent(transform, false);
            passer = host.AddComponent<SpriteRenderer>();
            passer.sortingOrder = RoadOrder(PasserOrder);
            passer.color = Color.white;
            passerFogBase = Color.white;
            UseSprite(passer);
            var riderHost = new GameObject("Rider");
            riderHost.transform.SetParent(host.transform, false);
            passerRider = riderHost.AddComponent<SpriteRenderer>();
            passerRider.sortingOrder = RoadOrder(PasserOrder + 1);
            passerRider.enabled = false;
            UseSprite(passerRider);
            passerShadow = MakeDisc("PasserShadow", TravelDemoSprites.ContactShadow());
            passerShadow.sortingOrder = RoadOrder(PasserShadowOrder);
        }

        static TravelDemoChart.Mix SolidMix(string terrain)
        {
            TravelDemoChart.Mix mix;
            string name = string.IsNullOrEmpty(terrain) ? "Dune Sea" : terrain;
            mix.a = name;
            mix.b = name;
            mix.bWeight = 0f;
            return mix;
        }

        void KeepShown()
        {
            farKeep.Clear();
            midKeep.Clear();
            nearKeep.Clear();
            string terrain = string.IsNullOrEmpty(shownTerrain) ? "Dune Sea" : shownTerrain;
            farKeep.Add(terrain);
            midKeep.Add(terrain);
            nearKeep.Add(terrain);
        }

        void ClearGroundStrips()
        {
            for (int i = 0; i < grounds.Count; i++)
            {
                if (grounds[i].root != null)
                    Destroy(grounds[i].root.gameObject);
            }

            grounds.Clear();
        }

        void ClearBackStrips()
        {
            for (int i = 0; i < backs.Count; i++)
            {
                if (backs[i].root != null)
                    Destroy(backs[i].root.gameObject);
            }

            backs.Clear();
        }

        Material SpriteMaterial()
        {
            if (unlit != null)
                return unlit;
            Material loaded = Resources.Load<Material>("Art/Travel/RoadSprite");
            if (loaded != null)
            {
                unlit = new Material(loaded);
                unlit.name = "TravelDemoSprite";
                unlit.hideFlags = HideFlags.HideAndDontSave;
                return unlit;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");
            unlit = new Material(shader);
            unlit.name = "TravelDemoSprite";
            unlit.hideFlags = HideFlags.HideAndDontSave;
            return unlit;
        }

        void UseSprite(SpriteRenderer renderer)
        {
            if (renderer == null)
                return;
            renderer.sharedMaterial = SpriteMaterial();
        }

        Material EdgeMaterial()
        {
            if (edge != null)
                return edge;
            Shader shader = Shader.Find("Caravans/TravelDemoEdge");
            if (shader == null)
                return SpriteMaterial();
            edge = new Material(shader);
            edge.name = "TravelDemoEdge";
            edge.hideFlags = HideFlags.HideAndDontSave;
            return edge;
        }

        void ApplyEdge(SpriteRenderer renderer, float edgeUv)
        {
            if (edgeBlock == null)
                edgeBlock = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(edgeBlock);
            edgeBlock.SetFloat("_Edge", edgeUv);
            renderer.SetPropertyBlock(edgeBlock);
        }

        // Dawn, midday, dusk, night. The 1 h windows before morning and night pass through dawn and dusk.
        static readonly string[] SkyNames = { "dawn", "midday", "dusk", "night" };
        const int SkyDawn = 0;
        const int SkyMidday = 1;
        const int SkyDusk = 2;
        const int SkyNight = 3;

        static readonly Color[] GroundTints =
        {
            new Color(1.07f, 1.18f, 1.43f, 1f),
            new Color(1.07f, 1.10f, 1.05f, 1f),
            new Color(1.00f, 0.81f, 0.69f, 1f),
            new Color(0.32f, 0.45f, 0.73f, 1f),
        };

        struct SkyBlend
        {
            public int back;
            public int front;
            public float frontWeight;

            public static SkyBlend Hold(int sky)
            {
                SkyBlend blend;
                blend.back = sky;
                blend.front = sky;
                blend.frontWeight = 0f;
                return blend;
            }

            public static SkyBlend Through(float hour, float start, int before, int mid, int after)
            {
                float t = hour - start;
                SkyBlend blend;
                if (t < 0.5f)
                {
                    blend.back = before;
                    blend.front = mid;
                    blend.frontWeight = Mathf.SmoothStep(0f, 1f, t / 0.5f);
                    return blend;
                }

                blend.back = mid;
                blend.front = after;
                blend.frontWeight = Mathf.SmoothStep(0f, 1f, (t - 0.5f) / 0.5f);
                return blend;
            }
        }

        public static Color DayTint(float hour)
        {
            SkyBlend blend = SkyBlendAt(hour);
            Color back = GroundTints[blend.back];
            if (blend.frontWeight <= 0.0001f || blend.front == blend.back)
                return back;
            return Color.Lerp(back, GroundTints[blend.front], blend.frontWeight);
        }

        // Dawn is the hour before morning, dusk the hour before night. Each window holds the named sky at its middle.
        static SkyBlend SkyBlendAt(float hour)
        {
            float dawn = EconomyRates.MorningHour;
            float dusk = EconomyRates.NightHour;
            float h = Mathf.Repeat(hour, 24f);
            float dawnStart = dawn - 1f;
            float duskStart = dusk - 1f;
            if (h >= dawn && h < duskStart)
                return SkyBlend.Hold(SkyMidday);
            if (h >= dusk || h < dawnStart)
                return SkyBlend.Hold(SkyNight);
            if (h < dawn)
                return SkyBlend.Through(h, dawnStart, SkyNight, SkyDawn, SkyMidday);
            return SkyBlend.Through(h, duskStart, SkyMidday, SkyDusk, SkyNight);
        }

        static Sprite[] LoadSkySet(string prefix)
        {
            var sprites = new Sprite[SkyNames.Length];
            for (int i = 0; i < SkyNames.Length; i++)
                sprites[i] = TravelDemoSprites.LoadOrNull("Art/Travel/Sky/" + prefix + SkyNames[i]);
            return sprites;
        }

        SpriteRenderer MakeBand(Transform parent, string name, int order)
        {
            var host = new GameObject(name);
            host.transform.SetParent(parent, false);
            var renderer = host.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = order;
            UseSprite(renderer);
            return renderer;
        }

        void ShowSky(float hour)
        {
            if (skyBack == null)
                return;
            WarnMissingSky();
            if ((TravelRoad.BarePicture || TravelRoad.FullFrame) && CoverBareBand(sky, skyBack, skyFront, skySprites, hour))
                return;
            float height = SkyHeightPx / SkyPpu;
            float top = WorldFromTop(0f);
            PlaceBand(sky, skyBack, skyFront, skySprites, SkyBlendAt(hour), ViewWidth(), height, top - height * 0.5f);
        }

        void ShowHaze(float hour)
        {
            if (hazeBack == null)
                return;
            float height = HazeHeightPx / SkyPpu;
            float top = WorldFromTop(HazeTopPx);
            float width = TravelRoad.BarePicture || TravelRoad.FullFrame ? BareSpanWidth() : ViewWidth();
            PlaceBand(hazeRoot, hazeBack, hazeFront, hazeSprites, SkyBlendAt(hour), width, height, top - height * 0.5f);
        }

        bool CoverBareBand(Transform root, SpriteRenderer back, SpriteRenderer front, Sprite[] art, float hour)
        {
            float width;
            float height;
            float cx;
            float cy;
            if (!VisibleSpan(out width, out height, out cx, out cy))
                return false;
            width *= 1.04f;
            height *= 1.04f;
            SkyBlend blend = SkyBlendAt(hour);
            root.localScale = Vector3.one;
            root.position = new Vector3(cx, cy, 0f);
            Sprite backSprite = BandSprite(art, blend.back);
            bool have = backSprite != null;
            back.gameObject.SetActive(have);
            if (have)
                PaintCover(back, backSprite, width, height, 1f);
            Sprite frontSprite = blend.front == blend.back ? null : BandSprite(art, blend.front);
            bool over = have && frontSprite != null && blend.frontWeight > 0.001f;
            front.gameObject.SetActive(over);
            if (over)
                PaintCover(front, frontSprite, width, height, blend.frontWeight);
            return true;
        }

        static void PaintCover(SpriteRenderer renderer, Sprite sprite, float width, float height, float alpha)
        {
            if (renderer.sprite != sprite)
                renderer.sprite = sprite;
            renderer.drawMode = SpriteDrawMode.Simple;
            Vector2 size = sprite.bounds.size;
            renderer.transform.localScale = new Vector3(
                width / Mathf.Max(0.01f, size.x),
                height / Mathf.Max(0.01f, size.y),
                1f);
            renderer.color = new Color(1f, 1f, 1f, alpha);
        }

        bool VisibleSpan(out float width, out float height, out float cx, out float cy)
        {
            width = ViewWidth();
            height = cam != null ? cam.orthographicSize * 2f : 10.8f;
            cx = cam != null ? cam.transform.position.x : 0f;
            cy = cam != null ? cam.transform.position.y : CameraY;
            if (cam == null)
                return false;
            Matrix4x4 projection = cam.projectionMatrix;
            if (Mathf.Abs(projection.m00) < 0.00001f || Mathf.Abs(projection.m11) < 0.00001f)
                return true;
            width = 2f / Mathf.Abs(projection.m00);
            height = 2f / Mathf.Abs(projection.m11);
            cx = cam.transform.position.x - projection.m03 / projection.m00;
            cy = cam.transform.position.y - projection.m13 / projection.m11;
            return true;
        }

        float BareSpanWidth()
        {
            float width;
            float height;
            float cx;
            float cy;
            if (!VisibleSpan(out width, out height, out cx, out cy))
                return ViewWidth() + 4f;
            return width + 1f;
        }

        void BareFillSpan(ref float width, ref float bottom)
        {
            if (!TravelRoad.BarePicture && !TravelRoad.FullFrame)
                return;
            float spanW;
            float spanH;
            float cx;
            float cy;
            if (!VisibleSpan(out spanW, out spanH, out cx, out cy))
                return;
            width = spanW + 1f;
            float visBottom = cy - spanH * 0.5f;
            if (visBottom < bottom)
                bottom = visBottom;
        }

        void PlaceBand(Transform root, SpriteRenderer back, SpriteRenderer front, Sprite[] art, SkyBlend blend, float width, float height, float centerY)
        {
            float x = cam != null ? cam.transform.position.x : 0f;
            root.localScale = Vector3.one;
            root.position = new Vector3(x, centerY, 0f);
            Sprite backSprite = BandSprite(art, blend.back);
            bool have = backSprite != null;
            back.gameObject.SetActive(have);
            if (have)
                PaintBand(back, backSprite, width, height, 1f);
            Sprite frontSprite = blend.front == blend.back ? null : BandSprite(art, blend.front);
            bool over = have && frontSprite != null && blend.frontWeight > 0.001f;
            front.gameObject.SetActive(over);
            if (over)
                PaintBand(front, frontSprite, width, height, blend.frontWeight);
        }

        static Sprite BandSprite(Sprite[] art, int index)
        {
            if (art == null || index < 0 || index >= art.Length)
                return null;
            return art[index];
        }

        static void PaintBand(SpriteRenderer renderer, Sprite sprite, float width, float height, float alpha)
        {
            if (renderer.sprite != sprite)
                renderer.sprite = sprite;
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.transform.localScale = Vector3.one;
            renderer.size = new Vector2(Mathf.Max(0.01f, width), height);
            renderer.color = new Color(1f, 1f, 1f, alpha);
        }

        void WarnMissingSky()
        {
            if (skyWarned || skySprites == null || skySprites.Length == 0 || skySprites[0] != null)
                return;
            skyWarned = true;
            Debug.LogWarning("Travel sky art is missing from Art/Travel/Sky.");
        }

        void ShowGround(TravelDemoChart chart, TravelDemoChart.Mix mix, float distance, Color day)
        {
            for (int i = 0; i < nearKeep.Count; i++)
            {
                if (!NearTiles(chart, nearKeep[i]))
                    PlaceGround(chart, nearKeep[i]);
            }

            float viewW = TravelRoad.BarePicture || TravelRoad.FullFrame ? BareSpanWidth() : ViewWidth();
            for (int i = 0; i < grounds.Count; i++)
            {
                GroundStrip strip = grounds[i];
                bool kept = Listed(nearKeep, strip.terrain);
                float alpha = kept ? Weight(mix, strip.terrain) : 0f;
                strip.root.gameObject.SetActive(alpha > 0.01f);
                strip.renderer.maskInteraction = SpriteMaskInteraction.None;
                float tile = strip.tile > 0.25f ? strip.tile : 4f;
                float shift = Mathf.Repeat(distance * strip.parallax, tile);
                // The shift walks a full tile. Four extra tiles keep one spare tile past each edge.
                float width = viewW + tile * 4f;
                strip.root.position = new Vector3(-shift, strip.y, 0f);
                strip.renderer.size = new Vector2(width / Mathf.Max(0.01f, strip.root.localScale.x), strip.bandHeight);
                Color lift = strip.lift;
                strip.renderer.color = new Color(lift.r * day.r, lift.g * day.g, lift.b * day.b, alpha);
            }
        }

        void ShowBack(TravelDemoChart chart, TravelDemoChart.Mix mix, float distance, Color day)
        {
            PlaceBack(chart, mix.a);
            if (mix.b != mix.a)
                PlaceBack(chart, mix.b);
            float viewW = TravelRoad.BarePicture || TravelRoad.FullFrame ? BareSpanWidth() : ViewWidth();
            for (int i = 0; i < backs.Count; i++)
            {
                GroundStrip strip = backs[i];
                float alpha = Weight(mix, strip.terrain);
                strip.root.gameObject.SetActive(alpha > 0.01f && strip.renderer.sprite != null);
                float tile = strip.tile > 0.25f ? strip.tile : 4f;
                float shift = Mathf.Repeat(distance * strip.parallax, tile);
                float width = viewW + tile * 3f;
                strip.root.position = new Vector3(-shift, strip.y, 0f);
                strip.renderer.size = new Vector2(width, strip.bandHeight);
                Color lift = strip.lift;
                strip.renderer.color = new Color(lift.r * day.r, lift.g * day.g, lift.b * day.b, alpha);
            }
        }

        void PlaceBack(TravelDemoChart chart, string terrain)
        {
            for (int i = 0; i < backs.Count; i++)
            {
                if (backs[i].terrain == terrain)
                    return;
            }

            TravelKitsFile.Terrain kit = chart.Kits != null ? chart.Kits.Find(terrain) : null;
            if (kit == null || string.IsNullOrEmpty(kit.back))
                return;
            Sprite sprite = TravelDemoSprites.LoadOrNull(kit.back);
            if (sprite == null)
                return;

            var host = new GameObject("Back " + terrain);
            host.transform.SetParent(transform, false);
            float scaleY = 0.62f;
            host.transform.localScale = new Vector3(1f, scaleY, 1f);
            var renderer = host.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.sortingOrder = -30;
            UseSprite(renderer);
            float worldH = sprite.bounds.size.y * scaleY;
            var strip = new GroundStrip();
            strip.terrain = terrain;
            strip.root = host.transform;
            strip.renderer = renderer;
            strip.tile = sprite.bounds.size.x;
            strip.parallax = kit.backSpeed > 0.001f ? kit.backSpeed : 0.08f;
            strip.bandHeight = sprite.bounds.size.y;
            strip.scaleY = scaleY;
            strip.y = SandTop - worldH * 0.5f;
            strip.lift = new Color(0.88f, 0.90f, 0.94f, 1f);
            backs.Add(strip);
        }

        static bool NearTiles(TravelDemoChart chart, string terrain)
        {
            TravelKitsFile.Terrain kit = chart.Kits != null ? chart.Kits.Find(terrain) : null;
            return kit != null && kit.nearTiles && kit.near != null && kit.near.Length > 0;
        }

        void PlaceGround(TravelDemoChart chart, string terrain)
        {
            for (int i = 0; i < grounds.Count; i++)
            {
                if (grounds[i].terrain == terrain)
                    return;
            }

            var host = new GameObject("Ground " + terrain);
            host.transform.SetParent(transform, false);
            var renderer = host.AddComponent<SpriteRenderer>();
            TravelKitsFile.Terrain kit = chart.Kits != null ? chart.Kits.Find(terrain) : null;
            Sprite sprite = kit != null ? TravelDemoSprites.LoadOrNull(kit.ground) : null;
            if (sprite == null)
                sprite = TravelDemoSprites.Ground(terrain);
            renderer.sprite = sprite;
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.sortingOrder = GroundOrder;
            UseSprite(renderer);
            var strip = new GroundStrip();
            strip.terrain = terrain;
            strip.root = host.transform;
            strip.renderer = renderer;
            strip.tile = sprite != null ? sprite.bounds.size.x : 4f;
            grounds.Add(strip);
        }

        void ShowBands(TravelDemoChart chart, TravelDemoChart.Mix mix, float distance, Color day)
        {
            int key = LayoutKey(chart);
            fillWindow = !opened || refill;
            if (refill)
            {
                for (int i = 0; i < streams.Count; i++)
                    streams[i].started = false;
            }

            if (layoutKey != key)
            {
                ClearStreams();
                layoutKey = key;
                fillWindow = true;
            }

            for (int i = 0; i < farKeep.Count; i++)
                EnsureLayer(chart, farKeep[i], 0);
            for (int i = 0; i < midKeep.Count; i++)
                EnsureLayer(chart, midKeep[i], 1);
            for (int i = 0; i < nearKeep.Count; i++)
                EnsureLayer(chart, nearKeep[i], 2);
            DropStreams();

            float half = ViewWidth() * 0.5f;
            if (TravelRoad.BarePicture || TravelRoad.FullFrame)
                half = BareSpanWidth() * 0.5f;
            for (int i = 0; i < streams.Count; i++)
            {
                LayerStream stream = streams[i];
                if (stream.layer < 2 && LayerPaired(stream.layer) && !IsDriver(stream))
                {
                    stream.started = true;
                    continue;
                }

                FillStream(stream, distance, half, fillWindow);
                if (stream.layer < 2 && LayerPaired(stream.layer))
                    SyncLayer(stream);
            }

            for (int i = 0; i < streams.Count; i++)
            {
                LayerStream stream = streams[i];
                float alpha = Weight(mix, stream.terrain);
                PlaceStream(stream, distance, half, day, alpha);
            }
        }

        void EnsureLayer(TravelDemoChart chart, string terrain, int layer)
        {
            TravelKitsFile.Terrain kit = chart.Kits != null ? chart.Kits.Find(terrain) : null;
            float farSpeed = kit != null && kit.farSpeed > 0.001f ? kit.farSpeed : FarParallax;
            float midSpeed = kit != null && kit.midSpeed > 0.001f ? kit.midSpeed : MidParallax;
            float nearSpeed = kit != null && kit.nearSpeed > 0.001f ? kit.nearSpeed : NearParallax;
            if (kit != null && layer == 1)
            {
                string[] nearProps;
                string[] midProps;
                kit.SplitProps(out nearProps, out midProps);
                if (midProps != null && midProps.Length > 0)
                    artProps = midProps;
                else if (kit.props != null && kit.props.Length > 0)
                    artProps = kit.props;
            }

            if (layer == 0)
                EnsureStream(chart, terrain, 0, farSpeed, FarOrder, new Color(0.78f, 0.84f, 0.96f, 1f));
            else if (layer == 1)
                EnsureStream(chart, terrain, 1, midSpeed, MidOrder, new Color(0.94f, 0.90f, 0.84f, 1f));
            else
            {
                int nearOrder = kit != null && kit.nearTiles ? GroundOrder : NearOrder;
                EnsureStream(chart, terrain, 2, nearSpeed, nearOrder, Color.white);
            }
        }

        static int LayoutKey(TravelDemoChart chart)
        {
            unchecked
            {
                int hash = chart.Seed == 0 ? 1 : chart.Seed;
                hash = hash * 397 ^ (chart.RouteIndex + 1) * 17;
                hash = hash * 397 ^ (chart.Forward ? 17 : 31);
                return hash;
            }
        }

        void EnsureTrio(TravelDemoChart chart, string terrain)
        {
            TravelKitsFile.Terrain kit = chart.Kits != null ? chart.Kits.Find(terrain) : null;
            float farSpeed = kit != null && kit.farSpeed > 0.001f ? kit.farSpeed : FarParallax;
            float midSpeed = kit != null && kit.midSpeed > 0.001f ? kit.midSpeed : MidParallax;
            float nearSpeed = kit != null && kit.nearSpeed > 0.001f ? kit.nearSpeed : NearParallax;
            if (kit != null)
            {
                string[] nearProps;
                string[] midProps;
                kit.SplitProps(out nearProps, out midProps);
                if (midProps != null && midProps.Length > 0)
                    artProps = midProps;
                else if (kit.props != null && kit.props.Length > 0)
                    artProps = kit.props;
            }

            EnsureStream(chart, terrain, 0, farSpeed, FarOrder, new Color(0.78f, 0.84f, 0.96f, 1f));
            EnsureStream(chart, terrain, 1, midSpeed, MidOrder, new Color(0.94f, 0.90f, 0.84f, 1f));
            int nearOrder = kit != null && kit.nearTiles ? GroundOrder : NearOrder;
            EnsureStream(chart, terrain, 2, nearSpeed, nearOrder, Color.white);
        }

        void EnsureStream(TravelDemoChart chart, string terrain, int layer, float parallax, int order, Color lift)
        {
            for (int i = 0; i < streams.Count; i++)
            {
                if (streams[i].terrain == terrain && streams[i].layer == layer)
                    return;
            }

            var stream = new LayerStream();
            stream.terrain = terrain;
            stream.layer = layer;
            stream.parallax = parallax;
            stream.order = order;
            stream.lift = lift;
            stream.y = layer == 0 ? Horizon + 1.35f : layer == 1 ? Horizon + 0.05f : Horizon - 1.05f;
            stream.minGap = layer == 0 ? 7.5f : layer == 1 ? 4.2f : 5.5f;
            stream.maxGap = layer == 0 ? 12f : layer == 1 ? 7f : 9f;
            stream.minScale = layer == 0 ? 1.7f : 1.05f;
            stream.maxScale = layer == 0 ? 2.5f : 1.7f;
            TravelKitsFile.Terrain kit = chart.Kits != null ? chart.Kits.Find(terrain) : null;
            if (layer == 0)
                stream.paths = kit != null ? kit.far : null;
            else if (layer == 1)
                stream.paths = kit != null ? kit.mid : null;
            else
                stream.paths = kit != null ? kit.near : null;
            stream.rng = new System.Random(MixSeed(chart.Seed, terrain, layer));
            WarmProfiles(stream.paths);
            if (kit != null)
            {
                string[] nearProps;
                string[] midProps;
                kit.SplitProps(out nearProps, out midProps);
                stream.midPaths = midProps;
                stream.oncePerScreen = kit.oncePerScreen;
                stream.midPropMin = kit.midPropMin;
                stream.midPropMax = kit.midPropMax;
                stream.midMinDepth = kit.midMinDepth;
                stream.nearOverlapPx = kit.nearOverlapPx;
            }

            float native = NativeWidth(stream.paths);
            bool painted = native > 8f;
            if (layer == 2 && kit != null && kit.nearTiles && native > 0.5f)
            {
                stream.tiles = true;
                float nearScale = kit.nearScale > 0.01f ? kit.nearScale : NearScale;
                stream.minScale = nearScale;
                stream.maxScale = nearScale;
                stream.scaleY = nearScale;
                stream.minGap = native * stream.minScale;
                stream.maxGap = stream.minGap;
                stream.y = GroundLine;
                stream.lift = Color.white;
                CacheTile(stream);
            }
            else if (painted && layer == 0)
            {
                stream.planted = true;
                float farMin = kit != null && kit.farScale > 0.01f ? kit.farScale : 0.59f;
                float farMax = kit != null && kit.farScaleMax > 0.01f ? kit.farScaleMax : farMin;
                stream.minScale = farMin;
                stream.maxScale = farMax;
                stream.fadePx = kit != null && kit.farFade > 0.5f ? kit.farFade : 36f;
                stream.explicitBottom = kit != null && kit.farBottom > 1f;
                stream.bottomPx = stream.explicitBottom ? kit.farBottom : 0f;
                stream.y = stream.explicitBottom ? WorldFromTop(kit.farBottom) : FarContact;
                stream.stepByWidth = kit != null && kit.pieceSpacing;
                stream.gapExtra = kit != null ? kit.farGapPx / 100f : 0f;
                stream.overlapPx = kit != null ? kit.farOverlapPx : 0f;
                stream.overlapBelowPx = kit != null ? kit.farOverlapBelowPx : 0f;
                BindFarScales(stream, kit);
                if (!stream.stepByWidth)
                {
                    stream.minGap = native * 0.34f;
                    stream.maxGap = native * 0.52f;
                }

                stream.lift = new Color(0.90f, 0.93f, 0.97f, 1f);
                stream.widest = Widest(stream);
            }
            else if (painted && layer == 1)
            {
                stream.planted = true;
                float midMin = kit != null && kit.midScale > 0.01f ? kit.midScale : 0.93f;
                float midMax = kit != null && kit.midScaleMax > 0.01f ? kit.midScaleMax : midMin;
                stream.minScale = midMin;
                stream.maxScale = midMax;
                stream.explicitBottom = kit != null && kit.midBottom > 1f;
                stream.bottomPx = stream.explicitBottom ? kit.midBottom : 0f;
                stream.y = stream.explicitBottom ? WorldFromTop(kit.midBottom) : GroundLine;
                stream.minGap = native * 0.46f;
                stream.maxGap = native * 0.70f;
                stream.lift = Color.white;
                stream.widest = Widest(stream);
            }
            else
            {
                stream.widest = Widest(stream);
            }

            streams.Add(stream);
        }

        static float NativeWidth(string[] paths)
        {
            float width = 0f;
            if (paths == null)
                return width;
            for (int i = 0; i < paths.Length; i++)
            {
                Sprite sprite = TravelDemoSprites.LoadOrNull(paths[i]);
                if (sprite != null)
                    width = Mathf.Max(width, sprite.bounds.size.x);
            }

            return width;
        }

        static void BindFarScales(LayerStream stream, TravelKitsFile.Terrain kit)
        {
            stream.pathScale = null;
            if (kit == null || stream.paths == null)
                return;
            float[] scales = new float[stream.paths.Length];
            bool any = false;
            for (int i = 0; i < stream.paths.Length; i++)
            {
                float scale = kit.FarScaleOf(stream.paths[i]);
                scales[i] = scale;
                if (scale > 0.01f)
                    any = true;
            }

            if (any)
                stream.pathScale = scales;
        }

        static float ScaleFor(LayerStream stream, int index)
        {
            if (stream.pathScale != null && index >= 0 && index < stream.pathScale.Length && stream.pathScale[index] > 0.01f)
                return stream.pathScale[index];
            return stream.maxScale > 0.01f ? stream.maxScale : stream.minScale;
        }

        static float Widest(LayerStream stream)
        {
            float width = 0f;
            if (stream.paths != null)
            {
                for (int i = 0; i < stream.paths.Length; i++)
                {
                    Sprite sprite = TravelDemoSprites.LoadOrNull(stream.paths[i]);
                    if (sprite != null)
                        width = Mathf.Max(width, sprite.bounds.size.x * ScaleFor(stream, i));
                }
            }

            if (width <= 0.01f)
            {
                Sprite sprite = TravelDemoSprites.Feature(stream.terrain, stream.layer, 0);
                if (sprite != null)
                    width = sprite.bounds.size.x * (stream.maxScale > 0.01f ? stream.maxScale : stream.minScale);
            }

            if (width <= 0.01f)
                width = 3f;
            return width;
        }

        void CacheTile(LayerStream stream)
        {
            int count = stream.paths != null && stream.paths.Length > 0 ? stream.paths.Length : 1;
            stream.tileVariant = stream.rng.Next(0, count);
            Sprite sprite = SpriteAt(stream.paths, stream.tileVariant, stream.terrain, stream.layer);
            float scale = stream.minScale;
            float spriteWidth = sprite != null ? sprite.bounds.size.x : 4f;
            float ppu = sprite != null && sprite.pixelsPerUnit > 0.01f ? sprite.pixelsPerUnit : 100f;
            float overlap = stream.nearOverlapPx / ppu * scale;
            float width = Mathf.Max(0.5f, spriteWidth * scale);
            if (overlap > width * 0.25f)
                overlap = width * 0.25f;
            stream.tileWidth = width;
            stream.tileStep = Mathf.Max(0.25f, width - overlap);
            stream.widest = width;
        }

        static float TileStart(LayerStream stream, float travel, float half, bool placeOnScreen)
        {
            float step = Mathf.Max(0.25f, stream.tileStep);
            float lead = placeOnScreen ? -half - step : half + SpawnMargin;
            float minLeft = travel + lead;
            int n = placeOnScreen
                ? Mathf.FloorToInt(minLeft / step)
                : Mathf.CeilToInt(minLeft / step - 0.0001f);
            return n * step;
        }

        void FillStream(LayerStream stream, float distance, float half, bool placeOnScreen)
        {
            float travel = distance * stream.parallax;
            // A terrain that joins after the first frame, including a biome picked from the
            // debug bar, still has to cover the view. Later frames only spawn ahead.
            bool cover = placeOnScreen || !stream.started;
            if (!stream.started && !stream.stepByWidth)
            {
                stream.started = true;
                if (stream.tiles)
                    stream.cursor = TileStart(stream, travel, half, cover);
                else if (cover)
                    stream.cursor = travel - half - stream.widest;
                else
                    stream.cursor = travel + half + SpawnMargin;
            }

            if (stream.tiles)
                FillTiles(stream, travel, half);
            else if (stream.stepByWidth)
                FillByWidth(stream, travel, half, cover);
            else
                FillFeatures(stream, travel, half, cover);
        }

        void FillTiles(LayerStream stream, float travel, float half)
        {
            float step = Mathf.Max(0.25f, stream.tileStep);
            float width = stream.tileWidth > 0.01f ? stream.tileWidth : step;
            int skip = 0;
            while (skip < 64 && stream.cursor + width - travel < -half)
            {
                stream.cursor += step;
                skip++;
            }

            int spawn = 0;
            while (spawn < 64 && stream.cursor - travel <= half + SpawnMargin + TileLead)
            {
                SpawnTile(stream);
                spawn++;
            }
        }

        void FillFeatures(LayerStream stream, float travel, float half, bool placeOnScreen)
        {
            // On-screen backfill only on the first fill. A lagging cursor jumps past the right edge.
            bool cover = placeOnScreen;
            int skipGuard = 0;
            int spawnGuard = 0;
            while (spawnGuard < 64)
            {
                if (stream.cursor - travel > half + SpawnMargin + stream.widest)
                    break;
                float gap = Mathf.Lerp(stream.minGap, stream.maxGap, (float)stream.rng.NextDouble());
                stream.cursor += gap;
                LayerStream hosted = Spawn(stream, travel, half, cover);
                if (hosted == null)
                {
                    skipGuard++;
                    if (skipGuard >= 64)
                        break;
                    continue;
                }

                int last = hosted.pieces.Count - 1;
                if (last < 0)
                    break;
                Piece piece = hosted.pieces[last];
                if (piece.stripX + piece.halfWidth - travel < -half)
                {
                    ReleasePiece(hosted, last);
                    skipGuard++;
                    if (skipGuard >= 64)
                        break;
                    continue;
                }

                spawnGuard++;
                if (!cover && piece.stripX - piece.halfWidth - travel >= half + SpawnMargin - 0.02f)
                    break;
            }
        }

        void SpawnTile(LayerStream stream)
        {
            Sprite sprite = SpriteAt(stream.paths, stream.tileVariant, stream.terrain, stream.layer);
            float scale = stream.minScale;
            float scaleY = stream.scaleY > 0.01f ? stream.scaleY : scale;
            float spriteHeight = sprite != null ? sprite.bounds.size.y : 1.15f;
            float width = stream.tileWidth > 0.01f ? stream.tileWidth : Mathf.Max(0.5f, (sprite != null ? sprite.bounds.size.x : 4f) * scale);
            float step = stream.tileStep > 0.01f ? stream.tileStep : width;
            Piece piece = TakePiece(stream, "GroundStrip");
            piece.root.localScale = new Vector3(scale, scaleY, 1f);
            piece.renderer.sprite = sprite;
            piece.renderer.flipX = false;
            piece.renderer.sharedMaterial = SpriteMaterial();
            piece.renderer.SetPropertyBlock(null);
            piece.renderer.sortingOrder = RoadOrder(stream.order);
            piece.halfWidth = width * 0.5f;
            piece.stripX = stream.cursor + piece.halfWidth;
            // Centre pivot. The crest line, not the texture top, is the ground.
            float top = GroundLine + NearCrest * scaleY;
            piece.y = top - spriteHeight * scaleY * 0.5f;
            stream.cursor += step;
        }

        void FillByWidth(LayerStream stream, float travel, float half, bool placeOnScreen)
        {
            if (!stream.started)
            {
                stream.started = true;
                float lead = stream.widest > 0.5f ? stream.widest : 8f;
                stream.cursor = placeOnScreen ? travel - half - lead : travel + half + SpawnMargin;
            }

            int guard = 0;
            while (guard < 64 && stream.cursor - travel < half + SpawnMargin)
            {
                guard++;
                Sprite sprite;
                float scale;
                float width;
                float step;
                if (!PickWidth(stream, travel, half, out sprite, out scale, out width, out step))
                {
                    stream.cursor += 2f;
                    continue;
                }

                float center = stream.cursor + width * 0.5f;
                stream.cursor += step;
                if (center + width * 0.5f - travel < -half)
                    continue;
                PlacePlanted(stream, sprite, scale, center, width * 0.5f);
            }
        }

        bool PickWidth(LayerStream stream, float travel, float half, out Sprite sprite, out float scale, out float width, out float step)
        {
            sprite = null;
            scale = stream.minScale;
            width = 1f;
            step = 1f;
            int variant = NextFree(stream, travel, half);
            if (variant < 0)
                return false;
            sprite = SpriteAt(stream.paths, variant, stream.terrain, stream.layer);
            if (stream.pathScale != null && variant >= 0 && variant < stream.pathScale.Length && stream.pathScale[variant] > 0.01f)
                scale = stream.pathScale[variant];
            else
                scale = stream.maxScale > stream.minScale + 0.001f
                    ? Mathf.Lerp(stream.minScale, stream.maxScale, (float)stream.rng.NextDouble())
                    : stream.minScale;
            float spriteWidth = sprite != null ? sprite.bounds.size.x : 4f;
            width = Mathf.Max(0.4f, spriteWidth * scale);
            float pixels = sprite != null ? sprite.rect.width : spriteWidth * 100f;
            float overlap = 0f;
            if (stream.overlapPx > 0.5f && (stream.overlapBelowPx <= 0.5f || pixels < stream.overlapBelowPx))
                overlap = stream.overlapPx / 100f;
            step = Mathf.Max(0.35f, width + stream.gapExtra - overlap);
            return true;
        }

        void PlacePlanted(LayerStream stream, Sprite sprite, float scale, float center, float halfWidth)
        {
            float jitter = ((float)stream.rng.NextDouble() * 2f - 1f) * 0.04f;
            Piece piece = TakePiece(stream, "Feature");
            piece.root.localScale = new Vector3(scale, scale, 1f);
            piece.renderer.sprite = sprite;
            piece.renderer.flipX = false;
            piece.renderer.sortingOrder = RoadOrder(stream.order);
            piece.stripX = center;
            piece.halfWidth = halfWidth;
            piece.y = PlantedY(stream, scale, jitter);
            ArmRamp(stream, piece, center);
            if (stream.layer == 1)
                PlantMidProps(stream, piece);
        }

        float PlantedY(LayerStream stream, float scale, float jitter)
        {
            if (!stream.planted)
                return stream.y + jitter;
            if (stream.explicitBottom)
            {
                float hangPx = stream.layer == 0 && stream.fadePx > 0.5f ? stream.fadePx : 36f;
                return WorldFromTop(stream.bottomPx) - (hangPx / 100f) * scale + jitter;
            }

            return stream.y - FeatureFade * scale + jitter;
        }

        float WorldFromTop(float pixelsFromTop)
        {
            float half = cam != null ? cam.orthographicSize : 5.4f;
            float top = (cam != null ? cam.transform.position.y : CameraY) + half;
            return top - (pixelsFromTop / FrameHeight) * (half * 2f);
        }

        int NextFree(LayerStream stream, float travel, float half)
        {
            if (stream.paths == null || stream.paths.Length == 0)
                return 0;
            int count = stream.paths.Length;
            int start = stream.rng.Next(0, count);
            for (int attempt = 0; attempt < count; attempt++)
            {
                int index = (start + attempt) % count;
                if (!OnceBlocked(stream, stream.paths[index], travel, half))
                    return index;
            }

            return -1;
        }

        bool OnceBlocked(LayerStream stream, string path, float travel, float half)
        {
            if (!IsOnce(stream, path))
                return false;
            Sprite sprite = TravelDemoSprites.LoadOrNull(path);
            if (sprite == null)
                return false;
            for (int i = 0; i < stream.pieces.Count; i++)
            {
                Piece piece = stream.pieces[i];
                if (piece.renderer == null || piece.renderer.sprite != sprite)
                    continue;
                float worldX = piece.stripX - travel;
                if (worldX + piece.halfWidth > -half && worldX - piece.halfWidth < half)
                    return true;
            }

            return false;
        }

        static bool IsOnce(LayerStream stream, string path)
        {
            if (stream.oncePerScreen == null || string.IsNullOrEmpty(path))
                return false;
            for (int i = 0; i < stream.oncePerScreen.Length; i++)
            {
                string id = stream.oncePerScreen[i];
                if (!string.IsNullOrEmpty(id) && path.IndexOf(id, System.StringComparison.Ordinal) >= 0)
                    return true;
            }

            return false;
        }

        LayerStream Spawn(LayerStream stream, float travel, float half, bool cover)
        {
            LayerStream art = stream;
            int variant = art.rng.Next(0, 6);
            if (art.oncePerScreen != null && art.oncePerScreen.Length > 0 && art.paths != null && art.paths.Length > 0)
            {
                int free = NextFree(art, travel, half);
                if (free < 0)
                    return null;
                variant = free;
            }

            float scale = Mathf.Lerp(art.minScale, art.maxScale, (float)art.rng.NextDouble());
            bool flip = art.rng.NextDouble() > 0.5f;
            if (art.planted)
                flip = false;
            float jitter = ((float)art.rng.NextDouble() * 2f - 1f) * (art.planted ? 0.04f : 0.12f);
            Sprite sprite = SpriteAt(art.paths, variant, art.terrain, art.layer);
            float spriteWidth = sprite != null ? sprite.bounds.size.x : 3f;
            float halfWidth = spriteWidth * scale * 0.5f;
            // Later spawns stay fully past the right edge. Travel already includes this layer's speed.
            if (!cover)
            {
                float minCenter = travel + half + SpawnMargin + halfWidth;
                if (stream.cursor < minCenter)
                    stream.cursor = minCenter;
            }

            Piece piece = TakePiece(art, "Feature");
            float signed = flip ? -scale : scale;
            piece.root.localScale = new Vector3(signed, scale, 1f);
            piece.renderer.sprite = sprite;
            piece.renderer.sortingOrder = RoadOrder(art.order);
            piece.stripX = stream.cursor;
            piece.halfWidth = halfWidth;
            // Bottom pivot. The fade hangs below the contact line into the surface behind it.
            piece.y = PlantedY(art, scale, jitter);
            ArmRamp(art, piece, stream.cursor);
            if (art.layer == 1 && art.planted)
                PlantMidProps(art, piece);
            return art;
        }

        Piece TakePiece(LayerStream stream, string label)
        {
            Piece piece;
            int last = stream.pool.Count - 1;
            if (last >= 0)
            {
                piece = stream.pool[last];
                stream.pool.RemoveAt(last);
                piece.root.gameObject.SetActive(true);
            }
            else
            {
                var host = new GameObject(label);
                host.transform.SetParent(transform, false);
                piece = new Piece();
                piece.root = host.transform;
                piece.renderer = host.AddComponent<SpriteRenderer>();
                UseSprite(piece.renderer);
            }

            piece.born = -1f;
            stream.pieces.Add(piece);
            return piece;
        }

        void PlaceStream(LayerStream stream, float distance, float half, Color day, float alpha)
        {
            float travel = distance * stream.parallax;
            for (int i = stream.pieces.Count - 1; i >= 0; i--)
            {
                Piece piece = stream.pieces[i];
                float worldX = piece.stripX - travel;
                if (worldX + piece.halfWidth < -half)
                {
                    ReleasePiece(stream, i);
                    continue;
                }

                piece.root.position = new Vector3(worldX, piece.y, 0f);
                float fade = 1f;
                if (piece.born >= 0f)
                    fade = Mathf.Clamp01((Time.time - piece.born) / FarRampSeconds);
                piece.renderer.maskInteraction = SpriteMaskInteraction.None;
                Color lift = stream.lift;
                piece.renderer.color = new Color(lift.r * day.r, lift.g * day.g, lift.b * day.b, alpha * fade);
                FitNearReach(stream, piece);
                if (piece.riders.Count > 0)
                    TintRiders(piece, day, alpha * fade);
            }

            if (stream.tiles)
                OrderTiles(stream);
        }

        void OrderTiles(LayerStream stream)
        {
            int count = stream.pieces.Count;
            for (int i = 0; i < count; i++)
            {
                int above = 0;
                float x = stream.pieces[i].stripX;
                for (int j = 0; j < count; j++)
                {
                    if (stream.pieces[j].stripX > x)
                        above++;
                }

                int boost = count - 1 - above;
                if (boost > 3)
                    boost = 3;
                stream.pieces[i].renderer.sortingOrder = RoadOrder(stream.order + boost);
            }
        }

        void DropStreams()
        {
            for (int i = streams.Count - 1; i >= 0; i--)
            {
                LayerStream stream = streams[i];
                List<string> keep = stream.layer == 0 ? farKeep : stream.layer == 1 ? midKeep : nearKeep;
                if (Listed(keep, stream.terrain))
                    continue;
                ClearPieces(stream);
                streams.RemoveAt(i);
            }
        }

        static Sprite SpriteAt(string[] paths, int variant, string terrain, int layer)
        {
            if (paths != null && paths.Length > 0)
            {
                Sprite loaded = TravelDemoSprites.LoadOrNull(paths[variant % paths.Length]);
                if (loaded != null)
                    return loaded;
            }

            return TravelDemoSprites.Feature(terrain, layer, variant);
        }

        void ShowProps(TravelDemoChart chart, float distance, Color day)
        {
            int key = chart.Seed ^ (chart.RouteIndex * 397) ^ (chart.Forward ? 17 : 0);
            if (propKey != key)
            {
                ClearProps();
                ClearPropLanes();
                fillWindow = true;
                string folder = chart.Kits != null ? chart.Kits.propFolder : null;
                IReadOnlyList<TravelDemoChart.PlacedProp> marks = chart.Props;
                for (int i = 0; i < marks.Count; i++)
                {
                    TravelDemoChart.PlacedProp mark = marks[i];
                    if (HasArtProps(chart, mark.terrain))
                        continue;
                    Sprite sprite = null;
                    if (!string.IsNullOrEmpty(folder))
                        sprite = TravelDemoSprites.LoadOrNull(folder + "/" + mark.id);
                    if (sprite == null)
                        sprite = TravelDemoSprites.Prop(mark.id);
                    var host = new GameObject(mark.id);
                    host.transform.SetParent(transform, false);
                    var renderer = host.AddComponent<SpriteRenderer>();
                    renderer.sprite = sprite;
                    renderer.sortingOrder = RoadOrder(PropOrder);
                    UseSprite(renderer);
                    props.Add(renderer);
                    propRouteX.Add(mark.routeX);
                }

                propKey = key;
            }

            float length = Mathf.Max(1f, chart.WorldLength);
            float camX = Mathf.Repeat(distance, length);
            for (int i = 0; i < props.Count; i++)
            {
                float delta = propRouteX[i] - camX;
                if (delta > length * 0.5f)
                    delta -= length;
                if (delta < -length * 0.5f)
                    delta += length;
                props[i].transform.position = new Vector3(delta, Horizon, 0f);
                props[i].color = day;
            }

            // Props follow the terrain already on screen. The chart can name the next biome
            // before the fade rebuilds the picture, and that mismatch used to hide every prop.
            ShowArtProps(chart, SolidMix(shownTerrain), distance, day);
        }

        static bool HasArtProps(TravelDemoChart chart, string terrain)
        {
            TravelKitsFile.Terrain kit = chart.Kits != null ? chart.Kits.Find(terrain) : null;
            if (kit == null)
                return false;
            if (kit.props != null && kit.props.Length > 0)
                return true;
            return kit.propSpecs != null && kit.propSpecs.Length > 0;
        }

        void ShowArtProps(TravelDemoChart chart, TravelDemoChart.Mix mix, float distance, Color day)
        {
            for (int i = 0; i < nearKeep.Count; i++)
                EnsurePropLanes(chart, nearKeep[i]);
            DropPropLanes();
            float half = ViewWidth() * 0.5f;
            propPaired = propLanes.Count > 1;
            PropLane driver = propPaired ? DriverLane() : null;
            for (int i = 0; i < propLanes.Count; i++)
            {
                PropLane lane = propLanes[i];
                if (refill)
                    lane.started = false;
                if (propPaired && lane != driver)
                {
                    lane.started = true;
                    continue;
                }

                FillLane(lane, distance, half, fillWindow);
            }

            if (driver != null)
            {
                for (int i = 0; i < propLanes.Count; i++)
                {
                    PropLane lane = propLanes[i];
                    if (lane == driver)
                        continue;
                    lane.cursor = driver.cursor;
                    lane.nextIndex = driver.nextIndex;
                    lane.started = true;
                    lane.clusterCursor = driver.clusterCursor;
                    lane.clusterGroup = driver.clusterGroup;
                }
            }

            for (int i = 0; i < propLanes.Count; i++)
                PlaceProps(propLanes[i], distance, half, day, Weight(mix, propLanes[i].terrain));
        }

        void EnsurePropLanes(TravelDemoChart chart, string terrain)
        {
            for (int i = 0; i < propLanes.Count; i++)
            {
                if (propLanes[i].terrain == terrain)
                    return;
            }

            TravelKitsFile.Terrain kit = chart.Kits != null ? chart.Kits.Find(terrain) : null;
            if (kit == null)
                return;
            string[] nearProps;
            string[] midProps;
            kit.SplitProps(out nearProps, out midProps);
            if (kit.props != null && kit.props.Length > 0)
                nearProps = kit.props;
            if (nearProps == null || nearProps.Length == 0)
                return;
            float widest = NativeWidth(nearProps);
            if (widest < 0.5f)
                widest = 1.5f;
            float speed = kit.nearSpeed > 0.001f ? kit.nearSpeed : NearParallax;
            AddLane(terrain, nearProps, speed, 0.70f, 1.15f, widest * 1.15f, MixSeed(chart.Seed, terrain, 11), kit.backMinDepth);
        }

        void AddLane(string terrain, string[] paths, float speed, float scaleMin, float scaleMax, float widest, int seed, float backMinDepth)
        {
            var lane = new PropLane();
            lane.terrain = terrain;
            lane.paths = paths;
            lane.speed = speed;
            lane.scaleMin = scaleMin;
            lane.scaleMax = scaleMax;
            lane.widest = Mathf.Max(0.4f, widest);
            lane.seed = seed;
            lane.lips = true;
            lane.gapMin = PropMinGap;
            lane.gapExtra = PropGapExtra;
            lane.backMinDepth = backMinDepth;
            propLanes.Add(lane);
        }

        void FillLane(PropLane lane, float distance, float half, bool placeOnScreen)
        {
            float travel = distance * lane.speed;
            bool cover = placeOnScreen || !lane.started;
            if (!lane.started)
            {
                lane.started = true;
                lane.nextIndex = 0;
                lane.clusterCursor = 0;
                lane.clusterGroup = 0;
                lane.placedY.Clear();
                lane.placedRight.Clear();
                lane.cursor = cover ? travel - half - lane.widest : travel + half + SpawnMargin;
            }

            int skip = 0;
            while (skip < 96)
            {
                float width = WidthAt(lane, lane.nextIndex);
                float left = PlaceLeft(lane, lane.nextIndex);
                float right = left + width;
                if (right - travel >= -half)
                    break;
                NotePlacement(lane, lane.nextIndex, right);
                lane.cursor = right;
                lane.nextIndex++;
                skip++;
            }

            // Keep props from the left edge out past the right edge. A missing near tile
            // leaves the cursor where it is, so the same spot is tried once the strip arrives.
            int steps = 0;
            while (steps < 96)
            {
                steps++;
                float width = WidthAt(lane, lane.nextIndex);
                float left = PlaceLeft(lane, lane.nextIndex);
                if (left - travel > half + SpawnMargin)
                    break;
                int planted = SpawnProp(lane, distance, lane.nextIndex, left, width);
                if (planted < 0)
                    break;
                float span = lane.lastSpan > 0.2f ? lane.lastSpan : width;
                float right = left + span;
                if (planted > 0)
                    NotePlacement(lane, lane.nextIndex, right);
                lane.cursor = right;
                lane.nextIndex++;
            }
        }

        float PlaceLeft(PropLane lane, int index)
        {
            float left = lane.cursor + GapAt(lane, index);
            float y = NominalY(lane, index);
            for (int i = lane.placedRight.Count - 1; i >= 0; i--)
            {
                if (lane.cursor - lane.placedRight[i] > 16f)
                    break;
                if (Mathf.Abs(lane.placedY[i] - y) > PropSameGround)
                    continue;
                float clearance = lane.placedRight[i] + 0.04f;
                if (left < clearance)
                    left = clearance;
            }

            return left;
        }

        static void NotePlacement(PropLane lane, int index, float right)
        {
            lane.placedY.Add(NominalY(lane, index));
            lane.placedRight.Add(right);
        }

        static float GapAt(PropLane lane, int index)
        {
            if (index <= 0)
                return lane.gapMin;
            int place;
            int size;
            ClusterAt(lane, index, out place, out size);
            if (place > 0 && place < size)
                return PropClusterGap + Hash01(lane.seed, index * 5 + 6) * PropClusterExtra;
            return lane.gapMin + Hash01(lane.seed, index * 5) * lane.gapExtra;
        }

        static void ClusterAt(PropLane lane, int index, out int place, out int size)
        {
            if (index < lane.clusterCursor)
            {
                lane.clusterCursor = 0;
                lane.clusterGroup = 0;
            }

            size = ClusterSize(lane, lane.clusterGroup);
            while (lane.clusterCursor + size <= index)
            {
                lane.clusterCursor += size;
                lane.clusterGroup++;
                size = ClusterSize(lane, lane.clusterGroup);
            }

            place = index - lane.clusterCursor;
        }

        static int ClusterSize(PropLane lane, int group)
        {
            float roll = Hash01(lane.seed, group * 13 + 7);
            if (roll < 0.40f)
                return 1;
            if (roll < 0.75f)
                return 2;
            return 3;
        }

        float WidthAt(PropLane lane, int index)
        {
            float scale;
            int variant;
            bool flip;
            Sprite sprite;
            ResolveProp(lane, index, out scale, out variant, out flip, out sprite);
            float spriteWidth = sprite != null ? sprite.bounds.size.x : 1.5f;
            return Mathf.Max(0.2f, spriteWidth * scale);
        }

        static float Along(PropLane lane, int index)
        {
            return Hash01(lane.seed, index * 5 + 1);
        }

        static bool IsBack(PropLane lane, int index)
        {
            return Along(lane, index) < BackShare;
        }

        static float FrontDepth(PropLane lane, int index)
        {
            float along = Along(lane, index);
            if (along < BackShare)
                return 0f;
            return (along - BackShare) / (1f - BackShare);
        }

        // Clearance groups back-row props together and front-row props by depth. The crest sets the real base.
        static float NominalY(PropLane lane, int index)
        {
            if (IsBack(lane, index))
                return 100f;
            return FrontDepth(lane, index) * 4f;
        }

        static void PickProp(PropLane lane, int index, out float scale, out int variant, out bool flip)
        {
            scale = Mathf.Lerp(lane.scaleMin, lane.scaleMax, FrontDepth(lane, index));
            flip = Hash01(lane.seed, index * 5 + 3) > 0.5f;
            variant = 0;
            if (lane.paths != null && lane.paths.Length > 0)
                variant = Mathf.FloorToInt(Hash01(lane.seed, index * 5 + 2) * lane.paths.Length) % lane.paths.Length;
        }

        void ResolveProp(PropLane lane, int index, out float scale, out int variant, out bool flip, out Sprite sprite)
        {
            PickProp(lane, index, out scale, out variant, out flip);
            sprite = SpriteAt(lane.paths, variant, lane.terrain, 3);
            if (!IsBack(lane, index) || sprite == null)
                return;
            float mountHeight = mountRenderer != null && mountRenderer.sprite != null
                ? mountRenderer.sprite.bounds.size.y * Mathf.Abs(mountRenderer.transform.lossyScale.y)
                : 0f;
            float spriteHeight = sprite.bounds.size.y;
            if (mountHeight <= 0.01f || spriteHeight <= 0.01f)
                return;
            float cap = mountHeight * 0.5f / spriteHeight;
            scale = Mathf.Lerp(cap * 0.62f, cap, Hash01(lane.seed, index * 5 + 8));
        }

        // 1 planted, 0 skipped a hole, -1 the near strip has not reached this x yet.
        int SpawnProp(PropLane lane, float distance, int index, float left, float width)
        {
            PropLane dest = lane;
            lane.lastSpan = width;
            float scale;
            int variant;
            bool flip;
            Sprite sprite;
            float travel = distance * lane.speed;
            float routeX = left + width * 0.5f;
            float worldX = routeX - travel;
            ResolveProp(dest, index, out scale, out variant, out flip, out sprite);
            Piece host = PropHost(dest, worldX);
            if (host == null || host.root == null || host.renderer == null || host.renderer.sprite == null)
                return -1;
            Sprite ground = host.renderer.sprite;
            if (ground.texture == null || !ground.texture.isReadable)
                return -1;
            SurfaceProfile profile = ProfileOf(ground);
            if (profile == null)
                return 0;

            bool back = IsBack(dest, index);
            float worldHeight = (sprite != null ? sprite.bounds.size.y : 1.2f) * scale;
            float minY = sprite != null ? sprite.bounds.min.y : 0f;
            float bury = Mathf.Lerp(0.08f, 0.15f, Hash01(dest.seed, index * 5 + 9));
            float buryDepth = back ? 0f : bury * worldHeight;
            float depth = back ? 0f : FrontDepth(dest, index);
            float share = DepthShare(dest.backMinDepth, BackDepthShare);
            float minDepth = HostHeight(host) * share;
            float rectBottom = host.root.position.y + ground.bounds.min.y * host.root.lossyScale.y;
            float usedRoute = routeX;
            float baseY = 0f;
            bool fitted = false;
            int nudges = 0;
            for (int n = 0; n < ContainShift.Length; n++)
            {
                float at = worldX + ContainShift[n] * width;
                if (n > 0)
                {
                    if (!HostCovers(host, at))
                        continue;
                    if (nudges >= 3)
                        break;
                    nudges++;
                }
                if (back)
                {
                    float y;
                    if (!TryContain(profile, host.root, at, width, minDepth, out y))
                        continue;
                    baseY = y;
                }
                else
                {
                    float floor;
                    if (!SampleFootprint(profile, host.root, at, width, out _, out floor))
                        continue;
                    float surface;
                    if (!SurfaceAt(ground, host.root.position, host.root.lossyScale, host.renderer.flipX, at, out surface))
                        continue;
                    float high = surface - FrontMargin;
                    float low = rectBottom + FrontBottomPad;
                    if (low > high)
                        low = high;
                    float jitter = (Hash01(dest.seed, index * 5 + 4) * 2f - 1f) * PropBandJitter;
                    float candidate = Mathf.Clamp(Mathf.Lerp(high, low, depth) + jitter, low, high);
                    if (candidate - buryDepth < floor)
                        continue;
                    baseY = candidate;
                }

                usedRoute = routeX + ContainShift[n] * width;
                fitted = true;
                break;
            }

            if (!fitted)
                return 0;

            PropPiece piece = TakeProp(dest);
            float signed = flip ? -scale : scale;
            piece.root.localScale = new Vector3(signed, scale, 1f);
            piece.renderer.sprite = sprite;
            piece.stripX = usedRoute;
            piece.halfWidth = width * 0.5f;
            piece.back = back;
            bool lips = dest.lips && !back;
            piece.baseY = baseY;
            piece.depth = depth;
            piece.y = baseY - buryDepth - minY * scale;

            if (piece.lip != null)
                piece.lip.gameObject.SetActive(lips);
            if (piece.shadow != null)
                piece.shadow.gameObject.SetActive(lips);
            if (!lips)
                return 1;
            float lipWidth = width * Mathf.Lerp(1.1f, 1.3f, Hash01(dest.seed, index * 5 + 10));
            float lipHeight = worldHeight * Mathf.Lerp(0.05f, 0.08f, Hash01(dest.seed, index * 5 + 11));
            // Most of the disc covers the buried cut. The lower edge and the shadow sit in the sand under it.
            float visualBottom = piece.baseY - buryDepth;
            piece.lipY = visualBottom + lipHeight * 0.62f;
            FitDisc(piece.lip, lipWidth, lipHeight);
            piece.shadowY = visualBottom - lipHeight * 0.35f;
            piece.shadowAlpha = Mathf.Lerp(0.25f, 0.35f, Hash01(dest.seed, index * 5 + 12));
            FitDisc(piece.shadow, width, width * 0.42f);
            return 1;
        }

        PropPiece TakeProp(PropLane lane)
        {
            PropPiece piece;
            int last = lane.pool.Count - 1;
            if (last >= 0)
            {
                piece = lane.pool[last];
                lane.pool.RemoveAt(last);
                piece.root.gameObject.SetActive(true);
                if (piece.lip != null)
                    piece.lip.gameObject.SetActive(true);
                if (piece.shadow != null)
                    piece.shadow.gameObject.SetActive(true);
            }
            else
            {
                var host = new GameObject("Prop");
                host.transform.SetParent(transform, false);
                piece = new PropPiece();
                piece.root = host.transform;
                piece.renderer = host.AddComponent<SpriteRenderer>();
                UseSprite(piece.renderer);
                piece.lip = MakeDisc("PropLip", TravelDemoSprites.SandLip());
                piece.shadow = MakeDisc("PropShadow", TravelDemoSprites.ContactShadow());
            }

            lane.pieces.Add(piece);
            return piece;
        }

        SpriteRenderer MakeDisc(string name, Sprite sprite)
        {
            var host = new GameObject(name);
            host.transform.SetParent(transform, false);
            var renderer = host.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            UseSprite(renderer);
            return renderer;
        }

        static void FitDisc(SpriteRenderer renderer, float worldWidth, float worldHeight)
        {
            if (renderer == null || renderer.sprite == null)
                return;
            Vector2 size = renderer.sprite.bounds.size;
            renderer.transform.localScale = new Vector3(
                worldWidth / Mathf.Max(0.01f, size.x),
                worldHeight / Mathf.Max(0.01f, size.y),
                1f);
        }

        void PlaceProps(PropLane lane, float distance, float half, Color day, float alpha)
        {
            float travel = distance * lane.speed;
            Color sand = NearSand(day);
            for (int i = lane.pieces.Count - 1; i >= 0; i--)
            {
                PropPiece piece = lane.pieces[i];
                float worldX = piece.stripX - travel;
                if (worldX + piece.halfWidth < -half)
                {
                    ReleaseProp(lane, i);
                    continue;
                }

                piece.root.position = new Vector3(worldX, piece.y, 0f);
                int order = piece.back ? BackPropOrder : FrontSort(piece.depth);
                piece.renderer.sortingOrder = RoadOrder(order);
                piece.renderer.color = PropTint(piece.depth, day, alpha);
                bool lips = !piece.back && piece.lip != null && piece.lip.gameObject.activeSelf;
                if (lips && piece.shadow != null)
                {
                    piece.shadow.transform.position = new Vector3(worldX, piece.shadowY, 0f);
                    piece.shadow.sortingOrder = RoadOrder(order - 1);
                    piece.shadow.color = new Color(0.30f, 0.18f, 0.08f, piece.shadowAlpha * alpha);
                }

                if (lips)
                {
                    piece.lip.transform.position = new Vector3(worldX, piece.lipY, 0f);
                    piece.lip.sortingOrder = RoadOrder(order + 1);
                    piece.lip.color = new Color(sand.r, sand.g, sand.b, alpha);
                }
            }
        }

        Color PropTint(float depth, Color day, float alpha)
        {
            float toward = Mathf.Lerp(0.25f, 0.12f, Mathf.Clamp01(depth));
            Color sand = NearSand(day);
            Color tint = Color.Lerp(day, sand, toward);
            return new Color(tint.r, tint.g, tint.b, alpha);
        }

        static readonly Color StripSand = new Color(212f / 255f, 155f / 255f, 85f / 255f, 1f);
        static readonly Color SkyHaze = new Color(220f / 255f, 225f / 255f, 234f / 255f, 1f);

        Color NearSand(Color day)
        {
            Color sand = nearTint.r + nearTint.g + nearTint.b > 0.01f ? nearTint : StripSand;
            return new Color(sand.r * day.r, sand.g * day.g, sand.b * day.b, 1f);
        }

        Color MixedFill(TravelDemoChart chart, TravelDemoChart.Mix mix, bool near, Color fallback)
        {
            Color a = FillOf(chart, mix.a, near, fallback);
            Color b = FillOf(chart, mix.b, near, a);
            return Color.Lerp(a, b, mix.bWeight);
        }

        static Color FillOf(TravelDemoChart chart, string terrain, bool near, Color fallback)
        {
            TravelKitsFile.Terrain kit = chart.Kits != null ? chart.Kits.Find(terrain) : null;
            TravelKitsFile.Rgb rgb = kit != null ? (near ? kit.nearFill : kit.backFill) : null;
            if (kit == null || !kit.HasFill(rgb))
                return fallback;
            return new Color(rgb.r / 255f, rgb.g / 255f, rgb.b / 255f, 1f);
        }

        void ShowBackFill(TravelDemoChart chart, TravelDemoChart.Mix mix, Color day)
        {
            if (backFill == null)
                return;
            Color fill = MixedFill(chart, mix, false, Color.clear);
            bool on = fill.r + fill.g + fill.b > 0.02f;
            backFillRoot.gameObject.SetActive(on);
            if (!on)
                return;
            float contact = WorldFromTop(FarBottomOf(chart, mix));
            // The far anchor is the sprite base. Colour above it is a straight edge in the sky.
            float top = contact;
            float bottom = FillBottom;
            float width = ViewWidth() + 4f;
            BareFillSpan(ref width, ref bottom);
            float height = top - bottom;
            if (height < 0.02f)
            {
                backFillRoot.gameObject.SetActive(false);
                return;
            }

            backFillRoot.localScale = new Vector3(width, height, 1f);
            float x = cam != null ? cam.transform.position.x : 0f;
            backFillRoot.position = new Vector3(x, (top + bottom) * 0.5f, 0f);
            backFill.color = new Color(fill.r * day.r, fill.g * day.g, fill.b * day.b, 1f);
        }

        static float FarBottomOf(TravelDemoChart chart, TravelDemoChart.Mix mix)
        {
            TravelKitsFile.Terrain kit = chart.Kits != null ? chart.Kits.Find(mix.bWeight > 0.5f ? mix.b : mix.a) : null;
            if (kit != null && kit.farBottom > 1f)
                return kit.farBottom;
            return 582f;
        }

        static Color MidTint(Color day, float alpha)
        {
            Color haze = new Color(SkyHaze.r * day.r, SkyHaze.g * day.g, SkyHaze.b * day.b, 1f);
            Color tint = Color.Lerp(day, haze, 0.55f);
            return new Color(tint.r, tint.g, tint.b, alpha);
        }

        void SortMount()
        {
            if (mountRenderer == null)
                return;
            mountRenderer.sortingOrder = RoadOrder(MountOrder);
            PlaceContactShadow(mountShadow, CaravanX, MountWorldWidth(), MountOrder, 1f);
        }

        void PlaceContactShadow(SpriteRenderer shadow, float worldX, float figureWidth, int figureOrder, float fade)
        {
            if (shadow == null)
                return;
            float width = Mathf.Max(0.35f, figureWidth * 0.45f);
            FitDisc(shadow, width, 0.16f);
            float shadowY = LowestCrest(worldX, width * 0.5f) - 0.08f;
            shadow.transform.position = new Vector3(worldX, shadowY, 0f);
            shadow.sortingOrder = RoadOrder(figureOrder - 1);
            shadow.color = new Color(0.08f, 0.05f, 0.04f, 0.6f * Mathf.Clamp01(fade));
            shadow.gameObject.SetActive(fade > 0.001f);
        }

        static int RoadOrder(int order)
        {
            if (order > RoadOrderCap)
                return RoadOrderCap;
            return order;
        }

        static int FrontSort(float depth)
        {
            float t = Mathf.Clamp01(depth);
            int limit = HazeOrder - 4;
            if (limit > RoadOrderCap)
                limit = RoadOrderCap;
            int order = NearPropBase + Mathf.RoundToInt(t * (limit - NearPropBase));
            if (order > limit)
                order = limit;
            if (order < NearPropBase)
                order = NearPropBase;
            return order;
        }

        static float NearPace(TravelDemoChart chart, TravelDemoChart.Mix mix)
        {
            string terrain = mix.bWeight > 0.5f ? mix.b : mix.a;
            TravelKitsFile.Terrain kit = chart.Kits != null ? chart.Kits.Find(terrain) : null;
            if (kit != null && kit.nearSpeed > 0.001f)
                return kit.nearSpeed;
            return NearParallax;
        }

        static float Hash01(int seed, int index)
        {
            unchecked
            {
                int n = seed * 374761393 + index * 668265263;
                n = (n ^ (n >> 13)) * 1274126177;
                n = n ^ (n >> 16);
                return (n & 0xFFFFFF) / (float)0x1000000;
            }
        }

        // The near strips carry the foreground to the frame edge. The flat sand fill stays off the live road.
        void FitNearReach(LayerStream stream, Piece piece)
        {
            if (piece == null || piece.root == null)
                return;
            bool want = stream != null && stream.tiles && stream.layer == 2
                && (TravelRoad.FullFrame || TravelRoad.BarePicture)
                && piece.renderer != null && piece.renderer.sprite != null;
            if (!want)
            {
                if (piece.reach != null)
                    piece.reach.gameObject.SetActive(false);
                return;
            }

            float spanW;
            float spanH;
            float cx;
            float cy;
            if (!VisibleSpan(out spanW, out spanH, out cx, out cy))
            {
                if (piece.reach != null)
                    piece.reach.gameObject.SetActive(false);
                return;
            }

            Sprite source = piece.renderer.sprite;
            Sprite band = ReachSprite(source);
            if (band == null)
            {
                if (piece.reach != null)
                    piece.reach.gameObject.SetActive(false);
                return;
            }

            if (piece.reach == null)
            {
                var host = new GameObject("Reach");
                host.transform.SetParent(piece.root, false);
                piece.reach = host.AddComponent<SpriteRenderer>();
                UseSprite(piece.reach);
            }

            float scaleY = Mathf.Abs(piece.root.lossyScale.y);
            if (scaleY < 0.01f)
                scaleY = 1f;
            float stripBottom = piece.root.position.y + source.bounds.min.y * scaleY;
            float visBottom = cy - spanH * 0.5f;
            float need = stripBottom - visBottom + 0.12f;
            if (need < 0.02f)
            {
                piece.reach.gameObject.SetActive(false);
                return;
            }

            piece.reach.gameObject.SetActive(true);
            piece.reach.sprite = band;
            piece.reach.drawMode = SpriteDrawMode.Tiled;
            piece.reach.sortingOrder = RoadOrder(piece.renderer.sortingOrder - 1);
            piece.reach.color = piece.renderer.color;
            float width = source.bounds.size.x;
            piece.reach.size = new Vector2(width, need / scaleY);
            piece.reach.transform.localPosition = new Vector3(0f, source.bounds.min.y + 0.04f / scaleY, 0f);
            piece.reach.transform.localScale = Vector3.one;
            piece.reach.transform.localRotation = Quaternion.identity;
        }

        Sprite ReachSprite(Sprite source)
        {
            if (source == null || source.texture == null)
                return null;
            EntityId key = source.GetEntityId();
            Sprite cached;
            if (reachSprites.TryGetValue(key, out cached) && cached != null)
                return cached;

            Texture2D texture = source.texture;
            texture.wrapMode = TextureWrapMode.Repeat;
            Rect rect = source.textureRect;
            float band = Mathf.Min(96f, rect.height);
            if (band < 8f || rect.width < 8f)
                return null;
            // The crop is the opaque sand at the strip bottom. A top pivot hangs it under the strip.
            var crop = new Rect(rect.x, rect.y, rect.width, band);
            Sprite made = Sprite.Create(texture, crop, new Vector2(0.5f, 1f), source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            reachSprites[key] = made;
            return made;
        }

        void ShowSand(TravelDemoChart chart, TravelDemoChart.Mix mix, Color day)
        {
            if (sandFill == null)
                return;
            if (TravelRoad.FullFrame)
            {
                sandRoot.gameObject.SetActive(false);
                return;
            }
            float alpha = 0f;
            if (NearTiles(chart, mix.a))
                alpha += Weight(mix, mix.a);
            if (mix.b != mix.a && NearTiles(chart, mix.b))
                alpha += Weight(mix, mix.b);
            alpha = Mathf.Clamp01(alpha);
            sandRoot.gameObject.SetActive(alpha > 0.01f);
            if (alpha <= 0.01f)
                return;
            float width = ViewWidth() + 4f;
            float bottom = FillBottom;
            BareFillSpan(ref width, ref bottom);
            float height = SandTop - bottom;
            sandRoot.localScale = new Vector3(width, height, 1f);
            float x = cam != null ? cam.transform.position.x : 0f;
            sandRoot.position = new Vector3(x, (SandTop + bottom) * 0.5f, 0f);
            Color sand = NearSand(day);
            sandFill.color = new Color(sand.r, sand.g, sand.b, alpha);
        }

        SpriteRenderer MakeEscort(string name)
        {
            var host = new GameObject(name);
            host.transform.SetParent(transform, false);
            var renderer = host.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = RoadOrder(MountOrder);
            renderer.color = Color.white;
            UseSprite(renderer);
            return renderer;
        }

        static void HideEscort(SpriteRenderer figure, SpriteRenderer shadow)
        {
            if (figure != null)
                figure.gameObject.SetActive(false);
            if (shadow != null)
                shadow.gameObject.SetActive(false);
        }

        static Sprite EscortSprite(string path)
        {
            Sprite sprite = TravelDemoSprites.LoadOrNull(path);
            if (sprite == null)
                sprite = TravelDemoSprites.LoadOrNull(RivalThraskSprite);
            return sprite;
        }

        void PlaceEscorts(float distance, float scroll, float nearSpeed, float bob)
        {
            SpriteRenderer first = null;
            SpriteRenderer firstShadow = null;
            SpriteRenderer second = null;
            SpriteRenderer secondShadow = null;
            string firstPath = null;
            string secondPath = null;
            bool firstGuard = false;
            if (escortGuardOn)
            {
                first = escortGuard;
                firstShadow = escortGuardShadow;
                firstPath = string.IsNullOrEmpty(escortFirstPath) ? SmugglerEscortSprite : escortFirstPath;
                firstGuard = true;
                if (escortHagglerOn)
                {
                    second = escortHaggler;
                    secondShadow = escortHagglerShadow;
                    secondPath = string.IsNullOrEmpty(escortSecondPath) ? HagglerEscortSprite : escortSecondPath;
                }
            }
            else if (escortHagglerOn)
            {
                first = escortHaggler;
                firstShadow = escortHagglerShadow;
                firstPath = string.IsNullOrEmpty(escortFirstPath) ? HagglerEscortSprite : escortFirstPath;
            }

            if (first == null)
            {
                HideEscort(escortGuard, escortGuardShadow);
                HideEscort(escortHaggler, escortHagglerShadow);
                return;
            }

            Sprite firstSprite = EscortSprite(firstPath);
            Sprite secondSprite = second != null ? EscortSprite(secondPath) : null;
            if (firstSprite == null)
            {
                HideEscort(first, firstShadow);
                HideEscort(second, secondShadow);
                return;
            }

            float playerHeight = PlayerWorldHeight();
            float playerWidth = MountWorldWidth();
            float scale = EscortScale(firstSprite, playerHeight);
            if (secondSprite != null)
            {
                float other = EscortScale(secondSprite, playerHeight);
                if (other < scale)
                    scale = other;
            }

            scale = FitEscortScale(scale, firstSprite, secondSprite, playerWidth);
            float firstX = EscortX(firstSprite, scale, PlayerTail(), playerWidth);
            PlaceOneEscort(first, firstShadow, firstSprite, firstX, scale, bob, firstGuard);
            if (second != null && secondSprite != null)
            {
                float firstWidth = Mathf.Abs(firstSprite.bounds.size.x * scale);
                float firstTail = firstX + firstSprite.bounds.min.x * scale;
                float secondX = EscortX(secondSprite, scale, firstTail, firstWidth);
                PlaceOneEscort(second, secondShadow, secondSprite, secondX, scale, bob, false);
            }
            else
            {
                HideEscort(escortGuardOn ? escortHaggler : escortGuard, escortGuardOn ? escortHagglerShadow : escortGuardShadow);
            }

            if (!escortGuardOn)
                HideEscort(escortGuard, escortGuardShadow);
            if (!escortHagglerOn)
                HideEscort(escortHaggler, escortHagglerShadow);
        }

        float EscortScale(Sprite sprite, float playerHeight)
        {
            float localH = sprite != null ? sprite.bounds.size.y : 0f;
            if (localH < 0.01f)
                localH = AvatarCanvasPx / AvatarPpu;
            float scale = playerHeight * EscortHeightShare / localH;
            float viewH = cam != null && cam.orthographicSize > 0.01f ? cam.orthographicSize * 2f : MountViewHeight;
            float halfH = cam != null ? cam.orthographicSize : viewH * 0.5f;
            float camY = cam != null ? cam.transform.position.y : CameraY;
            float rise = localH * (1f - MountSink);
            if (rise > 0.0001f)
            {
                float room = camY + halfH - CrestOrSand(CaravanX);
                if (room > 0.0001f)
                {
                    float limit = room / rise;
                    if (limit < scale)
                        scale = limit;
                }
            }

            if (scale < 0.01f)
                scale = 0.01f;
            return scale;
        }

        float FitEscortScale(float scale, Sprite first, Sprite second, float playerWidth)
        {
            float left = ViewLeft() + EscortEdgePad;
            for (int n = 0; n < 8; n++)
            {
                float firstX = EscortX(first, scale, PlayerTail(), playerWidth);
                float firstLeft = firstX + first.bounds.min.x * scale;
                float edge = firstLeft;
                if (second != null)
                {
                    float firstWidth = Mathf.Abs(first.bounds.size.x * scale);
                    float secondX = EscortX(second, scale, firstLeft, firstWidth);
                    edge = secondX + second.bounds.min.x * scale;
                }

                if (edge >= left)
                    return scale;
                scale *= 0.92f;
                if (scale < 0.01f)
                    return 0.01f;
            }

            return scale;
        }

        float PlayerTail()
        {
            if (mountRenderer != null && mountRenderer.sprite != null && caravan != null)
            {
                float scale = Mathf.Abs(caravan.localScale.x);
                return CaravanX + mountRenderer.sprite.bounds.min.x * scale;
            }

            return CaravanX - MountWorldWidth() * 0.5f;
        }

        static float EscortX(Sprite sprite, float scale, float leadTail, float leadWidth)
        {
            float gap = leadWidth * EscortGapShare;
            float maxX = sprite != null ? sprite.bounds.max.x : 0.5f;
            return leadTail - gap - maxX * scale;
        }

        float ViewLeft()
        {
            float half = ViewWidth() * 0.5f;
            float centre = cam != null ? cam.transform.position.x : 0f;
            return centre - half;
        }

        void PlaceOneEscort(SpriteRenderer figure, SpriteRenderer shadow, Sprite sprite, float x, float scale, float bob, bool guard)
        {
            if (figure == null || sprite == null)
                return;
            figure.sprite = sprite;
            figure.color = Color.white;
            if (figure == escortGuard)
                escortGuardFogBase = Color.white;
            else if (figure == escortHaggler)
                escortHagglerFogBase = Color.white;
            figure.sortingOrder = RoadOrder(MountOrder);
            figure.transform.localScale = new Vector3(scale, scale, 1f);
            float height = sprite.bounds.size.y * scale;
            float minY = sprite.bounds.min.y * scale;
            float surface = CrestOrSand(x);
            float target = surface - MountSink * height;
            float feet = guard ? escortGuardFeetY : escortHagglerFeetY;
            bool ready = guard ? escortGuardReady : escortHagglerReady;
            if (!ready || refill)
                feet = target;
            else
            {
                float blend = 1f - Mathf.Exp(-MountFollow * Time.deltaTime);
                feet = Mathf.Lerp(feet, target, blend);
            }

            if (guard)
            {
                escortGuardFeetY = feet;
                escortGuardReady = true;
            }
            else
            {
                escortHagglerFeetY = feet;
                escortHagglerReady = true;
            }

            figure.transform.position = new Vector3(x, feet - minY + bob, 0f);
            figure.gameObject.SetActive(true);
            float width = Mathf.Abs(sprite.bounds.size.x * scale);
            PlaceContactShadow(shadow, x, width, MountOrder, 1f);
        }

        void FadeEscorts()
        {
            FadeOneEscort(escortGuard, escortGuardShadow);
            FadeOneEscort(escortHaggler, escortHagglerShadow);
        }

        void FadeOneEscort(SpriteRenderer figure, SpriteRenderer shadow)
        {
            if (figure == null || !figure.gameObject.activeSelf || figure.sprite == null)
                return;
            figure.color = Color.white;
            if (figure == escortGuard)
                escortGuardFogBase = Color.white;
            else if (figure == escortHaggler)
                escortHagglerFogBase = Color.white;
            float width = Mathf.Abs(figure.sprite.bounds.size.x * figure.transform.localScale.x);
            PlaceContactShadow(shadow, figure.transform.position.x, width, MountOrder, 1f);
        }

        float BodyFade(float bodyX, float bodyWidth, float rivalX, float rivalWidth)
        {
            float touch = bodyWidth * 0.5f + rivalWidth * 0.5f;
            float clear = touch + PasserGap;
            float dx = Mathf.Abs(rivalX - bodyX);
            if (dx >= clear)
                return 1f;
            if (dx <= touch)
                return 0f;
            return (dx - touch) / PasserGap;
        }

        public void SetEscorts(bool guard, bool haggler)
        {
            SetEscorts(guard ? "Smuggler" : null, haggler ? "Haggler" : null);
        }

        public void SetEscorts(string firstRole, string secondRole)
        {
            escortFirstPath = EscortPath(firstRole);
            escortSecondPath = EscortPath(secondRole);
            escortGuardOn = !string.IsNullOrEmpty(escortFirstPath);
            escortHagglerOn = !string.IsNullOrEmpty(escortSecondPath);
            if (!escortGuardOn)
            {
                escortGuardReady = false;
                HideEscort(escortGuard, escortGuardShadow);
            }

            if (!escortHagglerOn)
            {
                escortHagglerReady = false;
                HideEscort(escortHaggler, escortHagglerShadow);
            }
        }

        static string EscortPath(string role)
        {
            if (string.Equals(role, "Smuggler", System.StringComparison.OrdinalIgnoreCase)
                || string.Equals(role, "Guard", System.StringComparison.OrdinalIgnoreCase))
                return SmugglerEscortSprite;
            if (string.Equals(role, "Haggler", System.StringComparison.OrdinalIgnoreCase))
                return HagglerEscortSprite;
            if (string.Equals(role, "Survivalist", System.StringComparison.OrdinalIgnoreCase))
                return SurvivalistEscortSprite;
            return null;
        }

        public void SetMountTier(int tier)
        {
            if (mountRenderer == null)
                return;
            if (tier < 1)
                tier = 1;
            if (tier > 3)
                tier = 3;
            if (tier == mountTierShown && mountRenderer.sprite != null)
                return;
            mountTierShown = tier;
            Sprite sprite = SpriteForTier(tier);
            if (sprite != null && mountRenderer.sprite != sprite)
            {
                mountRenderer.sprite = sprite;
                FitMount();
                PlantCaravan();
                return;
            }

            FitMount();
        }

        static Sprite SpriteForTier(int tier)
        {
            string path = tier >= 3
                ? PincerSprite
                : tier == 2
                    ? DuzhuSprite
                    : ThraskSprite;
            Sprite sprite = TravelDemoSprites.LoadOrNull(path);
            if (sprite == null && path != ThraskSprite)
                sprite = TravelDemoSprites.LoadOrNull(ThraskSprite);
            return sprite;
        }

        static float TierHeight(int tier)
        {
            if (tier >= 3)
                return 1.3f;
            if (tier == 2)
                return 1.1f;
            return 1f;
        }

        void FitMount()
        {
            if (caravan == null)
                return;
            Sprite sprite = mountRenderer != null ? mountRenderer.sprite : null;
            float localH = sprite != null ? sprite.bounds.size.y : 2.58f;
            if (localH < 0.01f)
                localH = 2.58f;
            float viewH = cam != null ? cam.orthographicSize * 2f : MountViewHeight;
            float scale = viewH * MountScreenShare * TierHeight(mountTierShown) / localH;
            scale = LimitMount(scale, sprite, viewH);
            caravan.localScale = new Vector3(scale, scale, 1f);
        }

        // Shrink uniformly when the figure would leave the picture. The hidden quarter stays sunk.
        float LimitMount(float scale, Sprite sprite, float viewH)
        {
            if (sprite == null || scale <= 0.0001f)
                return scale;

            float halfW = ViewWidth() * 0.5f;
            float minX = sprite.bounds.min.x;
            float maxX = sprite.bounds.max.x;
            if (minX < -0.0001f)
            {
                float limit = (halfW + CaravanX) / -minX;
                if (limit < scale)
                    scale = limit;
            }

            if (maxX > 0.0001f)
            {
                float limit = (halfW - CaravanX) / maxX;
                if (limit < scale)
                    scale = limit;
            }

            float halfH = cam != null ? cam.orthographicSize : viewH * 0.5f;
            float camY = cam != null ? cam.transform.position.y : CameraY;
            float localH = sprite.bounds.size.y;
            if (localH < 0.01f)
                localH = 0.01f;

            float rise = localH * (1f - MountSink);
            if (rise > 0.0001f)
            {
                float room = camY + halfH - CrestOrSand(CaravanX);
                if (room > 0.0001f)
                {
                    float limit = room / rise;
                    if (limit < scale)
                        scale = limit;
                }
            }

            if (scale < 0.01f)
                scale = 0.01f;
            return scale;
        }

        void MountSpan(out float height, out float minY)
        {
            Sprite sprite = mountRenderer != null ? mountRenderer.sprite : null;
            float scale = caravan != null ? Mathf.Abs(caravan.localScale.y) : 1f;
            if (scale < 0.0001f)
                scale = 1f;
            float localH = sprite != null ? sprite.bounds.size.y : 2.58f;
            float localMin = sprite != null ? sprite.bounds.min.y : 0f;
            height = localH * scale;
            minY = localMin * scale;
        }

        void PlantCaravan()
        {
            if (caravan == null || mountRenderer == null)
                return;
            FitMount();
            float height;
            float minY;
            MountSpan(out height, out minY);
            mountFeetY = SandTop - MountSink * height;
            WalkLane = mountFeetY;
            mountY = mountFeetY - minY;
            mountReady = false;
            caravan.position = new Vector3(CaravanX, mountY, 0f);
            SortMount();
            mountRenderer.color = Color.white;
            mountFogBase = Color.white;
        }

        void TintCaravan(Color day, float distance, float scroll, float nearSpeed)
        {
            if (caravan == null)
                return;
            FollowCrest();
            float bob = 0f;
            if (scroll > 0.01f)
            {
                float phase = distance * nearSpeed / StrideLength;
                bob = Mathf.Sin(phase * Mathf.PI * 2f) * BobHeight;
            }

            caravan.position = new Vector3(CaravanX, mountY + bob, 0f);
            if (mountRenderer == null)
                return;
            mountRenderer.color = Color.white;
            mountFogBase = Color.white;
            SortMount();
            PlaceEscorts(distance, scroll, nearSpeed, bob);
        }

        void FollowCrest()
        {
            if (mountRenderer == null)
                return;
            float height;
            float minY;
            MountSpan(out height, out minY);
            float surface = CrestOrSand(CaravanX);
            float target = surface - MountSink * height;
            if (!mountReady || refill)
                mountFeetY = target;
            else
            {
                float blend = 1f - Mathf.Exp(-MountFollow * Time.deltaTime);
                mountFeetY = Mathf.Lerp(mountFeetY, target, blend);
            }

            mountReady = true;
            WalkLane = mountFeetY;
            mountY = mountFeetY - minY;
        }

        float CrestOrSand(float worldX)
        {
            float surface;
            if (TryCrest(worldX, out surface))
                return surface;
            return SandTop;
        }

        float LowestCrest(float worldX, float halfWidth)
        {
            float span = Mathf.Max(0.08f, halfWidth);
            float lowest = float.PositiveInfinity;
            bool any = false;
            const int samples = 5;
            for (int i = 0; i < samples; i++)
            {
                float t = samples == 1 ? 0.5f : i / (float)(samples - 1);
                float x = worldX - span + t * span * 2f;
                float surface;
                if (!TryCrest(x, out surface))
                    continue;
                if (!any || surface < lowest)
                    lowest = surface;
                any = true;
            }

            if (any)
                return lowest;
            return SandTop;
        }

        public Bounds MountBounds()
        {
            if (mountRenderer != null)
                return mountRenderer.bounds;
            return new Bounds(new Vector3(CaravanX, SandTop, 0f), Vector3.one);
        }

        public bool TryCrest(float worldX, out float worldY)
        {
            float bottom;
            return SampleCrest(shownTerrain, worldX, out worldY, out bottom) > 0;
        }

        float ViewWidth()
        {
            if (cam == null)
                return 20f;
            return cam.orthographicSize * 2f * Mathf.Max(cam.aspect, 0.5f);
        }

        static float Weight(TravelDemoChart.Mix mix, string terrain)
        {
            if (mix.a == mix.b)
                return mix.a == terrain ? 1f : 0f;
            float weight = 0f;
            if (mix.a == terrain)
                weight += 1f - mix.bWeight;
            if (mix.b == terrain)
                weight += mix.bWeight;
            return Mathf.Clamp01(weight);
        }

        static int MixSeed(int seed, string terrain, int layer)
        {
            unchecked
            {
                int hash = seed == 0 ? 1 : seed;
                hash = hash * 397 ^ (layer + 1) * 17;
                if (!string.IsNullOrEmpty(terrain))
                {
                    for (int i = 0; i < terrain.Length; i++)
                        hash = hash * 31 + terrain[i];
                }

                if (hash == int.MinValue)
                    hash = 1;
                return hash & int.MaxValue;
            }
        }

        void DropPropLanes()
        {
            for (int i = propLanes.Count - 1; i >= 0; i--)
            {
                if (Listed(nearKeep, propLanes[i].terrain))
                    continue;
                ClearPropPieces(propLanes[i]);
                propLanes.RemoveAt(i);
            }
        }

        void ClearStreams()
        {
            for (int i = 0; i < streams.Count; i++)
                ClearPieces(streams[i]);
            streams.Clear();
            ClearPropLanes();
            DestroyMidPool();
        }

        void ClearPropLanes()
        {
            for (int i = 0; i < propLanes.Count; i++)
                ClearPropPieces(propLanes[i]);
            propLanes.Clear();
        }

        void ReleasePiece(LayerStream stream, int index)
        {
            Piece piece = stream.pieces[index];
            stream.pieces.RemoveAt(index);
            ReturnRiders(piece);
            if (piece.root == null)
                return;
            piece.root.gameObject.SetActive(false);
            stream.pool.Add(piece);
        }

        void ReleaseProp(PropLane lane, int index)
        {
            PropPiece piece = lane.pieces[index];
            lane.pieces.RemoveAt(index);
            ParkProp(piece);
            lane.pool.Add(piece);
        }

        static void ParkProp(PropPiece piece)
        {
            if (piece.root != null)
                piece.root.gameObject.SetActive(false);
            if (piece.lip != null)
                piece.lip.gameObject.SetActive(false);
            if (piece.shadow != null)
                piece.shadow.gameObject.SetActive(false);
        }

        void ClearPropPieces(PropLane lane)
        {
            for (int i = 0; i < lane.pieces.Count; i++)
                DestroyProp(lane.pieces[i]);
            for (int i = 0; i < lane.pool.Count; i++)
                DestroyProp(lane.pool[i]);
            lane.pieces.Clear();
            lane.pool.Clear();
        }

        static void DestroyProp(PropPiece piece)
        {
            if (piece.root != null)
                Destroy(piece.root.gameObject);
            if (piece.lip != null)
                Destroy(piece.lip.gameObject);
            if (piece.shadow != null)
                Destroy(piece.shadow.gameObject);
        }

        void ClearPieces(LayerStream stream)
        {
            for (int i = 0; i < stream.pieces.Count; i++)
                DestroyPiece(stream.pieces[i]);
            for (int i = 0; i < stream.pool.Count; i++)
                DestroyPiece(stream.pool[i]);
            stream.pieces.Clear();
            stream.pool.Clear();
        }

        void DestroyPiece(Piece piece)
        {
            ReturnRiders(piece);
            if (piece.root != null)
                Destroy(piece.root.gameObject);
        }

        void ClearProps()
        {
            for (int i = 0; i < props.Count; i++)
            {
                if (props[i] != null)
                    Destroy(props[i].gameObject);
            }

            props.Clear();
            propRouteX.Clear();
        }

        void WarmProfiles(string[] paths)
        {
            if (paths == null)
                return;
            for (int i = 0; i < paths.Length; i++)
                Profile(TravelDemoSprites.LoadOrNull(paths[i]));
        }

        static float DepthShare(float configured, float fallback)
        {
            return configured > 0.0001f ? configured : fallback;
        }

        static float HostHeight(Piece host)
        {
            if (host == null || host.root == null || host.renderer == null || host.renderer.sprite == null)
                return 0f;
            return host.renderer.sprite.bounds.size.y * Mathf.Abs(host.root.lossyScale.y);
        }

        static bool HostCovers(Piece host, float worldX)
        {
            if (host == null || host.root == null)
                return false;
            float x = host.root.position.x;
            return worldX >= x - host.halfWidth && worldX <= x + host.halfWidth;
        }

        Piece FindNearPiece(string terrain, float worldX)
        {
            Piece hit = null;
            float best = float.MaxValue;
            for (int i = 0; i < streams.Count; i++)
            {
                LayerStream stream = streams[i];
                if (!stream.tiles || stream.terrain != terrain)
                    continue;
                for (int p = 0; p < stream.pieces.Count; p++)
                {
                    Piece piece = stream.pieces[p];
                    if (piece.root == null)
                        continue;
                    float x = piece.root.position.x;
                    if (worldX < x - piece.halfWidth || worldX > x + piece.halfWidth)
                        continue;
                    float fromCenter = Mathf.Abs(worldX - x);
                    if (fromCenter >= best)
                        continue;
                    best = fromCenter;
                    hit = piece;
                }
            }

            return hit;
        }

        // baseY sits minDepth under the lowest crest along the footprint.
        // A gap, a sample past the piece, or a base below the opaque bottom fails.
        static bool TryContain(SurfaceProfile profile, Transform host, float x, float propWorldWidth, float minDepth, out float baseY)
        {
            baseY = 0f;
            float lowest;
            float floor;
            if (!SampleFootprint(profile, host, x, propWorldWidth, out lowest, out floor))
                return false;
            baseY = lowest - minDepth;
            return baseY >= floor;
        }

        static bool SampleFootprint(SurfaceProfile profile, Transform host, float x, float propWorldWidth, out float lowest, out float floor)
        {
            lowest = 0f;
            floor = 0f;
            if (profile == null || host == null || profile.crest == null || profile.floor == null)
                return false;
            float sx = host.lossyScale.x;
            float sy = host.lossyScale.y;
            if (Mathf.Abs(sx) < 0.00001f || Mathf.Abs(sy) < 0.00001f)
                return false;
            SpriteRenderer renderer = host.GetComponent<SpriteRenderer>();
            bool flipX = renderer != null && renderer.flipX;
            float span = propWorldWidth * BaseFootprint;
            if (span < 0.0001f)
                span = 0.0001f;
            float half = span * 0.5f;
            float low = float.PositiveInfinity;
            float bed = float.NegativeInfinity;
            int samples = FootSamples < 2 ? 2 : FootSamples;
            for (int i = 0; i < samples; i++)
            {
                float world = x - half + span * (i / (float)(samples - 1));
                float localX = (world - host.position.x) / sx;
                if (flipX)
                    localX = -localX;
                float crest;
                float bottom;
                if (!ColumnValue(profile, profile.crest, localX, out crest))
                    return false;
                if (!ColumnValue(profile, profile.floor, localX, out bottom))
                    return false;
                float crestW = host.position.y + crest * sy;
                float bedW = host.position.y + bottom * sy;
                if (crestW < low)
                    low = crestW;
                if (bedW > bed)
                    bed = bedW;
            }

            lowest = low;
            floor = bed;
            return true;
        }

        static bool ColumnValue(SurfaceProfile profile, float[] values, float localX, out float localY)
        {
            localY = 0f;
            if (profile == null || values == null || profile.width == 0 || profile.step <= 0f)
                return false;
            float col = (localX - profile.origin) / profile.step;
            if (col < 0f || col > profile.width - 1f)
                return false;
            int i0 = Mathf.FloorToInt(col);
            if (i0 < 0)
                i0 = 0;
            int i1 = i0 + 1;
            if (i1 >= profile.width)
                i1 = profile.width - 1;
            if (i0 >= values.Length || i1 >= values.Length)
                return false;
            float a = values[i0];
            float b = values[i1];
            if (float.IsNaN(a) || float.IsNaN(b))
                return false;
            localY = Mathf.Lerp(a, b, col - i0);
            return true;
        }

        // 1 when the crest is there, 0 when that column is empty, -1 when no readable strip covers x.
        int SampleCrest(string terrain, float worldX, out float surface, out float bottom)
        {
            surface = 0f;
            bottom = 0f;
            Piece hit = null;
            float best = float.MaxValue;
            for (int i = 0; i < streams.Count; i++)
            {
                LayerStream stream = streams[i];
                if (!stream.tiles || stream.terrain != terrain)
                    continue;
                for (int p = 0; p < stream.pieces.Count; p++)
                {
                    Piece piece = stream.pieces[p];
                    if (piece.root == null)
                        continue;
                    float x = piece.root.position.x;
                    if (worldX < x - piece.halfWidth || worldX > x + piece.halfWidth)
                        continue;
                    float fromCenter = Mathf.Abs(worldX - x);
                    if (fromCenter >= best)
                        continue;
                    best = fromCenter;
                    hit = piece;
                }
            }

            if (hit == null || hit.renderer == null || hit.renderer.sprite == null)
                return -1;
            Sprite sprite = hit.renderer.sprite;
            if (sprite.texture == null || !sprite.texture.isReadable)
                return -1;
            if (!SurfaceAt(sprite, hit.root.position, hit.root.lossyScale, hit.renderer.flipX, worldX, out surface))
                return 0;
            bottom = hit.root.position.y + sprite.bounds.min.y * hit.root.lossyScale.y;
            return 1;
        }

        void PlantMidProps(LayerStream stream, Piece piece)
        {
            ReturnRiders(piece);
            string[] props = stream.midPaths;
            if (props == null || props.Length == 0 || piece.renderer == null)
                return;
            Sprite dune = piece.renderer.sprite;
            SurfaceProfile profile = ProfileOf(dune);
            if (profile == null || profile.width < 2)
                return;
            float parentScale = Mathf.Abs(piece.root.localScale.y);
            if (parentScale < 0.01f)
                return;
            piece.root.position = new Vector3(piece.stripX, piece.y, 0f);
            float minX = profile.origin;
            float maxX = profile.origin + profile.step * (profile.width - 1);
            float runStart = float.NaN;
            float runEnd = float.NaN;
            for (float x = minX; x <= maxX + 0.001f; x += 0.08f)
            {
                bool gentle = x <= maxX && Gentle(profile, x);
                if (gentle)
                {
                    if (float.IsNaN(runStart))
                        runStart = x;
                    runEnd = x;
                    if (x + 0.08f <= maxX)
                        continue;
                }

                if (float.IsNaN(runStart))
                    continue;
                float length = runEnd - runStart;
                float localX = (runStart + runEnd) * 0.5f;
                runStart = float.NaN;
                if (length < GentleRun)
                    continue;
                float stripX = piece.stripX + localX * parentScale;
                if (MidTooClose(stream, stripX))
                    continue;
                PlaceMidProp(stream, piece, profile, localX, stripX, parentScale, props);
            }
        }

        bool MidTooClose(LayerStream stream, float stripX)
        {
            for (int i = 0; i < stream.pieces.Count; i++)
            {
                Piece other = stream.pieces[i];
                for (int r = 0; r < other.riders.Count; r++)
                {
                    if (Mathf.Abs(other.riders[r].anchorX - stripX) < MidPropGap)
                        return true;
                }
            }

            return false;
        }

        void PlaceMidProp(LayerStream stream, Piece piece, SurfaceProfile profile, float localX, float stripX, float parentScale, string[] props)
        {
            if (props == null || props.Length == 0)
                return;
            LayerStream owner = stream;
            if (owner != null && owner.midPaths != null && owner.midPaths.Length > 0)
                props = owner.midPaths;
            if (props == null || props.Length == 0)
                return;
            float scaleMin = owner != null && owner.midPropMin > 0.01f ? owner.midPropMin : stream.midPropMin;
            float scaleMax = owner != null && owner.midPropMax > 0.01f ? owner.midPropMax : stream.midPropMax;
            int key = Mathf.RoundToInt(stripX * 10f);
            int seed = MixSeed(91, owner != null ? owner.terrain : stream.terrain, key);
            int count = props.Length;
            int variant = Mathf.FloorToInt(Hash01(seed, 2) * count) % count;
            Sprite sprite = TravelDemoSprites.LoadOrNull(props[variant]);
            if (sprite == null)
                return;
            float lo = scaleMin > 0.01f ? scaleMin : 0.25f;
            float hi = scaleMax > 0.01f ? scaleMax : 0.40f;
            if (hi < lo)
                hi = lo;
            float worldScale = Mathf.Lerp(lo, hi, Hash01(seed, 3));
            float propWorldWidth = sprite.bounds.size.x * worldScale;
            if (propWorldWidth < 0.05f)
                propWorldWidth = 0.05f;
            float minDepth = HostHeight(piece) * DepthShare(stream.midMinDepth, MidDepthShare);
            float childScale = worldScale / parentScale;
            float minY = sprite.bounds.min.y;
            float scaleX = piece.root.lossyScale.x;
            float scaleY = piece.root.lossyScale.y;
            if (Mathf.Abs(scaleY) < 0.00001f)
                return;

            int nudges = 0;
            for (int n = 0; n < ContainShift.Length; n++)
            {
                float local = localX + (ContainShift[n] * propWorldWidth) / parentScale;
                float world = piece.root.position.x + local * scaleX;
                if (n > 0)
                {
                    if (!HostCovers(piece, world) || !Gentle(profile, local))
                        continue;
                    if (nudges >= 3)
                        break;
                    nudges++;
                }
                float anchor = piece.stripX + local * parentScale;
                if (n > 0 && MidTooClose(stream, anchor))
                    continue;
                float baseY;
                if (!TryContain(profile, piece.root, world, propWorldWidth, minDepth, out baseY))
                    continue;

                float localBase = (baseY - piece.root.position.y) / scaleY;
                PropPiece rider = TakeMidRider();
                rider.root.SetParent(piece.root, false);
                rider.root.localScale = new Vector3(childScale, childScale, 1f);
                rider.root.localPosition = new Vector3(local, localBase - minY * childScale, 0f);
                rider.renderer.sprite = sprite;
                rider.renderer.sortingOrder = RoadOrder(MidPropOrder);
                rider.renderer.flipX = false;
                rider.anchorX = anchor;
                rider.back = false;
                if (rider.lip != null)
                    rider.lip.gameObject.SetActive(false);
                if (rider.shadow != null)
                    rider.shadow.gameObject.SetActive(false);
                piece.riders.Add(rider);
                return;
            }
        }

        PropPiece TakeMidRider()
        {
            int last = midPool.Count - 1;
            if (last >= 0)
            {
                PropPiece pooled = midPool[last];
                midPool.RemoveAt(last);
                if (pooled.root != null)
                {
                    pooled.root.gameObject.SetActive(true);
                    return pooled;
                }
            }

            var host = new GameObject("MidProp");
            host.transform.SetParent(transform, false);
            var rider = new PropPiece();
            rider.root = host.transform;
            rider.renderer = host.AddComponent<SpriteRenderer>();
            UseSprite(rider.renderer);
            return rider;
        }

        void TintRiders(Piece piece, Color day, float alpha)
        {
            Color tint = MidTint(day, alpha);
            for (int i = 0; i < piece.riders.Count; i++)
            {
                SpriteRenderer renderer = piece.riders[i].renderer;
                if (renderer == null)
                    continue;
                renderer.color = tint;
                renderer.sortingOrder = RoadOrder(MidPropOrder);
            }
        }

        void ReturnRiders(Piece piece)
        {
            if (piece == null)
                return;
            for (int i = 0; i < piece.riders.Count; i++)
            {
                PropPiece rider = piece.riders[i];
                if (rider == null || rider.root == null)
                    continue;
                rider.root.SetParent(transform, false);
                rider.root.gameObject.SetActive(false);
                midPool.Add(rider);
            }

            piece.riders.Clear();
        }

        void DestroyMidPool()
        {
            for (int i = 0; i < midPool.Count; i++)
            {
                PropPiece rider = midPool[i];
                if (rider != null && rider.root != null)
                    Destroy(rider.root.gameObject);
            }

            midPool.Clear();
        }

        static bool Gentle(SurfaceProfile profile, float localX)
        {
            float y;
            float left;
            float right;
            if (!Sample(profile, localX, out y))
                return false;
            if (!Sample(profile, localX - GentleSpan, out left))
                return false;
            if (!Sample(profile, localX + GentleSpan, out right))
                return false;
            float slope = (right - left) / (GentleSpan * 2f);
            if (Mathf.Abs(slope) >= GentleSlope)
                return false;
            float sideL;
            float sideR;
            if (!Lowest(profile, localX - TipSpan, localX, out sideL))
                return false;
            if (!Lowest(profile, localX, localX + TipSpan, out sideR))
                return false;
            if (y - sideL > TipDrop && y - sideR > TipDrop)
                return false;
            return true;
        }

        sealed class SurfaceProfile
        {
            public float[] crest;
            public float[] floor;
            public float origin;
            public float step;
            public float ppu;
            public int width;
        }

        static readonly Dictionary<EntityId, SurfaceProfile> profiles = new Dictionary<EntityId, SurfaceProfile>();
        readonly Dictionary<EntityId, Sprite> reachSprites = new Dictionary<EntityId, Sprite>();

        static void Profile(Sprite sprite)
        {
            if (sprite == null || sprite.texture == null || !sprite.texture.isReadable)
                return;
            EntityId id = sprite.GetEntityId();
            if (profiles.ContainsKey(id))
                return;
            SurfaceProfile profile = BuildProfile(sprite);
            if (profile != null)
                profiles[id] = profile;
        }

        static SurfaceProfile ProfileOf(Sprite sprite)
        {
            if (sprite == null)
                return null;
            Profile(sprite);
            SurfaceProfile profile;
            profiles.TryGetValue(sprite.GetEntityId(), out profile);
            return profile;
        }

        static SurfaceProfile BuildProfile(Sprite sprite)
        {
            Texture2D texture = sprite.texture;
            Rect rect = sprite.textureRect;
            int x0 = Mathf.FloorToInt(rect.x);
            int y0 = Mathf.FloorToInt(rect.y);
            int width = Mathf.RoundToInt(rect.width);
            int height = Mathf.RoundToInt(rect.height);
            if (width < 2 || height < 2)
                return null;
            if (x0 < 0)
                x0 = 0;
            if (y0 < 0)
                y0 = 0;
            if (x0 + width > texture.width)
                width = texture.width - x0;
            if (y0 + height > texture.height)
                height = texture.height - y0;
            if (width < 2 || height < 2)
                return null;

            Color32[] pixels;
            try
            {
                pixels = texture.GetPixels32();
            }
            catch (System.Exception)
            {
                return null;
            }

            if (pixels == null || pixels.Length < texture.width * height)
                return null;

            float ppu = sprite.pixelsPerUnit > 0.01f ? sprite.pixelsPerUnit : 100f;
            Vector2 pivot = sprite.pivot;
            var raw = new float[width];
            var rawFloor = new float[width];
            int texWidth = texture.width;
            for (int x = 0; x < width; x++)
            {
                int top = -1;
                int bed = -1;
                int column = x0 + x;
                for (int y = height - 1; y >= 0; y--)
                {
                    int index = (y0 + y) * texWidth + column;
                    if (index < 0 || index >= pixels.Length)
                        continue;
                    if (pixels[index].a < CrestAlpha)
                        continue;
                    if (top < 0)
                        top = y;
                    bed = y;
                }

                raw[x] = top < 0 ? float.NaN : (top + 0.5f - pivot.y) / ppu;
                rawFloor[x] = bed < 0 ? float.NaN : (bed + 0.5f - pivot.y) / ppu;
            }

            var crest = new float[width];
            for (int i = 0; i < width; i++)
            {
                if (float.IsNaN(raw[i]))
                {
                    crest[i] = float.NaN;
                    continue;
                }

                float sum = 0f;
                int n = 0;
                int from = i - 2;
                int to = i + 2;
                if (from < 0)
                    from = 0;
                if (to >= width)
                    to = width - 1;
                for (int k = from; k <= to; k++)
                {
                    if (float.IsNaN(raw[k]))
                        continue;
                    sum += raw[k];
                    n++;
                }

                crest[i] = n > 0 ? sum / n : raw[i];
            }

            var profile = new SurfaceProfile();
            profile.crest = crest;
            profile.floor = rawFloor;
            profile.origin = (0.5f - pivot.x) / ppu;
            profile.step = 1f / ppu;
            profile.ppu = ppu;
            profile.width = width;
            return profile;
        }

        static bool SurfaceAt(Sprite sprite, Vector3 position, Vector3 scale, bool flipX, float worldX, out float worldY)
        {
            worldY = 0f;
            SurfaceProfile profile = ProfileOf(sprite);
            if (profile == null)
                return false;
            float sx = scale.x;
            if (Mathf.Abs(sx) < 0.00001f)
                return false;
            float localX = (worldX - position.x) / sx;
            if (flipX)
                localX = -localX;
            float localY;
            if (!Sample(profile, localX, out localY))
                return false;
            worldY = position.y + localY * scale.y;
            return true;
        }

        static bool Sample(SurfaceProfile profile, float localX, out float localY)
        {
            localY = 0f;
            if (profile == null || profile.width == 0 || profile.step <= 0f)
                return false;
            float col = (localX - profile.origin) / profile.step;
            // The sprite bounds sit half a pixel outside the end columns.
            if (col < 0f)
            {
                if (col < -1f)
                    return false;
                col = 0f;
            }
            else if (col > profile.width - 1)
            {
                if (col > profile.width)
                    return false;
                col = profile.width - 1f;
            }
            int i0 = Mathf.FloorToInt(col);
            int i1 = i0 + 1;
            if (i1 >= profile.width)
                i1 = profile.width - 1;
            float a = profile.crest[i0];
            float b = profile.crest[i1];
            if (float.IsNaN(a) || float.IsNaN(b))
                return false;
            localY = Mathf.Lerp(a, b, col - i0);
            return true;
        }

        static bool Lowest(SurfaceProfile profile, float from, float to, out float y)
        {
            y = 0f;
            if (profile == null || profile.step <= 0f)
                return false;
            if (to < from)
            {
                float swap = from;
                from = to;
                to = swap;
            }

            int i0 = Mathf.RoundToInt((from - profile.origin) / profile.step);
            int i1 = Mathf.RoundToInt((to - profile.origin) / profile.step);
            if (i0 < 0)
                i0 = 0;
            if (i1 >= profile.width)
                i1 = profile.width - 1;
            if (i0 > i1)
                return false;
            bool any = false;
            float best = 0f;
            for (int i = i0; i <= i1; i++)
            {
                float crest = profile.crest[i];
                if (float.IsNaN(crest))
                    continue;
                if (!any || crest < best)
                {
                    best = crest;
                    any = true;
                }
            }

            if (!any)
                return false;
            y = best;
            return true;
        }

        float NearSpeed(TravelDemoChart chart, string terrain)
        {
            return LayerPace(chart, terrain, 2);
        }

        float LayerSpeed(TravelDemoChart chart, TravelDemoChart.Mix mix, int layer)
        {
            return LayerPace(chart, mix.a, layer);
        }

        static float LayerPace(TravelDemoChart chart, string terrain, int layer)
        {
            TravelKitsFile.Terrain kit = chart != null && chart.Kits != null ? chart.Kits.Find(terrain) : null;
            if (layer == 0)
                return kit != null && kit.farSpeed > 0.001f ? kit.farSpeed : FarParallax;
            if (layer == 1)
                return kit != null && kit.midSpeed > 0.001f ? kit.midSpeed : MidParallax;
            return kit != null && kit.nearSpeed > 0.001f ? kit.nearSpeed : NearParallax;
        }

        static bool Listed(List<string> names, string terrain)
        {
            if (names == null || string.IsNullOrEmpty(terrain))
                return false;
            for (int i = 0; i < names.Count; i++)
            {
                if (names[i] == terrain)
                    return true;
            }

            return false;
        }

        bool LayerPaired(int layer)
        {
            int count = 0;
            for (int i = 0; i < streams.Count; i++)
            {
                if (streams[i].layer == layer)
                    count++;
            }

            return count > 1;
        }

        bool IsDriver(LayerStream stream)
        {
            if (stream == null || !LayerPaired(stream.layer))
                return true;
            string name = DriverName(stream.parallax);
            if (string.IsNullOrEmpty(name) || FindStream(name, stream.layer) == null)
                return stream == FirstOfLayer(stream.layer);
            return stream.terrain == name;
        }

        LayerStream FirstOfLayer(int layer)
        {
            for (int i = 0; i < streams.Count; i++)
            {
                if (streams[i].layer == layer)
                    return streams[i];
            }

            return null;
        }

        // The overlap's from terrain drives spacing. Outside an overlap, the terrain under the camera does.
        string DriverName(float parallax)
        {
            if (activeChart == null)
                return null;
            float speed = parallax > 0.02f ? parallax : 1f;
            float half = ViewWidth() * 0.5f;
            TravelDemoChart.Span span = activeChart.SpanAt(activeDistance);
            if (!span.live)
                span = activeChart.SpanAt(activeDistance + half / speed);
            return span.from;
        }

        void SyncLayer(LayerStream driver)
        {
            if (driver == null)
                return;
            for (int i = 0; i < streams.Count; i++)
            {
                LayerStream other = streams[i];
                if (other.layer != driver.layer || other == driver)
                    continue;
                other.cursor = driver.cursor;
                other.started = true;
            }
        }

        LayerStream FindStream(string terrain, int layer)
        {
            if (string.IsNullOrEmpty(terrain))
                return null;
            for (int i = 0; i < streams.Count; i++)
            {
                if (streams[i].layer == layer && streams[i].terrain == terrain)
                    return streams[i];
            }

            return null;
        }

        void ArmRamp(LayerStream stream, Piece piece, float stripCenter)
        {
            if (piece == null)
                return;
            piece.born = -1f;
            if (stream == null || stream.layer != 0 || activeChart == null)
                return;
            float parallax = stream.parallax > 0.02f ? stream.parallax : 1f;
            float weight = activeChart.WeightAt(stripCenter / parallax);
            if (weight > 0.02f && weight < 0.98f)
                piece.born = Time.time;
        }

        PropLane DriverLane()
        {
            if (propLanes.Count == 0)
                return null;
            string name = DriverName(propLanes[0].speed);
            PropLane found = FindLane(name);
            return found != null ? found : propLanes[0];
        }

        PropLane FindLane(string terrain)
        {
            if (string.IsNullOrEmpty(terrain))
                return null;
            for (int i = 0; i < propLanes.Count; i++)
            {
                if (propLanes[i].terrain == terrain)
                    return propLanes[i];
            }

            return null;
        }

        Piece PropHost(PropLane dest, float worldX)
        {
            return FindNearPiece(dest != null ? dest.terrain : null, worldX);
        }

    }
}
