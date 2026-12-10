using System;

namespace Caravans.Play
{
    // Flat rows for JsonUtility. -1, an empty array, an empty string, or false means no condition.
    [Serializable]
    public class CharacterLinesFile
    {
        public int schemaVersion;
        public Character[] characters;
        public Pool[] pools;
        public Venue[] venues;

        [Serializable]
        public class Character
        {
            public string id;
            public string place;
            public string placeType;
            public string screen;
            public string speakerLine;
            public string portrait;
            public bool canonLocal;
            public string introId;
            public string intro;
            public string[] pools;
            public Line[] lines;
        }

        [Serializable]
        public class Pool
        {
            public string name;
            public string role;
            public string placeType;
            public Line[] lines;
        }

        [Serializable]
        public class Venue
        {
            public string id;
            public string speakerLine;
            public string speakerCharacter;
            public string portrait;
            public string place;
            public string[] screens;
            public Line[] lines;
        }

        [Serializable]
        public class Line
        {
            public string id;
            public string kind;
            public int weight;
            public string text;
            public string[] weather;
            public string[] dayPart;
            public string[] month;
            public int[] mountTier;
            public string patron;
            public int rankMin;
            public int rankMax;
            public int tradesMin;
            public int tradesMax;
            public int ownedMapPiecesMin;
            public int ownedMapPiecesMax;
            public int coinMin;
            public int coinMax;
            public int agentsMin;
            public int agentsMax;
            public bool waterLow;
            public bool foodLow;
            public bool guardHired;
            public bool hagglerHired;
        }
    }
}
