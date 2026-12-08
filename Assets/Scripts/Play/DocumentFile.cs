using System;

namespace Caravans.Play
{
    [Serializable]
    public class DocumentFile
    {
        public int schemaVersion;
        public Entry[] documents;

        [Serializable]
        public class Entry
        {
            public string id;
            public string kind;
            public string title;
            public string author;
            public string place;
            public string date;
            public string[] lines;
            public string unlock;
        }
    }
}
