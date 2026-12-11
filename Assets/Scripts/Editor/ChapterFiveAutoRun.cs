using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;

[InitializeOnLoad]
static class ChapterFiveAutoRun
{
    const string Flag = "Library/run_chapter5.flag";

    static ChapterFiveAutoRun()
    {
        if (File.Exists(Flag)) EditorApplication.delayCall += Run;
    }

    static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += Run;
            return;
        }
        if (!File.Exists(Flag)) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            UnityEngine.Debug.LogWarning("Chapter 5 build postponed (save prompt cancelled). It will run after the next recompile, or use Tools > Chapter 5 > Build The Summit.");
            return;
        }
        File.Delete(Flag);
        UnityEngine.Debug.Log("Chapter 5 build: starting");
        VillageBuilder.BuildAll();
        SkyIslandsBuilder.Build();
        SummitBuilder.Build();
        OwnArtRestore.RestoreHouse();
        EditorSceneManager.OpenScene("Assets/Scenes/Summit.unity", OpenSceneMode.Single);
    }
}
