using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Editor-only playtest bots. Menu: Caravans/Run Playtest Bots.
// Batch: Unity.exe -batchmode -nographics -projectPath ... -executeMethod PlaytestBots.RunFromCommandLine -quit
public static class PlaytestBots
{
    [MenuItem("Caravans/Run Playtest Bots")]
    public static void RunFromMenu()
    {
        RunBatch(100, null, 100);
    }

    public static void RunFromCommandLine()
    {
        int runs = 100;
        int maxDays = 100;
        string styles = null;
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "-runs" && i + 1 < args.Length)
                int.TryParse(args[i + 1], out runs);
            else if (args[i] == "-maxDays" && i + 1 < args.Length)
                int.TryParse(args[i + 1], out maxDays);
            else if (args[i] == "-styles" && i + 1 < args.Length)
                styles = args[i + 1];
        }

        if (runs < 1)
            runs = 1;
        if (maxDays < 1)
            maxDays = 1;
        RunBatch(runs, styles, maxDays);
    }

    public static void RunBatch(int runsPerStyle, string styleList, int maxDays)
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("Leave Play mode before running playtest bots.");
            return;
        }

        List<PlaytestBot.Style> styles = ParseStyles(styleList);
        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Reports", "Playtest_Dec31_v7"));
        var report = new PlaytestReport(folder);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        int done = 0;
        int total = styles.Count * runsPerStyle;
        for (int s = 0; s < styles.Count; s++)
        {
            for (int n = 0; n < runsPerStyle; n++)
            {
                int seed = 1000 + s * 1000 + n + 1;
                PlaytestRecord record = PlaytestRun.Play(styles[s], seed, maxDays);
                report.Add(record);
                done++;
                if (done == 1 || done % 10 == 0 || done == total)
                    Debug.Log("Playtest bots " + done + "/" + total + " " + record.Style + " seed " + record.Seed + " " + record.End);
            }
        }

        string note = "Wall time: " + clock.Elapsed.TotalSeconds.ToString("0.0") + " seconds.";
        if (clock.Elapsed.TotalMinutes > 70)
            note += " The batch ran longer than an hour.";
        report.WriteSummary(true, runsPerStyle, maxDays, note);
        Debug.Log("Playtest bots wrote " + folder + " in " + clock.Elapsed.TotalMinutes.ToString("0.0") + " minutes.");
    }

    static List<PlaytestBot.Style> ParseStyles(string styleList)
    {
        var styles = new List<PlaytestBot.Style>();
        if (string.IsNullOrEmpty(styleList))
        {
            styles.Add(PlaytestBot.Style.Greedy);
            styles.Add(PlaytestBot.Style.Cautious);
            styles.Add(PlaytestBot.Style.Reckless);
            styles.Add(PlaytestBot.Style.Smuggler);
            styles.Add(PlaytestBot.Style.Sarn);
            styles.Add(PlaytestBot.Style.Planner);
            return styles;
        }

        string[] parts = styleList.Split(',');
        for (int i = 0; i < parts.Length; i++)
        {
            PlaytestBot.Style style;
            if (PlaytestRun.TryStyle(parts[i], out style) && !styles.Contains(style))
                styles.Add(style);
        }

        if (styles.Count == 0)
            styles.Add(PlaytestBot.Style.Greedy);
        return styles;
    }
}
