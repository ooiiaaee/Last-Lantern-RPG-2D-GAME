using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class SmokeTest
{
    const string Report = "Logs/smoke_report.txt";
    public static string Label = "";

    static SmokeTest()
    {
        if (!SessionState.GetBool("smoke_active", false)) return;
        Application.logMessageReceived -= OnLog;
        Application.logMessageReceived += OnLog;
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
    }

    public static void Run()
    {
        File.WriteAllText(Report, "Smoke test " + System.DateTime.Now + "\n");
        SessionState.SetBool("smoke_active", true);
        Application.logMessageReceived += OnLog;
        EditorApplication.update += Tick;
        EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
        EditorApplication.isPlaying = true;
    }

    public static void Write(string s) => File.AppendAllText(Report, s + "\n");

    static void OnLog(string msg, string stack, LogType type)
    {
        if (type == LogType.Log || type == LogType.Warning) return;
        string first = stack.Split('\n')[0];
        Write($"[{Label} | {SceneManager.GetActiveScene().name}] {type}: {msg}\n    at {first}");
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying || SmokeRunner.Started) return;
        SmokeRunner.Started = true;
        var go = new GameObject("SmokeRunner");
        Object.DontDestroyOnLoad(go);
        go.AddComponent<SmokeRunner>();
    }

    public static void Finish()
    {
        Write("DONE");
        SessionState.SetBool("smoke_active", false);
        EditorApplication.update -= Tick;
        EditorApplication.isPlaying = false;
        EditorApplication.delayCall += () => EditorApplication.Exit(0);
    }
}

public class SmokeRunner : MonoBehaviour
{
    public static bool Started;

    static readonly string[] AllScenes =
        { "MainMenu", "House", "ForestPath", "Village", "CursedLand", "Graveyard", "Crypt", "SkyIslands", "Summit" };
    static readonly HashSet<string> Skip = new HashSet<string> { "SavePoint", "Fishing", "LanternAltar", "LanternPedestal" };

    struct Case { public string label; public string[] items, flags, scenes; }

    IEnumerator Start()
    {
        var s = GameState.Instance;
        int cleared = PlayerPrefs.GetInt("game_cleared", -1);
        string[] L1 = { "shrine_lantern_1" }, L2 = { "shrine_lantern_1", "shrine_lantern_2" },
                 L3 = { "shrine_lantern_1", "shrine_lantern_2", "shrine_lantern_3" };
        string[] story = { "House", "ForestPath", "Village", "CursedLand", "Graveyard", "Crypt", "SkyIslands", "Summit" };
        var cases = new List<Case>
        {
            new Case { label = "fresh",   items = new string[0], flags = new string[0], scenes = AllScenes },
            new Case { label = "lantern1", items = L1, flags = new[] { "prologue_done", "lantern_quest" }, scenes = story },
            new Case { label = "lantern2", items = L2, flags = new[] { "prologue_done", "lantern_quest", "told_lantern_1", "chapter2_done" }, scenes = story },
            new Case { label = "end-light", items = L3, flags = new[] { "prologue_done", "lantern_quest", "curse_lifted", "ending_light", "epilogue_welcome" }, scenes = new[] { "Village", "House" } },
            new Case { label = "end-keep",  items = L3, flags = new[] { "prologue_done", "lantern_quest", "curse_lifted", "ending_keep", "epilogue_welcome" }, scenes = new[] { "Village", "House" } },
        };

        PrologueHUD.AutoPlay = true;
        foreach (var c in cases)
            foreach (var scene in c.scenes)
            {
                SmokeTest.Label = c.label;
                s.ResetInMemory();
                s.SavesDisabled = true;
                s.hasSword = true;
                foreach (var it in c.items) s.AddItem(it);
                foreach (var f in c.flags) s.SetFlag(f);
                SmokeTest.Write($"-- {c.label}: {scene}");
                SceneManager.LoadScene(scene);
                yield return Wait(3f);
                if (scene == "MainMenu") continue;
                yield return TalkToEveryone(scene);
            }
        PrologueHUD.AutoPlay = false;
        if (cleared < 0) PlayerPrefs.DeleteKey("game_cleared"); else PlayerPrefs.SetInt("game_cleared", cleared);
        SmokeTest.Finish();
    }

    static IEnumerator Wait(float t) { float end = Time.realtimeSinceStartup + t; while (Time.realtimeSinceStartup < end) yield return null; }

    IEnumerator TalkToEveryone(string scene)
    {
        var run = typeof(Interactable).GetMethod("Run", BindingFlags.Instance | BindingFlags.NonPublic);
        var busy = typeof(Interactable).GetField("busy", BindingFlags.Instance | BindingFlags.NonPublic);
        var list = FindObjectsByType<Interactable>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        int talked = 0;
        foreach (var it in list)
        {
            if (it == null || !it.isActiveAndEnabled || Skip.Contains(it.GetType().Name)) continue;
            if (SceneManager.GetActiveScene().name != scene) { SmokeTest.Write($"   (scene changed to {SceneManager.GetActiveScene().name}, stopping)"); yield break; }
            string who = $"{it.GetType().Name} '{it.speakerName}' ({it.name})";
            it.StartCoroutine((IEnumerator)run.Invoke(it, null));
            float end = Time.realtimeSinceStartup + 15f;
            yield return null;
            while (it != null && (bool)busy.GetValue(it) && Time.realtimeSinceStartup < end) yield return null;
            if (it != null && (bool)busy.GetValue(it))
            {
                SmokeTest.Write($"   still open after 15s (menu or long scene?): {who}");
                it.StopAllCoroutines(); busy.SetValue(it, false); PlayerLock.Set(false);
                yield return Wait(0.5f);
            }
            talked++;
        }
        SmokeTest.Write($"   talked to {talked}");
    }
}
