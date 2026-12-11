using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SideQuests
{
    public delegate IEnumerator SayFn(params string[] lines);
    public delegate IEnumerator AskFn(string question, string[] options, Action<int> result);

    const string Song = "sq_song", Spiders = "sq_spiders", Ore = "sq_ore";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook() => EnemyHealth.AnyDied += OnKill;

    static GameState S => GameState.Instance;
    static bool Active(string id) { var q = S.GetQuest(id); return q != null && !q.done; }

    static void OnKill(EnemyHealth e)
    {
        if (!GameState.Exists || e == null) return;
        string n = e.name;
        string scene = SceneManager.GetActiveScene().name;
        Vector3 at = e.transform.position + new Vector3(0.4f, 0.2f, 0f);
        var hud = PrologueHUD.Instance;

        if (Active(Song) && !S.HasItem("song_sheet") && n.Contains("Ghost") && scene == "Graveyard" && UnityEngine.Random.value < 0.4f)
        {
            var p = ItemPickup.Spawn(at, ItemPickup.Kind.Item, 1, new[] { ItemBook.Icon("song_sheet") });
            p.itemId = "song_sheet";
            p.message = "Old Maren's song sheet!   Bring it back to her.";
            p.transform.localScale = Vector3.one * 0.6f;
        }
        if (Active(Spiders) && n.Contains("Spider"))
        {
            S.ProgressQuest(Spiders);
            var q = S.GetQuest(Spiders);
            if (hud != null && q != null) hud.ShowCaption(q.progress >= q.goal ? "Spider Season: that's all 8. Tell the Guard." : "Spiders: " + q.progress + " / " + q.goal, 1.6f);
        }
        if (Active(Ore) && S.Count("iron_ore") < 3 && n.Contains("Skeleton") && UnityEngine.Random.value < 0.35f)
        {
            var p = ItemPickup.Spawn(at, ItemPickup.Kind.Food, 1, new[] { ItemBook.Icon("iron_ore") });
            p.itemId = "iron_ore";
            p.message = "Iron Ore  (" + (S.Count("iron_ore") + 1) + " / 3)";
            p.transform.localScale = Vector3.one * 0.6f;
        }
    }

    public static IEnumerator Talk(string who, SayFn say, AskFn ask, Action<bool> handled)
    {
        handled(false);
        if (!GameState.Exists || !S.HasFlag("lantern_quest") || S.HasFlag("curse_lifted")) yield break;
        switch (who)
        {
            case "Old Maren": yield return Maren(say, ask, handled); break;
            case "Guard": yield return Guard(say, ask, handled); break;
            case "Blacksmith": yield return Smith(say, ask, handled); break;
        }
    }

    static IEnumerator Offer(string question, AskFn ask, Action<bool> yes)
    {
        int c = 0;
        yield return ask(question, new[] { "I'll help.", "Not now." }, i => c = i);
        yes(c == 0);
    }

    static IEnumerator Maren(SayFn say, AskFn ask, Action<bool> handled)
    {
        var q = S.GetQuest(Song);
        if (q == null)
        {
            yield return say("Oh, dearie. I had a hymn - the one we sang at the lanterns every autumn. I kept it on a sheet in my pocket.",
                             "I dropped it in the old graveyard, visiting my Tomas. And now there's a ghost drifting about with it. I've seen it.");
            bool yes = false;
            yield return Offer("Would you fetch it back for me?", ask, v => yes = v);
            if (yes)
            {
                S.StartQuest(Song, "The Lost Hymn", "A ghost in the Old Graveyard took Old Maren's song sheet. Defeat the ghosts there until it turns up.", 1, true);
                yield return say("Bless you. Be gentle with them, if you can... they were someone, once.");
            }
            else yield return say("Of course. Another time.");
            handled(true); yield break;
        }
        if (q.done) yield break;
        if (S.HasItem("song_sheet"))
        {
            yield return say("My hymn! Oh... the corner's torn, but every word is still there.",
                             "Here - my mother made this charm from her copy. Keep it with you. It hums when you're tired, and you'll feel better for it.");
            S.RemoveItem("song_sheet");
            S.CompleteQuest(Song);
            S.AddItem("charm_hymn"); S.AddPotion();
            AudioFx.Play("solve");
            if (PrologueHUD.Instance != null) PrologueHUD.Instance.ShowCaption("Hymn Charm!   Out of a fight, you slowly heal.", 4f);
        }
        else yield return say("Any luck in the graveyard? It's a ghost carrying it - a sad, slow one.");
        handled(true);
    }

    static IEnumerator Guard(SayFn say, AskFn ask, Action<bool> handled)
    {
        var q = S.GetQuest(Spiders);
        if (q == null)
        {
            yield return say("The spiders out in the Cursed Land are breeding like mad. Every week there are more webs on the road east.",
                             "I can't leave my post. But someone with a sword...");
            bool yes = false;
            yield return Offer("Clear out eight of them?", ask, v => yes = v);
            if (yes)
            {
                S.StartQuest(Spiders, "Spider Season", "The Guard wants the spiders in the Cursed Land thinned out. Defeat 8 of them.", 8, true);
                yield return say("Good. Mind their webs - they'll slow you right down.");
            }
            else yield return say("Fair enough. They'll still be there.");
            handled(true); yield break;
        }
        if (q.done) yield break;
        if (q.progress >= q.goal)
        {
            yield return say("Eight! The road east might actually be passable again.",
                             "Here. Forty gold from the watch's purse - and this pebble. My grandfather swore it brought him luck. I think it's your turn.");
            S.CompleteQuest(Spiders);
            S.AddGold(40); S.AddItem("charm_pebble");
            AudioFx.Play("coin");
            if (PrologueHUD.Instance != null) PrologueHUD.Instance.ShowCaption("Lucky Pebble!   +25% gold from enemies and pots.", 4f);
        }
        else yield return say("That's " + q.progress + " of 8. Keep at it - east, in the Cursed Land.");
        handled(true);
    }

    static IEnumerator Smith(SayFn say, AskFn ask, Action<bool> handled)
    {
        var q = S.GetQuest(Ore);
        if (q == null)
        {
            if (!S.HasFlag("met_smith")) yield break;
            yield return say("Here's a thought. Those skeletons in the graveyard and the crypt - plenty of them were miners once.",
                             "Rusted, sure, but some still carry iron ore in their ribs. Bring me three lumps and I'll do your next job for nothing.");
            bool yes = false;
            yield return Offer("Bring him 3 iron ore?", ask, v => yes = v);
            if (yes) S.StartQuest(Ore, "Ore for the Forge", "The blacksmith wants 3 lumps of iron ore. Skeletons sometimes carry it.", 3, true);
            yield return say(yes ? "Good. Now - anything else while you're here?" : "Suit yourself. Now, the forge...");
            yield break;
        }
        if (q.done) yield break;
        if (S.Count("iron_ore") >= 3)
        {
            yield return say("Three lumps. Rust and all - but there's good iron under it.", "Your next job at the forge is on the house.");
            for (int i = 0; i < 3; i++) S.UseStack("iron_ore");
            S.CompleteQuest(Ore);
            S.SetFlag("forge_free");
            AudioFx.Play("solve");
            if (PrologueHUD.Instance != null) PrologueHUD.Instance.ShowCaption("Your next forge upgrade is free!", 3.5f);
        }
    }
}
