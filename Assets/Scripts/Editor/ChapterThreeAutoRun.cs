using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;

[InitializeOnLoad]
public static class ChapterThreeAutoRun
{
    const string Flag = "Library/run_chapter3.flag";

    static ChapterThreeAutoRun()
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
        CryptBuilder.Build();
        VillageBuilder.BuildAll();
        CursedLandBuilder.Build();
        EditorSceneManager.OpenScene("Assets/Scenes/Crypt.unity", OpenSceneMode.Single);
    }

    public static void BuildBatch()
    {
        if (File.Exists(Flag)) File.Delete(Flag);
        CryptBuilder.Build();
        VillageBuilder.BuildAll();
        CursedLandBuilder.Build();
    }
}
