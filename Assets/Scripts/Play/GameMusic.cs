using Caravans.FrontDoor;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace Caravans.Play
{
    // Looping play music. Two voices crossfade. Night eases across the hour
    // before dawn and the hour before dusk: open from 6 to 17, half volume
    // and a low-pass from 18 to 5. A clock jump follows the new hour.
    public sealed class GameMusic : MonoBehaviour
    {
        public const float RoadFadeSeconds = 1.5f;
        public const float TownFadeSeconds = 0.8f;
        const float NightVolume = 0.5f;
        const float NightCutoff = 1000f;
        const float OpenCutoff = 22000f;
        const string CreditsResource = "Audio/Music/CreditsTheme";
        const string TradePostResource = "Audio/Music/Trade Post (Silk Road)";

        enum Pick
        {
            Silence,
            Hold,
            Play
        }

        static GameMusic instance;

        AudioSource[] voices;
        AudioLowPassFilter[] filters;
        AudioMixerGroup musicGroup;
        AudioMixerGroup sfxGroup;
        CaravanSession session;
        TravelDemo road;
        string cardTerrain = "";
        bool cardShown;
        bool holdTitle;
        string targetResource = "";
        int front;
        int blendTo = -1;
        float blend;
        float blendDuration = RoadFadeSeconds;
        string warned = "";

        public static GameMusic Ensure()
        {
            if (instance != null)
                return instance;
            GameMusic existing = FindAnyObjectByType<GameMusic>();
            if (existing != null)
            {
                instance = existing;
                return existing;
            }

            var host = new GameObject("GameMusic");
            return host.AddComponent<GameMusic>();
        }

        public static void StopForTitle()
        {
            if (instance == null)
                return;
            instance.holdTitle = true;
            instance.session = null;
            instance.road = null;
            instance.cardShown = false;
            instance.Silence();
        }

        public void Bind(CaravanSession next)
        {
            holdTitle = false;
            session = next;
        }

        public void BindSandbox(TravelDemo demo)
        {
            holdTitle = false;
            session = null;
            road = demo;
        }

        public static void Attach(TravelDemo demo)
        {
            if (instance == null || demo == null)
                return;
            instance.road = demo;
        }

        public static void Detach(TravelDemo demo)
        {
            if (instance == null || instance.road != demo)
                return;
            instance.road = null;
            instance.cardShown = false;
        }

        // BeginFade names the card. EnterHold is when that terrain is on screen.
        public static void OnBiomeCard(string terrain, bool shown)
        {
            if (instance == null)
                return;
            instance.cardTerrain = string.IsNullOrEmpty(terrain) ? "Dune Sea" : terrain;
            instance.cardShown = shown;
        }

        public static void RouteEffects(AudioSource source)
        {
            if (source == null || instance == null || instance.sfxGroup == null)
                return;
            source.outputAudioMixerGroup = instance.sfxGroup;
        }

        void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += OnSceneLoaded;
            voices = new AudioSource[2];
            filters = new AudioLowPassFilter[2];
            for (int i = 0; i < 2; i++)
            {
                var child = new GameObject(i == 0 ? "MusicA" : "MusicB");
                child.transform.SetParent(transform, false);
                AudioSource source = child.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = true;
                source.spatialBlend = 0f;
                source.dopplerLevel = 0f;
                AudioLowPassFilter filter = child.AddComponent<AudioLowPassFilter>();
                filter.enabled = false;
                filter.cutoffFrequency = OpenCutoff;
                voices[i] = source;
                filters[i] = filter;
            }

            LoadMixer();
        }

        void OnDestroy()
        {
            if (instance == this)
                instance = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Additive)
                return;
            if (scene.name == Gate.TitleScene)
                StopForTitle();
        }

        void LateUpdate()
        {
            if (voices == null)
                return;
            if (holdTitle || SceneManager.GetActiveScene().name == Gate.TitleScene)
            {
                Silence();
                return;
            }

            float hour;
            string resource;
            float fade;
            Pick pick = Choose(out resource, out fade, out hour);
            if (pick == Pick.Silence)
            {
                Silence();
                return;
            }

            if (pick == Pick.Play)
                Play(resource, fade);
            TickFade(Step());
            ApplyNight(hour);
        }

        Pick Choose(out string resource, out float fade, out float hour)
        {
            resource = "";
            fade = TownFadeSeconds;
            hour = 12f;
            if (session != null)
            {
                hour = session.Hour;
                if (session.EndScreenUp)
                {
                    resource = CreditsResource;
                    fade = RoadFadeSeconds;
                    return Pick.Play;
                }

                bool onMap = session.OnMapRoute(out _, out _);
                if (session.Traveling && onMap)
                {
                    resource = RoadClip(TravelDemoChart.TerrainForTown(PlaceId.Westmark), Storming());
                    fade = RoadFadeSeconds;
                    return Pick.Play;
                }

                if (session.Traveling && RoadGraph.IsSea(session.LegOrigin, session.LegDestination))
                {
                    resource = RoadClip(TravelDemoChart.TerrainForTown(session.LegOrigin), Storming());
                    fade = RoadFadeSeconds;
                    return Pick.Play;
                }

                if (session.Traveling && road != null)
                {
                    resource = RoadClip(RoadTerrain(), Storming());
                    fade = RoadFadeSeconds;
                    return Pick.Play;
                }

                if (session.Traveling)
                {
                    if (string.IsNullOrEmpty(targetResource))
                    {
                        resource = TownClip(session.Dock);
                        return Pick.Play;
                    }

                    return Pick.Hold;
                }

                if (session.RestPending)
                {
                    resource = TradePostResource;
                    return Pick.Play;
                }

                resource = TownClip(session.Dock);
                return Pick.Play;
            }

            if (road != null)
            {
                hour = road.SandboxHour;
                resource = RoadClip(RoadTerrain(), false);
                fade = RoadFadeSeconds;
                return Pick.Play;
            }

            return Pick.Silence;
        }

        bool Storming()
        {
            return session != null && session.WeatherAt(session.CaravanPoint) == WeatherKind.Sandstorm;
        }

        string RoadTerrain()
        {
            if (cardShown && road != null && road.ShownTerrain() == cardTerrain)
                cardShown = false;
            if (cardShown && !string.IsNullOrEmpty(cardTerrain))
                return cardTerrain;
            if (road != null)
                return road.ShownTerrain();
            return "Dune Sea";
        }

        void Play(string resource, float fadeSeconds)
        {
            if (string.IsNullOrEmpty(resource) || resource == targetResource)
                return;
            AudioClip clip = Resources.Load<AudioClip>(resource);
            if (clip == null)
            {
                WarnMissing(resource);
                return;
            }

            if (string.IsNullOrEmpty(targetResource))
            {
                StartVoice(front, clip);
                targetResource = resource;
                return;
            }

            int next = blendTo >= 0 ? blendTo : 1 - front;
            if (blendTo < 0)
            {
                blendTo = next;
                blend = 0f;
                blendDuration = Mathf.Max(0.05f, fadeSeconds);
            }

            StartVoice(next, clip);
            targetResource = resource;
        }

        void StartVoice(int index, AudioClip clip)
        {
            AudioSource source = voices[index];
            source.loop = true;
            if (source.clip != clip)
                source.clip = clip;
            if (!source.isPlaying)
                source.Play();
        }

        void TickFade(float step)
        {
            if (blendTo < 0)
                return;
            blend += step / blendDuration;
            if (blend < 1f)
                return;
            voices[front].Stop();
            voices[front].clip = null;
            voices[front].volume = 0f;
            front = blendTo;
            blendTo = -1;
            blend = 0f;
        }

        void ApplyNight(float hour)
        {
            float night = NightAmount(hour);
            float gain = SessionSettings.Music * Mathf.Lerp(1f, NightVolume, night);
            bool dull = night > 0.001f;
            float cutoff = Mathf.Lerp(OpenCutoff, NightCutoff, night);
            float outgoing = blendTo >= 0 ? 1f - blend : 1f;
            SetVoice(front, gain * outgoing, dull, cutoff);
            if (blendTo >= 0)
                SetVoice(blendTo, gain * blend, dull, cutoff);
            else
                SetVoice(1 - front, 0f, false, OpenCutoff);
        }

        void SetVoice(int index, float volume, bool dull, float cutoff)
        {
            AudioSource source = voices[index];
            source.loop = true;
            source.volume = volume;
            if (musicGroup != null && source.outputAudioMixerGroup != musicGroup)
                source.outputAudioMixerGroup = musicGroup;
            AudioLowPassFilter filter = filters[index];
            filter.enabled = dull && volume > 0.0001f;
            if (filter.enabled)
                filter.cutoffFrequency = cutoff;
        }

        void Silence()
        {
            if (voices == null)
                return;
            for (int i = 0; i < voices.Length; i++)
            {
                if (voices[i] == null)
                    continue;
                voices[i].Stop();
                voices[i].clip = null;
                voices[i].volume = 0f;
                if (filters[i] != null)
                    filters[i].enabled = false;
            }

            targetResource = "";
            blendTo = -1;
            blend = 0f;
            cardShown = false;
        }

        void LoadMixer()
        {
            AudioMixer mixer = Resources.Load<AudioMixer>("Audio/Caravans");
            if (mixer == null)
                return;
            musicGroup = FirstGroup(mixer, "Music");
            sfxGroup = FirstGroup(mixer, "SFX");
            for (int i = 0; i < voices.Length; i++)
            {
                if (musicGroup != null)
                    voices[i].outputAudioMixerGroup = musicGroup;
            }
        }

        static AudioMixerGroup FirstGroup(AudioMixer mixer, string name)
        {
            AudioMixerGroup[] groups = mixer.FindMatchingGroups(name);
            if (groups == null)
                return null;
            for (int i = 0; i < groups.Length; i++)
            {
                if (groups[i] != null && groups[i].name == name)
                    return groups[i];
            }

            return null;
        }

        static float NightAmount(float hour)
        {
            float dawn = EconomyRates.MorningHour;
            float dusk = EconomyRates.NightHour;
            hour = Mathf.Repeat(hour, 24f);
            if (hour >= dawn && hour < dusk - 1f)
                return 0f;
            if (hour >= dusk || hour < dawn - 1f)
                return 1f;
            if (hour < dawn)
                return 1f - Mathf.SmoothStep(0f, 1f, hour - (dawn - 1f));
            return Mathf.SmoothStep(0f, 1f, hour - (dusk - 1f));
        }

        static float Step()
        {
#if UNITY_EDITOR
            float step = TrailerClock.Delta(Time.unscaledDeltaTime);
#else
            float step = Time.unscaledDeltaTime;
#endif
            if (step < 0f)
                step = 0f;
            if (step > 0.1f)
                step = 0.1f;
            return step;
        }

        static string RoadClip(string terrain, bool storm)
        {
            switch (terrain)
            {
                case "Badlands":
                    return storm ? "Audio/Music/Badlands (Sandstorm)" : "Audio/Music/Badlands (Tension)";
                case "Coast":
                    return storm ? "Audio/Music/Coast (Sandstorm)" : "Audio/Music/Coast";
                case "Dry Scrub":
                    return storm ? "Audio/Music/Dry Scrub (Sandstorm)" : "Audio/Music/Dry Scrub";
                case "Highlands":
                    return storm ? "Audio/Music/Highlands (Storm)" : "Audio/Music/Highlands";
                case "Salt Flats":
                    return storm ? "Audio/Music/Salt Flats (Sandstorm)" : "Audio/Music/Salt Flats (Mirage)";
                default:
                    return storm ? "Audio/Music/Dune Sea (Sandstorm)" : "Audio/Music/Dune Sea (Middle)";
            }
        }

        static string TownClip(PlaceId place)
        {
            if (place == PlaceId.Kharun)
                return "Audio/Music/Kharun (Capital)";
            if (EconomyCatalog.KindOf(place) == PlaceKind.City)
                return "Audio/Music/City";
            return TradePostResource;
        }

        void WarnMissing(string resource)
        {
            if (warned == resource)
                return;
            warned = resource;
            Debug.LogWarning("Caravans music missing " + resource);
        }
    }
}
