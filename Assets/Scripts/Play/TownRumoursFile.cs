using System;

namespace Caravans.Play
{
    [Serializable]
    public class TownRumoursFile
    {
        public int schemaVersion;
        public Rumour[] rumours;

        [Serializable]
        public class Rumour
        {
            public string place;
            public string text;
        }
    }
}
