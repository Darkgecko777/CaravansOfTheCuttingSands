using UnityEngine;

namespace Caravans.Play
{
    public static class MarketSounds
    {
        public const string SaleResource = "Audio/sale-scrubstone";

        static AudioSource source;
        static AudioSource saleSource;

        public static string BuyResource(GoodId good)
        {
            if (good == GoodId.Rations)
                return null;
            if (good == GoodId.Shimmersteel)
                return "Audio/ore-market-to-caravan-ui";
            return "Audio/buy-" + good;
        }

        public static void Bind(GameObject host)
        {
            AudioSource[] found = host.GetComponents<AudioSource>();
            source = found.Length > 0 ? found[0] : host.AddComponent<AudioSource>();
            saleSource = found.Length > 1 ? found[1] : host.AddComponent<AudioSource>();
            Configure(source);
            Configure(saleSource);
        }

        public static void PlayBuy(GoodId good)
        {
            Play(source, BuyResource(good), 1f);
        }

        public static void PlaySale(int coin)
        {
            Play(saleSource, SaleResource, SalePitch(coin));
        }

        static void Configure(AudioSource audio)
        {
            audio.playOnAwake = false;
            audio.loop = false;
            audio.spatialBlend = 0f;
            audio.pitch = 1f;
            GameMusic.RouteEffects(audio);
        }

        static float SalePitch(int coin)
        {
            GameConfig.EnsureLoaded();
            float low = GameConfig.Prices.salePitchLow;
            float high = GameConfig.Prices.salePitchHigh;
            int lowCoin = GameConfig.Prices.salePitchLowCoin;
            int highCoin = GameConfig.Prices.salePitchHighCoin;
            if (lowCoin < 1)
                lowCoin = 1;
            if (highCoin <= lowCoin)
                highCoin = lowCoin + 1;
            if (coin < 1)
                coin = 1;
            float t = Mathf.Clamp01(Mathf.Log(coin / (float)lowCoin) / Mathf.Log(highCoin / (float)lowCoin));
            return Mathf.Lerp(low, high, t);
        }

        static void Play(AudioSource audio, string resource, float pitch)
        {
            if (audio == null || string.IsNullOrEmpty(resource))
                return;
            AudioClip clip = Resources.Load<AudioClip>(resource);
            if (clip == null)
                return;
            audio.volume = Caravans.FrontDoor.SessionSettings.Sfx;
            audio.pitch = pitch;
            audio.PlayOneShot(clip);
        }
    }
}
