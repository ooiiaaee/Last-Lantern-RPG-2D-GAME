using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;

[InitializeOnLoad]
static class GraveyardAutoRun
{
    const string Flag = "Library/run_graveyard.flag";

    static GraveyardAutoRun()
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
        GraveyardSceneBuilder.Build();
        EditorSceneManager.OpenScene("Assets/Scenes/Graveyard.unity", OpenSceneMode.Single);
    }
}
