using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class MainMenuBuilder
{
    const string ScenePath = "Assets/Scenes/MainMenu.unity";
    const string Flag = "Library/run_mainmenu.flag";

    static MainMenuBuilder()
    {
        if (File.Exists(Flag)) EditorApplication.delayCall += AutoRun;
    }

    static void AutoRun()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += AutoRun;
            return;
        }
        if (!File.Exists(Flag)) return;
        if (Build()) File.Delete(Flag);
        else Debug.LogWarning("Main menu build postponed (save prompt cancelled). It will run after the next recompile, or use Tools > Main Menu > Build Main Menu.");
    }

    [MenuItem("Tools/Main Menu/Build Main Menu")]
    static void BuildFromMenu() => Build();

    public static bool Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.position = new Vector3(0, 0, -10);
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.025f, 0.02f, 0.05f);
        camGo.AddComponent<AudioListener>();

        new GameObject("MainMenu").AddComponent<MainMenu>();

        EditorSceneManager.SaveScene(scene, ScenePath);
        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        list.RemoveAll(s => s.path == ScenePath);
        list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = list.ToArray();
        Debug.Log("Main menu built: " + ScenePath + " is now the first scene. Press Play here to see the title screen.");
        return true;
    }
}
