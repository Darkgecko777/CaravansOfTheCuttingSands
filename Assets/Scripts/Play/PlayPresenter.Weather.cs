using UnityEngine;
using UnityEngine.UI;

namespace Caravans.Play
{
    public sealed partial class PlayPresenter
    {
        RawImage weatherHaze;
        Texture2D hazeTexture;
        WeatherLook.Weights lookWeights;

        internal float SandstormLookWeight
        {
            get { return lookWeights.Sandstorm; }
        }

        internal WeatherLook.Weights LookWeights
        {
            get { return lookWeights; }
        }

        void PaintRoadWeather()
        {
            if (travelDemo == null)
                return;
            float dt = Time.unscaledDeltaTime;
#if UNITY_EDITOR
            dt = Caravans.FrontDoor.TrailerClock.Delta(dt);
#endif
            travelDemo.ShowRoadWeather(lookWeights, dt);
        }

        void BuildWeatherLook()
        {
            WeatherLookFile look = GameConfig.WeatherLook;
            hazeTexture = WeatherLook.BuildHazeTexture(look.noiseSeed);

            RectTransform haze = Child(mapRoot, "WeatherHaze");
            haze.SetSiblingIndex(mapSheet.GetSiblingIndex() + 1);
            Stretch(haze);
            weatherHaze = haze.gameObject.AddComponent<RawImage>();
            weatherHaze.texture = hazeTexture;
            weatherHaze.raycastTarget = false;
            weatherHaze.color = new Color(1f, 1f, 1f, 0f);
            weatherHaze.enabled = false;
        }

        void StepWeatherLook(float dt)
        {
            if (session == null)
                return;
            WeatherKind target = WeatherLook.Target(session.Traveling, session.WeatherAt(session.CaravanPoint));
            lookWeights = WeatherLook.Step(lookWeights, target, dt, GameConfig.WeatherLook.fadeSeconds);
        }

        void PaintWeatherLook()
        {
            if (mapImage != null && mapImage.texture != null)
            {
                float sun = TravelScale.Sunlight(session.Hour);
                Color sunColour = Color.Lerp(new Color(0.55f, 0.62f, 0.8f), Color.white, sun);
                mapImage.color = WeatherLook.MapGrade(sunColour, lookWeights);
            }

            if (weatherHaze != null)
            {
                Color haze = WeatherLook.HazeColour(lookWeights);
                weatherHaze.color = haze;
                weatherHaze.enabled = haze.a >= 0.002f;
            }

        }

        void OnDestroy()
        {
            if (CaravanSession.SaveNow != null)
                SaveOnLeave(session);
            CaravanSession.SaveNow = null;
            ReleaseSteamSync();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            PlayDebugPanel.ResetTickScale();
#endif
            if (hazeTexture != null)
                Destroy(hazeTexture);
        }

#if UNITY_EDITOR
        void SnapWeatherLook()
        {
            if (session == null)
                return;
            WeatherKind target = WeatherLook.Target(session.Traveling, session.WeatherAt(session.CaravanPoint));
            lookWeights = WeatherLook.Snap(target);
        }
#endif
    }
}
