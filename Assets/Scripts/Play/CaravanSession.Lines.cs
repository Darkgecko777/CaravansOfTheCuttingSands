using System.Collections.Generic;

namespace Caravans.Play
{
    public sealed partial class CaravanSession
    {
        readonly HashSet<string> seenCharacters = new HashSet<string>();
        readonly Dictionary<string, List<string>> recentLines = new Dictionary<string, List<string>>();
        string lastKharunTavernSpeaker = "";
        System.Random lineRandom;

        public string MountName()
        {
            if (MerchantMountTier >= 3)
                return "pincer beast";
            if (MerchantMountTier == 2)
                return "duzhu";
            return "thrask";
        }

        internal bool CharacterSeen(string id)
        {
            return !string.IsNullOrEmpty(id) && seenCharacters.Contains(id);
        }

        internal void MarkCharacterSeen(string id)
        {
            if (!string.IsNullOrEmpty(id))
                seenCharacters.Add(id);
        }

        internal void ForgetCharacterSeen(string id)
        {
            if (!string.IsNullOrEmpty(id))
                seenCharacters.Remove(id);
        }

        internal string LastKharunTavernSpeaker
        {
            get { return lastKharunTavernSpeaker ?? ""; }
        }

        internal bool LineIsRecent(string characterId, string lineId, int keep)
        {
            if (keep < 1 || string.IsNullOrEmpty(characterId) || string.IsNullOrEmpty(lineId))
                return false;
            List<string> list;
            if (!recentLines.TryGetValue(characterId, out list) || list == null || list.Count == 0)
                return false;
            int start = list.Count - keep;
            if (start < 0)
                start = 0;
            for (int i = start; i < list.Count; i++)
            {
                if (list[i] == lineId)
                    return true;
            }

            return false;
        }

        internal int LineRoll(int count)
        {
            if (count <= 1)
                return 0;
            if (lineRandom == null)
                lineRandom = new System.Random(runSeed);
            return lineRandom.Next(count);
        }

        internal void CommitSpoken(string characterId, string lineId, bool intro, bool kharunTavern)
        {
            if (string.IsNullOrEmpty(characterId))
                return;
            if (intro)
                seenCharacters.Add(characterId);
            if (!string.IsNullOrEmpty(lineId))
            {
                List<string> list;
                if (!recentLines.TryGetValue(characterId, out list) || list == null)
                {
                    list = new List<string>(3);
                    recentLines[characterId] = list;
                }

                list.Add(lineId);
                while (list.Count > 3)
                    list.RemoveAt(0);
            }

            if (kharunTavern)
                lastKharunTavernSpeaker = characterId;
        }

        internal string[] ExportSeenCharacters()
        {
            if (seenCharacters.Count == 0)
                return new string[0];
            var copy = new string[seenCharacters.Count];
            seenCharacters.CopyTo(copy);
            return copy;
        }

        internal void ImportSeenCharacters(string[] ids)
        {
            seenCharacters.Clear();
            if (ids == null)
                return;
            for (int i = 0; i < ids.Length; i++)
            {
                if (!string.IsNullOrEmpty(ids[i]))
                    seenCharacters.Add(ids[i]);
            }
        }

        void ClearSpokenMemory()
        {
            seenCharacters.Clear();
            recentLines.Clear();
            lastKharunTavernSpeaker = "";
            lineRandom = null;
        }
    }
}
