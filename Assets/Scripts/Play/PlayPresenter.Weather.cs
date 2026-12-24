using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Caravans.Play
{
    public sealed partial class PlayPresenter
    {
        RawImage weatherHaze;
        RectTransform weatherRoot;
        readonly List<RawImage> massPatches = new List<RawImage>();
        Texture2D hazeTexture;
        Texture2D massTexture;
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
            massTexture = WeatherLook.BuildMassTexture(look.noiseSeed);

            weatherRoot = Child(mapSheet, "Weather");
            Stretch(weatherRoot);
            weatherRoot.SetSiblingIndex(0);

            IReadOnlyList<WeatherMass> masses = session.Masses;
            var order = new int[masses.Count];
            for (int i = 0; i < masses.Count; i++)
                order[i] = i;
            System.Array.Sort(order, delegate (int a, int b)
            {
                return KindOrder(masses[a].Kind).CompareTo(KindOrder(masses[b].Kind));
            });

            for (int i = 0; i < masses.Count; i++)
                massPatches.Add(null);
            for (int slot = 0; slot < order.Length; slot++)
            {
                int index = order[slot];
                var patch = Child(weatherRoot, "Mass").gameObject.AddComponent<RawImage>();
                patch.texture = massTexture;
                patch.raycastTarget = false;
                patch.color = WeatherLook.MassColour(masses[index].Kind);
                massPatches[index] = patch;
            }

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

            if (weatherRoot != null)
                weatherRoot.gameObject.SetActive(GameConfig.WeatherLook.showMasses);
            if (weatherRoot == null || mapSheet == null || session == null)
                return;

            float height = mapSheet.rect.height;
            IReadOnlyList<WeatherMass> masses = session.Masses;
            int count = masses.Count < massPatches.Count ? masses.Count : massPatches.Count;
            for (int i = 0; i < count; i++)
            {
                RawImage patch = massPatches[i];
                if (patch == null)
                    continue;
                WeatherMass mass = masses[i];
                PlaceOnMap(patch.rectTransform, mass.Center, WeatherLook.MassDiameter(mass.Radius, height));
                patch.color = WeatherLook.MassColour(mass.Kind);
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
            if (massTexture != null)
                Destroy(massTexture);
        }

        static int KindOrder(WeatherKind kind)
        {
            switch (kind)
            {
                case WeatherKind.Heat:
                    return 0;
                case WeatherKind.Wind:
                    return 1;
                case WeatherKind.Sandstorm:
                    return 2;
                default:
                    return 3;
            }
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
