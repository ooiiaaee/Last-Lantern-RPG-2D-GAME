using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class BossRush : MonoBehaviour
{
    static readonly string[] Stages = { "CursedLand", "Crypt", "Summit" };
    public static bool Active { get; private set; }
    static int stage;
    static float startTime, endTime;
    static BossRush runner;

    public static string FormatTime(float t) => Mathf.FloorToInt(t / 60f) + ":" + (t % 60f).ToString("00.0");
    static float Elapsed => (endTime > 0f ? endTime : Time.unscaledTime) - startTime;

    public static void Begin()
    {
        var s = GameState.Instance;
        s.ResetInMemory();
        s.SavesDisabled = true;
        s.GiveSword(); s.GiveShield(); s.AddItem("knives");
        foreach (var f in new[] { "forge_sword_2", "forge_sword_3", "forge_armor_1", "prologue_done", "lantern_quest", "tut_run", HouseTutorial.DoneFlag,
                                  "power_seen_0", "power_seen_1", "power_seen_2", "met_Blighted Sporeling", "met_Crypt Guardian", "warden_met",
                                  "seen_area_CursedLand", "seen_area_Crypt", "seen_area_Summit", "epilogue_welcome" })
            s.SetFlag(f);
        s.AddPotion(4); s.AddStack("bread", 2);
        Active = true;
        stage = 0;
        endTime = 0f;
        startTime = Time.unscaledTime;
        if (runner == null)
        {
            runner = new GameObject("BossRush").AddComponent<BossRush>();
            DontDestroyOnLoad(runner.gameObject);
            SceneManager.sceneLoaded += (sc, m) => { if (Active && runner != null) runner.StartCoroutine(runner.Arrive()); };
        }
        SceneManager.LoadScene(Stages[0]);
    }

    public static void Next()
    {
        if (!Active) return;
        stage++;
        if (stage >= Stages.Length) { Cleared(); return; }
        runner.StartCoroutine(runner.GoNext());
    }

    IEnumerator GoNext()
    {
        var hud = PrologueHUD.Instance;
        if (hud != null) hud.ShowCaption("Boss " + stage + " of " + Stages.Length + " down.   Next...", 2.2f);
        yield return new WaitForSecondsRealtime(2.4f);
        if (hud != null) hud.FadeOutAndLoad(Stages[stage], 0.7f);
        else SceneManager.LoadScene(Stages[stage]);
    }

    IEnumerator Arrive()
    {
        yield return null; yield return null;
        var player = GameObject.FindWithTag("Player");
        var arena = FindFirstObjectByType<BossArena>();
        if (player != null && arena != null && arena.boss != null)
        {
            Vector2 boss = arena.boss.transform.position;
            Vector2 best = boss + Vector2.down * 3.5f;
            foreach (var off in new[] { Vector2.down * 3.5f, Vector2.up * 3.5f, Vector2.left * 3.5f, Vector2.right * 3.5f, Vector2.down * 2.5f })
            {
                bool blocked = false;
                foreach (var c in Physics2D.OverlapCircleAll(boss + off, 0.35f)) if (!c.isTrigger && c.attachedRigidbody != player.GetComponent<Rigidbody2D>()) blocked = true;
                if (!blocked) { best = boss + off; break; }
            }
            var rb = player.GetComponent<Rigidbody2D>();
            player.transform.position = best;
            if (rb != null) rb.position = best;
            var cam = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
            if (cam != null) cam.SnapToTarget();
        }
    }

    void Update()
    {
        if (!Active) return;
        var hud = PrologueHUD.Instance;
        if (hud != null) hud.SetTimer("Boss Rush   " + FormatTime(Elapsed));
    }

    public static void Cleared()
    {
        if (!Active) return;
        endTime = Time.unscaledTime;
        float t = Elapsed;
        float best = PlayerPrefs.GetFloat("rush_best", 9999f);
        bool record = t < best;
        if (record) { PlayerPrefs.SetFloat("rush_best", t); PlayerPrefs.Save(); }
        runner.StartCoroutine(runner.Results("Boss Rush cleared!", FormatTime(t) + (record ? "   - a new best!" : "   (best " + FormatTime(best) + ")")));
    }

    public static void Fail()
    {
        if (!Active) return;
        endTime = Time.unscaledTime;
        runner.StartCoroutine(runner.Results("The rush ends here.", "You reached boss " + (stage + 1) + " of " + Stages.Length + "   -   " + FormatTime(Elapsed)));
    }

    IEnumerator Results(string title, string line)
    {
        var hud = PrologueHUD.Instance;
        AudioFx.Play(title.StartsWith("Boss") ? "solve" : "hurt");
        yield return new WaitForSecondsRealtime(1.5f);
        if (hud != null)
        {
            hud.HideTimer();
            hud.FadeOutToCard(title + "\n<size=40>" + line + "</size>", 1.2f);
            yield return new WaitForSecondsRealtime(2f);
            while (!Input.anyKeyDown) yield return null;
        }
        Active = false;
        var s = GameState.Instance;
        s.SavesDisabled = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }
}
