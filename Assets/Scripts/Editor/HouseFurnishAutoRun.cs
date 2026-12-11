using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;

[InitializeOnLoad]
static class HouseFurnishAutoRun
{
    const string Flag = "Library/run_house.flag";

    static HouseFurnishAutoRun()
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
        HouseFurnish.Patch();
    }
}
