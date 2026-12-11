using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;

[InitializeOnLoad]
static class OwnArtAutoRun
{
    const string Flag = "Library/run_ownart.flag";

    static OwnArtAutoRun()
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
        OwnArtRestore.RunAll();
    }
}
