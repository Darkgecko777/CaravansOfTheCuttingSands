using Caravans.FrontDoor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Caravans.Play
{
    // Quiet weather bed under the road music. Two voices crossfade.
    public sealed class RoadAmbience : MonoBehaviour
    {
        static RoadAmbience instance;

        AudioSource[] voices;
        CaravanSession session;
        string targetResource = "";
        int front;
        int blendTo = -1;
        float blend;
        float blendDuration = 2f;
        float townGain = 1f;
        float breathClock;
        float breathPhase;
        float breathPeriod = 7f;
        float breathSeed;
        bool holdTitle;
        bool gamePaused;
        bool sourcesPaused;
        string warned = "";

        public static RoadAmbience Ensure()
        {
            if (instance != null)
                return instance;
            RoadAmbience existing = FindAnyObjectByType<RoadAmbience>();
            if (existing != null)
            {
                instance = existing;
                return existing;
            }

            var host = new GameObject("RoadAmbience");
            return host.AddComponent<RoadAmbience>();
        }

        public static void StopForTitle()
        {
            if (instance == null)
                return;
            instance.holdTitle = true;
            instance.session = null;
            instance.Silence();
        }

        public void Bind(CaravanSession next)
        {
            holdTitle = false;
            session = next;
        }

        public static void SetGamePaused(bool paused)
        {
            if (instance == null)
                return;
            instance.gamePaused = paused;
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
            for (int i = 0; i < 2; i++)
            {
                var child = new GameObject(i == 0 ? "RoadA" : "RoadB");
                child.transform.SetParent(transform, false);
                AudioSource source = child.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = true;
                source.spatialBlend = 0f;
                source.dopplerLevel = 0f;
                voices[i] = source;
                GameMusic.RouteEffects(source);
            }

            breathSeed = 17.3f;
            breathPeriod = 7f;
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

            GameConfig.EnsureLoaded();
            SfxFile file = GameConfig.Sfx;
            float fade = file != null && file.townFadeSeconds > 0.05f ? file.townFadeSeconds : 2f;
            bool traveling = session != null && session.Traveling;
            float step = Step();
            if (traveling)
                townGain = Mathf.MoveTowards(townGain, 1f, step / fade);
            else
                townGain = Mathf.MoveTowards(townGain, 0f, step / fade);

            bool paused = gamePaused || (session != null && (session.HoldTravel || (session.Traveling && session.Pace == 0)));
            if (paused)
            {
                PauseVoices();
                return;
            }

            ResumeVoices();
            if (traveling)
            {
                string resource = ClipFor(session.WeatherAt(session.CaravanPoint));
                Play(resource, file != null && file.crossfadeSeconds > 0.05f ? file.crossfadeSeconds : 2f);
            }

            TickFade(step);
            TickBreath(step, file);
            ApplyGain(file, Breath(file));
            if (!traveling && townGain <= 0.001f)
                Silence();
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

            if (string.IsNullOrEmpty(targetResource) || townGain <= 0.001f)
            {
                StartVoice(front, clip);
                targetResource = resource;
                blendTo = -1;
                blend = 0f;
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

        void TickBreath(float step, SfxFile file)
        {
            float period = breathPeriod < 0.5f ? 7f : breathPeriod;
            breathClock += step;
            breathPhase += step / period;
            float min = file != null && file.breathSecondsMin > 0.5f ? file.breathSecondsMin : 4f;
            float max = file != null && file.breathSecondsMax > min ? file.breathSecondsMax : 10f;
            if (breathClock < breathPeriod)
                return;
            breathClock = 0f;
            breathSeed += 1.7f;
            breathPeriod = Mathf.Lerp(min, max, Mathf.PerlinNoise(breathSeed, 0.31f));
        }

        float Breath(SfxFile file)
        {
            float low = 0.7f;
            float high = 1f;
            WeatherKind weather = session != null ? session.WeatherAt(session.CaravanPoint) : WeatherKind.Clear;
            bool gust = weather == WeatherKind.Wind || weather == WeatherKind.Sandstorm;
            if (file != null)
            {
                if (gust)
                {
                    low = file.gustLow;
                    high = file.gustHigh;
                }
                else
                {
                    low = file.breathLow;
                    high = file.breathHigh;
                }
            }
            else if (gust)
                low = 0.55f;

            if (high < low)
                high = low;
            float noise = Mathf.PerlinNoise(breathPhase, 0.37f);
            return Mathf.Lerp(low, high, noise);
        }

        void ApplyGain(SfxFile file, float breath)
        {
            float effects = SessionSettings.Sfx;
            float bed = file != null && file.bedGain > 0f ? file.bedGain : 0.2f;
            float outgoing = blendTo >= 0 ? 1f - blend : 1f;
            SetVoice(front, GainFor(voices[front].clip, file) * bed * breath * townGain * effects * outgoing);
            if (blendTo >= 0)
                SetVoice(blendTo, GainFor(voices[blendTo].clip, file) * bed * breath * townGain * effects * blend);
            else
                SetVoice(1 - front, 0f);
        }

        static float GainFor(AudioClip clip, SfxFile file)
        {
            if (clip == null)
                return 1f;
            string name = clip.name ?? "";
            if (file == null)
                return 1f;
            if (name.IndexOf("sandstorm", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return file.sandstormGain;
            if (name.IndexOf("heat", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return file.heatGain;
            if (name.IndexOf("wind", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return file.windGain;
            if (name.IndexOf("fog", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return file.fogGain;
            return file.clearGain;
        }

        void SetVoice(int index, float volume)
        {
            AudioSource source = voices[index];
            source.loop = true;
            source.volume = volume;
            GameMusic.RouteEffects(source);
        }

        void PauseVoices()
        {
            if (sourcesPaused)
                return;
            sourcesPaused = true;
            for (int i = 0; i < voices.Length; i++)
            {
                if (voices[i] != null && voices[i].isPlaying)
                    voices[i].Pause();
            }
        }

        void ResumeVoices()
        {
            if (!sourcesPaused)
                return;
            sourcesPaused = false;
            for (int i = 0; i < voices.Length; i++)
            {
                if (voices[i] != null && voices[i].clip != null)
                    voices[i].UnPause();
            }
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
            }

            targetResource = "";
            blendTo = -1;
            blend = 0f;
            townGain = 0f;
            sourcesPaused = false;
        }

        static string ClipFor(WeatherKind weather)
        {
            switch (weather)
            {
                case WeatherKind.Heat:
                    return "Audio/Sfx/road_heat";
                case WeatherKind.Wind:
                    return "Audio/Sfx/road_wind";
                case WeatherKind.Sandstorm:
                    return "Audio/Sfx/road_sandstorm";
                case WeatherKind.Fog:
                    return "Audio/Sfx/road_fog";
                default:
                    return "Audio/Sfx/road_clear";
            }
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

        void WarnMissing(string resource)
        {
            if (warned == resource)
                return;
            warned = resource;
            Debug.LogWarning("Caravans road ambience missing " + resource);
        }
    }
}
