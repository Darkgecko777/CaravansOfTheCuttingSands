using System;

namespace Caravans.Play
{
    [Serializable]
    public class WeatherLookFile
    {
        public int schemaVersion;
        public float fadeSeconds;
        public bool showMasses;
        public string sandstormGrade;
        public float sandstormGradeStrength;
        public string sandstormHaze;
        public float sandstormHazeAlpha;
        public string heatGrade;
        public float heatGradeStrength;
        public string heatHaze;
        public float heatHazeAlpha;
        public string windGrade;
        public float windGradeStrength;
        public string windHaze;
        public float windHazeAlpha;
        public string fogGrade;
        public float fogGradeStrength;
        public string fogHaze;
        public float fogHazeAlpha;
        public float hazeCenterRatio;
        public string massSandstorm;
        public float massSandstormAlpha;
        public string massHeat;
        public float massHeatAlpha;
        public string massWind;
        public float massWindAlpha;
        public string massFog;
        public float massFogAlpha;
        public float fogBankNearSpeed;
        public float fogBankMidSpeed;
        public float fogBankFarSpeed;
        public float massCore;
        public float noiseScale;
        public float noiseStrength;
        public int noiseSeed;
        public string roadStormSky;
        public float roadStormSkyAlpha;
        public string roadStormHaze;
        public float roadStormHazeAlpha;
        public float roadStormGroundKeep;
        public float roadStormGustFloor;
        public string roadGrainColour;
        public float roadWindGrainFade;
        public float roadFogHazeAlpha;
        public float roadFogBankAlpha;
        public float roadFogFigureTint;
        public float roadFogFarTint;
        public float roadStormFigureTint;
        public float roadStormFarTint;
        public float fogPulseSeconds;
        public float fogPulseMin;
        public float fogPulseMax;
    }
}
