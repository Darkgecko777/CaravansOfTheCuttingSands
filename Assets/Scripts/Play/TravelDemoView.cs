using System.Collections.Generic;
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
        // PlantCaravan sinks a quarter of the thrask under that crest.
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
        const float FillTop = 0.35f;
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
        const float MountSink = 0.25f;
        // sky is -100 and the back plain is -30, both below these.
        const int FillOrder = -20;
        const int FarOrder = 0;
        const int MidOrder = 10;
        // Mid props draw in front of the mid dunes and behind the near strips.
        const int MidPropOrder = 20;
        const int PlainOrder = 12;
        const int PropOrder = 16;
        const int BackPropOrder = 40;
        // The thrask draws behind the near strip and in front of the back-row tops.
        const int MountOrder = 48;
        const int GroundOrder = 50;
        const int NearOrder = 56;
        // Front-row Y-sort starts above the near strips. Haze stays above the deepest base.
        const int NearPropBase = 64;
        const int HazeOrder = 300;
        const float MountFollow = 12f;
        const float FarRampSeconds = 0.3f;

        Camera cam;
        Transform sky;
        SpriteRenderer skyRenderer;
        Texture2D skyTexture;
        Sprite proceduralSky;
        Transform caravan;
        SpriteRenderer mountRenderer;
        float mountY;
        float mountFeetY;
        bool mountReady;
        string shownTerrain;
        string[] artProps;
        Transform hazeRoot;
        SpriteRenderer hazeRenderer;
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
        TravelDemoChart activeChart;
        float activeDistance;
        float transitionRagged = 0.35f;
        bool maskOn;
        string maskFrom;
        string maskTo;
        float maskWorldLeft;
        float maskWorldWidth;
        SpriteMask transitionMask;
        Texture2D maskTexture;
        Sprite maskSprite;
        int maskSeed;
        float maskPad;
        int maskStamp = int.MinValue;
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

            skyTexture = TravelDemoSprites.SkyTexture();
            var skyObject = new GameObject("Sky");
            skyObject.transform.SetParent(transform, false);
            sky = skyObject.transform;
            skyRenderer = skyObject.AddComponent<SpriteRenderer>();
            proceduralSky = TravelDemoSprites.Sky(skyTexture);
            skyRenderer.sprite = proceduralSky;
            skyRenderer.sortingOrder = -100;
            UseSprite(skyRenderer);
            FitSky();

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
            mountRenderer.sprite = TravelDemoSprites.LoadOrNull("Art/Travel/Avatar/avatar_t1_bird_01");
            if (mountRenderer.sprite == null)
                mountRenderer.sprite = TravelDemoSprites.LoadOrNull("Travel/caravan");
            if (mountRenderer.sprite == null)
                mountRenderer.sprite = TravelDemoSprites.Caravan();
            mountRenderer.sortingOrder = MountOrder;
            UseSprite(mountRenderer);
            PlantCaravan();

            var hazeObject = new GameObject("Haze");
            hazeObject.transform.SetParent(transform, false);
            hazeRoot = hazeObject.transform;
            hazeRenderer = hazeObject.AddComponent<SpriteRenderer>();
            hazeRenderer.sprite = TravelDemoSprites.LoadOrNull("Travel/haze");
            if (hazeRenderer.sprite == null)
                hazeRenderer.sprite = TravelDemoSprites.Haze();
            hazeRenderer.drawMode = SpriteDrawMode.Tiled;
            hazeRenderer.sortingOrder = HazeOrder;
            UseSprite(hazeRenderer);

            var maskObject = new GameObject("TransitionMask");
            maskObject.transform.SetParent(transform, false);
            transitionMask = maskObject.AddComponent<SpriteMask>();
            transitionMask.isCustomRangeActive = true;
            transitionMask.backSortingOrder = GroundOrder;
            transitionMask.frontSortingOrder = NearOrder;
            maskObject.SetActive(false);
        }

        public float Width
        {
            get { return ViewWidth(); }
        }

        public void SetRagged(float ragged)
        {
            transitionRagged = Mathf.Clamp(ragged, 0f, 1f);
        }

        void OnDestroy()
        {
            if (unlit != null)
                Destroy(unlit);
            if (edge != null)
                Destroy(edge);
            if (maskSprite != null)
                Destroy(maskSprite);
            if (maskTexture != null)
                Destroy(maskTexture);
        }

        public void Show(TravelDemoChart chart, float distance, float hour, float scroll)
        {
            if (chart == null)
                return;
            // A discontinuous move, such as the still, fills again. Scroll gaps do not.
            refill = !float.IsNaN(anchoredDistance) && Mathf.Abs(distance - anchoredDistance) > ViewWidth();
            anchoredDistance = distance;
            activeChart = chart;
            activeDistance = distance;
            float half = ViewWidth() * 0.5f;
            TravelDemoChart.Span preview = chart.SpanAt(distance);
            chart.Advance(distance, ViewWidth(), NearSpeed(chart, preview.from));
            TravelDemoChart.Mix mix = chart.At(distance);
            shownTerrain = mix.bWeight > 0.5f ? mix.b : mix.a;
            float farSpeed = LayerSpeed(chart, mix, 0);
            float midSpeed = LayerSpeed(chart, mix, 1);
            float nearSpeed = LayerSpeed(chart, mix, 2);
            chart.Collect(distance, half, farSpeed, farKeep);
            chart.Collect(distance, half, midSpeed, midKeep);
            chart.Collect(distance, half, nearSpeed, nearKeep);
            SyncMask(chart, distance, half, nearSpeed);
            nearTint = MixedFill(chart, mix, true, StripSand);
            Color day = DayTint(hour);
            Color zenith = Zenith(hour);
            Color horizon = Color.Lerp(HorizonColor(mix.a, hour), HorizonColor(mix.b, hour), mix.bWeight);
            ShowSky(chart, mix, zenith, horizon, day);
            if (cam != null)
                cam.backgroundColor = zenith;
            ShowSand(chart, mix, day);
            ShowBackFill(chart, mix, day);
            ShowGround(chart, mix, distance, day);
            ShowBack(chart, mix, distance, day);
            ShowBands(chart, mix, distance, day);
            ShowProps(chart, distance, day);
            ShowHaze(chart, mix, distance, day);
            TintCaravan(day, distance, scroll, nearSpeed);
            FitSky();
            opened = true;
        }

        Material SpriteMaterial()
        {
            if (unlit != null)
                return unlit;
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

        public static Color DayTint(float hour)
        {
            float h = Mathf.Repeat(hour, 24f);
            return Sample(h, DayKeys, DayColors);
        }

        static Color Zenith(float hour)
        {
            float h = Mathf.Repeat(hour, 24f);
            return Sample(h, DayKeys, ZenithColors);
        }

        static Color HorizonColor(string terrain, float hour)
        {
            Color ground = TravelDemoSprites.TerrainColor(terrain);
            Color day = DayTint(hour);
            return new Color(
                ground.r * 0.55f + day.r * 0.45f,
                ground.g * 0.5f + day.g * 0.5f,
                ground.b * 0.45f + day.b * 0.55f,
                1f);
        }

        static readonly float[] DayKeys = { 0f, 3f, 6f, 9f, 12f, 15f, 18f, 21f, 24f };

        static readonly Color[] DayColors =
        {
            new Color(0.32f, 0.36f, 0.55f, 1f),
            new Color(0.20f, 0.22f, 0.36f, 1f),
            new Color(1.00f, 0.72f, 0.55f, 1f),
            new Color(1.00f, 0.92f, 0.78f, 1f),
            new Color(1.00f, 0.97f, 0.88f, 1f),
            new Color(1.00f, 0.84f, 0.60f, 1f),
            new Color(0.86f, 0.52f, 0.46f, 1f),
            new Color(0.46f, 0.40f, 0.60f, 1f),
            new Color(0.32f, 0.36f, 0.55f, 1f),
        };

        static readonly Color[] ZenithColors =
        {
            new Color(0.10f, 0.12f, 0.24f, 1f),
            new Color(0.06f, 0.07f, 0.14f, 1f),
            new Color(0.55f, 0.42f, 0.58f, 1f),
            new Color(0.45f, 0.62f, 0.82f, 1f),
            new Color(0.38f, 0.58f, 0.86f, 1f),
            new Color(0.55f, 0.58f, 0.78f, 1f),
            new Color(0.42f, 0.28f, 0.48f, 1f),
            new Color(0.16f, 0.14f, 0.32f, 1f),
            new Color(0.10f, 0.12f, 0.24f, 1f),
        };

        static Color Sample(float hour, float[] keys, Color[] colors)
        {
            for (int i = 0; i < keys.Length - 1; i++)
            {
                if (hour <= keys[i + 1] || i == keys.Length - 2)
                {
                    float t = Mathf.InverseLerp(keys[i], keys[i + 1], hour);
                    return Color.Lerp(colors[i], colors[i + 1], t);
                }
            }

            return colors[0];
        }

        void ShowSky(TravelDemoChart chart, TravelDemoChart.Mix mix, Color zenith, Color horizon, Color day)
        {
            Sprite art = SkyArt(chart, mix);
            if (art != null)
            {
                if (skyRenderer.sprite != art)
                    skyRenderer.sprite = art;
                skyRenderer.color = SkyTint(mix, day);
                return;
            }

            if (proceduralSky != null && skyRenderer.sprite != proceduralSky)
                skyRenderer.sprite = proceduralSky;
            skyRenderer.color = Color.white;
            PaintSky(zenith, horizon);
        }

        static Sprite SkyArt(TravelDemoChart chart, TravelDemoChart.Mix mix)
        {
            string terrain = mix.bWeight > 0.5f ? mix.b : mix.a;
            TravelKitsFile.Terrain kit = chart.Kits != null ? chart.Kits.Find(terrain) : null;
            if (kit == null)
                return null;
            Sprite sprite = TravelDemoSprites.LoadOrNull(kit.sky);
            if (sprite == null)
                sprite = TravelDemoSprites.LoadOrNull(kit.skyStrip);
            return sprite;
        }

        // Steady sky stays the day colour. A live overlap leans each side toward its ground.
        static Color SkyTint(TravelDemoChart.Mix mix, Color day)
        {
            if (mix.a == mix.b)
                return day;
            Color a = Color.Lerp(day, TravelDemoSprites.TerrainColor(mix.a), 0.18f);
            Color b = Color.Lerp(day, TravelDemoSprites.TerrainColor(mix.b), 0.18f);
            return Color.Lerp(a, b, mix.bWeight);
        }

        void PaintSky(Color zenith, Color horizon)
        {
            if (skyTexture == null || cam == null)
                return;
            float view = cam.orthographicSize * 2f;
            float horizonV = Mathf.Clamp01((Horizon - (cam.transform.position.y - cam.orthographicSize)) / view);
            TravelDemoSprites.PaintSky(skyTexture, horizon, zenith, horizonV);
        }

        void FitSky()
        {
            if (skyRenderer == null || skyRenderer.sprite == null || cam == null)
                return;
            float viewH = cam.orthographicSize * 2f;
            float viewW = viewH * Mathf.Max(cam.aspect, 0.5f);
            Vector2 size = skyRenderer.sprite.bounds.size;
            sky.localScale = new Vector3(viewW / Mathf.Max(0.01f, size.x), viewH / Mathf.Max(0.01f, size.y), 1f);
            sky.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);
        }

        void ShowGround(TravelDemoChart chart, TravelDemoChart.Mix mix, float distance, Color day)
        {
            for (int i = 0; i < nearKeep.Count; i++)
            {
                if (!NearTiles(chart, nearKeep[i]))
                    PlaceGround(chart, nearKeep[i]);
            }

            float viewW = ViewWidth();
            for (int i = 0; i < grounds.Count; i++)
            {
                GroundStrip strip = grounds[i];
                bool kept = Listed(nearKeep, strip.terrain);
                float alpha = kept ? (maskOn ? 1f : Weight(mix, strip.terrain)) : 0f;
                strip.root.gameObject.SetActive(alpha > 0.01f);
                strip.renderer.maskInteraction = GroundMask(strip.terrain);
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
            float viewW = ViewWidth();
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
            strip.y = Horizon - 0.08f + worldH * 0.5f;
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
                float alpha = stream.layer == 2 && !maskOn ? Weight(mix, stream.terrain) : 1f;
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

        static float Widest(LayerStream stream)
        {
            float width = 0f;
            if (stream.paths != null)
            {
                for (int i = 0; i < stream.paths.Length; i++)
                {
                    Sprite sprite = TravelDemoSprites.LoadOrNull(stream.paths[i]);
                    if (sprite != null)
                        width = Mathf.Max(width, sprite.bounds.size.x);
                }
            }

            if (width <= 0.01f)
            {
                Sprite sprite = TravelDemoSprites.Feature(stream.terrain, stream.layer, 0);
                if (sprite != null)
                    width = sprite.bounds.size.x;
            }

            if (width <= 0.01f)
                width = 3f;
            return width * stream.maxScale;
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
            piece.renderer.sortingOrder = stream.order;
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
                LayerStream dest = SlotDest(stream, center);
                if (dest != stream)
                {
                    Sprite owned;
                    float ownedScale;
                    float ownedWidth;
                    float ignored;
                    if (PickWidth(dest, travel, half, out owned, out ownedScale, out ownedWidth, out ignored))
                    {
                        sprite = owned;
                        scale = ownedScale;
                        width = ownedWidth;
                    }
                }

                PlacePlanted(dest, sprite, scale, center, width * 0.5f);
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
            piece.renderer.sortingOrder = stream.order;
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
            LayerStream art = SlotDest(stream, stream.cursor);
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
            piece.renderer.sortingOrder = art.order;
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
                piece.renderer.maskInteraction = stream.layer == 2 ? GroundMask(stream.terrain) : SpriteMaskInteraction.None;
                Color lift = stream.lift;
                piece.renderer.color = new Color(lift.r * day.r, lift.g * day.g, lift.b * day.b, alpha * fade);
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
                stream.pieces[i].renderer.sortingOrder = stream.order + boost;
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
                    renderer.sortingOrder = PropOrder;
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

            ShowArtProps(chart, chart.At(distance), distance, day);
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
                PlaceProps(propLanes[i], distance, half, day, maskOn ? 1f : Weight(mix, propLanes[i].terrain));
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

            // On-screen backfill only on the first fill. A lagging cursor jumps past the right edge.
            int spawn = 0;
            int steps = 0;
            while (spawn < 96 && steps < 96)
            {
                steps++;
                float width = WidthAt(lane, lane.nextIndex);
                float left = PlaceLeft(lane, lane.nextIndex);
                float minLeft = travel + half + SpawnMargin;
                if (!cover && left < minLeft)
                    left = minLeft;
                if (left - travel > half + SpawnMargin)
                    break;
                int planted = SpawnProp(lane, distance, lane.nextIndex, left, width);
                if (planted < 0)
                    break;
                float span = lane.lastSpan > 0.2f ? lane.lastSpan : width;
                float right = left + span;
                if (planted > 0)
                {
                    NotePlacement(lane, lane.nextIndex, right);
                    spawn++;
                }

                lane.cursor = right;
                lane.nextIndex++;
                if (!cover)
                    break;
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
                ? mountRenderer.sprite.bounds.size.y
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
            PropLane dest = PropDest(lane, distance, index, left, width);
            if (dest == null)
                dest = lane;
            if (dest != lane)
            {
                float owned = WidthAt(dest, index);
                if (owned > 0.2f)
                    width = owned;
            }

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
                piece.renderer.sortingOrder = order;
                piece.renderer.color = PropTint(piece.depth, day, alpha);
                bool lips = !piece.back && piece.lip != null && piece.lip.gameObject.activeSelf;
                if (lips && piece.shadow != null)
                {
                    piece.shadow.transform.position = new Vector3(worldX, piece.shadowY, 0f);
                    piece.shadow.sortingOrder = order - 1;
                    piece.shadow.color = new Color(0.30f, 0.18f, 0.08f, piece.shadowAlpha * alpha);
                }

                if (lips)
                {
                    piece.lip.transform.position = new Vector3(worldX, piece.lipY, 0f);
                    piece.lip.sortingOrder = order + 1;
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
            float bottomPx = FarBottomOf(chart, mix);
            float contact = WorldFromTop(bottomPx > 1f ? bottomPx : 582f);
            float height = 2.6f;
            float width = ViewWidth() + 4f;
            backFillRoot.localScale = new Vector3(width, height, 1f);
            float x = cam != null ? cam.transform.position.x : 0f;
            backFillRoot.position = new Vector3(x, contact - 0.15f + height * 0.5f, 0f);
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

        static int FrontSort(float depth)
        {
            float t = Mathf.Clamp01(depth);
            int limit = HazeOrder - 4;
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

        void ShowHaze(TravelDemoChart chart, TravelDemoChart.Mix mix, float distance, Color day)
        {
            if (hazeRenderer == null)
                return;
            float viewW = ViewWidth() + 6f;
            float viewH = cam != null ? cam.orthographicSize * 2f : 10.8f;
            hazeRenderer.size = new Vector2(viewW, viewH);
            float shift = Mathf.Repeat(distance * 0.35f, 3f);
            float hazeY = cam != null ? cam.transform.position.y : 0f;
            hazeRoot.position = new Vector3(-shift, hazeY, 0f);
            Color haze = HazeDay(day);
            if (mix.a != mix.b)
                haze = Color.Lerp(HazeGround(day, mix.a), HazeGround(day, mix.b), mix.bWeight);
            hazeRenderer.color = haze;
        }

        static Color HazeDay(Color day)
        {
            return new Color(day.r, day.g * 0.92f, day.b * 0.75f, 0.2f);
        }

        static Color HazeGround(Color day, string terrain)
        {
            Color plain = HazeDay(day);
            Color ground = TravelDemoSprites.TerrainColor(terrain);
            return new Color(
                Mathf.Lerp(plain.r, ground.r, 0.35f),
                Mathf.Lerp(plain.g, ground.g, 0.35f),
                Mathf.Lerp(plain.b, ground.b, 0.35f),
                plain.a);
        }

        void ShowSand(TravelDemoChart chart, TravelDemoChart.Mix mix, Color day)
        {
            if (sandFill == null)
                return;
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
            float height = FillTop - FillBottom;
            sandRoot.localScale = new Vector3(width, height, 1f);
            float x = cam != null ? cam.transform.position.x : 0f;
            sandRoot.position = new Vector3(x, (FillTop + FillBottom) * 0.5f, 0f);
            Color sand = NearSand(day);
            sandFill.color = new Color(sand.r, sand.g, sand.b, alpha);
        }

        void PlantCaravan()
        {
            if (caravan == null || mountRenderer == null)
                return;
            Sprite sprite = mountRenderer.sprite;
            float height = sprite != null ? sprite.bounds.size.y : 2.58f;
            float minY = sprite != null ? sprite.bounds.min.y : 0f;
            mountFeetY = SandTop - MountSink * height;
            WalkLane = mountFeetY;
            mountY = mountFeetY - minY;
            mountReady = false;
            caravan.position = new Vector3(CaravanX, mountY, 0f);
            mountRenderer.sortingOrder = MountOrder;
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
            mountRenderer.color = day;
            mountRenderer.sortingOrder = MountOrder;
        }

        void FollowCrest()
        {
            if (mountRenderer == null)
                return;
            float surface;
            if (!TryCrest(CaravanX, out surface))
                return;
            Sprite sprite = mountRenderer.sprite;
            float height = sprite != null ? sprite.bounds.size.y : 2.58f;
            float minY = sprite != null ? sprite.bounds.min.y : 0f;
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

        public Bounds MountBounds()
        {
            if (mountRenderer != null)
                return mountRenderer.bounds;
            return new Bounds(new Vector3(CaravanX, SandTop, 0f), Vector3.one);
        }

        public bool TryCrest(float worldX, out float worldY)
        {
            float bottom;
            if (!maskOn)
                return SampleCrest(shownTerrain, worldX, out worldY, out bottom) > 0;
            // The mask picks the strip under this x. A gap in that strip falls through to the other
            // so the thrask does not drop between the two crests.
            float alpha = MaskAlpha(worldX, SandTop - 0.36f);
            string first = alpha >= 0.5f ? maskTo : maskFrom;
            string second = first == maskTo ? maskFrom : maskTo;
            int hit = SampleCrest(first, worldX, out worldY, out bottom);
            if (hit > 0)
                return true;
            float other;
            hit = SampleCrest(second, worldX, out other, out bottom);
            if (hit > 0)
            {
                worldY = other;
                return true;
            }

            worldY = 0f;
            return false;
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
            string[] props = stream.midPaths != null && stream.midPaths.Length > 0 ? stream.midPaths : artProps;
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
            LayerStream owner = MidOwner(stream, stripX);
            if (owner != null && owner.midPaths != null && owner.midPaths.Length > 0)
                props = owner.midPaths;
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
                rider.renderer.sortingOrder = MidPropOrder;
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
                renderer.sortingOrder = MidPropOrder;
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

        SpriteMaskInteraction GroundMask(string terrain)
        {
            if (!maskOn)
                return SpriteMaskInteraction.None;
            if (terrain == maskTo)
                return SpriteMaskInteraction.VisibleInsideMask;
            if (terrain == maskFrom)
                return SpriteMaskInteraction.VisibleOutsideMask;
            return SpriteMaskInteraction.None;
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

        // One slot, one owner. Outside the overlap the local terrain owns it, so the far side is not stuck on from.
        LayerStream SlotDest(LayerStream driver, float stripCenter)
        {
            if (driver == null || activeChart == null || !LayerPaired(driver.layer))
                return driver;
            float parallax = driver.parallax > 0.02f ? driver.parallax : 1f;
            float route = stripCenter / parallax;
            TravelDemoChart.Span span = activeChart.SpanAt(route);
            string owner = span.from;
            if (span.live)
            {
                int slot = Mathf.Abs(Mathf.FloorToInt(route * 8f));
                float hash = Hash01(activeChart.Seed, slot * 17 + driver.layer * 131);
                owner = activeChart.WeightAt(route) > hash ? span.to : span.from;
            }

            return FindStream(owner, driver.layer) ?? driver;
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

        PropLane PropDest(PropLane lane, float distance, int index, float left, float width)
        {
            if (lane == null || !propPaired || activeChart == null)
                return lane;
            float speed = lane.speed > 0.02f ? lane.speed : 1f;
            float route = (left + width * 0.5f) / speed;
            TravelDemoChart.Span span = activeChart.SpanAt(route);
            string owner = span.from;
            if (span.live)
            {
                int slot = Mathf.Abs(Mathf.FloorToInt(route * 8f));
                float hash = Hash01(activeChart.Seed, slot * 17 + 11);
                owner = activeChart.WeightAt(route) > hash ? span.to : span.from;
            }

            PropLane found = FindLane(owner);
            return found != null ? found : lane;
        }

        Piece PropHost(PropLane dest, float worldX)
        {
            if (!maskOn)
                return FindNearPiece(dest != null ? dest.terrain : null, worldX);
            float alpha = MaskAlpha(worldX, SandTop - 0.36f);
            string first = alpha >= 0.5f ? maskTo : maskFrom;
            Piece hit = FindNearPiece(first, worldX);
            if (hit != null)
                return hit;
            string second = first == maskTo ? maskFrom : maskTo;
            hit = FindNearPiece(second, worldX);
            if (hit != null)
                return hit;
            return FindNearPiece(dest != null ? dest.terrain : null, worldX);
        }

        LayerStream MidOwner(LayerStream host, float stripX)
        {
            if (host == null || activeChart == null)
                return host;
            float parallax = host.parallax > 0.02f ? host.parallax : 1f;
            float route = stripX / parallax;
            TravelDemoChart.Span span = activeChart.SpanAt(route);
            if (!span.live)
                return host;
            int slot = Mathf.Abs(Mathf.FloorToInt(route * 8f));
            float hash = Hash01(activeChart.Seed, slot * 17 + 11);
            string biome = activeChart.WeightAt(route) > hash ? span.to : span.from;
            LayerStream owned = FindStream(biome, 1);
            return owned != null ? owned : host;
        }

        void SyncMask(TravelDemoChart chart, float distance, float half, float nearSpeed)
        {
            if (transitionMask == null || chart == null)
                return;
            float speed = nearSpeed > 0.02f ? nearSpeed : 1f;
            TravelDemoChart.Span span = chart.SpanAt(distance);
            if (!span.live)
                span = chart.SpanAt(distance + half / speed);
            bool live = span.live && span.from != span.to && span.width > 0.01f;
            if (!live)
            {
                maskOn = false;
                maskFrom = null;
                maskTo = null;
                transitionMask.gameObject.SetActive(false);
                return;
            }

            maskOn = true;
            maskFrom = span.from;
            maskTo = span.to;
            maskWorldLeft = (span.startX - distance) * speed;
            maskWorldWidth = span.width * speed;
            int stamp = MaskStamp(span, speed);
            if (stamp != maskStamp || maskTexture == null)
            {
                maskStamp = stamp;
                maskSeed = stamp == int.MinValue ? 1 : stamp;
                BuildMask(half);
            }

            float camY = cam != null ? cam.transform.position.y : CameraY;
            transitionMask.transform.position = new Vector3(maskWorldLeft - maskPad, camY, 0f);
            transitionMask.gameObject.SetActive(true);
        }

        int MaskStamp(TravelDemoChart.Span span, float speed)
        {
            unchecked
            {
                int hash = Mathf.RoundToInt(span.startX * 10f);
                hash = hash * 397 ^ Mathf.RoundToInt(span.width * 10f);
                hash = hash * 397 ^ Mathf.RoundToInt(speed * 1000f);
                hash = hash * 397 ^ Mathf.RoundToInt(transitionRagged * 1000f);
                hash = hash * 397 ^ Mathf.RoundToInt(ViewWidth() * 10f);
                hash = hash * 397 ^ MixSeed(3, span.from, 1);
                hash = hash * 397 ^ MixSeed(5, span.to, 2);
                if (hash == int.MinValue)
                    hash = 1;
                return hash;
            }
        }

        void BuildMask(float half)
        {
            const float ppu = 12f;
            float pad = half * 2f + 6f;
            float ramp = Mathf.Max(0.25f, maskWorldWidth);
            float worldW = pad * 2f + ramp;
            float worldH = (cam != null ? cam.orthographicSize * 2f : 10.8f) + 2f;
            int width = Mathf.Clamp(Mathf.RoundToInt(worldW * ppu), 8, 2048);
            int height = Mathf.Clamp(Mathf.RoundToInt(worldH * ppu), 8, 512);
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.name = "TravelTransitionMask";
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Point;
            tex.hideFlags = HideFlags.HideAndDontSave;
            maskPad = pad;
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float localY = (y + 0.5f) / ppu - worldH * 0.5f;
                for (int x = 0; x < width; x++)
                {
                    float localX = (x + 0.5f) / ppu;
                    float u = (localX - pad) / ramp;
                    byte alpha = CutByte(u, localY);
                    pixels[y * width + x] = new Color32(255, 255, 255, alpha);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            Sprite sprite = Sprite.Create(tex, new Rect(0f, 0f, width, height), new Vector2(0f, 0.5f), ppu, 0, SpriteMeshType.FullRect);
            sprite.name = "TravelTransitionMask";
            sprite.hideFlags = HideFlags.HideAndDontSave;
            Sprite previous = maskSprite;
            Texture2D previousTex = maskTexture;
            maskTexture = tex;
            maskSprite = sprite;
            transitionMask.sprite = sprite;
            transitionMask.alphaCutoff = 0.5f;
            if (previous != null)
                Destroy(previous);
            if (previousTex != null)
                Destroy(previousTex);
        }

        // 1 where the incoming near strip shows. Pads outside the ramp are solid.
        float MaskAlpha(float worldX, float worldY)
        {
            if (!maskOn || maskWorldWidth < 0.01f || transitionMask == null)
                return 0f;
            float u = (worldX - maskWorldLeft) / maskWorldWidth;
            float localY = worldY - transitionMask.transform.position.y;
            return CutByte(u, localY) > 0 ? 1f : 0f;
        }

        byte CutByte(float u, float localY)
        {
            if (u <= 0f)
                return 0;
            if (u >= 1f)
                return 255;
            float noise = Octave(u, localY);
            float field = u + (noise - 0.5f) * 2f * transitionRagged;
            bool inside = field >= 0.5f;
            if (Island(u, localY, true))
                inside = true;
            else if (Island(u, localY, false))
                inside = false;
            return inside ? (byte)255 : (byte)0;
        }

        float Octave(float u, float localY)
        {
            float coarse = ValueNoise(u * 3.1f, localY * 0.55f, maskSeed);
            float fine = ValueNoise(u * 6.3f, localY * 1.1f, maskSeed + 19);
            return coarse * 0.65f + fine * 0.35f;
        }

        static float ValueNoise(float x, float y, int seed)
        {
            int x0 = Mathf.FloorToInt(x);
            int y0 = Mathf.FloorToInt(y);
            float tx = x - x0;
            float ty = y - y0;
            tx = tx * tx * (3f - 2f * tx);
            ty = ty * ty * (3f - 2f * ty);
            float a = Lattice(x0, y0, seed);
            float b = Lattice(x0 + 1, y0, seed);
            float c = Lattice(x0, y0 + 1, seed);
            float d = Lattice(x0 + 1, y0 + 1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, ty), ty);
        }

        static float Lattice(int x, int y, int seed)
        {
            unchecked
            {
                int index = x * 73856093 ^ y * 19349663;
                return Hash01(seed, index);
            }
        }

        // A few blobs of the other biome, set past the noise so they stay detached from the edge.
        bool Island(float u, float localY, bool incoming)
        {
            float reach = transitionRagged + 0.07f;
            float band = incoming ? 0.5f - reach : 0.5f + reach;
            if (incoming)
            {
                if (band < 0.05f)
                    band = 0.05f;
            }
            else if (band > 0.95f)
            {
                band = 0.95f;
            }

            float viewH = cam != null ? cam.orthographicSize * 2f : 10.8f;
            for (int i = 0; i < 3; i++)
            {
                int salt = incoming ? i + 1 : 40 + i;
                float y = (Hash01(maskSeed, salt * 17) - 0.5f) * viewH * 0.62f;
                float u0 = band + (Hash01(maskSeed, salt * 3) - 0.5f) * 0.04f;
                float ry = 0.28f + Hash01(maskSeed, salt * 9) * 0.22f;
                float du = (u - u0) / 0.03f;
                float dy = (localY - y) / ry;
                if (du * du + dy * dy <= 1f)
                    return true;
            }

            return false;
        }

    }
}
