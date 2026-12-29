using System.Collections.Generic;
using Caravans.Steam;
using UnityEngine;

namespace Caravans.Play
{
    public sealed class RunAchievements
    {
        public const string SarnsRest = "ACH_SARNS_REST";
        public const string FirstHeirloom = "ACH_FIRST_HEIRLOOM";
        public const string EveryRoad = "ACH_EVERY_ROAD";
        public const string ScrubstoneHoard = "ACH_SCRUBSTONE_HOARD";
        public const string BuyLow = "ACH_BUY_LOW";
        public const string SwiftHands = "ACH_SWIFT_HANDS";

        const string PrefsKey = "caravans.achievements";
        const string LegacyFirstPiece = "ACH_FIRST_PIECE";
        const string LegacyEmbark = "ACH_EMBARK";
        const string RetiredRank = "ACH_RANK_5";
        const string RetiredFlip = "ACH_FIRST_FLIP";

        static readonly string[] LiveIds =
        {
            SarnsRest,
            FirstHeirloom,
            EveryRoad,
            ScrubstoneHoard,
            BuyLow,
            SwiftHands
        };

        readonly HashSet<string> unlocked = new HashSet<string>(System.StringComparer.Ordinal);
        readonly Dictionary<string, int> fires = new Dictionary<string, int>(System.StringComparer.Ordinal);

        public void Unlock(string id)
        {
            id = LiveId(id);
            if (string.IsNullOrEmpty(id) || unlocked.Contains(id))
                return;
            fires[id] = 1;
            unlocked.Add(id);
            RememberLocal(id);
            try
            {
                SteamAchievements.Report(id);
            }
            catch (System.Exception)
            {
                // The local flag is already set. A missing Steam client must not throw.
            }
        }

        public bool IsUnlocked(string id)
        {
            id = LiveId(id);
            return !string.IsNullOrEmpty(id) && unlocked.Contains(id);
        }

        public int UnlockCount(string id)
        {
            id = LiveId(id);
            int count;
            if (string.IsNullOrEmpty(id) || !fires.TryGetValue(id, out count))
                return 0;
            return count;
        }

        public void Clear()
        {
            unlocked.Clear();
            fires.Clear();
        }

        internal void Export(out string[] ids, out int[] counts)
        {
            var list = new System.Collections.Generic.List<string>(unlocked);
            list.Sort(System.StringComparer.Ordinal);
            ids = list.ToArray();
            counts = new int[ids.Length];
            for (int i = 0; i < ids.Length; i++)
                counts[i] = UnlockCount(ids[i]);
        }

        internal void Import(string[] ids, int[] counts)
        {
            Clear();
            if (ids == null || counts == null || ids.Length != counts.Length)
                return;
            for (int i = 0; i < ids.Length; i++)
            {
                string id = LiveId(ids[i]);
                if (string.IsNullOrEmpty(id) || counts[i] < 1)
                    continue;
                unlocked.Add(id);
                int previous;
                fires.TryGetValue(id, out previous);
                fires[id] = previous < 1 ? 1 : previous;
                RememberLocal(id);
            }
        }

        internal static bool IsLive(string id)
        {
            return !string.IsNullOrEmpty(LiveId(id)) && LiveId(id) == id;
        }

        internal static string[] LocalIds()
        {
            string stored = PlayerPrefs.GetString(PrefsKey, string.Empty);
            if (string.IsNullOrEmpty(stored))
                return new string[0];
            string[] parts = stored.Split(',');
            var list = new List<string>();
            for (int i = 0; i < parts.Length; i++)
            {
                string id = LiveId(parts[i]);
                if (string.IsNullOrEmpty(id) || list.Contains(id))
                    continue;
                list.Add(id);
            }

            return list.ToArray();
        }

        internal static void PushLocal()
        {
            SteamAchievements.Push(LocalIds());
        }

        static void RememberLocal(string id)
        {
            if (!IsLive(id))
                return;
            string[] current = LocalIds();
            for (int i = 0; i < current.Length; i++)
            {
                if (current[i] == id)
                    return;
            }

            var next = new List<string>(current);
            next.Add(id);
            next.Sort(System.StringComparer.Ordinal);
            PlayerPrefs.SetString(PrefsKey, string.Join(",", next.ToArray()));
            PlayerPrefs.Save();
        }

        static string LiveId(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            if (id == LegacyFirstPiece)
                return FirstHeirloom;
            if (id == LegacyEmbark)
                return SarnsRest;
            if (id == RetiredRank || id == RetiredFlip)
                return null;
            for (int i = 0; i < LiveIds.Length; i++)
            {
                if (LiveIds[i] == id)
                    return id;
            }

            return null;
        }
    }
}
