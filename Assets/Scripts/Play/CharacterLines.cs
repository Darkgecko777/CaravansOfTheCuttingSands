using System;
using System.Collections.Generic;

namespace Caravans.Play
{
    public static class CharacterLines
    {
        public const string TamsaId = "kharun.tavern-leaf-rack.tamsa";
        public const string TolmId = "kharun.tavern-hire-board.tolm";

        public struct Spoken
        {
            public string characterId;
            public string lineId;
            public bool intro;
            public string speakerLine;
            public string portrait;
            public string text;
            public bool kharunTavern;
        }

        public static bool TryPick(CaravanSession session, string screen, out Spoken spoken)
        {
            spoken = default;
            if (session == null || string.IsNullOrEmpty(screen))
                return false;
            CharacterLinesFile file = GameConfig.CharacterLines;
            if (file == null || file.characters == null)
                return false;

            string place = session.Dock.ToString();
            if (screen == "tavern" && session.Dock == PlaceId.Kharun)
                return PickKharunTavern(session, file, out spoken);

            CharacterLinesFile.Character speaker = Find(file, place, screen);
            if (speaker == null)
                return false;
            if (screen == "market")
            {
                string shockId;
                string marketLine;
                GoodId shockGood;
                if (session.TryGetActiveShockAt(session.Dock, out shockId, out marketLine, out shockGood)
                    && !session.ShockMarketSpoken(shockId))
                {
                    session.NoteHeardShock(shockId);
                    session.NoteShockMarketSpoken(shockId);
                    spoken = new Spoken
                    {
                        characterId = speaker.id,
                        lineId = shockId,
                        intro = false,
                        speakerLine = speaker.speakerLine ?? "",
                        portrait = speaker.portrait ?? "",
                        text = marketLine,
                        kharunTavern = false
                    };
                    return !string.IsNullOrEmpty(spoken.text);
                }
            }

            return Speak(session, file, speaker, out spoken);
        }

        static bool PickKharunTavern(CaravanSession session, CharacterLinesFile file, out Spoken spoken)
        {
            spoken = default;
            CharacterLinesFile.Character tamsa = FindId(file, TamsaId);
            CharacterLinesFile.Character tolm = FindId(file, TolmId);
            CharacterLinesFile.Character speaker = null;
            if (tamsa != null && !session.CharacterSeen(tamsa.id))
                speaker = tamsa;
            else if (tolm != null && !session.CharacterSeen(tolm.id))
                speaker = tolm;
            else
            {
                string last = session.LastKharunTavernSpeaker;
                var open = new List<CharacterLinesFile.Character>(2);
                if (tamsa != null && tamsa.id != last)
                    open.Add(tamsa);
                if (tolm != null && tolm.id != last)
                    open.Add(tolm);
                if (open.Count == 0)
                {
                    if (tamsa != null)
                        open.Add(tamsa);
                    if (tolm != null)
                        open.Add(tolm);
                }

                if (open.Count == 0)
                    return false;
                speaker = open[session.LineRoll(open.Count)];
            }

            return speaker != null && Speak(session, file, speaker, out spoken);
        }

        static bool Speak(CaravanSession session, CharacterLinesFile file, CharacterLinesFile.Character speaker, out Spoken spoken)
        {
            spoken = default;
            if (speaker == null || string.IsNullOrEmpty(speaker.id))
                return false;
            bool tavern = speaker.id == TamsaId || speaker.id == TolmId;
            if (!session.CharacterSeen(speaker.id))
            {
                spoken = new Spoken
                {
                    characterId = speaker.id,
                    lineId = string.IsNullOrEmpty(speaker.introId) ? speaker.id + ".intro" : speaker.introId,
                    intro = true,
                    speakerLine = speaker.speakerLine ?? "",
                    portrait = speaker.portrait ?? "",
                    text = Fill(session, speaker.intro),
                    kharunTavern = tavern
                };
                return !string.IsNullOrEmpty(spoken.text);
            }

            var candidates = new List<Choice>();
            AddLines(candidates, speaker.lines, null);
            if (speaker.pools != null && file.pools != null)
            {
                for (int i = 0; i < speaker.pools.Length; i++)
                {
                    CharacterLinesFile.Pool pool = FindPool(file, speaker.pools[i]);
                    if (pool != null)
                        AddLines(candidates, pool.lines, null);
                }
            }

            if (file.venues != null)
            {
                for (int i = 0; i < file.venues.Length; i++)
                {
                    CharacterLinesFile.Venue venue = file.venues[i];
                    if (venue == null || !Same(venue.place, speaker.place) || !Listed(venue.screens, speaker.screen))
                        continue;
                    AddLines(candidates, venue.lines, venue);
                }
            }

            var passing = new List<Choice>();
            for (int i = 0; i < candidates.Count; i++)
            {
                if (Passes(session, candidates[i].line))
                    passing.Add(candidates[i]);
            }

            if (passing.Count == 0)
                return false;
            List<Choice> usable = WithoutRecent(session, speaker.id, passing, 3);
            if (usable.Count == 0)
                usable = WithoutRecent(session, speaker.id, passing, 1);
            if (usable.Count == 0)
                usable = passing;

            Choice picked = Weighted(session, usable);
            if (picked.line == null || string.IsNullOrEmpty(picked.line.text))
                return false;
            string speakerLine = speaker.speakerLine ?? "";
            string portrait = speaker.portrait ?? "";
            if (picked.venue != null)
            {
                if (!string.IsNullOrEmpty(picked.venue.speakerLine))
                    speakerLine = picked.venue.speakerLine;
                if (!string.IsNullOrEmpty(picked.venue.portrait))
                    portrait = picked.venue.portrait;
            }

            spoken = new Spoken
            {
                characterId = speaker.id,
                lineId = picked.line.id ?? "",
                intro = false,
                speakerLine = speakerLine,
                portrait = portrait,
                text = Fill(session, picked.line.text),
                kharunTavern = tavern
            };
            return !string.IsNullOrEmpty(spoken.text);
        }

        struct Choice
        {
            public CharacterLinesFile.Line line;
            public CharacterLinesFile.Venue venue;
        }

        static void AddLines(List<Choice> into, CharacterLinesFile.Line[] lines, CharacterLinesFile.Venue venue)
        {
            if (lines == null)
                return;
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i] == null || string.IsNullOrEmpty(lines[i].text))
                    continue;
                into.Add(new Choice { line = lines[i], venue = venue });
            }
        }

        static List<Choice> WithoutRecent(CaravanSession session, string characterId, List<Choice> passing, int keep)
        {
            var kept = new List<Choice>();
            for (int i = 0; i < passing.Count; i++)
            {
                string id = passing[i].line.id ?? "";
                if (!session.LineIsRecent(characterId, id, keep))
                    kept.Add(passing[i]);
            }

            return kept;
        }

        static Choice Weighted(CaravanSession session, List<Choice> usable)
        {
            int total = 0;
            for (int i = 0; i < usable.Count; i++)
            {
                int weight = usable[i].line.weight;
                if (weight < 1)
                    weight = 1;
                total += weight;
            }

            int roll = session.LineRoll(total);
            int cursor = 0;
            for (int i = 0; i < usable.Count; i++)
            {
                int weight = usable[i].line.weight;
                if (weight < 1)
                    weight = 1;
                cursor += weight;
                if (roll < cursor)
                    return usable[i];
            }

            return usable[usable.Count - 1];
        }

        static bool Passes(CaravanSession session, CharacterLinesFile.Line line)
        {
            if (line == null)
                return false;
            string weather = session.WeatherAt(RoadGraph.DockPoint(session.Dock)).ToString();
            string dayPart = WorldClock.DayPart(session.Hour);
            string month = WorldClock.MonthName(session.Day);
            if (!Any(line.weather, weather))
                return false;
            if (!Any(line.dayPart, dayPart))
                return false;
            if (!Any(line.month, month))
                return false;
            if (!Tier(line.mountTier, session.MerchantMountTier))
                return false;
            if (!Range(session.RecentTradeCount(), line.tradesMin, line.tradesMax))
                return false;
            if (!Range(session.OwnedMapPieces, line.ownedMapPiecesMin, line.ownedMapPiecesMax))
                return false;
            if (!Range(session.Coin, line.coinMin, line.coinMax))
                return false;
            if (!Range(session.AgentCount, line.agentsMin, line.agentsMax))
                return false;
            if (line.waterLow && !(session.WaterSupplyHours < session.LowHours))
                return false;
            if (line.foodLow && !(session.RationSupplyHours < session.LowHours))
                return false;
            if (line.guardHired && !session.GuardHired)
                return false;
            if (line.hagglerHired && !session.HagglerHired)
                return false;
            return true;
        }

        static string Fill(CaravanSession session, string text)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf('{') < 0)
                return text ?? "";
            return text.Replace("{owned}", session.OwnedMapPieces.ToString())
                .Replace("{mount}", session.MountName());
        }

        static bool Any(string[] list, string value)
        {
            if (list == null || list.Length == 0)
                return true;
            for (int i = 0; i < list.Length; i++)
            {
                if (!string.IsNullOrEmpty(list[i]) && Same(list[i], value))
                    return true;
            }

            return false;
        }

        static bool Tier(int[] list, int tier)
        {
            if (list == null || list.Length == 0)
                return true;
            for (int i = 0; i < list.Length; i++)
            {
                if (list[i] == tier)
                    return true;
            }

            return false;
        }

        static bool Range(int value, int min, int max)
        {
            if (min >= 0 && value < min)
                return false;
            if (max >= 0 && value > max)
                return false;
            return true;
        }

        static bool Listed(string[] list, string value)
        {
            if (list == null)
                return false;
            for (int i = 0; i < list.Length; i++)
            {
                if (Same(list[i], value))
                    return true;
            }

            return false;
        }

        static bool Same(string a, string b)
        {
            return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }

        static CharacterLinesFile.Character Find(CharacterLinesFile file, string place, string screen)
        {
            for (int i = 0; i < file.characters.Length; i++)
            {
                CharacterLinesFile.Character row = file.characters[i];
                if (row != null && Same(row.place, place) && Same(row.screen, screen))
                    return row;
            }

            return null;
        }

        static CharacterLinesFile.Character FindId(CharacterLinesFile file, string id)
        {
            for (int i = 0; i < file.characters.Length; i++)
            {
                CharacterLinesFile.Character row = file.characters[i];
                if (row != null && row.id == id)
                    return row;
            }

            return null;
        }

        static CharacterLinesFile.Pool FindPool(CharacterLinesFile file, string name)
        {
            if (string.IsNullOrEmpty(name))
                return null;
            for (int i = 0; i < file.pools.Length; i++)
            {
                CharacterLinesFile.Pool pool = file.pools[i];
                if (pool != null && pool.name == name)
                    return pool;
            }

            return null;
        }
    }
}
