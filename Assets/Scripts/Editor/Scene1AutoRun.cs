using System.IO;
using UnityEditor;

[InitializeOnLoad]
static class Scene1AutoRun
{
    const string Flag = "Library/run_scene1_setup.flag";

    static Scene1AutoRun()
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
        Scene1Setup.RunWithoutPrompt();
    }
}
