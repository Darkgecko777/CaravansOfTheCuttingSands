using System;

namespace Caravans.Play
{
    [Serializable]
    public class TavernEntriesFile
    {
        public int schemaVersion;
        public Place[] places;

        [Serializable]
        public class Place
        {
            public string place;
            public string[] dawn;
            public string[] midday;
            public string[] dusk;
            public string[] night;
        }
    }
}
