using System;
using System.IO;
using System.Reflection;
using Caravans.FrontDoor;
using Caravans.Play;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// One still of the play debug overlay. It does not walk the full screenshot set.
public static class DebugPanelShot
{
    const string RunKey = "Caravans.DebugPanelShot";
    const string PhaseKey = "Caravans.DebugPanelShot.Phase";
    const string SandboxKey = "Caravans.DebugPanelShot.SaveDir";
    const string PrevKey = "Caravans.DebugPanelShot.PrevSize";
    const string PrevOk = "Caravans.DebugPanelShot.PrevOk";
    const string BackgroundKey = "Caravans.DebugPanelShot.Background";
    const string BackgroundOk = "Caravans.DebugPanelShot.BackgroundOk";
    const string SteamOffVariable = "CARAVANS_EDITOR_NO_STEAM";
    const string TitleScenePath = "Assets/Scenes/TitleScreen.unity";
    const string FileName = "63_debug_panel.png";
    const string Blurb = "63_debug_panel.png is the debug overlay on the Kharûn market in SampleScene, with the intro skipped. F1 opens it in the Editor and in a development build. The playtest player is built without it.";
    const int Width = 1920;
    const int Height = 1080;

    static bool updateHooked;
    static bool modeHooked;
    static double phaseStart;
    static int keyStep;
    static string pendingFile;
    static long pendingLength;
    static int pendingStable;

    [InitializeOnLoadMethod]
    static void Boot()
    {
        string key = SessionState.GetString(RunKey, "");
        if (key == "enter" || key == "walk" || key == "exit" || key == "done" || key == "abort")
            Hook();
    }

    [MenuItem("Caravans/Capture Debug Panel")]
    public static void Capture()
    {
        Hook();
        if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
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
            Environment.SetEnvironmentVariable(SteamOffVariable, "1");
            if (!SessionState.GetBool(BackgroundOk, false))
            {
                SessionState.SetBool(BackgroundKey, Application.runInBackground);
                SessionState.SetBool(BackgroundOk, true);
            }

            Application.runInBackground = true;
            SessionState.SetBool(PrevOk, false);
            ForceGameView();
            var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(TitleScenePath);
            if (scene == null)
            {
                Fail("TitleScreen scene is missing.");
                return;
            }

            EditorSceneManager.playModeStartScene = scene;
            SessionState.SetString(RunKey, "enter");
            SessionState.SetString(PhaseKey, "title");
            phaseStart = EditorApplication.timeSinceStartup;
            pendingFile = null;
            pendingLength = 0;
            pendingStable = 0;
            keyStep = 0;
            EditorApplication.isPlaying = true;
        }
        catch (Exception error)
        {
            Fail(error.Message);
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
                SaveSlot.DirectoryOverride = folder;
            SessionState.SetString(RunKey, "walk");
            SessionState.SetString(PhaseKey, "title");
            phaseStart = EditorApplication.timeSinceStartup;
            Application.runInBackground = true;
            try
            {
                ForceGameView();
            }
            catch (Exception error)
            {
                Fail(error.Message);
            }

            return;
        }

        if (change != PlayModeStateChange.EnteredEditMode)
            return;

        string key = SessionState.GetString(RunKey, "");
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(TitleScenePath);
        if (key == "exit")
        {
            Begin();
            return;
        }

        if (key == "enter" || key == "walk" || key == "done" || key == "abort")
            Cleanup();
    }

    static void Tick()
    {
        if (SessionState.GetString(RunKey, "") != "walk")
            return;
        if (EditorApplication.isCompiling || !EditorApplication.isPlaying)
        {
            if (!EditorApplication.isPlaying && !EditorApplication.isPlayingOrWillChangePlaymode)
                Fail("Play mode ended before the debug panel capture finished.");
            return;
        }

        EditorApplication.isPaused = false;
        EditorApplication.QueuePlayerLoopUpdate();
        Application.runInBackground = true;
        string phase = SessionState.GetString(PhaseKey, "title");
        if (EditorApplication.timeSinceStartup - phaseStart > 45d)
        {
            Fail("Debug panel capture timed out in " + phase + ".");
            return;
        }

        try
        {
            if (phase == "title")
                WaitTitle();
            else if (phase == "play")
                WaitPlay();
            else if (phase == "press")
                WaitPress();
            else if (phase == "release")
                WaitRelease();
            else if (phase == "close")
                WaitClose();
            else if (phase == "settle")
                WaitSettle();
            else if (phase == "file")
                WaitFile();
        }
        catch (Exception error)
        {
            Fail(error.Message);
        }
    }

    static void WaitTitle()
    {
        if (SceneManager.GetActiveScene().name != Gate.TitleScene)
            return;
        if (UnityEngine.Object.FindAnyObjectByType<TitleScreen>() == null)
            return;
        phaseStart = EditorApplication.timeSinceStartup;
        SessionState.SetString(PhaseKey, "play");
        Gate.ConfirmRun();
    }

    static void WaitPlay()
    {
        if (SceneManager.GetActiveScene().name != Gate.PlayScene)
            return;
        PlayPresenter presenter = UnityEngine.Object.FindAnyObjectByType<PlayPresenter>();
        if (presenter == null)
            return;
        presenter.ShotSkipIntro();
        if (PlayDebugPanel.IsOpen)
        {
            Fail("Debug panel opened before F1.");
            return;
        }

        QueueF1(true);
        phaseStart = EditorApplication.timeSinceStartup;
        SessionState.SetString(PhaseKey, "press");
    }

    static void WaitPress()
    {
        if (!PlayDebugPanel.IsOpen)
            return;
        QueueF1(false);
        keyStep = 0;
        phaseStart = EditorApplication.timeSinceStartup;
        SessionState.SetString(PhaseKey, "release");
    }

    static void WaitRelease()
    {
        keyStep++;
        if (keyStep < 2)
            return;
        QueueF1(true);
        phaseStart = EditorApplication.timeSinceStartup;
        SessionState.SetString(PhaseKey, "close");
    }

    static void WaitClose()
    {
        if (PlayDebugPanel.IsOpen)
            return;
        if (!ClosedPanelLetsPlayThrough())
        {
            Fail("Closed debug panel still takes input.");
            return;
        }

        PlayDebugPanel.OpenForShot();
        if (!PlayDebugPanel.IsOpen)
            return;
        phaseStart = EditorApplication.timeSinceStartup;
        SessionState.SetString(PhaseKey, "settle");
    }

    static bool ClosedPanelLetsPlayThrough()
    {
        PlayDebugPanel panel = UnityEngine.Object.FindAnyObjectByType<PlayDebugPanel>();
        if (panel == null)
            return false;
        Canvas[] canvases = panel.GetComponentsInChildren<Canvas>(true);
        Canvas overlay = null;
        for (int i = 0; i < canvases.Length; i++)
        {
            if (canvases[i] != null && canvases[i].sortingOrder == 200)
                overlay = canvases[i];
        }

        if (overlay == null || overlay.enabled)
            return false;
        GraphicRaycaster raycaster = overlay.GetComponent<GraphicRaycaster>();
        return raycaster != null && !raycaster.enabled;
    }

    static void QueueF1(bool down)
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            keyboard = InputSystem.AddDevice<Keyboard>();
        if (down)
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F1));
        else
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
    }

    static void WaitSettle()
    {
        if (!PlayDebugPanel.IsOpen)
            return;
        if (EditorApplication.timeSinceStartup - phaseStart < 0.8d)
            return;
        Canvas.ForceUpdateCanvases();
        string path = Path.Combine(ProjectRoot(), "Screenshots", FileName);
        if (File.Exists(path))
            File.Delete(path);
        pendingFile = path;
        pendingLength = 0;
        pendingStable = 0;
        ScreenCapture.CaptureScreenshot(path, 1);
        phaseStart = EditorApplication.timeSinceStartup;
        SessionState.SetString(PhaseKey, "file");
    }

    static void WaitFile()
    {
        if (!FileSettled(pendingFile))
            return;
        int width;
        int height;
        if (!ReadPngSize(pendingFile, out width, out height) || width != Width || height != Height)
        {
            if (File.Exists(pendingFile))
                File.Delete(pendingFile);
            Fail("Debug panel shot is " + width + "x" + height + ".");
            return;
        }

        AppendBlurb();
        UnityEngine.Debug.Log("Captured debug panel to Screenshots/" + FileName + ".");
        SessionState.SetString(RunKey, "done");
        EditorApplication.isPlaying = false;
    }

    static void AppendBlurb()
    {
        string index = Path.Combine(ProjectRoot(), "Screenshots", "index.md");
        string text = File.Exists(index) ? File.ReadAllText(index) : "";
        if (text.IndexOf(FileName, StringComparison.Ordinal) >= 0)
            return;
        if (text.Length > 0 && !text.EndsWith("\n", StringComparison.Ordinal))
            text += "\n";
        text += "\n" + Blurb + "\n";
        File.WriteAllText(index, text);
    }

    static void Fail(string message)
    {
        UnityEngine.Debug.LogError("Debug panel capture failed. " + message);
        if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            SessionState.SetString(RunKey, "abort");
            EditorApplication.isPlaying = false;
            return;
        }

        Cleanup();
    }

    static void Cleanup()
    {
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(TitleScenePath);
        EndSaveSandbox();
        RestoreSize();
        RestoreBackground();
        ReleaseSteamOff();
        SessionState.SetString(RunKey, "");
        SessionState.SetString(PhaseKey, "");
        Unhook();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void RestoreSaveSandbox()
    {
        string key = SessionState.GetString(RunKey, "");
        if (key != "enter" && key != "walk")
            return;
        string folder = SessionState.GetString(SandboxKey, "");
        if (string.IsNullOrEmpty(folder))
            return;
        SaveSlot.DirectoryOverride = folder;
    }

    static void BeginSaveSandbox()
    {
        string folder = Path.Combine(Application.temporaryCachePath, "caravans-debug-panel-shot");
        if (Directory.Exists(folder))
            Directory.Delete(folder, true);
        Directory.CreateDirectory(folder);
        SessionState.SetString(SandboxKey, folder);
        SaveSlot.DirectoryOverride = folder;
    }

    static void EndSaveSandbox()
    {
        string folder = SessionState.GetString(SandboxKey, "");
        SaveSlot.DirectoryOverride = null;
        SessionState.SetString(SandboxKey, "");
        if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
            return;
        try
        {
            Directory.Delete(folder, true);
        }
        catch (Exception error)
        {
            UnityEngine.Debug.LogWarning("Debug panel save folder was not removed. " + error.Message);
        }
    }

    static void ReleaseSteamOff()
    {
        if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        Environment.SetEnvironmentVariable(SteamOffVariable, null);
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

    static string ProjectRoot()
    {
        return Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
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
