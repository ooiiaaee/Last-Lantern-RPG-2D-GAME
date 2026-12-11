using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;

[InitializeOnLoad]
static class ChapterFourAutoRun
{
    const string Flag = "Library/run_chapter4.flag";

    static ChapterFourAutoRun()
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
        GraveyardSceneBuilder.Build();
        OwnArtRestore.RestoreHouse();
        SkyIslandsBuilder.Build();
        EditorSceneManager.OpenScene("Assets/Scenes/Village.unity", OpenSceneMode.Single);
    }
}
