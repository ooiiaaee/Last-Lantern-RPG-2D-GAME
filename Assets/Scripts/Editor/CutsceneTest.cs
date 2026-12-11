using System.Collections;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class CutsceneTest
{
    const string Key = "cutscene_test";

    static CutsceneTest()
    {
        EditorApplication.playModeStateChanged += s =>
        {
            if (s != PlayModeStateChange.EnteredPlayMode) return;
            string which = SessionState.GetString(Key, "");
            SessionState.SetString(Key, "");
            if (which == "" || EditorApplication.timeSinceStartup - SessionState.GetFloat(Key + "_at", -999f) > 30f) return;
            var go = new GameObject("CutsceneTestRunner");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<CutsceneTestRunner>().sets = which.Split(',');
        };
    }

    [MenuItem("The Last Lantern/Watch Cutscene/All of them")] public static void PlayAll() => Play("prologue,ending_light,ending_keep,home_light,home_keep");
    [MenuItem("The Last Lantern/Watch Cutscene/End of the prologue")] static void P0() => Play("prologue");
    [MenuItem("The Last Lantern/Watch Cutscene/Ending - Let it burn")] static void P1() => Play("ending_light");
    [MenuItem("The Last Lantern/Watch Cutscene/Ending - No. I just found you")] static void P2() => Play("ending_keep");
    [MenuItem("The Last Lantern/Watch Cutscene/Home epilogue (let it burn)")] static void P3() => Play("home_light");
    [MenuItem("The Last Lantern/Watch Cutscene/Home epilogue (found him)")] static void P4() => Play("home_keep");

    static void Play(string sets)
    {
        if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene("Assets/Scenes/House.unity", OpenSceneMode.Single);
        SessionState.SetString(Key, sets);
        SessionState.SetFloat(Key + "_at", (float)EditorApplication.timeSinceStartup);
        EditorApplication.isPlaying = true;
    }
}

public class CutsceneTestRunner : MonoBehaviour
{
    public string[] sets;

    static string[] Lines(string set)
    {
        var f = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        string field = set == "ending_light" ? "EndingLight" : set == "ending_keep" ? "EndingKeep" : set == "home_light" ? "HomeLight" : set == "home_keep" ? "HomeKeep" : null;
        if (field != null) return (string[])typeof(StoryScript).GetField(field, f).GetValue(null);
        return new[]
        {
            "The creature was gone. Only a mark remained on the ground - pulsing, like a heartbeat.",
            "It pointed east. Past the forest. Past the village. Toward the land the old songs called cursed.",
            "That same night, a shrine lantern flickered... and went out.",
            "And somewhere in that dark, someone who had sworn to keep it lit sat down beside it...",
            "...and said a name you no longer remember.",
        };
    }

    IEnumerator Start()
    {
        var s = GameState.Instance;
        s.ResetInMemory();
        s.SavesDisabled = true;
        foreach (var flag in new[] { "prologue_done", "lantern_quest", "story_door", HouseTutorial.DoneFlag }) s.SetFlag(flag);
        yield return new WaitForSecondsRealtime(1.5f);
        foreach (var set in sets)
        {
            var hud = PrologueHUD.Instance;
            if (hud == null) { Debug.LogError("CutsceneTest: no PrologueHUD in the scene"); break; }
            bool home = set.StartsWith("home");
            yield return hud.StoryEnding(Lines(set), set == "prologue" ? "CHAPTER  I" : home ? PrologueHUD.GameTitle : "EPILOGUE",
                                         set == "prologue" ? "The Village" : home ? "The End" : "Home",
                                         titleDrop: set == "prologue", cutscene: set);
            yield return new WaitForSecondsRealtime(1f);
            if (set != sets[sets.Length - 1])
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene("House");
                yield return new WaitForSecondsRealtime(1.5f);
            }
        }
        UnityEditor.EditorApplication.isPlaying = false;
    }
}
