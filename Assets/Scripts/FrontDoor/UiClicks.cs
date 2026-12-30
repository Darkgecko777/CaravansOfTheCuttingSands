using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Caravans.FrontDoor
{
    // One shared click for every hooked button and tab.
    public static class UiClicks
    {
        public const string Resource = "Audio/Sfx/ui_click";

        static AudioSource source;
        static AudioClip clip;
        static bool warned;

        public static System.Action<AudioSource> Route;

        public static void Hook(Button button)
        {
            if (button == null)
                return;
            ClickHook hook = button.GetComponent<ClickHook>();
            if (hook == null)
                hook = button.gameObject.AddComponent<ClickHook>();
            hook.Bind(button);
        }

        public static void Play()
        {
            EnsureSource();
            if (source == null)
                return;
            if (clip == null)
                clip = Resources.Load<AudioClip>(Resource);
            if (clip == null)
            {
                if (!warned)
                {
                    warned = true;
                    Debug.LogWarning("Caravans click missing " + Resource);
                }

                return;
            }

            if (Route != null)
                Route(source);
            source.volume = SessionSettings.Sfx;
            source.PlayOneShot(clip);
        }

        static void EnsureSource()
        {
            if (source != null)
                return;
            var host = new GameObject("UiClicks");
            Object.DontDestroyOnLoad(host);
            source = host.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            source.dopplerLevel = 0f;
        }

        sealed class ClickHook : MonoBehaviour, IPointerClickHandler
        {
            Button button;

            public void Bind(Button next)
            {
                button = next;
            }

            public void OnPointerClick(PointerEventData eventData)
            {
                if (button == null || !button.IsInteractable())
                    return;
                if (eventData != null && eventData.button != PointerEventData.InputButton.Left)
                    return;
                Play();
            }
        }
    }
}
