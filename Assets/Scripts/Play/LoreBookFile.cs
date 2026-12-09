using System;

namespace Caravans.Play
{
    [Serializable]
    public class LoreBookFile
    {
        public string status;
        public int tier1Visits;
        public int tier2Visits;
        public int tier3Visits;
        public Good[] goods;
        public Place[] places;

        [Serializable]
        public class Good
        {
            public string good;
            public string title;
            public string text;
        }

        [Serializable]
        public class Place
        {
            public string place;
            public string title;
            public string tier1;
            public string tier2;
            public string tier3;
        }
    }
}
