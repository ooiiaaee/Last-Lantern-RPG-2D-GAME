using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;

[InitializeOnLoad]
static class ChapterTwoAutoRun
{
    const string Flag = "Library/run_chapter2.flag";

    static ChapterTwoAutoRun()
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
        File.Delete(Flag);
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        VillageBuilder.BuildAll();
        CursedLandBuilder.Build();
        EditorSceneManager.OpenScene("Assets/Scenes/Village.unity", OpenSceneMode.Single);
    }
}
