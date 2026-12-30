using System;

namespace Caravans.Play
{
    [Serializable]
    public class AmbientRoadLinesFile
    {
        public int schemaVersion;
        public Line[] lines;

        [Serializable]
        public class Line
        {
            public string id;
            public string biome;
            public string weather;
            public string[] seasons;
            public string text;
        }
    }
}
