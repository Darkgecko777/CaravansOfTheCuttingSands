using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.WindowsStandalone;
using UnityEngine;

// Caravans/Build Windows writes the upload player and a root steam_appid.txt of 4765690
// so a double-click starts while Steam is running. Copies in subfolders are removed.
// The Steam upload excludes the file.
// Caravans/Build Windows (Dev, F1 debug) writes a development player to Builds/WindowsDev.
public static class WindowsPlayerBuild
{
    const string Company = "Uncanny Mercantile";
    const string Product = "Caravans of the Cutting Sands";
    const string AppIdText = "4765690";

    [MenuItem("Caravans/Build Windows")]
    public static void Build()
    {
        BuildPlayer("Windows", BuildOptions.None);
    }

    [MenuItem("Caravans/Build Windows (Dev, F1 debug)")]
    public static void BuildDev()
    {
        BuildPlayer("WindowsDev", BuildOptions.Development);
    }

    static void BuildPlayer(string folderName, BuildOptions options)
    {
        if (EditorApplication.isPlaying)
        {
            Fail("Leave Play mode before building.");
            return;
        }

        if (PlayerSettings.productName != Product)
        {
            Fail("productName must stay " + Product + ".");
            return;
        }

        if (PlayerSettings.companyName != Company)
        {
            PlayerSettings.companyName = Company;
            AssetDatabase.SaveAssets();
        }

        string[] scenes = EnabledScenes();
        if (scenes.Length < 2
            || !scenes[0].EndsWith("TitleScreen.unity")
            || !scenes[1].EndsWith("SampleScene.unity"))
        {
            Fail("Build settings must enable TitleScreen, then SampleScene (TravelRoad and other scenes may follow).");
            return;
        }

        string project = Path.GetDirectoryName(Application.dataPath);
        string folder = Path.Combine(project, "Builds", folderName);
        Directory.CreateDirectory(folder);
        string exe = Path.Combine(folder, Product + ".exe");
        bool previousPdb = UserBuildSettings.copyPDBFiles;
        UserBuildSettings.copyPDBFiles = false;
        BuildReport report = null;
        try
        {
            report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = exe,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = options
            });
        }
        finally
        {
            UserBuildSettings.copyPDBFiles = previousPdb;
            RemoveNestedAppIds(folder);
        }

        if (report == null || report.summary.result != BuildResult.Succeeded)
        {
            string result = report == null ? "no report" : report.summary.result.ToString();
            Fail("Windows build failed (" + result + ").");
            return;
        }

        WriteLocalAppId(folder);
        string problem = LocalAppIdProblem(folder);
        if (problem != null)
        {
            Fail(problem);
            return;
        }

        Debug.Log("Windows player written to " + exe);
    }

    static string[] EnabledScenes()
    {
        var scenes = new System.Collections.Generic.List<string>();
        EditorBuildSettingsScene[] listed = EditorBuildSettings.scenes;
        for (int i = 0; i < listed.Length; i++)
        {
            if (listed[i].enabled)
                scenes.Add(listed[i].path);
        }

        return scenes.ToArray();
    }

    static void WriteLocalAppId(string folder)
    {
        string path = Path.Combine(folder, "steam_appid.txt");
        File.WriteAllBytes(path, System.Text.Encoding.ASCII.GetBytes(AppIdText));
    }

    static string LocalAppIdProblem(string folder)
    {
        string root = Path.Combine(folder, "steam_appid.txt");
        string written = File.Exists(root) ? File.ReadAllText(root) : "";
        if (written != AppIdText)
            return "steam_appid.txt in the player folder must be exactly 4765690.";

        string rootFull = Path.GetFullPath(root);
        string[] found = Directory.GetFiles(folder, "steam_appid.txt", SearchOption.AllDirectories);
        for (int i = 0; i < found.Length; i++)
        {
            if (!string.Equals(Path.GetFullPath(found[i]), rootFull, System.StringComparison.OrdinalIgnoreCase))
                return "steam_appid.txt is still in a player subfolder.";
        }

        return null;
    }

    static void RemoveNestedAppIds(string folder)
    {
        if (!Directory.Exists(folder))
            return;
        string root = Path.GetFullPath(Path.Combine(folder, "steam_appid.txt"));
        string[] found = Directory.GetFiles(folder, "steam_appid.txt", SearchOption.AllDirectories);
        for (int i = 0; i < found.Length; i++)
        {
            if (string.Equals(Path.GetFullPath(found[i]), root, System.StringComparison.OrdinalIgnoreCase))
                continue;
            Debug.LogWarning("Removing steam_appid.txt from a player subfolder: " + found[i]);
            File.Delete(found[i]);
        }
    }

    static void Fail(string message)
    {
        Debug.LogError(message);
        EditorUtility.DisplayDialog("Caravans/Build Windows", message, "OK");
    }
}
