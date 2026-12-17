using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using YG.EditorScr.BuildModify;

public sealed class CrazyGamesWebBuild : IProcessSceneWithReport
{
    private const string CrazyGamesDefine = "CURSED_CRAZYGAMES";
    public int callbackOrder => 0;

    [MenuItem("Tools/Cursed Academy/Build CrazyGames WebGL")]
    private static void BuildFromMenu()
    {
        string parent = EditorUtility.OpenFolderPanel("Choose CrazyGames output folder", "", "");
        if (!string.IsNullOrEmpty(parent))
            Build(Path.Combine(parent, "CursedAcademy-CrazyGames-" + DateTime.Now.ToString("yyyyMMdd-HHmmss")));
    }

    public static void BuildFromCommandLine()
    {
        string[] args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "-crazyOutput");
        if (index < 0 || index == args.Length - 1)
            throw new BuildFailedException("Specify -crazyOutput followed by a new output directory.");

        Build(args[index + 1]);
    }

    private static void Build(string output)
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            throw new BuildFailedException("Switch Unity's active build target to WebGL first.");

        output = Path.GetFullPath(output);
        if (Directory.Exists(output) || File.Exists(output))
            throw new BuildFailedException($"Choose a new output path: {output}");

        string originalTemplate = PlayerSettings.WebGL.template;
        var compression = PlayerSettings.WebGL.compressionFormat;
        bool fallback = PlayerSettings.WebGL.decompressionFallback;
        try
        {
            ProcessBuild.BuildingCrazyGames = true;
            PlayerSettings.WebGL.template = "PROJECT:CrazyGames";

            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = false;
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled)
                    .Select(scene => scene.path).ToArray(),
                locationPathName = output,
                target = BuildTarget.WebGL,
                extraScriptingDefines = new[] { CrazyGamesDefine },
                options = BuildOptions.StrictMode
            });

            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"CrazyGames build: {report.summary.result}");

            string indexPath = Path.Combine(output, "index.html");
            string html = File.ReadAllText(indexPath);
            if (!html.Contains("crazygames-sdk-v3.js") || !html.Contains("unity-canvas") ||
                html.Contains("/sdk.js") || html.Contains("YaGames.init"))
                throw new BuildFailedException("Unexpected CrazyGames WebGL entry point.");

            var files = new DirectoryInfo(output).GetFiles("*", SearchOption.AllDirectories);
            long bytes = files.Sum(file => file.Length);
            Debug.Log($"CrazyGames folder {output} ({files.Length} files, {bytes / 1e6:F1} MB)");
            if (files.Length > 1500 || bytes > 250000000)
                throw new BuildFailedException("CrazyGames package exceeds the total size or file count limit.");
            if (bytes > 20000000)
                Debug.LogWarning("Verify download before gameplayStart in Preview (50 MB maximum, 20 MB for mobile homepage).");
        }
        finally
        {
            PlayerSettings.WebGL.compressionFormat = compression;
            PlayerSettings.WebGL.decompressionFallback = fallback;
            PlayerSettings.WebGL.template = originalTemplate;
            ProcessBuild.BuildingCrazyGames = false;
        }
    }

    public void OnProcessScene(Scene scene, BuildReport report)
    {
        if (!ProcessBuild.BuildingCrazyGames || report == null)
            return;

        string buttonName = scene.name switch
        {
            "Menu" => "Liderbords",
            "TestGameScene" => "Liderbord",
            _ => null
        };

        if (buttonName == null)
            return;

        Button[] matches = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Button>(true))
            .Where(button => button.name == buttonName)
            .ToArray();

        if (matches.Length != 1)
            throw new BuildFailedException($"Expected one leaderboard button in {scene.path}.");

        matches[0].gameObject.SetActive(false);
    }
}
