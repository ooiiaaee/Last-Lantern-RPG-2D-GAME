using System.Collections;
using UnityEngine;

public class SummitDirector : MonoBehaviour
{
    public BruteEnemy warden;
    public Sprite wardenPortrait;
    public Transform playerStart;
    public string speaker = "The Lantern Warden";
    public string epithet = "Keeper of the Black Flame";

    [TextArea] public string[] intro =
    {
        "So. The lantern-bearer climbs all the way up. I watched you light every one of them.",
        "Forty years I kept those lanterns. Forty years I stood between this village and the dark beyond the hills.",
        "And every year the lanterns burned brighter... and every year the dark grew hungrier. It was drawn to them. Like moths to a flame.",
        "So I put them out. Starve it, I thought. Let it sleep.",
        "But it did not sleep. It found the one light left - mine - and it has been feeding on me ever since.",
    };
    public string question = "Will you let me finish what I started?";
    public string[] options = { "No. I'm taking the light home.", "You were their protector..." };
    [TextArea] public string[] protector = { "I was. I am. Everything I did, I did for them." };
    [TextArea] public string[] begin = { "Then show me that light is stronger than what's left of me." };
    [TextArea] public string[] defeat =
    {
        "...It's... quiet. The flame is out. I can hear the wind again.",
        "I was wrong. You don't starve the dark. You stand in front of it, with the light held high, and you don't move.",
        "Take the lanterns home, lantern-bearer. Tell them... tell them the Warden is sorry.",
    };
    [TextArea] public string[] ending =
    {
        "The black flame guttered out. Across the valley, every shrine lantern flared at once.",
        "In the forest, in the red sands, in the crypt beneath the graveyard, the changed creatures stopped... and remembered what they were.",
        "The curse was over. And for the first time in a long while, the road home was only a road.",
    };

    IEnumerator Start()
    {
        var s = GameState.Instance;
        if (s.HasFlag("curse_lifted")) { if (warden != null) warden.gameObject.SetActive(false); yield break; }
        var hud = PrologueHUD.Instance;
        yield return new WaitForSeconds(1.2f);
        bool again = s.HasFlag("warden_met");
        s.SetFlag("warden_met");
        yield return BossCinematics.Intro(this, warden.transform, speaker, epithet, () => again ? Talk(new[] { "Back again, lantern-bearer? Then come. Show me." }) : Conversation(hud));

        bool dead = false;
        warden.OnDied += () => dead = true;
        warden.OnHealthChanged += (h, m) => hud.SetEnemyBar((float)h / m);
        warden.OnPhaseChanged += p =>
        {
            if (p == 2) StartCoroutine(BossCinematics.Phase(warden.transform, "\"Come back to me - all of you!\"  The creatures of the curse answer his call."));
            if (p == 3) StartCoroutine(BossCinematics.Phase(warden.transform, "The Warden's flame roars. The island begins to break apart!"));
        };
        hud.ShowEnemyBar(speaker);
        AudioFx.Music("boss_warden");
        AudioFx.Story(false);
        yield return new WaitForSeconds(0.8f);
        warden.aiEnabled = true;
        warden.attacksEnabled = true;
        while (!dead) yield return null;

        var p0 = GameObject.FindWithTag("Player");
        var pc = p0 != null ? p0.GetComponent<PlayerCombat>() : null;
        if (pc != null) pc.ForgiveDeath();
        hud.HideEnemyBar();
        s.SetFlag("warden_defeated");
        yield return BossCinematics.Finale(warden.transform);
        if (BossRush.Active) { BossRush.Cleared(); yield break; }
        yield return new WaitForSeconds(0.6f);
        PlayerLock.Set(true);
        yield return Talk(defeat);
        int last = 0;
        bool chose = false;
        hud.PlayChoice("", null, StoryScript.FinalQuestion, StoryScript.FinalOptions, i => { last = i; chose = true; });
        while (!chose) yield return null;
        s.SetFlag(last == 0 ? "ending_light" : "ending_keep");
        yield return Talk(last == 0 ? StoryScript.FarewellLight : StoryScript.FarewellKeep);
        ending = last == 0 ? StoryScript.EndingLight : StoryScript.EndingKeep;
        hud.Flash(new Color(1f, 0.96f, 0.8f, 1f), 2.5f);
        AudioFx.Play("seal");
        var cam = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
        if (cam != null) cam.Shake(0.1f, 2f);
        s.SetFlag("curse_lifted");
        if (s.GetQuest("lanterns") != null) s.CompleteQuest("lanterns");
        yield return new WaitForSeconds(2.5f);
        yield return hud.StoryEnding(ending, "EPILOGUE", "Home", cutscene: last == 0 ? "ending_light" : "ending_keep");
        s.nextSpawn = "sky";
        UnityEngine.SceneManagement.SceneManager.LoadScene("Village");
    }

    IEnumerator Conversation(PrologueHUD hud)
    {
        yield return Talk(intro);
        int choice = 0;
        bool picked = false;
        hud.PlayChoice(speaker, wardenPortrait, question, options, i => { choice = i; picked = true; });
        while (!picked) yield return null;
        if (choice == 1) yield return Talk(protector);
        yield return Talk(begin);
    }

    IEnumerator Talk(string[] lines)
    {
        bool done = false;
        PrologueHUD.Instance.PlayDialogue(speaker, wardenPortrait, lines, () => done = true);
        while (!done) yield return null;
    }
}
