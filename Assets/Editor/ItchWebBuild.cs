using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using YG.EditorScr.BuildModify;

public sealed class ItchWebBuild : IProcessSceneWithReport
{
    private const string ItchDefine = "CURSED_ITCH";
    private const string ViewportStyle =
        "<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">\n" +
        "<style>html,body{height:100%;overflow:hidden;background:#121319}" +
        "body{display:grid;place-items:center}" +
        "#unity-canvas{position:static!important;width:min(100vw,177.78vh)!important;" +
        "height:min(100vh,56.25vw)!important}</style>\n";

    public int callbackOrder => 0;

    [MenuItem("Tools/Cursed Academy/Build itch.io WebGL")]
    private static void BuildFromMenu()
    {
        string parent = EditorUtility.OpenFolderPanel("Choose itch.io output folder", "", "");
        if (!string.IsNullOrEmpty(parent))
            Build(Path.Combine(parent, "CursedAcademy-Itch-" + DateTime.Now.ToString("yyyyMMdd-HHmmss")));
    }

    public static void BuildFromCommandLine()
    {
        string[] args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "-itchOutput");
        if (index < 0 || index == args.Length - 1)
            throw new BuildFailedException("Specify -itchOutput followed by a new output directory.");

        Build(args[index + 1]);
    }

    private static void Build(string output)
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            throw new BuildFailedException("Switch Unity's active build target to WebGL first.");

        output = Path.GetFullPath(output);
        string zipPath = output + ".zip";
        if (Directory.Exists(output) || File.Exists(zipPath))
            throw new BuildFailedException($"Choose a new output path: {output}");

        string originalTemplate = PlayerSettings.WebGL.template;
        try
        {
            ProcessBuild.SkipForItch = true;
            PlayerSettings.WebGL.template = "APPLICATION:Minimal";

            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled)
                    .Select(scene => scene.path).ToArray(),
                locationPathName = output,
                target = BuildTarget.WebGL,
                extraScriptingDefines = new[] { ItchDefine },
                options = BuildOptions.StrictMode
            });

            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"itch.io build: {report.summary.result}");

            string indexPath = Path.Combine(output, "index.html");
            string html = File.ReadAllText(indexPath);
            if (!html.Contains("</head>") || !html.Contains("unity-canvas") ||
                html.Contains("/sdk.js") || html.Contains("YaGames.init"))
                throw new BuildFailedException("Unexpected itch.io WebGL entry point.");

            File.WriteAllText(indexPath, html.Replace("</head>", ViewportStyle + "</head>"));
            ZipFile.CreateFromDirectory(output, zipPath);
            Debug.Log($"itch.io ZIP: {zipPath}");
        }
        finally
        {
            PlayerSettings.WebGL.template = originalTemplate;
            ProcessBuild.SkipForItch = false;
        }
    }

    public void OnProcessScene(Scene scene, BuildReport report)
    {
        if (!ProcessBuild.SkipForItch || report == null)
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
