using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;

[InitializeOnLoad]
static class HomeLinkAutoRun
{
    const string Flag = "Library/run_homelink.flag";

    static HomeLinkAutoRun()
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
        HomeLinkBuild.Patch();
        EditorSceneManager.OpenScene("Assets/Scenes/ForestPath.unity", OpenSceneMode.Single);
    }
}
