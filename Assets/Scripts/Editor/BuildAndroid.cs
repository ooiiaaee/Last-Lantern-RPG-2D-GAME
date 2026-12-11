using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildAndroid
{
    public const string OutputPath = "../Builds/Android/TheLastLantern.apk";

    [MenuItem("Tools/Build Android APK")]
    public static void Build()
    {
        Branding.Apply();
        PlayerSettings.productName = "The Last Lantern";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.jezvy.thelastlantern");
        PlayerSettings.bundleVersion = "1.0";
        PlayerSettings.Android.bundleVersionCode = 1;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        EditorUserBuildSettings.buildAppBundle = false;

        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled && System.IO.File.Exists(s.path)).Select(s => s.path).ToArray();
        Debug.Log("BUILD_SCENES " + string.Join(", ", scenes));
        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = OutputPath,
            target = BuildTarget.Android,
            options = BuildOptions.None,
        };
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(OutputPath)));
        BuildReport report = BuildPipeline.BuildPlayer(options);
        var sum = report.summary;
        Debug.Log("BUILD_RESULT " + sum.result + " size=" + sum.totalSize + " errors=" + sum.totalErrors + " path=" + sum.outputPath);
        if (Application.isBatchMode) EditorApplication.Exit(sum.result == BuildResult.Succeeded ? 0 : 1);
    }
}
