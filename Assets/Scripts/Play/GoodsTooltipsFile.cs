using System;

namespace Caravans.Play
{
    [Serializable]
    public class GoodsTooltipsFile
    {
        public int schemaVersion;
        public Good[] goods;

        [Serializable]
        public class Good
        {
            public string good;
            public string title;
            public string tooltip;
        }
    }
}
