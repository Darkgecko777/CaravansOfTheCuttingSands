using System;

namespace Caravans.Play
{
    [Serializable]
    public class PlaceBlurbsFile
    {
        public int schemaVersion;
        public Place[] places;

        [Serializable]
        public class Place
        {
            public string place;
            public string line;
            public string approach;
        }
    }
}
