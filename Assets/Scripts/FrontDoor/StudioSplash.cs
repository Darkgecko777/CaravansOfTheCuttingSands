using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Caravans.FrontDoor
{
    // One black overlay at launch. ClearRun must not clear shown, or a return to the title plays it again.
    [DefaultExecutionOrder(-10000)]
    public sealed class StudioSplash : MonoBehaviour
    {
        const float FadeInSeconds = 0.5f;
        const float HoldSeconds = 1.5f;
        const float FadeOutSeconds = 0.5f;
        const float SkipFadeSeconds = 0.2f;
        const float MaxStep = 0.05f;
        const float BadgeHeight = 0.425f;
        const int Sort = 1000;
        const string LogoPath = "Ui/Brand/um_logo";

        enum Beat
        {
            In,
            Hold,
            Out,
            Release
        }

        static bool shown;

        public static void TryBegin()
        {
            if (shown || CaptureSkips())
                return;
            shown = true;
            var host = new GameObject("StudioSplash");
            DontDestroyOnLoad(host);
            host.AddComponent<StudioSplash>();
        }

        static bool CaptureSkips()
        {
            if (Environment.GetEnvironmentVariable("CARAVANS_EDITOR_NO_STEAM") == "1")
                return true;
#if UNITY_EDITOR
            if (TrailerClock.Active)
                return true;
#endif
            return false;
        }

        CanvasGroup group;
        Image badge;
        EventSystem blocked;
        Beat beat;
        float cursor;
        float outSeconds = FadeOutSeconds;
        float outFrom = 1f;

        void Awake()
        {
            var canvas = FrontUi.Canvas("StudioSplashCanvas", Sort);
            canvas.SetParent(transform, false);
            group = canvas.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = true;
            group.interactable = false;

            var backdrop = FrontUi.Box(canvas, "Backdrop", Vector2.zero);
            backdrop.anchorMin = Vector2.zero;
            backdrop.anchorMax = Vector2.one;
            backdrop.offsetMin = Vector2.zero;
            backdrop.offsetMax = Vector2.zero;
            var black = backdrop.gameObject.AddComponent<Image>();
            black.color = Color.black;
            black.raycastTarget = true;

            var mark = FrontUi.Box(canvas, "Badge", Vector2.zero);
            mark.anchorMin = mark.anchorMax = new Vector2(0.5f, 0.5f);
            mark.pivot = new Vector2(0.5f, 0.5f);
            mark.anchoredPosition = Vector2.zero;
            badge = mark.gameObject.AddComponent<Image>();
            badge.sprite = Resources.Load<Sprite>(LogoPath);
            badge.preserveAspect = true;
            badge.raycastTarget = false;
            badge.enabled = badge.sprite != null;
            badge.color = Color.white;
            FitBadge();
        }

        void FitBadge()
        {
            if (badge.sprite == null)
                return;
            var root = badge.canvas != null ? badge.canvas.rootCanvas : null;
            float scale = root != null && root.scaleFactor > 0f ? root.scaleFactor : 1f;
            float height = Screen.height / scale * BadgeHeight;
            var rect = badge.sprite.rect;
            float aspect = rect.width / Mathf.Max(1f, rect.height);
            badge.rectTransform.sizeDelta = new Vector2(height * aspect, height);
        }

        void Update()
        {
            HoldInput();
            FitBadge();
            if (beat == Beat.Release)
            {
                if (!AnyHeld())
                    Close();
                return;
            }

            if (SkipPressed())
                BeginOut(SkipFadeSeconds);

            float step = Time.unscaledDeltaTime;
            if (step > MaxStep)
                step = MaxStep;
            cursor += step;

            if (beat == Beat.In)
            {
                group.alpha = Mathf.Clamp01(cursor / FadeInSeconds);
                if (cursor < FadeInSeconds)
                    return;
                beat = Beat.Hold;
                cursor = 0f;
                group.alpha = 1f;
                return;
            }

            if (beat == Beat.Hold)
            {
                group.alpha = 1f;
                if (cursor < HoldSeconds)
                    return;
                BeginOut(FadeOutSeconds);
                return;
            }

            float span = outSeconds > 0f ? outSeconds : SkipFadeSeconds;
            float along = Mathf.Clamp01(cursor / span);
            group.alpha = outFrom * (1f - along);
            if (along < 1f)
                return;
            group.alpha = 0f;
            beat = Beat.Release;
        }

        void BeginOut(float seconds)
        {
            if (beat == Beat.Out)
            {
                if (outSeconds - cursor <= seconds)
                    return;
                outFrom = group.alpha;
                outSeconds = seconds;
                cursor = 0f;
                return;
            }

            outFrom = group.alpha;
            outSeconds = seconds;
            cursor = 0f;
            beat = Beat.Out;
        }

        // The press that skips is still down when the badge goes. Leave the title menu quiet until it lifts.
        void HoldInput()
        {
            if (blocked == null)
                blocked = FindAnyObjectByType<EventSystem>();
            if (blocked != null && blocked.enabled)
                blocked.enabled = false;
        }

        void Close()
        {
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (blocked != null)
                blocked.enabled = true;
        }

        static bool SkipPressed()
        {
            var mouse = Mouse.current;
            if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame || mouse.middleButton.wasPressedThisFrame))
                return true;
            var keyboard = Keyboard.current;
            return keyboard != null && keyboard.anyKey.wasPressedThisFrame;
        }

        static bool AnyHeld()
        {
            var mouse = Mouse.current;
            if (mouse != null && (mouse.leftButton.isPressed || mouse.rightButton.isPressed || mouse.middleButton.isPressed))
                return true;
            var keyboard = Keyboard.current;
            return keyboard != null && keyboard.anyKey.isPressed;
        }
    }
}
