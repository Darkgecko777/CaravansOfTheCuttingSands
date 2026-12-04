using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Caravans.FrontDoor
{
    // Keeps every camera and the UI inside one centred 16:9 area, with black bars outside it.
    [DefaultExecutionOrder(-200)]
    public sealed class DisplayFrame : MonoBehaviour
    {
        public const float TargetAspect = 16f / 9f;
        public static readonly Rect Full = new Rect(0f, 0f, 1f, 1f);
        public static readonly int[] Widths = { 1280, 1600, 1920, 2560, 3840 };
        public static readonly int[] Heights = { 720, 900, 1080, 1440, 2160 };

        const string FullKey = "caravans.display.full";
        const string WidthKey = "caravans.display.w";
        const string HeightKey = "caravans.display.h";
        const int PushFrames = 30;

        static DisplayFrame live;
        static readonly List<Camera> framed = new List<Camera>();
        static readonly List<Rect> framedRects = new List<Rect>();
        static bool pushed;
        static int pushTries;

        Camera bars;

        public static bool Fullscreen { get; private set; }
        public static int Width { get; private set; } = 1920;
        public static int Height { get; private set; } = 1080;
        public static bool Saved { get; private set; }
        public static Rect Viewport { get; private set; } = Full;
        public static Vector2 UiPixels { get; private set; } = new Vector2(1920f, 1080f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            live = null;
            framed.Clear();
            framedRects.Clear();
            pushed = false;
            pushTries = 0;
            Fullscreen = false;
            Width = 1920;
            Height = 1080;
            Saved = false;
            Viewport = Full;
            UiPixels = new Vector2(1920f, 1080f);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSplashScreen)]
        static void PushBeforeSplash()
        {
            Read();
            PushSaved();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            Read();
            PushSaved();
            Install();
        }

        public static void Install()
        {
            if (live != null)
                return;
            var existing = FindAnyObjectByType<DisplayFrame>();
            if (existing != null)
            {
                live = existing;
                return;
            }

            var host = new GameObject("DisplayFrame");
            host.AddComponent<DisplayFrame>();
        }

        public static void Apply()
        {
            Install();
            if (live != null)
                live.ApplyView();
        }

        public static bool Owns(Camera camera)
        {
            return live != null && camera != null && camera == live.bars;
        }

        // normalizedInFrame is inside the 16:9 area. Full fills that area.
        public static void SetFrame(Camera camera, Rect normalizedInFrame)
        {
            if (camera == null)
                return;
            Install();
            if (Owns(camera))
                return;
            int index = IndexOf(camera);
            if (index < 0)
            {
                framed.Add(camera);
                framedRects.Add(normalizedInFrame);
            }
            else
                framedRects[index] = normalizedInFrame;
            Apply();
        }

        public static int OfferedCount()
        {
            Desktop(out int deskW, out int deskH);
            return CountFitting(deskW, deskH);
        }

        public static void Offered(int index, out int width, out int height)
        {
            Desktop(out int deskW, out int deskH);
            int seen = 0;
            for (int i = 0; i < Widths.Length; i++)
            {
                if (!Fits(Widths[i], Heights[i], deskW, deskH))
                    continue;
                if (seen == index)
                {
                    width = Widths[i];
                    height = Heights[i];
                    return;
                }

                seen++;
            }

            width = Widths[0];
            height = Heights[0];
        }

        public static void ApplyChoice(bool fullscreen, int width, int height)
        {
            RememberLive();
            Desktop(out int deskW, out int deskH);
            Fit(ref width, ref height, deskW, deskH);
            Fullscreen = fullscreen;
            Width = width;
            Height = height;
            Saved = true;
            PlayerPrefs.SetInt(FullKey, fullscreen ? 1 : 0);
            PlayerPrefs.SetInt(WidthKey, width);
            PlayerPrefs.SetInt(HeightKey, height);
            PlayerPrefs.Save();
            if (!Application.isEditor)
                Screen.SetResolution(width, height, fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
            Apply();
        }

        static void Read()
        {
            Saved = PlayerPrefs.HasKey(FullKey);
            if (!Saved)
            {
                RememberLive();
                return;
            }

            Fullscreen = PlayerPrefs.GetInt(FullKey, 0) != 0;
            Width = PlayerPrefs.GetInt(WidthKey, 1920);
            Height = PlayerPrefs.GetInt(HeightKey, 1080);
        }

        static void RememberLive()
        {
            if (Saved)
                return;
            if (Screen.width > 1 && Screen.height > 1)
            {
                Width = Screen.width;
                Height = Screen.height;
            }

            Fullscreen = Screen.fullScreen;
        }

        void Awake()
        {
            if (live != null && live != this)
            {
                Destroy(gameObject);
                return;
            }

            live = this;
            DontDestroyOnLoad(gameObject);
            EnsureCameras();
            ApplyView();
        }

        void Update()
        {
            PushSaved();
        }

        void LateUpdate()
        {
            ApplyView();
        }

        static void PushSaved()
        {
            if (pushed || Application.isEditor || !Saved)
            {
                pushed = true;
                return;
            }

            Desktop(out int deskW, out int deskH);
            if (deskW < 2 || deskH < 2)
            {
                pushTries++;
                if (pushTries > PushFrames)
                    pushed = true;
                return;
            }

            int width = Width;
            int height = Height;
            Fit(ref width, ref height, deskW, deskH);
            Width = width;
            Height = height;
            if (width != PlayerPrefs.GetInt(WidthKey, width) || height != PlayerPrefs.GetInt(HeightKey, height))
            {
                PlayerPrefs.SetInt(WidthKey, width);
                PlayerPrefs.SetInt(HeightKey, height);
                PlayerPrefs.Save();
            }

            Screen.SetResolution(width, height, Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
            pushed = true;
            if (live != null)
                live.ApplyView();
        }

        void EnsureCameras()
        {
            if (bars == null)
            {
                bars = gameObject.GetComponent<Camera>();
                if (bars == null)
                    bars = gameObject.AddComponent<Camera>();
                bars.clearFlags = CameraClearFlags.SolidColor;
                bars.backgroundColor = Color.black;
                bars.depth = -100f;
                bars.orthographic = true;
                bars.orthographicSize = 1f;
                bars.nearClipPlane = 0.3f;
                bars.farClipPlane = 10f;
                bars.allowHDR = false;
                bars.allowMSAA = false;
                bars.cullingMask = 0;
                bars.useOcclusionCulling = false;
                bars.rect = Full;
                transform.position = new Vector3(0f, -20000f, -10f);
                Tune(bars);
            }
        }

        static void Tune(Camera camera)
        {
            var data = camera.GetUniversalAdditionalCameraData();
            data.renderType = CameraRenderType.Base;
            data.renderPostProcessing = false;
            data.renderShadows = false;
        }

        void ApplyView()
        {
            EnsureCameras();
            Viewport = Letterbox(Screen.width, Screen.height);
            bars.rect = Full;
            int pixelW = Mathf.Max(1, Mathf.RoundToInt(Viewport.width * Mathf.Max(Screen.width, 1)));
            int pixelH = Mathf.Max(1, Mathf.RoundToInt(Viewport.height * Mathf.Max(Screen.height, 1)));
            UiPixels = new Vector2(pixelW, pixelH);
            Prune();
            Camera[] cameras = FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < cameras.Length; i++)
            {
                Camera camera = cameras[i];
                if (camera == null || camera == bars)
                    continue;
                camera.rect = Place(Viewport, FrameOf(camera));
            }

            FitCanvases();
        }

        void FitCanvases()
        {
            Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < canvases.Length; i++)
            {
                Canvas canvas = canvases[i];
                if (canvas == null || !canvas.isRootCanvas)
                    continue;
                if (canvas.renderMode == RenderMode.WorldSpace)
                    continue;
                var root = canvas.transform as RectTransform;
                if (root == null)
                    continue;
                RectTransform safe = null;
                for (int c = 0; c < root.childCount; c++)
                {
                    if (root.GetChild(c).name == "SafeArea")
                    {
                        safe = root.GetChild(c) as RectTransform;
                        break;
                    }
                }

                if (safe == null)
                {
                    var host = new GameObject("SafeArea", typeof(RectTransform));
                    host.transform.SetParent(root, false);
                    safe = host.GetComponent<RectTransform>();
                }

                Vector2 min = new Vector2(Viewport.x, Viewport.y);
                Vector2 max = new Vector2(Viewport.xMax, Viewport.yMax);
                if (safe.anchorMin != min || safe.anchorMax != max || safe.offsetMin != Vector2.zero || safe.offsetMax != Vector2.zero)
                {
                    safe.anchorMin = min;
                    safe.anchorMax = max;
                    safe.offsetMin = Vector2.zero;
                    safe.offsetMax = Vector2.zero;
                    safe.pivot = new Vector2(0.5f, 0.5f);
                }

                var moving = new List<Transform>();
                for (int c = 0; c < root.childCount; c++)
                {
                    Transform child = root.GetChild(c);
                    if (child != safe)
                        moving.Add(child);
                }

                for (int m = 0; m < moving.Count; m++)
                {
                    moving[m].SetParent(safe, false);
                    moving[m].SetSiblingIndex(m);
                }
                var scaler = canvas.GetComponent<CanvasScaler>();
                if (scaler == null || scaler is FrameScaler)
                    continue;
                var mode = scaler.uiScaleMode;
                var reference = scaler.referenceResolution;
                var matchMode = scaler.screenMatchMode;
                float match = scaler.matchWidthOrHeight;
                float ppu = scaler.referencePixelsPerUnit;
                DestroyImmediate(scaler);
                var next = canvas.gameObject.AddComponent<FrameScaler>();
                next.uiScaleMode = mode;
                next.referenceResolution = reference;
                next.screenMatchMode = matchMode;
                next.matchWidthOrHeight = match;
                next.referencePixelsPerUnit = ppu;
            }
        }

        static Rect FrameOf(Camera camera)
        {
            int index = IndexOf(camera);
            if (index < 0)
                return Full;
            return framedRects[index];
        }

        static int IndexOf(Camera camera)
        {
            for (int i = 0; i < framed.Count; i++)
            {
                if (framed[i] == camera)
                    return i;
            }

            return -1;
        }

        static void Prune()
        {
            for (int i = framed.Count - 1; i >= 0; i--)
            {
                if (framed[i] != null)
                    continue;
                framed.RemoveAt(i);
                framedRects.RemoveAt(i);
            }
        }

        public static Rect Letterbox(int screenW, int screenH)
        {
            if (screenW < 2 || screenH < 2)
                return Full;
            float window = screenW / (float)screenH;
            if (window > TargetAspect + 0.002f)
            {
                float width = TargetAspect / window;
                return new Rect((1f - width) * 0.5f, 0f, width, 1f);
            }

            if (window < TargetAspect - 0.002f)
            {
                float height = window / TargetAspect;
                return new Rect(0f, (1f - height) * 0.5f, 1f, height);
            }

            return Full;
        }

        public static Rect Place(Rect frame, Rect content)
        {
            return new Rect(
                frame.x + content.x * frame.width,
                frame.y + content.y * frame.height,
                content.width * frame.width,
                content.height * frame.height);
        }

        static void Desktop(out int width, out int height)
        {
            width = Screen.currentResolution.width;
            height = Screen.currentResolution.height;
            if (width < 2 || height < 2)
            {
                width = Screen.width;
                height = Screen.height;
            }
        }

        static int CountFitting(int deskW, int deskH)
        {
            if (deskW < 2 || deskH < 2)
                return Widths.Length;
            int count = 0;
            for (int i = 0; i < Widths.Length; i++)
            {
                if (Fits(Widths[i], Heights[i], deskW, deskH))
                    count++;
            }

            return count;
        }

        static bool Listed(int width, int height)
        {
            for (int i = 0; i < Widths.Length; i++)
            {
                if (Widths[i] == width && Heights[i] == height)
                    return true;
            }

            return false;
        }

        static bool Fits(int width, int height, int deskW, int deskH)
        {
            if (deskW < 2 || deskH < 2)
                return true;
            return width <= deskW && height <= deskH;
        }

        static void Fit(ref int width, ref int height, int deskW, int deskH)
        {
            if (deskW < 2 || deskH < 2)
                return;
            if (Listed(width, height) && Fits(width, height, deskW, deskH))
                return;
            int best = -1;
            int bestDist = int.MaxValue;
            for (int i = 0; i < Widths.Length; i++)
            {
                if (!Fits(Widths[i], Heights[i], deskW, deskH))
                    continue;
                int dist = Mathf.Abs(Widths[i] - width) + Mathf.Abs(Heights[i] - height);
                if (dist < bestDist)
                {
                    bestDist = dist;
                    best = i;
                }
            }

            if (best >= 0)
            {
                width = Widths[best];
                height = Heights[best];
                return;
            }

            float fit = Mathf.Min(deskW / TargetAspect, deskH);
            height = Mathf.Max(1, Mathf.FloorToInt(fit));
            width = Mathf.Max(1, Mathf.FloorToInt(height * TargetAspect));
        }
    }
}
