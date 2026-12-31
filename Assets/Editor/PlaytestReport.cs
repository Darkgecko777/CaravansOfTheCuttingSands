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
        text.AppendLine("# Playtest bots v9, 31 December 2026");
        text.AppendLine();
        text.AppendLine(finished ? "The batch finished." : "The batch is still writing. This summary covers the runs finished so far.");
        text.AppendLine();
        WriteCompare(text);
        WriteFindings(text);
        WriteLoadStop(text);
        WriteV5(text);
        WriteV6(text);
        WriteV7(text);
        text.AppendLine();
        text.AppendLine("Runs recorded: " + runs.Count + ". Target per style: " + runsPerStyle + ". Day cap: " + maxDays + ".");
        text.AppendLine("Seeds are 1001-1025 greedy, 2001-2025 cautious, 3001-3025 reckless, 4001-4025 smuggler, 5001-5025 Sarn, and 6001-6025 planner.");
        if (!string.IsNullOrEmpty(note))
            text.AppendLine(note);
        text.AppendLine();
        text.AppendLine("Command line:");
        text.AppendLine();
        text.AppendLine("```");
        text.AppendLine("\"C:\\Program Files\\Unity\\Hub\\Editor\\6000.6.4f1\\Editor\\Unity.exe\" -batchmode -nographics -projectPath \"C:\\Dev\\Projects\\Unity\\Caravans of the Cutting Sands\" -executeMethod PlaytestBots.RunFromCommandLine -quit -runs 25 -styles greedy,cautious,reckless,smuggler,sarn,planner -maxDays 100");
        text.AppendLine("```");
        text.AppendLine();
        text.AppendLine("The Editor menu is Caravans/Run Playtest Bots. Close the open Editor before a batchmode run, because the project can only be open once.");
        text.AppendLine();
        WriteCoin(text);
        WriteTargets(text);
        WriteEnds(text);
        WriteSmuggle(text);
        WriteHaggle(text);
        WriteEnding(text);
        WriteBreaks(text);
        WriteCoverage(text);
        WriteTradeGoods(text);
        WriteSeaWater(text);
        WriteAchievements(text);
        WriteMoney(text);
        WriteSurprises(text);
        WriteRivals(text);
        File.WriteAllText(summaryPath, text.ToString());
    }

    void WriteCoin(StringBuilder text)
    {
        text.AppendLine("## Coin over time");
        text.AppendLine();
        text.AppendLine("| Style | Day | Median | 10th | 90th |");
        text.AppendLine("| --- | --- | --- | --- | --- |");
        string[] styles = StyleNames();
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

    void WriteTargets(StringBuilder text)
    {
        text.AppendLine("## Coin against the day-10 and day-25 targets");
        text.AppendLine();
        text.AppendLine("Targets are about 700-900 coin by day 10 and about 2,000 coin by day 25.");
        text.AppendLine();
        text.AppendLine("| Style | Day 10 median | Day 10 against 700-900 | Day 25 median | Day 25 against 2,000 |");
        text.AppendLine("| --- | --- | --- | --- | --- |");
        string[] styles = StyleNames();
        for (int s = 0; s < styles.Length; s++)
        {
            string day10 = MedianOrNone(styles[s], 10);
            string day25 = MedianOrNone(styles[s], 25);
            text.AppendLine("| " + styles[s] + " | " + day10 + " | " + AgainstBand(day10, 700, 900)
                + " | " + day25 + " | " + AgainstTarget(day25, 2000) + " |");
        }

        text.AppendLine();
    }

    string MedianOrNone(string style, int day)
    {
        List<int> coins = CoinsOnDay(style, day);
        if (coins.Count == 0)
            return "none reached";
        coins.Sort();
        return Percentile(coins, 0.5f).ToString(CultureInfo.InvariantCulture);
    }

    static string AgainstBand(string median, int low, int high)
    {
        int coin;
        if (!int.TryParse(median, out coin))
            return "none reached";
        if (coin < low)
            return "below";
        if (coin > high)
            return "above";
        return "inside";
    }

    static string AgainstTarget(string median, int target)
    {
        int coin;
        if (!int.TryParse(median, out coin))
            return "none reached";
        if (coin < target)
            return "below";
        if (coin > target)
            return "above";
        return "on target";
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
            if (run.End == "death" || run.End == "broke")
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
        WriteBreakEven(text);
    }

    void WriteBreakEven(StringBuilder text)
    {
        text.AppendLine("## Break-even sell/buy shelf-price ratio");
        text.AppendLine();
        text.AppendLine("A sale at another town pays when that town's shelf sell price, divided by the buy town's shelf price, is at least this ratio. Buy coin is the shelf after the unit leaves, times one plus the spread. Sell coin is the shelf after the unit returns, times one minus the spread. Rounding can move a single coin.");
        text.AppendLine();
        text.AppendLine("| Case | Spread each way | Break-even sell/buy |");
        text.AppendLine("| --- | --- | --- |");
        WriteBreakEvenRow(text, "normal", EconomyRates.MerchantSpread);
        WriteBreakEvenRow(text, "haggle", GameConfig.Actions.haggleSpread);
        WriteBreakEvenRow(text, "Haggler", EconomyRates.HagglerSpread);
        WriteBreakEvenRow(text, "haggle with Haggler", GameConfig.Actions.haggleTravellingSpread);
        text.AppendLine();
        text.AppendLine("Haggle savings per use: "
            + HaggleSavingsPerUse()
            + " coin.");
        text.AppendLine();
    }

    void WriteBreakEvenRow(StringBuilder text, string name, float spread)
    {
        float ratio = (1f + spread) / (1f - spread);
        text.AppendLine("| " + name + " | "
            + (spread * 100f).ToString("0", CultureInfo.InvariantCulture) + "% | "
            + ratio.ToString("0.000", CultureInfo.InvariantCulture) + " |");
    }

    string HaggleSavingsPerUse()
    {
        int uses = 0;
        int saved = 0;
        for (int i = 0; i < runs.Count; i++)
        {
            uses += runs[i].HaggleUses;
            saved += runs[i].HaggleSaved;
        }

        if (uses == 0)
            return "0";
        return (saved / (float)uses).ToString("0.00", CultureInfo.InvariantCulture);
    }

    void WriteEnding(StringBuilder text)
    {
        text.AppendLine("## Sarn ending");
        text.AppendLine();
        string[] styles = StyleNames();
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
                + ". Unpaid event cargo: " + unpaid + " (counted, seeds omitted). Other impossible states: " + other + ".");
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

    void WriteTradeGoods(StringBuilder text)
    {
        text.AppendLine("## Goods bought, and how mixed a load is");
        text.AppendLine();
        var player = new Dictionary<string, int>();
        var rival = new Dictionary<string, int>();
        var loads = new List<int>();
        for (int i = 0; i < runs.Count; i++)
        {
            PlaytestWatch watch = runs[i].Watch;
            if (watch == null)
                continue;
            foreach (KeyValuePair<string, int> pair in watch.PlayerGoods)
            {
                int have;
                player.TryGetValue(pair.Key, out have);
                player[pair.Key] = have + pair.Value;
            }

            foreach (KeyValuePair<string, int> pair in watch.RivalGoods)
            {
                int have;
                rival.TryGetValue(pair.Key, out have);
                rival[pair.Key] = have + pair.Value;
            }

            for (int d = 0; d < watch.LoadDistinct.Count; d++)
                loads.Add(watch.LoadDistinct[d]);
        }

        loads.Sort();
        var slots = new List<int>();
        var weights = new List<int>();
        for (int i = 0; i < runs.Count; i++)
        {
            PlaytestWatch watch = runs[i].Watch;
            if (watch == null)
                continue;
            for (int d = 0; d < watch.LoadSlots.Count; d++)
                slots.Add(watch.LoadSlots[d]);
            for (int d = 0; d < watch.LoadWeights.Count; d++)
                weights.Add(watch.LoadWeights[d]);
        }

        slots.Sort();
        weights.Sort();
        text.AppendLine("Typical load, median distinct goods aboard at departure: "
            + (loads.Count == 0 ? "none" : Percentile(loads, 0.5f).ToString(CultureInfo.InvariantCulture))
            + ".");
        text.AppendLine("Median cargo fill at departure: "
            + (slots.Count == 0 ? "none" : Percentile(slots, 0.5f).ToString(CultureInfo.InvariantCulture))
            + " slots and "
            + (weights.Count == 0 ? "none" : Percentile(weights, 0.5f).ToString(CultureInfo.InvariantCulture))
            + " weight.");
        text.AppendLine();
        text.AppendLine("Units bought by the player bots:");
        text.AppendLine();
        WriteUnitTable(text, player);
        text.AppendLine("Units bought by rivals:");
        text.AppendLine();
        WriteUnitTable(text, rival);
    }

    void WriteSeaWater(StringBuilder text)
    {
        text.AppendLine("## Sea Water and water sell prices");
        text.AppendLine();
        int hauled = 0;
        int sold = 0;
        var townSells = new List<int>[WorldIds.PlaceCount];
        for (int p = 0; p < townSells.Length; p++)
            townSells[p] = new List<int>();
        for (int i = 0; i < runs.Count; i++)
        {
            PlaytestWatch watch = runs[i].Watch;
            if (watch == null)
                continue;
            hauled += watch.SeaWaterBought;
            sold += watch.SeaWaterSold;
            for (int p = 0; p < townSells.Length; p++)
            {
                List<int> samples = watch.WaterSells[p];
                for (int s = 0; s < samples.Count; s++)
                    townSells[p].Add(samples[s]);
            }
        }

        text.AppendLine("Sea Water units hauled: " + hauled + ". Sea Water units sold: " + sold + ".");
        text.AppendLine();
        text.AppendLine("| Town | Median water sell |");
        text.AppendLine("| --- | --- |");
        for (int p = 0; p < WorldIds.PlaceCount; p++)
        {
            townSells[p].Sort();
            string median = townSells[p].Count == 0 ? "none" : Percentile(townSells[p], 0.5f).ToString(CultureInfo.InvariantCulture);
            text.AppendLine("| " + CaravanSession.PlaceName((PlaceId)p) + " | " + median + " |");
        }

        text.AppendLine();
    }

    void WriteAchievements(StringBuilder text)
    {
        text.AppendLine("## Achievement unlocks");
        text.AppendLine();
        string[] styles = StyleNames();
        string[] ids =
        {
            RunAchievements.FirstHeirloom, RunAchievements.SarnsRest, RunAchievements.EveryRoad,
            RunAchievements.ScrubstoneHoard, RunAchievements.BuyLow
        };
        text.AppendLine("| Style | " + string.Join(" | ", ids) + " |");
        text.AppendLine("| --- | --- | --- | --- | --- | --- |");
        for (int s = 0; s < styles.Length; s++)
        {
            var line = new StringBuilder();
            line.Append("| " + styles[s]);
            for (int a = 0; a < ids.Length; a++)
            {
                int n = 0;
                int total = 0;
                for (int i = 0; i < runs.Count; i++)
                {
                    if (runs[i].Style != styles[s])
                        continue;
                    total++;
                    if (runs[i].Achievements.Contains(ids[a]))
                        n++;
                }

                line.Append(" | " + n + " of " + total);
            }

            line.Append(" |");
            text.AppendLine(line.ToString());
        }

        text.AppendLine();
        int market = 0;
        int tavern = 0;
        int both = 0;
        int unknown = 0;
        for (int i = 0; i < runs.Count; i++)
        {
            if (!runs[i].Achievements.Contains(RunAchievements.BuyLow))
                continue;
            if (runs[i].BuyLowMarket && runs[i].BuyLowTavern)
                both++;
            else if (runs[i].BuyLowMarket)
                market++;
            else if (runs[i].BuyLowTavern)
                tavern++;
            else
                unknown++;
        }

        text.AppendLine("ACH_BUY_LOW unlocks from a market sale: " + market
            + ". From a tavern sale: " + tavern
            + ". Recorded on both: " + both
            + ". Unlocks with no sale mark: " + unknown + ".");
        text.AppendLine();
    }

    static void WriteUnitTable(StringBuilder text, Dictionary<string, int> map)
    {
        var rows = new List<KeyValuePair<string, int>>(map);
        rows.Sort((a, b) => b.Value.CompareTo(a.Value));
        if (rows.Count == 0)
        {
            text.AppendLine("None.");
            text.AppendLine();
            return;
        }

        for (int i = 0; i < rows.Count; i++)
            text.AppendLine("- " + rows[i].Key + ": " + rows[i].Value);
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
        int broke = 0;
        int endings = 0;
        int stuck = 0;
        int dayLimit = 0;
        int recklessDeaths = 0;
        int sarnEnds = 0;
        for (int i = 0; i < runs.Count; i++)
        {
            if (runs[i].End == "death")
                deaths++;
            if (runs[i].End == "broke")
                broke++;
            if (runs[i].End == "ending")
                endings++;
            if (runs[i].End == "stuck" || runs[i].End == "exception")
                stuck++;
            if (runs[i].End == "day-limit")
                dayLimit++;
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

        lines.Add(deaths + " of " + runs.Count + " runs died of thirst or starvation, and " + broke
            + " ended broke. " + dayLimit + " reached the day cap. The longest run lasted " + maxDay + " days.");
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
            if (!string.IsNullOrEmpty(id))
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

    void WriteV5(StringBuilder text)
    {
        text.AppendLine("## Events by trigger");
        text.AppendLine();
        int weather = 0;
        int biome = 0;
        int transition = 0;
        int rival = 0;
        int scripted = 0;
        var seen = new Dictionary<string, int>();
        for (int i = 0; i < runs.Count; i++)
        {
            weather += runs[i].TriggerWeather;
            biome += runs[i].TriggerBiome;
            transition += runs[i].TriggerTransition;
            rival += runs[i].TriggerRival;
            scripted += runs[i].TriggerScripted;
            CountSet(seen, runs[i].Events);
        }

        text.AppendLine("Weather cards: " + weather + ". Biome cards: " + biome
            + ". Transition cards: " + transition + ". Rival cards: " + rival
            + ". Scripted cards: " + scripted + ".");
        text.AppendLine();
        WriteMissing(text, "Events never drawn", seen, EventIds());

        text.AppendLine("## Decay guards and decay loss");
        text.AppendLine();
        int guard0 = 0;
        int guard1 = 0;
        int guard2 = 0;
        var decay = new List<int>();
        for (int i = 0; i < runs.Count; i++)
        {
            guard0 += runs[i].Guard0;
            guard1 += runs[i].Guard1;
            guard2 += runs[i].Guard2;
            decay.Add(runs[i].DecayCoinLost);
        }

        decay.Sort();
        text.AppendLine("Decay guards bought: 0 AP " + guard0 + ", 1 AP " + guard1 + ", 2 AP " + guard2 + ".");
        text.AppendLine("Coin lost to decay per run: median "
            + (decay.Count == 0 ? "none" : Percentile(decay, 0.5f).ToString(CultureInfo.InvariantCulture))
            + ", 90th percentile "
            + (decay.Count == 0 ? "none" : Percentile(decay, 0.9f).ToString(CultureInfo.InvariantCulture))
            + ".");
        text.AppendLine();

        text.AppendLine("## Mount buys");
        text.AppendLine();
        string[] styles = StyleNames();
        for (int s = 0; s < styles.Length; s++)
        {
            int buys = 0;
            var mounts = new Dictionary<string, int>();
            for (int i = 0; i < runs.Count; i++)
            {
                if (runs[i].Style != styles[s])
                    continue;
                if (runs[i].MountCoin > 0)
                    buys++;
                CountSet(mounts, runs[i].Mounts);
            }

            text.Append("- " + styles[s] + ": " + buys + " runs bought a mount");
            if (mounts.Count == 0)
                text.AppendLine(".");
            else
            {
                text.Append(". Owned: ");
                bool first = true;
                foreach (KeyValuePair<string, int> pair in mounts)
                {
                    if (!first)
                        text.Append(", ");
                    first = false;
                    text.Append(pair.Key + " " + pair.Value);
                }

                text.AppendLine(".");
            }
        }

        text.AppendLine();
    }

    void WriteCompare(StringBuilder text)
    {
        text.AppendLine("## v8 and v9");
        text.AppendLine();
        V2Snap v2 = ReadPriorSnap("Playtest_Dec31_v8");
        List<int> gaps = AllGaps();
        List<int> profits = AllProfits();
        List<int> buyout = AllBuyoutDays();
        List<int> flood = AllFloodDays();
        gaps.Sort();
        profits.Sort();
        buyout.Sort();
        flood.Sort();
        List<int> greedyWorth = WorthOnDay("greedy", 25);
        greedyWorth.Sort();
        string greedyWorthText = greedyWorth.Count == 0 ? "none" : Percentile(greedyWorth, 0.5f).ToString(CultureInfo.InvariantCulture);
        text.AppendLine("| Measure | v8 | v9 |");
        text.AppendLine("| --- | --- | --- |");
        text.AppendLine("| neighbouring buy-price gap, median | " + v2.GapMedian + " | " + DayPct(gaps, 0.5f) + " |");
        text.AppendLine("| neighbouring buy-price gap, 90th percentile | " + v2.GapP90 + " | " + DayPct(gaps, 0.9f) + " |");
        text.AppendLine("| median profit per trade leg | " + v2.ProfitMedian + " | " + DayPct(profits, 0.5f) + " |");
        text.AppendLine("| average price rise per unit bought | " + v2.PriceRise + " | " + PriceRiseText() + " |");
        text.AppendLine("| greedy day-25 coin plus cargo | " + v2.GreedyWorth25 + " | " + greedyWorthText + " |");
        text.AppendLine("| units sold at a loss | " + v2.LossPct + " | " + LossPctText() + " |");
        text.AppendLine("| shelf recovery days after a buy, median | " + v2.BuyMedian + " | " + DayPct(buyout, 0.5f) + " |");
        text.AppendLine("| shelf recovery days after a buy, 90th percentile | " + v2.BuyP90 + " | " + DayPct(buyout, 0.9f) + " |");
        text.AppendLine("| shelf recovery days after a sale, median | " + v2.SaleMedian + " | " + DayPct(flood, 0.5f) + " |");
        text.AppendLine("| shelf recovery days after a sale, 90th percentile | " + v2.SaleP90 + " | " + DayPct(flood, 0.9f) + " |");
        text.AppendLine("| rival units moved per day | " + v2.RivalPerDay + " | " + RivalPerDayText() + " |");
        text.AppendLine();
        text.AppendLine("| Style | v8 deaths | v9 deaths | v8 thirst | v9 thirst | v8 broke | v9 broke | v8 coin d10 | v9 coin d10 | v8 coin d25 | v9 coin d25 |");
        text.AppendLine("| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |");
        string[] styles = StyleNames();
        List<V1Row> prior = ReadPrior("Playtest_Dec31_v8");
        for (int s = 0; s < styles.Length; s++)
        {
            string style = styles[s];
            text.AppendLine("| " + style
                + " | " + CountDeaths(prior, style) + " | " + CountDeathsV2(style)
                + " | " + CountThirst(prior, style) + " | " + CountThirstV8(style)
                + " | " + CountBroke(prior, style) + " | " + CountBrokeV3(style)
                + " | " + MedianV1(prior, style, 10) + " | " + MedianV2(style, 10)
                + " | " + MedianV1(prior, style, 25) + " | " + MedianV2(style, 25)
                + " |");
        }

        text.AppendLine();
    }

    void WriteV6(StringBuilder text)
    {
        text.AppendLine("## Day-25 and day-50 purse ceiling");
        text.AppendLine();
        text.AppendLine("| Style | Day 25 best | Day 25 90th | Day 50 best | Day 50 90th |");
        text.AppendLine("| --- | --- | --- | --- | --- |");
        string[] styles = StyleNames();
        for (int s = 0; s < styles.Length; s++)
        {
            text.AppendLine("| " + styles[s]
                + " | " + BestOrNone(styles[s], 25)
                + " | " + PctOrNone(styles[s], 25, 0.9f)
                + " | " + BestOrNone(styles[s], 50)
                + " | " + PctOrNone(styles[s], 50, 0.9f)
                + " |");
        }

        text.AppendLine();
        text.AppendLine("## Market shocks");
        text.AppendLine();
        var fires = new Dictionary<string, int>();
        int shockedCoin = 0;
        int sweeps = 0;
        var made = new int[0];
        var trickle = new int[0];
        var player = new int[0];
        for (int i = 0; i < runs.Count; i++)
        {
            PlaytestWatch watch = runs[i].Watch;
            if (watch == null)
                continue;
            shockedCoin += watch.ShockedSaleCoin;
            sweeps += watch.RivalSweeps;
            if (watch.WorkshopMade != null && watch.WorkshopMade.Length > made.Length)
            {
                made = new int[watch.WorkshopMade.Length];
                trickle = new int[watch.WorkshopMade.Length];
                player = new int[watch.WorkshopMade.Length];
            }

            if (watch.WorkshopMade != null)
            {
                for (int w = 0; w < watch.WorkshopMade.Length; w++)
                {
                    made[w] += watch.WorkshopMade[w];
                    trickle[w] += watch.WorkshopTrickle[w];
                    player[w] += watch.WorkshopPlayer[w];
                }
            }

            if (watch.ShockFires == null)
                continue;
            foreach (KeyValuePair<string, int> pair in watch.ShockFires)
            {
                int have;
                fires.TryGetValue(pair.Key, out have);
                fires[pair.Key] = have + pair.Value;
            }
        }

        if (fires.Count == 0)
            text.AppendLine("No shocks fired.");
        else
        {
            var ids = new List<string>(fires.Keys);
            ids.Sort(StringComparer.Ordinal);
            for (int i = 0; i < ids.Count; i++)
                text.AppendLine("- " + ids[i] + ": " + fires[ids[i]]);
        }

        text.AppendLine();
        text.AppendLine("Coin made by bots on shocked goods: " + shockedCoin + ".");
        text.AppendLine();
        text.AppendLine("## Rival sweeps and workshop output");
        text.AppendLine();
        float sweepEach = runs.Count == 0 ? 0f : sweeps / (float)runs.Count;
        text.AppendLine("Rival sweeps per run: " + sweepEach.ToString("0.00", CultureInfo.InvariantCulture)
            + " (" + sweeps + " sweeps over " + runs.Count + " runs).");
        text.AppendLine();
        text.AppendLine("| Workshop | Output | Trickle inputs used | Player inputs sold |");
        text.AppendLine("| --- | --- | --- | --- |");
        Recipe[] recipes = EconomyRates.Recipes;
        for (int i = 0; i < made.Length; i++)
        {
            string name = "workshop " + i;
            if (recipes != null && i < recipes.Length)
                name = CaravanSession.PlaceName(recipes[i].Place) + " " + CaravanSession.GoodName(recipes[i].Output);
            text.AppendLine("| " + name + " | " + made[i] + " | " + trickle[i] + " | " + player[i] + " |");
        }

        text.AppendLine();
    }

    string BestOrNone(string style, int day)
    {
        List<int> coins = CoinsOnDay(style, day);
        if (coins.Count == 0)
            return "none reached";
        coins.Sort();
        return coins[coins.Count - 1].ToString(CultureInfo.InvariantCulture);
    }

    string PctOrNone(string style, int day, float p)
    {
        List<int> coins = CoinsOnDay(style, day);
        if (coins.Count == 0)
            return "none reached";
        coins.Sort();
        return Percentile(coins, p).ToString(CultureInfo.InvariantCulture);
    }

    void WriteFindings(StringBuilder text)
    {
        text.AppendLine("## Findings about the game");
        text.AppendLine();
        var profits = new List<int>();
        int sold = 0;
        int loss = 0;
        float rise = 0f;
        int riseN = 0;
        var lean = new Dictionary<string, int>();
        var events = new Dictionary<string, int>();
        for (int i = 0; i < runs.Count; i++)
        {
            PlaytestWatch watch = runs[i].Watch;
            if (watch != null)
            {
                for (int p = 0; p < watch.TradeProfits.Count; p++)
                    profits.Add(watch.TradeProfits[p]);
                sold += watch.SoldUnits;
                loss += watch.SoldAtLoss;
                for (int r = 0; r < watch.PriceRises.Count; r++)
                {
                    rise += watch.PriceRises[r];
                    riseN++;
                }

                for (int d = 0; d < watch.FullLeanDry.Count; d++)
                    AddCount(lean, watch.FullLeanDry[d]);
            }

            CountSet(events, runs[i].Events);
        }

        profits.Sort();
        string profitText = profits.Count == 0 ? "no closed trades" : Percentile(profits, 0.5f).ToString(CultureInfo.InvariantCulture);
        string lossText = sold == 0 ? "no bought units sold" : (100f * loss / sold).ToString("0.0", CultureInfo.InvariantCulture) + "%";
        string riseText = riseN == 0 ? "no second unit quoted" : (rise / riseN).ToString("0.00", CultureInfo.InvariantCulture);
        text.AppendLine("- Median profit per trade leg: " + profitText + " coin.");
        text.AppendLine("- Bought units sold at a loss: " + lossText + " (" + loss + " of " + sold + ").");
        text.AppendLine("- Average price rise per unit bought: " + riseText + " coin.");
        text.AppendLine("- Legs where a full lean kit ran dry:");
        if (lean.Count == 0)
            text.AppendLine("  - none");
        else
        {
            var ordered = new List<KeyValuePair<string, int>>(lean);
            ordered.Sort((a, b) => b.Value.CompareTo(a.Value));
            int shown = 0;
            for (int i = 0; i < ordered.Count && shown < 12; i++)
            {
                text.AppendLine("  - " + ordered[i].Key + ": " + ordered[i].Value);
                shown++;
            }
        }

        text.AppendLine("- Overrepresented events, with weights:");
        Dictionary<string, float> weights = EventWeights();
        var hot = new List<KeyValuePair<string, int>>(events);
        hot.Sort((a, b) => b.Value.CompareTo(a.Value));
        int listed = 0;
        for (int i = 0; i < hot.Count && listed < 8; i++)
        {
            if (hot[i].Value * 5 < runs.Count)
                continue;
            float weight;
            weights.TryGetValue(hot[i].Key, out weight);
            text.AppendLine("  - " + hot[i].Key + " appeared in " + hot[i].Value + " of " + runs.Count
                + " runs, weight " + weight.ToString("0.0", CultureInfo.InvariantCulture) + ".");
            listed++;
        }

        if (listed == 0)
            text.AppendLine("  - none above one run in five.");
        text.AppendLine();
    }

    void WriteRivals(StringBuilder text)
    {
        text.AppendLine("## Rivals");
        text.AppendLine();
        int units = 0;
        int days = 0;
        int hits = 0;
        int chances = 0;
        int buyNever = 0;
        int floodNever = 0;
        int buyRefill = 0;
        int buyRival = 0;
        int buyPlayer = 0;
        var goods = new Dictionary<string, int>();
        var buyout = new List<int>();
        var flood = new List<int>();
        var gaps = new List<int>();
        for (int i = 0; i < runs.Count; i++)
        {
            PlaytestWatch watch = runs[i].Watch;
            if (watch == null)
                continue;
            units += watch.RivalUnits;
            days += Math.Max(1, watch.DaysSeen);
            hits += watch.CompeteHits;
            chances += watch.CompeteChances;
            buyNever += watch.BuyoutNever;
            floodNever += watch.FloodNever;
            buyRefill += watch.BuyoutRefill;
            buyRival += watch.BuyoutRival;
            buyPlayer += watch.BuyoutPlayer;
            foreach (KeyValuePair<string, int> pair in watch.RivalGoods)
            {
                int have;
                goods.TryGetValue(pair.Key, out have);
                goods[pair.Key] = have + pair.Value;
            }

            for (int d = 0; d < watch.BuyoutDays.Count; d++)
                buyout.Add(watch.BuyoutDays[d]);
            for (int d = 0; d < watch.FloodDays.Count; d++)
                flood.Add(watch.FloodDays[d]);
            for (int g = 0; g < watch.NeighborGaps.Count; g++)
                gaps.Add(watch.NeighborGaps[g]);
        }

        float perDay = days == 0 ? 0f : units / (float)days;
        text.AppendLine("Units moved by rivals per day across the map: " + perDay.ToString("0.00", CultureInfo.InvariantCulture)
            + " (" + units + " units over " + days + " run-days).");
        text.AppendLine();
        text.AppendLine("Top goods rivals move:");
        text.AppendLine();
        var top = new List<KeyValuePair<string, int>>(goods);
        top.Sort((a, b) => b.Value.CompareTo(a.Value));
        if (top.Count == 0)
            text.AppendLine("- none");
        for (int i = 0; i < top.Count && i < 8; i++)
            text.AppendLine("- " + top[i].Key + ": " + top[i].Value);
        text.AppendLine();
        buyout.Sort();
        flood.Sort();
        gaps.Sort();
        text.AppendLine("After a player buy, days until that shelf is back to its pre-buy stock: median "
            + DayPct(buyout, 0.5f) + ", 90th percentile " + DayPct(buyout, 0.9f)
            + ". Recovered waits: " + buyout.Count + ". Never recovered: " + buyNever + ".");
        text.AppendLine("Of the stock that came back after a player buy, " + buyRefill
            + " units came from the town's own refill and " + buyRival
            + " units came from rival deliveries"
            + (buyPlayer > 0 ? ", and " + buyPlayer + " units came from later player sales" : "")
            + ".");
        text.AppendLine("After a player sale, days until that shelf is back to its pre-sale stock: median "
            + DayPct(flood, 0.5f) + ", 90th percentile " + DayPct(flood, 0.9f)
            + ". Recovered waits: " + flood.Count + ". Never recovered: " + floodNever + ".");
        text.AppendLine("Buy-price gap for the same good between neighbouring towns: median "
            + DayPct(gaps, 0.5f) + " coin, 90th percentile " + DayPct(gaps, 0.9f) + " coin.");
        string compete = chances == 0 ? "no player buys" : (100f * hits / chances).ToString("0.0", CultureInfo.InvariantCulture) + "%";
        text.AppendLine("A rival bought the same good at the same town on the same day as the bot: "
            + compete + " (" + hits + " of " + chances + " player buys).");
        text.AppendLine();
        text.AppendLine("Rival settings currently in use:");
        text.AppendLine();
        RivalMaster[] masters = GameConfig.Rivals != null ? GameConfig.Rivals.masters : null;
        int count = masters == null ? 0 : masters.Length;
        text.AppendLine("- count: " + count + " (`data/config/rivals.json` `masters`)");
        text.AppendLine("- hop limit: " + (GameConfig.Rivals != null ? GameConfig.Rivals.hopLimit : 0)
            + " (`data/config/rivals.json` `hopLimit`, read as `EconomyRates.NpcHopLimit`)");
        text.AppendLine("- minimum margin: " + EconomyRates.NpcMinMargin.ToString("0.00", CultureInfo.InvariantCulture)
            + " (`data/config/rivals.json` `minMarginPct`, read as `EconomyRates.NpcMinMargin`); a rival takes a unit only when profit is at least that share of the paid price, and at least 1 coin");
        text.AppendLine("- dock rest: " + EconomyRates.NpcDockRestHours.ToString("0", CultureInfo.InvariantCulture)
            + " hours (`dockRestHours`); habitual route chance " + EconomyRates.NpcHabitualChance.ToString("0.00", CultureInfo.InvariantCulture)
            + "; sweep chance " + EconomyRates.NpcSweepChance.ToString("0.00", CultureInfo.InvariantCulture));
        text.AppendLine("- cargo: " + EconomyRates.WagonSpace + " slots and " + EconomyRates.WagonWeight
            + " weight (`data/config/travel.json` `wagonSpace` and `wagonWeight`, read as `EconomyRates.WagonSpace` and `EconomyRates.WagonWeight`)");
        text.AppendLine("- decision rule: `CaravanSession.Plan` picks a destination within the hop limit with the best profit per trip hour; `FillLoad` buys units that clear the minimum margin until the rival cap, pricing each further unit of the same good after the units already loaded; `SellCargo` sells on arrival; `UnitProfit` uses the climbing buy price and `Net` with the merchant spread");
        text.AppendLine("- speed: rivals stretch `RoadGraph.Hours` with the same weather stretch the player gets (`data/config/weather.json` via `Climate` and `TravelScale.TimeScale`), using the weather where the rival is (`CaravanSession.StepNpc`); a sea opening uses `seaHourFloor` in `data/config/travel.json`");
        text.AppendLine();
    }

    static string DayPct(List<int> sorted, float p)
    {
        if (sorted.Count == 0)
            return "none";
        return Percentile(sorted, p).ToString(CultureInfo.InvariantCulture);
    }

    List<int> AllGaps()
    {
        var gaps = new List<int>();
        for (int i = 0; i < runs.Count; i++)
        {
            PlaytestWatch watch = runs[i].Watch;
            if (watch == null)
                continue;
            for (int g = 0; g < watch.NeighborGaps.Count; g++)
                gaps.Add(watch.NeighborGaps[g]);
        }

        return gaps;
    }

    List<int> AllProfits()
    {
        var profits = new List<int>();
        for (int i = 0; i < runs.Count; i++)
        {
            PlaytestWatch watch = runs[i].Watch;
            if (watch == null)
                continue;
            for (int p = 0; p < watch.TradeProfits.Count; p++)
                profits.Add(watch.TradeProfits[p]);
        }

        return profits;
    }

    List<int> AllBuyoutDays()
    {
        var days = new List<int>();
        for (int i = 0; i < runs.Count; i++)
        {
            PlaytestWatch watch = runs[i].Watch;
            if (watch == null)
                continue;
            for (int d = 0; d < watch.BuyoutDays.Count; d++)
                days.Add(watch.BuyoutDays[d]);
        }

        return days;
    }

    List<int> AllFloodDays()
    {
        var days = new List<int>();
        for (int i = 0; i < runs.Count; i++)
        {
            PlaytestWatch watch = runs[i].Watch;
            if (watch == null)
                continue;
            for (int d = 0; d < watch.FloodDays.Count; d++)
                days.Add(watch.FloodDays[d]);
        }

        return days;
    }

    string RivalPerDayText()
    {
        int units = 0;
        int days = 0;
        for (int i = 0; i < runs.Count; i++)
        {
            PlaytestWatch watch = runs[i].Watch;
            if (watch == null)
                continue;
            units += watch.RivalUnits;
            days += Math.Max(1, watch.DaysSeen);
        }

        if (days == 0)
            return "none";
        return (units / (float)days).ToString("0.00", CultureInfo.InvariantCulture);
    }

    int CountBrokeV3(string style)
    {
        int n = 0;
        for (int i = 0; i < runs.Count; i++)
        {
            if (runs[i].Style == style && runs[i].End == "broke")
                n++;
        }

        return n;
    }

    static int CountBroke(List<V1Row> rows, string style)
    {
        int n = 0;
        for (int i = 0; i < rows.Count; i++)
        {
            if (rows[i].Style == style && rows[i].End == "broke")
                n++;
        }

        return n;
    }

    sealed class V2Snap
    {
        public string GapMedian = "none";
        public string GapP90 = "none";
        public string ProfitMedian = "none";
        public string BuyMedian = "none";
        public string BuyP90 = "none";
        public string SaleMedian = "none";
        public string SaleP90 = "none";
        public string RivalPerDay = "none";
        public string PriceRise = "none";
        public string GreedyWorth25 = "none";
        public string LossPct = "none";
    }

    static V2Snap ReadPriorSnap(string reportName)
    {
        var snap = new V2Snap();
        string path = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "..", "Reports", reportName, "summary.md"));
        if (!File.Exists(path))
            return snap;
        string[] lines = File.ReadAllLines(path);
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i];
            if (line.StartsWith("- Median profit per trade leg:", StringComparison.Ordinal))
                snap.ProfitMedian = DigitsAfter(line, ": ");
            else if (line.StartsWith("Units moved by rivals per day", StringComparison.Ordinal))
                snap.RivalPerDay = DigitsAfter(line, ": ");
            else if (line.StartsWith("After a player buy, days until", StringComparison.Ordinal))
            {
                snap.BuyMedian = DigitsAfter(line, "median ");
                snap.BuyP90 = DigitsAfter(line, "90th percentile ");
            }
            else if (line.StartsWith("After a player sale, days until", StringComparison.Ordinal))
            {
                snap.SaleMedian = DigitsAfter(line, "median ");
                snap.SaleP90 = DigitsAfter(line, "90th percentile ");
            }
            else if (line.StartsWith("Buy-price gap for the same good", StringComparison.Ordinal))
            {
                snap.GapMedian = DigitsAfter(line, "median ");
                snap.GapP90 = DigitsAfter(line, "90th percentile ");
            }
            else if (line.StartsWith("- Average price rise per unit bought:", StringComparison.Ordinal))
                snap.PriceRise = DigitsAfter(line, ": ");
            else if (line.StartsWith("- Bought units sold at a loss:", StringComparison.Ordinal))
                snap.LossPct = DigitsAfter(line, ": ") + "%";
            else if (snap.GreedyWorth25 == "none" && line.StartsWith("| greedy | 25 |", StringComparison.Ordinal))
                snap.GreedyWorth25 = DigitsAfter(line, "| 25 | ");
        }

        return snap;
    }

    static string DigitsAfter(string line, string mark)
    {
        int at = line.IndexOf(mark, StringComparison.Ordinal);
        if (at < 0)
            return "none";
        at += mark.Length;
        int end = at;
        while (end < line.Length && char.IsDigit(line[end]))
            end++;
        if (end < line.Length && line[end] == '.' && end + 1 < line.Length && char.IsDigit(line[end + 1]))
        {
            end++;
            while (end < line.Length && char.IsDigit(line[end]))
                end++;
        }

        if (end == at)
            return "none";
        return line.Substring(at, end - at);
    }

    sealed class V1Row
    {
        public string Style;
        public int Seed;
        public string End;
        public int Day;
        public int Coin;
        public int Mount;
        public int Agent;
        public string Death;
        public readonly Dictionary<int, int> CoinOnDay = new Dictionary<int, int>();
    }

    static List<V1Row> ReadV1()
    {
        return ReadPrior("Playtest_Dec30");
    }

    static List<V1Row> ReadPrior(string reportName)
    {
        var rows = new List<V1Row>();
        string folder = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "..", "Reports", reportName));
        string runsFile = Path.Combine(folder, "runs.csv");
        string timeFile = Path.Combine(folder, "timeline.csv");
        if (!File.Exists(runsFile))
            return rows;
        string[] lines = File.ReadAllLines(runsFile);
        for (int i = 1; i < lines.Length; i++)
        {
            string[] parts = SplitCsv(lines[i]);
            if (parts.Length < 6)
                continue;
            var row = new V1Row();
            row.Style = parts[0];
            int.TryParse(parts[1], out row.Seed);
            row.End = parts[2];
            row.Death = parts.Length > 3 ? parts[3] : "";
            int.TryParse(parts[4], out row.Day);
            int.TryParse(parts[5], out row.Coin);
            if (parts.Length > 23)
                int.TryParse(parts[23], out row.Mount);
            if (parts.Length > 24)
                int.TryParse(parts[24], out row.Agent);
            rows.Add(row);
        }

        if (!File.Exists(timeFile))
            return rows;
        string[] times = File.ReadAllLines(timeFile);
        for (int i = 1; i < times.Length; i++)
        {
            string[] parts = SplitCsv(times[i]);
            int day;
            int coin;
            int seed;
            if (parts.Length < 4 || !int.TryParse(parts[1], out seed) || !int.TryParse(parts[2], out day) || !int.TryParse(parts[3], out coin))
                continue;
            V1Row row = FindV1(rows, parts[0], seed);
            if (row == null)
                continue;
            row.CoinOnDay[day] = coin;
        }

        return rows;
    }

    static V1Row FindV1(List<V1Row> rows, string style, int seed)
    {
        for (int i = 0; i < rows.Count; i++)
        {
            if (rows[i].Style == style && rows[i].Seed == seed)
                return rows[i];
        }

        return null;
    }

    static string[] SplitCsv(string line)
    {
        return line.Split(',');
    }

    static int CountDeaths(List<V1Row> rows, string style)
    {
        int n = 0;
        for (int i = 0; i < rows.Count; i++)
        {
            if (rows[i].Style == style && rows[i].End == "death")
                n++;
        }

        return n;
    }

    int CountDeathsV2(string style)
    {
        int n = 0;
        for (int i = 0; i < runs.Count; i++)
        {
            if (runs[i].Style == style && runs[i].End == "death")
                n++;
        }

        return n;
    }

    static int CountThirst(List<V1Row> rows, string style)
    {
        int n = 0;
        for (int i = 0; i < rows.Count; i++)
        {
            if (rows[i].Style != style || rows[i].End != "death")
                continue;
            if (!string.IsNullOrEmpty(rows[i].Death) && rows[i].Death.IndexOf("thirst", StringComparison.Ordinal) >= 0)
                n++;
        }

        return n;
    }

    int CountThirstV8(string style)
    {
        int n = 0;
        for (int i = 0; i < runs.Count; i++)
        {
            if (runs[i].Style != style || runs[i].End != "death")
                continue;
            if (!string.IsNullOrEmpty(runs[i].DeathCause) && runs[i].DeathCause.IndexOf("thirst", StringComparison.Ordinal) >= 0)
                n++;
        }

        return n;
    }

    string PriceRiseText()
    {
        float rise = 0f;
        int riseN = 0;
        for (int i = 0; i < runs.Count; i++)
        {
            PlaytestWatch watch = runs[i].Watch;
            if (watch == null)
                continue;
            for (int r = 0; r < watch.PriceRises.Count; r++)
            {
                rise += watch.PriceRises[r];
                riseN++;
            }
        }

        if (riseN == 0)
            return "none";
        return (rise / riseN).ToString("0.00", CultureInfo.InvariantCulture);
    }

    string LossPctText()
    {
        int sold = 0;
        int loss = 0;
        for (int i = 0; i < runs.Count; i++)
        {
            PlaytestWatch watch = runs[i].Watch;
            if (watch == null)
                continue;
            sold += watch.SoldUnits;
            loss += watch.SoldAtLoss;
        }

        if (sold == 0)
            return "none";
        return (100f * loss / sold).ToString("0.0", CultureInfo.InvariantCulture) + "%";
    }

    static string MedianV1(List<V1Row> rows, string style, int day)
    {
        var coins = new List<int>();
        for (int i = 0; i < rows.Count; i++)
        {
            if (rows[i].Style != style || rows[i].Day < day)
                continue;
            int coin = rows[i].Coin;
            int bestDay = -1;
            foreach (KeyValuePair<int, int> pair in rows[i].CoinOnDay)
            {
                if (pair.Key > 0 && pair.Key <= day && pair.Key >= bestDay)
                {
                    bestDay = pair.Key;
                    coin = pair.Value;
                }
            }

            coins.Add(coin);
        }

        if (coins.Count == 0)
            return "none";
        coins.Sort();
        return Percentile(coins, 0.5f).ToString(CultureInfo.InvariantCulture);
    }

    string MedianV2(string style, int day)
    {
        List<int> coins = CoinsOnDay(style, day);
        if (coins.Count == 0)
            return "none";
        coins.Sort();
        return Percentile(coins, 0.5f).ToString(CultureInfo.InvariantCulture);
    }

    static int CountEnding(List<V1Row> rows, string style)
    {
        int n = 0;
        for (int i = 0; i < rows.Count; i++)
        {
            if (rows[i].Style == style && rows[i].End == "ending")
                n++;
        }

        return n;
    }

    int CountEndingV2(string style)
    {
        int n = 0;
        for (int i = 0; i < runs.Count; i++)
        {
            if (runs[i].Style == style && runs[i].End == "ending")
                n++;
        }

        return n;
    }

    static int CountMounts(List<V1Row> rows, string style)
    {
        int n = 0;
        for (int i = 0; i < rows.Count; i++)
        {
            if (rows[i].Style == style && rows[i].Mount > 0)
                n++;
        }

        return n;
    }

    int CountMountsV2(string style)
    {
        int n = 0;
        for (int i = 0; i < runs.Count; i++)
        {
            if (runs[i].Style == style && runs[i].MountCoin > 0)
                n++;
        }

        return n;
    }

    static int CountAgents(List<V1Row> rows, string style)
    {
        int n = 0;
        for (int i = 0; i < rows.Count; i++)
        {
            if (rows[i].Style == style && rows[i].Agent > 0)
                n++;
        }

        return n;
    }

    int CountAgentsV2(string style)
    {
        int n = 0;
        for (int i = 0; i < runs.Count; i++)
        {
            if (runs[i].Style == style && runs[i].AgentCoin > 0)
                n++;
        }

        return n;
    }

    static Dictionary<string, float> EventWeights()
    {
        var map = new Dictionary<string, float>();
        string path = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "..", "data", "config", "travel_events.json"));
        if (!File.Exists(path))
            return map;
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
            int next = json.IndexOf("\"id\": \"", end, StringComparison.Ordinal);
            int weightAt = json.IndexOf("\"weight\":", end, StringComparison.Ordinal);
            if (weightAt >= 0 && (next < 0 || weightAt < next))
            {
                int num = weightAt + 9;
                while (num < json.Length && (json[num] == ' ' || json[num] == '\t'))
                    num++;
                int stop = num;
                while (stop < json.Length && (char.IsDigit(json[stop]) || json[stop] == '.'))
                    stop++;
                float weight;
                if (float.TryParse(json.Substring(num, stop - num), NumberStyles.Float, CultureInfo.InvariantCulture, out weight))
                    map[id] = weight;
            }

            at = end + 1;
        }

        return map;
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

    static string[] StyleNames()
    {
        return new[] { "greedy", "cautious", "reckless", "smuggler", "sarn", "planner" };
    }

    void WriteLoadStop(StringBuilder text)
    {
        text.AppendLine("## Why v6 loads stopped early");
        text.AppendLine();
        text.AppendLine("Buying stopped early for three reasons. SimulateLoad applied decay and refused a load when no unit stayed non-negative after decay, so BuyGoods bought nothing even when a unit still broke even on sale against buy. DestSale used the last seen sell and did not climb the destination shelf, while the origin buy price climbed, so later units failed sale against buy. SellUnwanted dumped cargo whenever coin fell below two full kit refills, even when the planned destination still paid more. v7 keeps adding units while any unit at least breaks even at the planned destination, after the kit reserve, until slots or weight run out.");
        text.AppendLine();
    }

    void WriteV7(StringBuilder text)
    {
        text.AppendLine("## Coin plus cargo by day, runs still alive");
        text.AppendLine();
        text.AppendLine("Targets are about 800 at day 10 and about 2,000 at day 25. Only runs still alive on that day are counted.");
        text.AppendLine();
        text.AppendLine("| Style | Day | Median coin plus cargo | Alive runs | Target |");
        text.AppendLine("| --- | --- | --- | --- | --- |");
        string[] styles = StyleNames();
        int[] days = { 1, 5, 10, 15, 20, 25, 50 };
        for (int s = 0; s < styles.Length; s++)
        {
            for (int d = 0; d < days.Length; d++)
            {
                List<int> worth = WorthOnDay(styles[s], days[d]);
                string target = TargetLine(days[d]);
                if (worth.Count == 0)
                {
                    text.AppendLine("| " + styles[s] + " | " + days[d] + " | none alive | 0 | " + target + " |");
                    continue;
                }

                worth.Sort();
                text.AppendLine("| " + styles[s] + " | " + days[d] + " | " + Percentile(worth, 0.5f)
                    + " | " + worth.Count + " | " + target + " |");
            }
        }

        text.AppendLine();
        text.AppendLine("## Deaths by cause, and short departures");
        text.AppendLine();
        text.AppendLine("| Style | Deaths | Broke | Short departures |");
        text.AppendLine("| --- | --- | --- | --- |");
        int shortAll = 0;
        for (int s = 0; s < styles.Length; s++)
        {
            int deaths = 0;
            int broke = 0;
            int shortDepart = 0;
            var causes = new Dictionary<string, int>();
            for (int i = 0; i < runs.Count; i++)
            {
                if (runs[i].Style != styles[s])
                    continue;
                shortDepart += runs[i].ShortDeparts;
                if (runs[i].End == "broke")
                    broke++;
                else if (runs[i].End == "death")
                {
                    deaths++;
                    AddCount(causes, string.IsNullOrEmpty(runs[i].DeathCause) ? "death" : runs[i].DeathCause);
                }
            }

            shortAll += shortDepart;
            text.AppendLine("| " + styles[s] + " | " + deaths + " | " + broke + " | " + shortDepart + " |");
            foreach (KeyValuePair<string, int> pair in causes)
                text.AppendLine("| " + styles[s] + " / " + pair.Key + " | " + pair.Value + " |  |  |");
        }

        text.AppendLine();
        text.AppendLine("Departures made below the forecast need: " + shortAll + ".");
        text.AppendLine();
        text.AppendLine("## Median cargo fill and distinct goods");
        text.AppendLine();
        text.AppendLine("| Style | Median slots | Median weight | Median distinct goods |");
        text.AppendLine("| --- | --- | --- | --- |");
        for (int s = 0; s < styles.Length; s++)
        {
            var slots = new List<int>();
            var weights = new List<int>();
            var distinct = new List<int>();
            for (int i = 0; i < runs.Count; i++)
            {
                if (runs[i].Style != styles[s] || runs[i].Watch == null)
                    continue;
                PlaytestWatch watch = runs[i].Watch;
                for (int n = 0; n < watch.LoadSlots.Count; n++)
                    slots.Add(watch.LoadSlots[n]);
                for (int n = 0; n < watch.LoadWeights.Count; n++)
                    weights.Add(watch.LoadWeights[n]);
                for (int n = 0; n < watch.LoadDistinct.Count; n++)
                    distinct.Add(watch.LoadDistinct[n]);
            }

            slots.Sort();
            weights.Sort();
            distinct.Sort();
            text.AppendLine("| " + styles[s] + " | "
                + (slots.Count == 0 ? "none" : Percentile(slots, 0.5f).ToString(CultureInfo.InvariantCulture))
                + " | " + (weights.Count == 0 ? "none" : Percentile(weights, 0.5f).ToString(CultureInfo.InvariantCulture))
                + " | " + (distinct.Count == 0 ? "none" : Percentile(distinct, 0.5f).ToString(CultureInfo.InvariantCulture))
                + " |");
        }

        text.AppendLine();
        text.AppendLine("## Planner against the simulated good player");
        text.AppendLine();
        text.AppendLine("| Day | Planner median coin | Sim good player |");
        text.AppendLine("| --- | --- | --- |");
        text.AppendLine("| 10 | " + MedianOrNone("planner", 10) + " | 777 |");
        text.AppendLine("| 25 | " + MedianOrNone("planner", 25) + " | 1930 |");
        text.AppendLine();
    }

    List<int> WorthOnDay(string style, int day)
    {
        var worth = new List<int>();
        for (int i = 0; i < runs.Count; i++)
        {
            if (runs[i].Style != style)
                continue;
            if (!AliveOnDay(runs[i], day))
                continue;
            int coin = CoinAt(runs[i], day);
            int cargo = CargoAt(runs[i], day);
            if (coin < 0)
                continue;
            if (cargo < 0)
                cargo = 0;
            worth.Add(coin + cargo);
        }

        return worth;
    }

    static bool AliveOnDay(PlaytestRecord run, int day)
    {
        if (run.Day > day)
            return true;
        if (run.Day < day)
            return false;
        return run.End != "death" && run.End != "broke";
    }

    static int CargoAt(PlaytestRecord run, int day)
    {
        int cargo = -1;
        for (int i = 0; i < run.Timeline.Count; i++)
        {
            string[] parts = run.Timeline[i].Split(',');
            int at;
            int value;
            if (parts.Length < 5 || !int.TryParse(parts[2], out at) || !int.TryParse(parts[4], out value))
                continue;
            if (at <= day)
                cargo = value;
        }

        if (cargo < 0 && run.Day >= day)
            cargo = run.CargoValue;
        return cargo;
    }

    static string TargetLine(int day)
    {
        if (day == 10)
            return "about 800";
        if (day == 25)
            return "about 2,000";
        if (day < 10)
            return "";
        if (day < 25)
            return "";
        return "";
    }
}
