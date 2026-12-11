using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildWindows
{
    public const string OutputPath = "../Builds/Windows/TheLastLantern.exe";

    [MenuItem("Tools/Build Windows")]
    public static void Build()
    {
        Branding.Apply();
        PlayerSettings.productName = "The Last Lantern";
        PlayerSettings.bundleVersion = "1.0";
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.defaultIsNativeResolution = true;
        PlayerSettings.resizableWindow = true;

        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled && System.IO.File.Exists(s.path)).Select(s => s.path).ToArray();
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(OutputPath)));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = OutputPath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
        });
        var sum = report.summary;
        Debug.Log("BUILD_RESULT " + sum.result + " size=" + sum.totalSize + " errors=" + sum.totalErrors + " path=" + sum.outputPath);
        if (Application.isBatchMode) EditorApplication.Exit(sum.result == BuildResult.Succeeded ? 0 : 1);
        else if (sum.result == BuildResult.Succeeded) EditorUtility.RevealInFinder(sum.outputPath);
    }
}
