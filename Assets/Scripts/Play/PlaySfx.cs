using Caravans.FrontDoor;
using UnityEngine;

namespace Caravans.Play
{
    // One-shots for sales, books, event cards, mounts, and lore goods.
    public sealed class PlaySfx : MonoBehaviour
    {
        public const string CoinResource = "Audio/Sfx/ui_coin";
        public const string BookOpenResource = "Audio/Sfx/ui_book_open";
        public const string BookCloseResource = "Audio/Sfx/ui_book_close";
        public const string EventResource = "Audio/Sfx/event_sting";
        public const string MarketResource = "Audio/Sfx/locations/loc_market";
        public const string TavernResource = "Audio/Sfx/locations/loc_tavern";
        public const string StablesResource = "Audio/Sfx/locations/loc_stables";
        public const string GatesResource = "Audio/Sfx/locations/loc_gates";

        static PlaySfx instance;

        AudioSource voice;
        CaravanSession session;
        bool cardWasOpen;
        bool locationPlaying;

        public static PlaySfx Ensure()
        {
            if (instance != null)
                return instance;
            PlaySfx existing = FindAnyObjectByType<PlaySfx>();
            if (existing != null)
            {
                instance = existing;
                return existing;
            }

            var host = new GameObject("PlaySfx");
            return host.AddComponent<PlaySfx>();
        }

        public static void StopForTitle()
        {
            if (instance == null)
                return;
            instance.session = null;
            instance.cardWasOpen = false;
            instance.locationPlaying = false;
            if (instance.voice != null)
                instance.voice.Stop();
        }

        public void Bind(CaravanSession next)
        {
            session = next;
            cardWasOpen = next != null && next.EncounterPending;
        }

        public static void PlayCoin()
        {
            Ensure().PlayTrimmed(CoinResource, TrimCoin());
        }

        public static void PlayBookOpen()
        {
            Ensure().PlayTrimmed(BookOpenResource, TrimBookOpen());
        }

        public static void PlayBookClose()
        {
            Ensure().PlayTrimmed(BookCloseResource, TrimBookClose());
        }

        public static void PlayEvent()
        {
            Ensure().PlayTrimmed(EventResource, 0f);
        }

        public static void PlayMount(string mountId)
        {
            Ensure().PlayTrimmed(MountResource(mountId), 0f);
        }

        public static void PlayLocation(string spot)
        {
            Ensure().PlayTrimmed(LocationResource(spot), 0f, true);
        }

        public static void StopLocation()
        {
            if (instance == null || instance.voice == null || !instance.locationPlaying)
                return;
            instance.voice.Stop();
            instance.locationPlaying = false;
        }

        public static void PlayGood(GoodId good)
        {
            string resource = MarketSounds.BuyResource(good);
            if (string.IsNullOrEmpty(resource))
                return;
            Ensure().PlayTrimmed(resource, 0f);
        }

        public static string MountResource(string mountId)
        {
            int tier = MountCatalog.Tier(mountId);
            if (tier >= 3)
                return "Audio/Sfx/mounts/pincer_call";
            if (tier == 2)
                return "Audio/Sfx/mounts/duzhu_call";
            return "Audio/Sfx/mounts/thrask_call";
        }

        public static string LocationResource(string spot)
        {
            if (spot == "market")
                return MarketResource;
            if (spot == "tavern")
                return TavernResource;
            if (spot == "stables")
                return StablesResource;
            if (spot == "gates")
                return GatesResource;
            return null;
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
            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.loop = false;
            voice.spatialBlend = 0f;
            voice.dopplerLevel = 0f;
            GameMusic.RouteEffects(voice);
            UiClicks.Route = GameMusic.RouteEffects;
        }

        void OnDestroy()
        {
            if (instance == this)
                instance = null;
        }

        void LateUpdate()
        {
            bool cardOpen = session != null && session.EncounterPending;
            if (cardOpen && !cardWasOpen)
                PlayEvent();
            cardWasOpen = cardOpen;
            if (voice != null && voice.isPlaying)
                voice.volume = SessionSettings.Sfx;
            if (locationPlaying && (voice == null || !voice.isPlaying))
                locationPlaying = false;
        }

        void PlayTrimmed(string resource, float trim)
        {
            PlayTrimmed(resource, trim, false);
        }

        void PlayTrimmed(string resource, float trim, bool location)
        {
            if (voice == null || string.IsNullOrEmpty(resource))
                return;
            AudioClip clip = Resources.Load<AudioClip>(resource);
            if (clip == null)
                return;
            GameMusic.RouteEffects(voice);
            voice.Stop();
            voice.clip = clip;
            voice.volume = SessionSettings.Sfx;
            voice.pitch = 1f;
            locationPlaying = location;
            float start = trim;
            if (start < 0f)
                start = 0f;
            if (clip.length > 0.02f && start > clip.length - 0.02f)
                start = 0f;
            voice.Play();
            if (start > 0f)
                voice.time = start;
        }

        static float TrimCoin()
        {
            GameConfig.EnsureLoaded();
            return GameConfig.Sfx != null ? GameConfig.Sfx.coinTrim : 0.15f;
        }

        static float TrimBookOpen()
        {
            GameConfig.EnsureLoaded();
            return GameConfig.Sfx != null ? GameConfig.Sfx.bookOpenTrim : 0.25f;
        }

        static float TrimBookClose()
        {
            GameConfig.EnsureLoaded();
            return GameConfig.Sfx != null ? GameConfig.Sfx.bookCloseTrim : 0.25f;
        }
    }
}
