using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using Caravans.FrontDoor;
using Caravans.Play;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// One menu walks the current review screens and writes 1920x1080 pictures.
public static class UiScreenshots
{
    const string RunKey = "Caravans.UiShots";
    const string OnlyKey = "Caravans.UiShots.Only";
    const string SkipPrepareKey = "Caravans.UiShots.SkipPrepare";
    const string ListKey = "Caravans.UiShots.List";
    const string FolderKey = "Caravans.UiShots.Folder";
    const string SandboxKey = "Caravans.UiShots.SaveDir";
    const string PrevKey = "Caravans.UiShots.PrevSize";
    const string PrevOk = "Caravans.UiShots.PrevOk";
    const string BackgroundKey = "Caravans.UiShots.Background";
    const string BackgroundOk = "Caravans.UiShots.BackgroundOk";
    const string TitleScenePath = "Assets/Scenes/TitleScreen.unity";
    const string ReviewFolder = "Screenshots/Clean_Dec23";
    const string StoreFolder = "Screenshots/Store_Dec22";
    const int Width = 1920;
    const int Height = 1080;
    const double StepSeconds = 40d;
    const string SteamOffVariable = "CARAVANS_EDITOR_NO_STEAM";

    enum Kind { Title, Play, PlayMap }
    enum Phase { WaitTitle, StartRun, WaitPlay, Apply, Settle, Pause, Capture, WaitFile, CloseRun }

    struct Shot
    {
        public string Apply;
        public string File;
        public string Scene;
        public string State;
        public Kind Need;
        public Kind Until;
    }

    static readonly Shot[] Shots =
    {
        ShotOf("title", "title.png", "TitleScreen", "Title screen. Compact wood panel under the tagline, desert around it. NEW GAME, OPTIONS, and EXIT. Options closed.", Kind.Title, Kind.Title),
        ShotOf("market", "market.png", "SampleScene", "Market at Kharûn from a new game. Opening cards closed. Packs empty. The owned thrask sets the pack room.", Kind.Play, Kind.Play),
        ShotOf("tavern-zamath", "tavern_zamath.png", "SampleScene", "Tavern at Zamath. The Zamath location picture is the ground. The entry card is closed. Lothe's Sarn Heirloom sits on the small board.", Kind.Play, Kind.Play),
        ShotOf("gates", "gates.png", "SampleScene", "Gates at Kharûn with a neighbour road lit. The painted map shows the gold trail. The player token follows the owned thrask. Rival tokens keep their fixed looks.", Kind.PlayMap, Kind.PlayMap),
        ShotOf("stables", "stables.png", "SampleScene", "Stables at Kharûn. Your mount is the owned thrask with the player rider. The monthly list shows name, type, price, and Buy.", Kind.Play, Kind.Play),
        ShotOf("road-day", "road_day.png", "SampleScene", "Road from Kharûn to Kaleth, clear day, Dune Sea in view. The owned thrask and rider walk the road. The travel panel shows the route, kit, and packs.", Kind.Play, Kind.Play),
        ShotOf("road-fog", "road_fog.png", "SampleScene", "The same road in fog at full strength. Soft banks fade before their edges.", Kind.Play, Kind.Play),
        ShotOf("road-wind", "road_wind.png", "SampleScene", "The same road in wind. Short sand wisps lift off the dune crests, with a light grain drift.", Kind.Play, Kind.Play),
        ShotOf("road-storm", "road_storm.png", "SampleScene", "The same road inside a sandstorm. The route reads Day and Sandstorm. The owned thrask and rider stay on the road.", Kind.Play, Kind.Play),
        ShotOf("road-night", "road_night.png", "SampleScene", "The same road at night, clear weather. The painted night sky is up. The owned thrask and rider walk the road.", Kind.Play, Kind.Play),
        ShotOf("event-card", "event_card.png", "SampleScene", "An event card open on the road. The title, the scene, and the choices are visible.", Kind.Play, Kind.Play),
        ShotOf("event-card-long", "event_card_1920.png", "SampleScene", "The longest event card at 1920x1080. The full scene text and every choice sit on the wood face.", Kind.Play, Kind.Play),
        ShotOf("event-card-agent", "event_card_agent.png", "SampleScene", "An event card with a choice free through a hired agent.", Kind.Play, Kind.Play),
        ShotOf("event-card-agent-open", "event_card_agent_open.png", "SampleScene", "An event card with an agent tag and no agent hired.", Kind.Play, Kind.Play),
        ShotOf("tavern-agent-hire", "tavern_agent_hire.png", "SampleScene", "A tavern showing an agent for hire.", Kind.Play, Kind.Play),
    };

    static readonly Shot[] StoreShots =
    {
        ShotOf("store-market-buy", "store_01_market_buy.png", "SampleScene", "Kharûn market, a shop row selected, the trade strip ready to buy, caravan partly loaded.", Kind.Play, Kind.Play),
        ShotOf("store-market-sell", "store_02_market_sell.png", "SampleScene", "Draven market, a caravan row selected, ready to sell.", Kind.Play, Kind.Play),
        ShotOf("store-living-lumber", "store_03_market_living_lumber.png", "SampleScene", "Zamath market, Living Lumber selected.", Kind.Play, Kind.Play),
        ShotOf("store-tavern-agents", "store_04_tavern_agents.png", "SampleScene", "Kharûn tavern hire board, entry card closed.", Kind.Play, Kind.Play),
        ShotOf("store-tavern-rumours", "store_05_tavern_rumours.png", "SampleScene", "Kharûn tavern rumours board, entry card closed.", Kind.Play, Kind.Play),
        ShotOf("store-gates-route", "store_06_gates_route.png", "SampleScene", "Kharûn Gates, a neighbour road lit, rival tokens on the map.", Kind.PlayMap, Kind.PlayMap),
        ShotOf("store-road-day-riders", "store_07_road_day_riders.png", "SampleScene", "Day road, the owned thrask with its rider.", Kind.Play, Kind.Play),
        ShotOf("store-rival-pass", "store_08_rival_pass.png", "SampleScene", "Rival passing, fully faded in, facing its way of travel.", Kind.Play, Kind.Play),
        ShotOf("store-stables", "store_09_stables.png", "SampleScene", "Kharûn Stables, the owned thrask and the monthly list.", Kind.Play, Kind.Play),
    };

    static bool updateHooked;
    static bool modeHooked;
    static int step;
    static Phase phase;
    static double stepStart;
    static int anchorFrame;
    static string pendingFile;
    static long pendingLength;
    static int pendingStable;
    static bool runStarted;

    [InitializeOnLoadMethod]
    static void Boot()
    {
        string key = SessionState.GetString(RunKey, "");
        if (key == "enter" || key == "walk" || key == "exit" || key == "done")
            Hook();
    }

    [MenuItem("Caravans/Capture UI Screenshots")]
    static void Capture()
    {
        CaptureSubset("");
    }

    // only is a comma-separated list of shot names or file names from the review list.
    public static void CaptureSubset(string only)
    {
        SessionState.SetString(ListKey, "");
        SessionState.SetString(FolderKey, ReviewFolder);
        SessionState.SetBool(SkipPrepareKey, true);
        Directory.CreateDirectory(Path.Combine(ProjectRoot(), ReviewFolder));
        BeginCaptureRun(only ?? "");
    }

    [MenuItem("Caravans/Store/Capture Store Screenshots")]
    public static void CaptureStore()
    {
        CaptureStoreSubset("");
    }

    public static void CaptureStoreSubset(string only)
    {
        SessionState.SetString(ListKey, "store");
        SessionState.SetString(FolderKey, StoreFolder);
        SessionState.SetBool(SkipPrepareKey, true);
        Directory.CreateDirectory(Path.Combine(ProjectRoot(), StoreFolder));
        BeginCaptureRun(only ?? "");
    }

    static bool StoreList
    {
        get { return SessionState.GetString(ListKey, "") == "store"; }
    }

    static Shot[] ActiveShots()
    {
        return StoreList ? StoreShots : Shots;
    }

    static void BeginCaptureRun(string only)
    {
        Hook();
        string key = SessionState.GetString(RunKey, "");
        if (key == "enter" || key == "walk" || key == "exit")
        {
            UnityEngine.Debug.LogError("UI screenshot capture is already running.");
            return;
        }

        SessionState.SetString(OnlyKey, only ?? "");
        if (EditorApplication.isPlaying)
        {
            SessionState.SetString(RunKey, "exit");
            EditorApplication.isPlaying = false;
            return;
        }

        Begin();
    }

    static void Begin()
    {
        try
        {
            BeginSaveSandbox();
            step = 0;
            phase = Phase.WaitTitle;
            runStarted = false;
            SessionState.SetString(RunKey, "enter");
            SessionState.SetBool(PrevOk, false);
            ForceGameView();
            var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(TitleScenePath);
            if (scene == null)
            {
                Abort("TitleScreen scene is missing.");
                return;
            }

            EditorSceneManager.playModeStartScene = scene;
            Environment.SetEnvironmentVariable(SteamOffVariable, "1");
            EditorApplication.isPlaying = true;
        }
        catch (Exception error)
        {
            Abort(error.Message);
        }
    }

    static void Hook()
    {
        if (!updateHooked)
        {
            EditorApplication.update += Tick;
            updateHooked = true;
        }

        if (!modeHooked)
        {
            EditorApplication.playModeStateChanged += OnMode;
            modeHooked = true;
        }
    }

    static void Unhook()
    {
        if (updateHooked)
        {
            EditorApplication.update -= Tick;
            updateHooked = false;
        }

        if (modeHooked)
        {
            EditorApplication.playModeStateChanged -= OnMode;
            modeHooked = false;
        }
    }

    static void OnMode(PlayModeStateChange change)
    {
        if (change == PlayModeStateChange.EnteredPlayMode)
        {
            if (SessionState.GetString(RunKey, "") != "enter")
                return;
            string folder = SessionState.GetString(SandboxKey, "");
            if (!string.IsNullOrEmpty(folder))
            {
                SaveSlot.DirectoryOverride = folder;
                SaveSlot.FileNameOverride = SaveSlot.CaptureFileName;
            }

            SessionState.SetString(RunKey, "walk");
            step = 0;
            phase = Phase.WaitTitle;
            runStarted = false;
            stepStart = EditorApplication.timeSinceStartup;
            if (!SessionState.GetBool(BackgroundOk, false))
            {
                SessionState.SetBool(BackgroundKey, Application.runInBackground);
                SessionState.SetBool(BackgroundOk, true);
            }

            Application.runInBackground = true;
            try
            {
                ForceGameView();
            }
            catch (Exception error)
            {
                Abort(error.Message);
            }

            return;
        }

        if (change != PlayModeStateChange.EnteredEditMode)
            return;

        HoverTooltip.SuppressPointer = false;
        Time.timeScale = 1f;

        string key = SessionState.GetString(RunKey, "");
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(TitleScenePath);
        if (key == "exit")
        {
            EndSaveSandbox();
            Begin();
            return;
        }

        EndSaveSandbox();
        ReleaseSteamOff();

        if (SessionState.GetBool(PrevOk, false))
            RestoreSize();
        SessionState.SetString(RunKey, "");
        Unhook();
    }

    static void Tick()
    {
        string key = SessionState.GetString(RunKey, "");
        if (key != "walk")
            return;
        if (EditorApplication.isCompiling || !EditorApplication.isPlaying)
        {
            if (!EditorApplication.isPlaying && !EditorApplication.isPlayingOrWillChangePlaymode)
                Abort("Play mode ended before the capture finished.");
            return;
        }

        EditorApplication.isPaused = false;
        EditorApplication.QueuePlayerLoopUpdate();
        try
        {
            Advance();
        }
        catch (Exception error)
        {
            Abort(error.Message);
        }
    }

    static void Advance()
    {
        SkipUnlisted();
        if (step >= ActiveShots().Length)
        {
            Finish();
            return;
        }

        Shot shot = ActiveShots()[step];
        if (phase == Phase.WaitTitle)
        {
            if (TimedOut(shot))
                return;
            if (!Ready(Kind.Title) || !FadeIdle())
                return;
            if (shot.Need == Kind.Title)
            {
                phase = Phase.Apply;
            }
            else
            {
                phase = Phase.StartRun;
            }
        }

        if (phase == Phase.StartRun)
        {
            SaveSlot.Clear();
            Gate.ConfirmRun();
            runStarted = true;
            phase = Phase.WaitPlay;
            stepStart = EditorApplication.timeSinceStartup;
            return;
        }

        if (phase == Phase.WaitPlay)
        {
            if (TimedOut(shot))
                return;
            if (!Ready(shot.Need) || !FadeIdle())
                return;
            PlayPresenter play = UnityEngine.Object.FindAnyObjectByType<PlayPresenter>();
            if (play == null)
                return;
            play.ShotCloseOpeningCards();
            if (!play.ShotCardsClear)
                return;
            phase = Phase.Apply;
            stepStart = EditorApplication.timeSinceStartup;
        }

        if (phase == Phase.Apply)
        {
            if (!DoApply(shot))
            {
                if (WaitsForRoad(shot) || shot.Need != Kind.Title)
                {
                    TimedOut(shot);
                    return;
                }

                Abort("Could not apply " + shot.Apply + " in " + SceneManager.GetActiveScene().name + ".");
                return;
            }

            phase = Phase.Settle;
            anchorFrame = -1;
            stepStart = EditorApplication.timeSinceStartup;
        }

        if (phase == Phase.Settle)
        {
            if (TimedOut(shot))
                return;
            if (!Ready(shot.Until) || !FadeIdle())
            {
                anchorFrame = -1;
                return;
            }

            if (shot.Need != Kind.Title)
            {
                PlayPresenter play = UnityEngine.Object.FindAnyObjectByType<PlayPresenter>();
                if (play == null || !play.ShotCardsClear)
                {
                    anchorFrame = -1;
                    return;
                }
            }

            if (anchorFrame < 0)
                anchorFrame = Time.frameCount;
            if (Time.frameCount < anchorFrame + 4)
                return;
            phase = Phase.Pause;
            anchorFrame = Time.frameCount;
        }

        if (phase == Phase.Pause)
        {
            PauseCapture(shot);
            if (Time.frameCount < anchorFrame + 2)
                return;
            phase = Phase.Capture;
        }

        if (phase == Phase.Capture)
        {
            BeginCapture(shot.File);
            phase = Phase.WaitFile;
            anchorFrame = Time.frameCount;
            pendingLength = -1;
            pendingStable = 0;
        }

        if (phase == Phase.WaitFile)
        {
            if (Time.frameCount > anchorFrame + 240)
            {
                Abort("Screenshot was not written: " + pendingFile + ".");
                return;
            }

            if (!FileSettled(pendingFile))
                return;
            int w;
            int h;
            if (!ReadPngSize(pendingFile, out w, out h) || w != Width || h != Height)
            {
                Abort("Picture " + shot.File + " is " + w + "x" + h
                    + " with the game view at " + Screen.width + "x" + Screen.height
                    + ". Expected " + Width + "x" + Height + ".");
                return;
            }

            phase = Phase.CloseRun;
        }

        if (phase == Phase.CloseRun)
        {
            ReleaseCapture(shot);
            if (runStarted && shot.Need != Kind.Title)
            {
                Gate.ReturnToTitle();
                runStarted = false;
                Next();
                return;
            }

            Next();
        }
    }

    static void SkipUnlisted()
    {
        while (step < ActiveShots().Length && !Listed(ActiveShots()[step]))
            step++;
    }

    static void Next()
    {
        step++;
        phase = Phase.WaitTitle;
        stepStart = EditorApplication.timeSinceStartup;
        anchorFrame = -1;
        runStarted = false;
        SkipUnlisted();
        if (step >= ActiveShots().Length)
            Finish();
    }

    static bool WaitsForRoad(Shot shot)
    {
        return shot.Apply == "road-day" || shot.Apply == "road-storm" || shot.Apply == "road-night"
            || shot.Apply == "event-card"
            || shot.Apply == "event-card-agent"
            || shot.Apply == "event-card-agent-open"
            || shot.Apply == "store-road-day-riders" || shot.Apply == "store-rival-pass";
    }

    static bool TimedOut(Shot shot)
    {
        double budget = WaitsForRoad(shot) ? 90d : StepSeconds;
        if (EditorApplication.timeSinceStartup - stepStart < budget)
            return false;
        Abort("Timed out on " + shot.Apply + " in " + SceneManager.GetActiveScene().name + ".");
        return true;
    }

    static void Finish()
    {
        Shot[] shots = ActiveShots();
        int count = 0;
        for (int i = 0; i < shots.Length; i++)
        {
            if (!string.IsNullOrEmpty(shots[i].File) && Listed(shots[i]))
                count++;
        }

        if (!StoreList)
            WriteIndex();
        string folder = StoreList ? StoreFolder + "/." : ReviewFolder + "/.";
        UnityEngine.Debug.Log("Captured " + count + " screenshots to " + folder);
        SessionState.SetString(OnlyKey, "");
        SessionState.SetBool(SkipPrepareKey, false);
        SessionState.SetString(ListKey, "");
        SessionState.SetString(FolderKey, "");
        SessionState.SetString(RunKey, "done");
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(TitleScenePath);
        Time.timeScale = 1f;
        RestoreBackground();
        RestoreSize();
        if (EditorApplication.isPlaying)
            EditorApplication.isPlaying = false;
    }

    static void Abort(string reason)
    {
        UnityEngine.Debug.LogError("UI screenshot capture failed. " + reason);
        SessionState.SetString(OnlyKey, "");
        SessionState.SetBool(SkipPrepareKey, false);
        SessionState.SetString(ListKey, "");
        SessionState.SetString(FolderKey, "");
        SessionState.SetString(RunKey, "");
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(TitleScenePath);
        Time.timeScale = 1f;
        RestoreBackground();
        RestoreSize();
        if (EditorApplication.isPlaying)
            EditorApplication.isPlaying = false;
        else
        {
            EndSaveSandbox();
            ReleaseSteamOff();
        }
    }

    static void ReleaseSteamOff()
    {
        if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        Environment.SetEnvironmentVariable(SteamOffVariable, null);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void RestoreSaveSandbox()
    {
        string phaseName = SessionState.GetString(RunKey, "");
        if (phaseName != "enter" && phaseName != "walk" && phaseName != "exit")
            return;
        string folder = SessionState.GetString(SandboxKey, "");
        if (string.IsNullOrEmpty(folder))
            return;
        SaveSlot.DirectoryOverride = folder;
        SaveSlot.FileNameOverride = SaveSlot.CaptureFileName;
    }

    static void BeginSaveSandbox()
    {
        string folder = Path.Combine(Application.temporaryCachePath, "caravans-ui-shots");
        if (Directory.Exists(folder))
            Directory.Delete(folder, true);
        Directory.CreateDirectory(folder);
        SessionState.SetString(SandboxKey, folder);
        SaveSlot.DirectoryOverride = folder;
        SaveSlot.FileNameOverride = SaveSlot.CaptureFileName;
    }

    static void EndSaveSandbox()
    {
        string folder = SessionState.GetString(SandboxKey, "");
        SaveSlot.DirectoryOverride = null;
        SaveSlot.FileNameOverride = null;
        SessionState.SetString(SandboxKey, "");
        if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
            return;
        try
        {
            Directory.Delete(folder, true);
        }
        catch (Exception error)
        {
            UnityEngine.Debug.LogWarning("UI screenshot save folder was not removed. " + error.Message);
        }
    }

    static bool DoApply(Shot shot)
    {
        if (shot.Apply == "title")
            return TitleShot();
        PlayPresenter play = UnityEngine.Object.FindAnyObjectByType<PlayPresenter>();
        return play != null && play.Shot(shot.Apply);
    }

    static bool TitleShot()
    {
        TitleScreen title = UnityEngine.Object.FindAnyObjectByType<TitleScreen>();
        if (title == null || !title.ShotReady)
            return false;
        title.ShotOptions(false);
        title.ShotSaveState(false);
        title.ShotConfirm(false);
        return true;
    }

    static void PauseCapture(Shot shot)
    {
        Time.timeScale = 0f;
        if (shot.Need == Kind.Title)
            return;
        PlayPresenter play = UnityEngine.Object.FindAnyObjectByType<PlayPresenter>();
        if (play != null)
            play.ShotPauseCapture();
    }

    static void ReleaseCapture(Shot shot)
    {
        Time.timeScale = 1f;
        if (shot.Need == Kind.Title)
            return;
        PlayPresenter play = UnityEngine.Object.FindAnyObjectByType<PlayPresenter>();
        if (play != null)
            play.ShotReleaseCapture();
    }

    static bool Ready(Kind kind)
    {
        if (!FadeIdle())
            return false;
        string scene = SceneManager.GetActiveScene().name;
        switch (kind)
        {
            case Kind.Title:
                TitleScreen title = UnityEngine.Object.FindAnyObjectByType<TitleScreen>();
                return title != null && title.ShotReady && scene == Gate.TitleScene;
            case Kind.Play:
                return scene == Gate.PlayScene && UnityEngine.Object.FindAnyObjectByType<PlayPresenter>() != null;
            case Kind.PlayMap:
                PlayPresenter play = UnityEngine.Object.FindAnyObjectByType<PlayPresenter>();
                return scene == Gate.PlayScene && play != null && play.ShotMapReady;
            default:
                return false;
        }
    }

    static bool FadeIdle()
    {
        StormDirector[] storms = UnityEngine.Object.FindObjectsByType<StormDirector>(FindObjectsInactive.Exclude);
        if (storms == null || storms.Length == 0)
            return false;
        for (int i = 0; i < storms.Length; i++)
        {
            if (storms[i] != null && storms[i].ShotFadeIdle)
                return true;
        }

        return false;
    }

    static void BeginCapture(string file)
    {
        string path = PicturePath(file);
        string folder = Path.GetFullPath(Folder());
        string full = Path.GetFullPath(path);
        if (!full.StartsWith(folder, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Screenshot path left the run folder.");
        if (File.Exists(path))
            File.Delete(path);
        pendingFile = path;
        ScreenCapture.CaptureScreenshot(path, 1);
    }

    static bool FileSettled(string path)
    {
        if (string.IsNullOrEmpty(path) || !File.Exists(path))
            return false;
        long length;
        try
        {
            length = new FileInfo(path).Length;
        }
        catch (IOException)
        {
            return false;
        }

        if (length < 24)
            return false;
        if (length == pendingLength)
            pendingStable++;
        else
        {
            pendingLength = length;
            pendingStable = 0;
        }

        return pendingStable >= 2;
    }

    static bool ReadPngSize(string path, out int width, out int height)
    {
        width = 0;
        height = 0;
        byte[] header = new byte[24];
        using (FileStream stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        {
            if (stream.Read(header, 0, header.Length) < header.Length)
                return false;
        }

        if (header[0] != 137 || header[1] != 80 || header[2] != 78 || header[3] != 71)
            return false;
        width = (header[16] << 24) | (header[17] << 16) | (header[18] << 8) | header[19];
        height = (header[20] << 24) | (header[21] << 16) | (header[22] << 8) | header[23];
        return true;
    }

    static bool Listed(Shot shot)
    {
        string only = SessionState.GetString(OnlyKey, "");
        if (string.IsNullOrEmpty(only))
            return true;
        string[] names = only.Split(',');
        for (int i = 0; i < names.Length; i++)
        {
            string name = names[i].Trim();
            if (name.Length == 0)
                continue;
            if (string.Equals(name, shot.Apply, StringComparison.OrdinalIgnoreCase))
                return true;
            if (string.Equals(name, shot.File, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    static void WriteIndex()
    {
        var text = new StringBuilder();
        text.Append("# UI screenshots\n\nCaptured ");
        text.Append(DateTime.Now.ToString("yyyy-MM-dd"));
        text.Append(" at commit ");
        text.Append(CommitLine());
        text.Append(".\n\n| File | Scene | State |\n| --- | --- | --- |\n");
        Shot[] shots = ActiveShots();
        for (int i = 0; i < shots.Length; i++)
        {
            Shot shot = shots[i];
            if (string.IsNullOrEmpty(shot.File))
                continue;
            text.Append("| ");
            text.Append(shot.File);
            text.Append(" | ");
            text.Append(shot.Scene);
            text.Append(" | ");
            text.Append(shot.State);
            text.Append(" |\n");
        }

        File.WriteAllText(Path.Combine(Folder(), "index.md"), text.ToString());
    }

    static string CommitLine()
    {
        string root = ProjectRoot();
        string hash = Git(root, "rev-parse --short HEAD");
        if (string.IsNullOrEmpty(hash))
            return "unknown";
        string dirty = Git(root, "status --porcelain");
        if (!string.IsNullOrEmpty(dirty))
            return hash + " (working tree)";
        return hash;
    }

    static string Git(string root, string args)
    {
        try
        {
            var start = new ProcessStartInfo();
            start.FileName = "git";
            start.Arguments = "-C \"" + root + "\" " + args;
            start.UseShellExecute = false;
            start.RedirectStandardOutput = true;
            start.CreateNoWindow = true;
            using (Process process = Process.Start(start))
            {
                if (process == null)
                    return "";
                string output = process.StandardOutput.ReadToEnd();
                if (!process.WaitForExit(5000))
                    return "";
                if (process.ExitCode != 0)
                    return "";
                return output.Trim();
            }
        }
        catch (Exception)
        {
            return "";
        }
    }

    static string Folder()
    {
        string rel = SessionState.GetString(FolderKey, "");
        if (string.IsNullOrEmpty(rel))
            rel = ReviewFolder;
        return Path.Combine(ProjectRoot(), rel);
    }

    static string PicturePath(string file)
    {
        return Path.Combine(Folder(), file);
    }

    static string ProjectRoot()
    {
        return Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
    }

    static Shot ShotOf(string apply, string file, string scene, string state, Kind need, Kind until)
    {
        Shot shot;
        shot.Apply = apply;
        shot.File = file;
        shot.Scene = scene;
        shot.State = state;
        shot.Need = need;
        shot.Until = until;
        return shot;
    }

    static void ForceGameView()
    {
        EditorWindow view = GameView();
        int current = SelectedSize(view);
        int target = FindOrAddSize(view);
        if (!SessionState.GetBool(PrevOk, false))
        {
            SessionState.SetInt(PrevKey, current);
            SessionState.SetBool(PrevOk, true);
        }

        SelectSize(view, target);
        view.Repaint();
    }

    static void RestoreSize()
    {
        if (!SessionState.GetBool(PrevOk, false))
            return;
        try
        {
            SelectSize(GameView(), SessionState.GetInt(PrevKey, 0));
        }
        catch (Exception)
        {
        }

        SessionState.SetBool(PrevOk, false);
    }

    static void RestoreBackground()
    {
        if (!SessionState.GetBool(BackgroundOk, false))
            return;
        Application.runInBackground = SessionState.GetBool(BackgroundKey, false);
        SessionState.SetBool(BackgroundOk, false);
    }

    static EditorWindow GameView()
    {
        Type type = typeof(Editor).Assembly.GetType("UnityEditor.GameView");
        if (type == null)
            throw new InvalidOperationException("Game view type is missing.");
        return EditorWindow.GetWindow(type);
    }

    static int SelectedSize(EditorWindow view)
    {
        PropertyInfo property = FindProperty(view.GetType(), "selectedSizeIndex");
        if (property == null)
            throw new InvalidOperationException("Game view selectedSizeIndex is missing.");
        return (int)property.GetValue(view, null);
    }

    static void SelectSize(EditorWindow view, int index)
    {
        PropertyInfo property = FindProperty(view.GetType(), "selectedSizeIndex");
        if (property != null && property.CanWrite)
            property.SetValue(view, index, null);
        MethodInfo callback = view.GetType().GetMethod(
            "SizeSelectionCallback",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (callback != null)
            callback.Invoke(view, new object[] { index, null });
    }

    static int FindOrAddSize(EditorWindow view)
    {
        object sizes = SizesInstance();
        object group = CurrentGroup(sizes, view);
        MethodInfo getSize = group.GetType().GetMethod("GetGameViewSize");
        MethodInfo totalMethod = group.GetType().GetMethod("GetTotalCount");
        if (getSize == null || totalMethod == null)
            throw new InvalidOperationException("Game view size group is missing its lookup.");
        int total = (int)totalMethod.Invoke(group, null);
        for (int i = 0; i < total; i++)
        {
            object size = getSize.Invoke(group, new object[] { i });
            int w;
            int h;
            string kind;
            ReadSize(size, out w, out h, out kind);
            if (kind == "FixedResolution" && w == Width && h == Height)
                return i;
        }

        Type sizeType = typeof(Editor).Assembly.GetType("UnityEditor.GameViewSize");
        Type enumType = typeof(Editor).Assembly.GetType("UnityEditor.GameViewSizeType");
        if (sizeType == null || enumType == null)
            throw new InvalidOperationException("Game view size type is missing.");
        object fixedResolution = Enum.Parse(enumType, "FixedResolution");
        ConstructorInfo ctor = sizeType.GetConstructor(new[] { enumType, typeof(int), typeof(int), typeof(string) });
        if (ctor == null)
            throw new InvalidOperationException("Game view size constructor is missing.");
        object custom = ctor.Invoke(new object[] { fixedResolution, Width, Height, "1920x1080" });
        MethodInfo add = group.GetType().GetMethod("AddCustomSize");
        if (add == null)
            throw new InvalidOperationException("Game view AddCustomSize is missing.");
        add.Invoke(group, new object[] { custom });
        return (int)totalMethod.Invoke(group, null) - 1;
    }

    static void ReadSize(object size, out int width, out int height, out string kind)
    {
        Type type = size.GetType();
        width = (int)type.GetProperty("width").GetValue(size, null);
        height = (int)type.GetProperty("height").GetValue(size, null);
        kind = type.GetProperty("sizeType").GetValue(size, null).ToString();
    }

    static object SizesInstance()
    {
        Type sizesType = typeof(Editor).Assembly.GetType("UnityEditor.GameViewSizes");
        if (sizesType == null)
            throw new InvalidOperationException("GameViewSizes is missing.");
        Type singleton = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
        PropertyInfo instance = singleton.GetProperty("instance", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
        if (instance == null)
            throw new InvalidOperationException("GameViewSizes instance is missing.");
        return instance.GetValue(null, null);
    }

    static object CurrentGroup(object sizes, EditorWindow view)
    {
        object groupType = null;
        PropertyInfo current = FindProperty(view.GetType(), "currentSizeGroupType");
        if (current != null)
        {
            MethodInfo getter = current.GetGetMethod(true);
            groupType = getter.IsStatic ? current.GetValue(null, null) : current.GetValue(view, null);
        }

        if (groupType == null)
        {
            PropertyInfo onSizes = sizes.GetType().GetProperty(
                "currentGroupType",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (onSizes != null)
                groupType = onSizes.GetValue(sizes, null);
        }

        if (groupType == null)
            throw new InvalidOperationException("Game view size group is missing.");
        MethodInfo getGroup = sizes.GetType().GetMethod("GetGroup");
        if (getGroup == null)
            throw new InvalidOperationException("GameViewSizes.GetGroup is missing.");
        return getGroup.Invoke(sizes, new object[] { groupType });
    }

    static PropertyInfo FindProperty(Type type, string name)
    {
        BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
        while (type != null)
        {
            PropertyInfo property = type.GetProperty(name, flags);
            if (property != null)
                return property;
            type = type.BaseType;
        }

        return null;
    }
}
