using System;

namespace Caravans.Play
{
    [Serializable]
    public class MountLoreFile
    {
        public int schemaVersion;
        public string source;
        public Type[] types;
        public Variant[] variants;

        [Serializable]
        public class Type
        {
            public string type;
            public int tier;
            public string text;
            public string origin;
            public bool originInferred;
        }

        [Serializable]
        public class Variant
        {
            public string id;
            public string name;
            public string type;
            public bool sold;
            public string phrase;
        }
    }
}
