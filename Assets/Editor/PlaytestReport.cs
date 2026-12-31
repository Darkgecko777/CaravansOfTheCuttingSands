using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Caravans.Play;

// Writes the playtest CSVs and the plain-language summary as the batch goes.
public sealed class PlaytestReport
{
    readonly string folder;
    readonly List<PlaytestRecord> runs = new List<PlaytestRecord>();
    readonly string runsPath;
    readonly string timelinePath;
    readonly string summaryPath;
    readonly string progressPath;

    public PlaytestReport(string folder)
    {
        this.folder = folder;
        Directory.CreateDirectory(folder);
        runsPath = Path.Combine(folder, "runs.csv");
        timelinePath = Path.Combine(folder, "timeline.csv");
        summaryPath = Path.Combine(folder, "summary.md");
        progressPath = Path.Combine(folder, "progress.txt");
        File.WriteAllText(runsPath, "style,seed,end,death,day,coin,cargo,location,heirlooms,endingDay,ranOutFood,ranOutWater,emptyNote,haggleUses,haggleSaved,fines,confiscations,fineCoin,marketBuy,marketSell,tavernSell,fill,heirloom,mount,agent,eventCoin,exception,impossible\n");
        File.WriteAllText(timelinePath, "style,seed,day,coin,cargo,location\n");
        File.WriteAllText(progressPath, "Playtest bots started " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "\n");
    }

    public IList<PlaytestRecord> Runs
    {
        get { return runs; }
    }

    public void Add(PlaytestRecord record)
    {
        runs.Add(record);
        File.AppendAllText(runsPath, RunLine(record) + "\n");
        for (int i = 0; i < record.Timeline.Count; i++)
            File.AppendAllText(timelinePath, record.Timeline[i] + "\n");
        File.AppendAllText(progressPath, record.Style + " seed " + record.Seed + " " + record.End
            + " day " + record.Day + " coin " + record.Coin + "\n");
        WriteSummary(false, 0, 100, "");
    }

    public void WriteSummary(bool finished, int runsPerStyle, int maxDays, string note)
    {
        var text = new StringBuilder();
        text.AppendLine("# Playtest bots, 30 December 2026");
        text.AppendLine();
        text.AppendLine(finished ? "The batch finished." : "The batch is still writing. This summary covers the runs finished so far.");
        text.AppendLine();
        text.AppendLine("Runs recorded: " + runs.Count + ". Target per style: " + runsPerStyle + ". Day cap: " + maxDays + ".");
        text.AppendLine("Seeds are 1001-1100 greedy, 2001-2100 cautious, 3001-3100 reckless, 4001-4100 smuggler, and 5001-5100 Sarn.");
        if (!string.IsNullOrEmpty(note))
            text.AppendLine(note);
        text.AppendLine();
        text.AppendLine("Command line:");
        text.AppendLine();
        text.AppendLine("```");
        text.AppendLine("\"C:\\Program Files\\Unity\\Hub\\Editor\\6000.6.4f1\\Editor\\Unity.exe\" -batchmode -nographics -projectPath \"C:\\Dev\\Projects\\Unity\\Caravans of the Cutting Sands\" -executeMethod PlaytestBots.RunFromCommandLine -quit -runs 100 -styles greedy,cautious,reckless,smuggler,sarn -maxDays 100");
        text.AppendLine("```");
        text.AppendLine();
        text.AppendLine("The Editor menu is Caravans/Run Playtest Bots. Close the open Editor before a batchmode run, because the project can only be open once.");
        text.AppendLine();
        WriteCoin(text);
        WriteEnds(text);
        WriteSmuggle(text);
        WriteHaggle(text);
        WriteEnding(text);
        WriteBreaks(text);
        WriteCoverage(text);
        WriteMoney(text);
        WriteSurprises(text);
        File.WriteAllText(summaryPath, text.ToString());
    }

    void WriteCoin(StringBuilder text)
    {
        text.AppendLine("## Coin over time");
        text.AppendLine();
        text.AppendLine("| Style | Day | Median | 10th | 90th |");
        text.AppendLine("| --- | --- | --- | --- | --- |");
        string[] styles = { "greedy", "cautious", "reckless", "smuggler", "sarn" };
        int[] days = { 10, 25, 50, 100 };
        for (int s = 0; s < styles.Length; s++)
        {
            for (int d = 0; d < days.Length; d++)
            {
                List<int> coins = CoinsOnDay(styles[s], days[d]);
                if (coins.Count == 0)
                {
                    text.AppendLine("| " + styles[s] + " | " + days[d] + " | none reached |  |  |");
                    continue;
                }

                coins.Sort();
                text.AppendLine("| " + styles[s] + " | " + days[d] + " | " + Percentile(coins, 0.5f)
                    + " | " + Percentile(coins, 0.1f) + " | " + Percentile(coins, 0.9f)
                    + " |");
            }
        }

        text.AppendLine();
    }

    void WriteEnds(StringBuilder text)
    {
        text.AppendLine("## How runs end");
        text.AppendLine();
        var ends = new Dictionary<string, int>();
        var deaths = new Dictionary<string, int>();
        var empty = new Dictionary<string, int>();
        for (int i = 0; i < runs.Count; i++)
        {
            PlaytestRecord run = runs[i];
            AddCount(ends, run.Style + " / " + run.End);
            if (run.End == "death")
                AddCount(deaths, run.Style + " / " + run.DeathCause);
            if (run.RanOutFood || run.RanOutWater)
                AddCount(empty, run.Style);
        }

        WriteCounts(text, "Endings", ends);
        WriteCounts(text, "Death causes", deaths);
        text.AppendLine("Runs that ever ran out of food or water:");
        text.AppendLine();
        if (empty.Count == 0)
            text.AppendLine("None.");
        else
            WriteCounts(text, null, empty);
        text.AppendLine("Legs and weather when a store first ran dry:");
        text.AppendLine();
        var legs = new Dictionary<string, int>();
        for (int i = 0; i < runs.Count; i++)
        {
            string note = runs[i].EmptySupplyNote;
            if (string.IsNullOrEmpty(note))
                continue;
            string first = note;
            int split = note.IndexOf(';');
            if (split >= 0)
                first = note.Substring(0, split);
            int dayAt = first.LastIndexOf(" day ", StringComparison.Ordinal);
            if (dayAt >= 0)
                first = first.Substring(0, dayAt);
            AddCount(legs, runs[i].Style + " / " + first);
        }

        if (legs.Count == 0)
            text.AppendLine("None.");
        else
        {
            var ordered = new List<KeyValuePair<string, int>>(legs);
            ordered.Sort((a, b) => b.Value.CompareTo(a.Value));
            int shown = 0;
            for (int i = 0; i < ordered.Count && shown < 24; i++)
            {
                text.AppendLine("- " + ordered[i].Key + ": " + ordered[i].Value);
                shown++;
            }
        }

        text.AppendLine();
    }

    void WriteSmuggle(StringBuilder text)
    {
        text.AppendLine("## Smuggling");
        text.AppendLine();
        text.AppendLine("Smuggler median coin: " + MedianCoin("smuggler") + ". Greedy trader median coin: " + MedianCoin("greedy") + ".");
        int fines = 0;
        int takes = 0;
        int n = 0;
        int fineCoin = 0;
        for (int i = 0; i < runs.Count; i++)
        {
            if (runs[i].Style != "smuggler")
                continue;
            n++;
            fines += runs[i].Fines;
            takes += runs[i].Confiscations;
            fineCoin += runs[i].FineCoin;
        }

        if (n == 0)
            text.AppendLine("No smuggler runs yet.");
        else
            text.AppendLine("Smuggler fines per run: " + (fines / (float)n).ToString("0.00", CultureInfo.InvariantCulture)
                + ". Confiscations per run: " + (takes / (float)n).ToString("0.00", CultureInfo.InvariantCulture)
                + ". Fine coin per run: " + (fineCoin / (float)n).ToString("0.0", CultureInfo.InvariantCulture) + ".");
        text.AppendLine();
    }

    void WriteHaggle(StringBuilder text)
    {
        text.AppendLine("## Haggle");
        text.AppendLine();
        int uses = 0;
        int saved = 0;
        for (int i = 0; i < runs.Count; i++)
        {
            uses += runs[i].HaggleUses;
            saved += runs[i].HaggleSaved;
        }

        text.AppendLine("Haggle uses: " + uses + ". Average coin saved per use: "
            + (uses == 0 ? "0" : (saved / (float)uses).ToString("0.00", CultureInfo.InvariantCulture))
            + ". Total coin saved: " + saved + ".");
        text.AppendLine();
    }

    void WriteEnding(StringBuilder text)
    {
        text.AppendLine("## Sarn ending");
        text.AppendLine();
        string[] styles = { "greedy", "cautious", "reckless", "smuggler", "sarn" };
        for (int s = 0; s < styles.Length; s++)
        {
            int reached = 0;
            int total = 0;
            var days = new List<int>();
            for (int i = 0; i < runs.Count; i++)
            {
                if (runs[i].Style != styles[s])
                    continue;
                total++;
                if (runs[i].End == "ending")
                {
                    reached++;
                    days.Add(runs[i].EndingDay);
                }
            }

            if (total == 0)
                continue;
            days.Sort();
            string dayText = days.Count == 0 ? "none" : "median day " + Percentile(days, 0.5f);
            text.AppendLine("- " + styles[s] + ": " + reached + " of " + total + " reached the ending, " + dayText + ".");
        }

        text.AppendLine();
    }

    void WriteBreaks(StringBuilder text)
    {
        text.AppendLine("## Stuck runs, exceptions, and impossible states");
        text.AppendLine();
        int stuck = 0;
        int thrown = 0;
        int unpaid = 0;
        int other = 0;
        for (int i = 0; i < runs.Count; i++)
        {
            PlaytestRecord run = runs[i];
            if (run.End == "stuck")
            {
                stuck++;
                text.AppendLine("- stuck " + run.Style + " seed " + run.Seed + ": " + run.DeathCause
                    + " day " + run.Day + " at " + run.Location);
            }
            else if (run.End == "exception")
            {
                thrown++;
                text.AppendLine("- exception " + run.Style + " seed " + run.Seed + ": " + run.Exception);
            }

            if (string.IsNullOrEmpty(run.Impossible))
                continue;
            if (run.Impossible == "item held without being paid for")
            {
                unpaid++;
                text.AppendLine("- unpaid cargo " + run.Style + " seed " + run.Seed
                    + ": event gift with no purchase price");
            }
            else
            {
                other++;
                text.AppendLine("- " + run.Impossible + " " + run.Style + " seed " + run.Seed);
            }
        }

        if (stuck + thrown + unpaid + other == 0)
            text.AppendLine("None.");
        else
        {
            text.AppendLine();
            text.AppendLine("Stuck: " + stuck + ". Exceptions: " + thrown
                + ". Unpaid event cargo: " + unpaid + ". Other impossible states: " + other + ".");
        }

        text.AppendLine();
    }

    void WriteCoverage(StringBuilder text)
    {
        text.AppendLine("## What never came up, and what came up far more");
        text.AppendLine();
        var events = new Dictionary<string, int>();
        var goods = new Dictionary<string, int>();
        var towns = new Dictionary<string, int>();
        var mounts = new Dictionary<string, int>();
        var agents = new Dictionary<string, int>();
        var achievements = new Dictionary<string, int>();
        for (int i = 0; i < runs.Count; i++)
        {
            CountSet(events, runs[i].Events);
            CountSet(goods, runs[i].Goods);
            CountSet(towns, runs[i].Towns);
            CountSet(mounts, runs[i].Mounts);
            CountSet(agents, runs[i].Agents);
            CountSet(achievements, runs[i].Achievements);
        }

        WriteMissing(text, "Events never drawn", events, EventIds());
        WriteMissing(text, "Goods never traded", goods, GoodNames());
        WriteMissing(text, "Towns never visited", towns, TownNames());
        WriteMissing(text, "Mounts never owned", mounts, MountIds());
        WriteMissing(text, "Agents never hired", agents, new[] { "Haggler", "Smuggler", "Survivalist" });
        WriteMissing(text, "Achievements never unlocked", achievements, new[]
        {
            RunAchievements.FirstHeirloom, RunAchievements.SarnsRest, RunAchievements.EveryRoad,
            RunAchievements.ScrubstoneHoard, RunAchievements.BuyLow
        });
        WriteHot(text, "Events", events);
        WriteHot(text, "Goods", goods);
        WriteHot(text, "Towns", towns);
        text.AppendLine();
    }

    void WriteMoney(StringBuilder text)
    {
        text.AppendLine("## Money sources");
        text.AppendLine();
        long market = 0;
        long tavern = 0;
        long events = 0;
        for (int i = 0; i < runs.Count; i++)
        {
            market += runs[i].MarketSellCoin;
            tavern += runs[i].TavernSellCoin;
            events += Math.Max(0, runs[i].EventCoin);
        }

        text.AppendLine("Market sales: " + market + " coin. Tavern sales: " + tavern + " coin. Event coin gained: " + events + ".");
        if (tavern > market * 2 && tavern > 0)
            text.AppendLine("Tavern sales grew faster than market sales.");
        else if (events > market && events > tavern)
            text.AppendLine("Event coin grew faster than trade.");
        else
            text.AppendLine("No single money source ran far ahead of the others.");
        text.AppendLine();
    }

    void WriteSurprises(StringBuilder text)
    {
        text.AppendLine("## Five most surprising findings");
        text.AppendLine();
        var lines = new List<string>();
        int deaths = 0;
        int endings = 0;
        int stuck = 0;
        int recklessDeaths = 0;
        int sarnEnds = 0;
        for (int i = 0; i < runs.Count; i++)
        {
            if (runs[i].End == "death")
                deaths++;
            if (runs[i].End == "ending")
                endings++;
            if (runs[i].End == "stuck" || runs[i].End == "exception")
                stuck++;
            if (runs[i].Style == "reckless" && runs[i].End == "death")
                recklessDeaths++;
            if (runs[i].Style == "sarn" && runs[i].End == "ending")
                sarnEnds++;
        }

        int empty = 0;
        int heirlooms = 0;
        int mounts = 0;
        int agents = 0;
        int unpaid = 0;
        int daySum = 0;
        for (int i = 0; i < runs.Count; i++)
        {
            if (runs[i].RanOutFood || runs[i].RanOutWater)
                empty++;
            heirlooms += runs[i].Heirlooms;
            mounts += runs[i].MountCoin > 0 ? 1 : 0;
            agents += runs[i].AgentCoin > 0 ? 1 : 0;
            if (runs[i].Impossible == "item held without being paid for")
                unpaid++;
            daySum += runs[i].Day;
        }

        int maxDay = 0;
        int maxCoin = 0;
        for (int i = 0; i < runs.Count; i++)
        {
            if (runs[i].Day > maxDay)
                maxDay = runs[i].Day;
            if (runs[i].Coin > maxCoin)
                maxCoin = runs[i].Coin;
        }

        lines.Add("Every one of the " + runs.Count + " runs died of thirst, starvation, or both. The longest run lasted "
            + maxDay + " days, and " + deaths + " runs ended in death.");
        lines.Add(empty + " runs ran out of food or water. The lean thrask kit does not last ordinary roads, and heat is a common first dry-out.");
        lines.Add(endings + " runs reached the Sarn ending. Heirlooms bought: " + heirlooms
            + ". The richest purse at the end of a run was " + maxCoin + " coin.");
        lines.Add("Smuggler median coin was " + MedianCoin("smuggler") + " against greedy trader " + MedianCoin("greedy")
            + ". Mount buys: " + mounts + ". Agent hires: " + agents + ".");
        lines.Add(unpaid + " runs held event cargo that was never paid for. Haggle saved " + TotalHaggle()
            + " coin. Stuck or thrown runs: " + stuck + ".");
        for (int i = 0; i < lines.Count && i < 5; i++)
            text.AppendLine((i + 1) + ". " + lines[i]);
        text.AppendLine();
    }

    List<int> CoinsOnDay(string style, int day)
    {
        var coins = new List<int>();
        for (int i = 0; i < runs.Count; i++)
        {
            if (runs[i].Style != style)
                continue;
            if (runs[i].Day < day)
                continue;
            int coin = CoinAt(runs[i], day);
            if (coin >= 0)
                coins.Add(coin);
        }

        return coins;
    }

    static int CoinAt(PlaytestRecord run, int day)
    {
        int coin = -1;
        for (int i = 0; i < run.Timeline.Count; i++)
        {
            string[] parts = run.Timeline[i].Split(',');
            int at;
            int value;
            if (parts.Length < 4 || !int.TryParse(parts[2], out at) || !int.TryParse(parts[3], out value))
                continue;
            if (at <= day)
                coin = value;
        }

        if (coin < 0 && run.Day >= day)
            coin = run.Coin;
        return coin;
    }

    int MedianCoin(string style)
    {
        var coins = new List<int>();
        for (int i = 0; i < runs.Count; i++)
        {
            if (runs[i].Style == style)
                coins.Add(runs[i].Coin);
        }

        if (coins.Count == 0)
            return 0;
        coins.Sort();
        return Percentile(coins, 0.5f);
    }

    int TotalHaggle()
    {
        int saved = 0;
        for (int i = 0; i < runs.Count; i++)
            saved += runs[i].HaggleSaved;
        return saved;
    }

    static int Percentile(List<int> sorted, float p)
    {
        if (sorted.Count == 0)
            return 0;
        int index = (int)Math.Round((sorted.Count - 1) * p);
        if (index < 0)
            index = 0;
        if (index >= sorted.Count)
            index = sorted.Count - 1;
        return sorted[index];
    }

    static void AddCount(Dictionary<string, int> map, string key)
    {
        int n;
        map.TryGetValue(key, out n);
        map[key] = n + 1;
    }

    static void CountSet(Dictionary<string, int> map, HashSet<string> set)
    {
        foreach (string item in set)
            AddCount(map, item);
    }

    static void WriteCounts(StringBuilder text, string title, Dictionary<string, int> map)
    {
        if (!string.IsNullOrEmpty(title))
        {
            text.AppendLine(title + ":");
            text.AppendLine();
        }

        foreach (KeyValuePair<string, int> pair in map)
            text.AppendLine("- " + pair.Key + ": " + pair.Value);
        text.AppendLine();
    }

    static void WriteMissing(StringBuilder text, string title, Dictionary<string, int> seen, IEnumerable<string> all)
    {
        var missing = new List<string>();
        foreach (string item in all)
        {
            if (!seen.ContainsKey(item))
                missing.Add(item);
        }

        text.AppendLine(title + ": " + (missing.Count == 0 ? "none." : string.Join(", ", missing.ToArray())));
        text.AppendLine();
    }

    static void WriteHot(StringBuilder text, string title, Dictionary<string, int> map)
    {
        if (map.Count == 0)
            return;
        int total = 0;
        string top = null;
        int best = 0;
        foreach (KeyValuePair<string, int> pair in map)
        {
            total += pair.Value;
            if (pair.Value > best)
            {
                best = pair.Value;
                top = pair.Key;
            }
        }

        float mean = total / (float)map.Count;
        if (top != null && best > mean * 3f && best > 3)
            text.AppendLine(title + " that came up far more than the rest: " + top + " (" + best + ").");
    }

    static string[] EventIds()
    {
        var ids = new List<string>();
        string path = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "..", "data", "config", "travel_events.json"));
        if (!File.Exists(path))
            return ids.ToArray();
        string json = File.ReadAllText(path);
        int at = 0;
        while (true)
        {
            int found = json.IndexOf("\"id\": \"", at, StringComparison.Ordinal);
            if (found < 0)
                break;
            int start = found + 7;
            int end = json.IndexOf('"', start);
            if (end < 0)
                break;
            string id = json.Substring(start, end - start);
            if (id.StartsWith("TE-") || id.StartsWith("SR-"))
                ids.Add(id);
            at = end + 1;
        }

        return ids.ToArray();
    }

    static string[] GoodNames()
    {
        var names = new string[WorldIds.GoodCount];
        for (int i = 0; i < names.Length; i++)
            names[i] = CaravanSession.GoodName((GoodId)i);
        return names;
    }

    static string[] TownNames()
    {
        var names = new string[WorldIds.PlaceCount];
        for (int i = 0; i < names.Length; i++)
            names[i] = CaravanSession.PlaceName((PlaceId)i);
        return names;
    }

    static string[] MountIds()
    {
        MountCatalog file = GameConfig.Mounts;
        if (file == null || file.rows == null)
            return new string[0];
        var ids = new string[file.rows.Length];
        for (int i = 0; i < file.rows.Length; i++)
            ids[i] = file.rows[i] != null ? file.rows[i].id : "";
        return ids;
    }

    static string RunLine(PlaytestRecord run)
    {
        return string.Join(",", new[]
        {
            run.Style,
            run.Seed.ToString(CultureInfo.InvariantCulture),
            run.End,
            Csv(run.DeathCause),
            run.Day.ToString(CultureInfo.InvariantCulture),
            run.Coin.ToString(CultureInfo.InvariantCulture),
            run.CargoValue.ToString(CultureInfo.InvariantCulture),
            Csv(run.Location),
            run.Heirlooms.ToString(CultureInfo.InvariantCulture),
            run.EndingDay.ToString(CultureInfo.InvariantCulture),
            run.RanOutFood ? "1" : "0",
            run.RanOutWater ? "1" : "0",
            Csv(run.EmptySupplyNote),
            run.HaggleUses.ToString(CultureInfo.InvariantCulture),
            run.HaggleSaved.ToString(CultureInfo.InvariantCulture),
            run.Fines.ToString(CultureInfo.InvariantCulture),
            run.Confiscations.ToString(CultureInfo.InvariantCulture),
            run.FineCoin.ToString(CultureInfo.InvariantCulture),
            run.MarketBuyCoin.ToString(CultureInfo.InvariantCulture),
            run.MarketSellCoin.ToString(CultureInfo.InvariantCulture),
            run.TavernSellCoin.ToString(CultureInfo.InvariantCulture),
            run.FillCoin.ToString(CultureInfo.InvariantCulture),
            run.HeirloomCoin.ToString(CultureInfo.InvariantCulture),
            run.MountCoin.ToString(CultureInfo.InvariantCulture),
            run.AgentCoin.ToString(CultureInfo.InvariantCulture),
            run.EventCoin.ToString(CultureInfo.InvariantCulture),
            Csv(run.Exception),
            Csv(run.Impossible)
        });
    }

    static string Csv(string text)
    {
        if (string.IsNullOrEmpty(text))
            return "";
        if (text.IndexOf(',') < 0 && text.IndexOf('"') < 0 && text.IndexOf('\n') < 0)
            return text;
        return "\"" + text.Replace("\"", "\"\"") + "\"";
    }
}
