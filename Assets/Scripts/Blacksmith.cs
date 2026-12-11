using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Forge
{
    public const int MaxSword = 4, MaxArmor = 2, MaxKnives = 1;
    static readonly int[] SwordPrice = { 0, 0, 35, 80, 140 };
    static readonly int[] ArmorPrice = { 50, 120 };
    const int KnifePrice = 60;

    public static int SwordLevel(GameState s)
    {
        int lv = 1;
        for (int i = 2; i <= MaxSword; i++) if (s.HasFlag("forge_sword_" + i)) lv = i;
        return lv;
    }
    public static int ArmorLevel(GameState s) => (s.HasFlag("forge_armor_2") ? 2 : s.HasFlag("forge_armor_1") ? 1 : 0);
    public static int KnifeLevel(GameState s) => s.HasFlag("forge_knives_1") ? 1 : 0;

    public static int NextSwordPrice(GameState s) => SwordLevel(s) >= MaxSword ? -1 : SwordPrice[SwordLevel(s) + 1];
    public static int NextArmorPrice(GameState s) => ArmorLevel(s) >= MaxArmor ? -1 : ArmorPrice[ArmorLevel(s)];
    public static int NextKnifePrice(GameState s) => KnifeLevel(s) >= MaxKnives ? -1 : KnifePrice;

    public static string SwordLock(GameState s)
    {
        int next = SwordLevel(s) + 1;
        if (next == 3 && !s.HasItem("shrine_lantern_1")) return "first lantern";
        if (next == 4 && !s.HasItem("shrine_lantern_2")) return "second lantern";
        return null;
    }
    public static string ArmorLock(GameState s) => ArmorLevel(s) == 1 && !s.HasItem("shrine_lantern_1") ? "first lantern" : null;

    public static string SwordName(GameState s)
    {
        int lv = SwordLevel(s);
        return lv <= 1 ? "Rusty Sword" : lv == 2 ? "Honed Sword +1" : lv == 3 ? "Tempered Sword +2" : "Lantern-forged Sword +3";
    }
}

public class BlacksmithShop : Interactable
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded += (s, m) => Attach();
        Attach();
    }

    static void Attach()
    {
        if (SceneManager.GetActiveScene().name != "Village") return;
        foreach (var npc in FindObjectsByType<TalkNPC>(FindObjectsSortMode.None))
        {
            if (npc.speakerName != "Blacksmith" || npc.GetComponent<BlacksmithShop>() != null) continue;
            var shop = npc.gameObject.AddComponent<BlacksmithShop>();
            shop.speakerName = npc.speakerName;
            shop.portrait = npc.portrait;
            shop.promptText = "Press E to visit the forge";
            Destroy(npc);
        }
    }

    protected override IEnumerator Interact()
    {
        var s = State;
        if (!s.HasFlag("met_smith"))
        {
            s.SetFlag("met_smith");
            yield return Say(
                "No iron's come down from the hills in months. Not with those things prowling about.",
                "But I can still hone and temper what you've already got. Bring me gold and I'll make that old blade sing.",
                "And the lanterns... when one burns again, the forge burns hotter. I'll be able to do finer work.");
        }
        else if (s.HasFlag("curse_lifted")) yield return Say(StoryScript.KeptBrother
            ? "Your brother came by. Brought me the old lantern hook. Bent, like always. I'm straightening it for him."
            : "Found an old lantern hook in the back of the forge this morning. Bent from someone holding on too tight. Can't think whose.",
            "The forge is yours whenever you need it.");
        else if (!s.HasFlag("story_keeper_hook"))
        {
            s.SetFlag("story_keeper_hook");
            yield return Say(
                "I made the lantern-keeper's hook, you know. Strongest thing I ever forged.",
                "He'd bring it in every winter to have it straightened.",
                "Always bent. From holding on too tight.");
        }
        bool handled = false;
        yield return SideQuests.Talk("Blacksmith", Say, Ask, h => handled = h);
        if (handled) yield break;

        while (true)
        {
            var opts = new System.Collections.Generic.List<string>();
            var acts = new System.Collections.Generic.List<int>();

            if (!s.hasSword) { opts.Add("Sharpen sword  (you need a sword first)"); acts.Add(-1); }
            else if (Forge.NextSwordPrice(s) < 0) { opts.Add("Sword: " + Forge.SwordName(s) + "  (finest I can do)"); acts.Add(-1); }
            else if (Forge.SwordLock(s) != null) { opts.Add("Temper sword  (needs the " + Forge.SwordLock(s) + " lit)"); acts.Add(-1); }
            else { opts.Add("Sharpen sword -> Lv " + (Forge.SwordLevel(s) + 1) + "  (" + Forge.NextSwordPrice(s) + " gold)"); acts.Add(0); }

            if (Forge.NextArmorPrice(s) < 0) { opts.Add("Armor: fully reinforced"); acts.Add(-1); }
            else if (Forge.ArmorLock(s) != null) { opts.Add("Reinforce armor  (needs the " + Forge.ArmorLock(s) + " lit)"); acts.Add(-1); }
            else { opts.Add("Reinforce armor  +1 heart  (" + Forge.NextArmorPrice(s) + " gold)"); acts.Add(1); }

            if (s.HasItem("knives"))
            {
                if (Forge.NextKnifePrice(s) < 0) { opts.Add("Knives: honed"); acts.Add(-1); }
                else { opts.Add("Hone throwing knives  (" + Forge.NextKnifePrice(s) + " gold)"); acts.Add(2); }
            }
            opts.Add("What does this do?"); acts.Add(3);
            opts.Add("Leave"); acts.Add(4);

            int pick = 0;
            yield return Ask("The forge is hot.   You have " + s.gold + " gold.", opts.ToArray(), i => pick = i);
            int act = acts[pick];
            if (act == 4) { yield return Say("Mind that edge out there."); yield break; }
            if (act == -1) { yield return Say(opts[pick].Contains("needs") ? "Not yet. The forge needs more light before I can do that." : "Nothing more I can do there."); continue; }
            if (act == 3)
            {
                yield return Say(
                    "Sharpening: every swing bites harder, and a charged swing comes quicker.",
                    "Armor: I rivet another plate on - that's another heart before you go down.",
                    "Knives: a keener edge, so each throw hurts more. And it all stays with you, wherever you go.");
                continue;
            }

            int price = act == 0 ? Forge.NextSwordPrice(s) : act == 1 ? Forge.NextArmorPrice(s) : Forge.NextKnifePrice(s);
            if (s.HasFlag("forge_free")) { price = 0; s.ClearFlag("forge_free"); yield return Say("This one's on the house - for the ore."); }
            if (!s.SpendGold(price)) { yield return Say("That's " + price + " gold. Come back when your purse is heavier."); continue; }

            for (int i = 0; i < 3; i++) { AudioFx.Play("slam", 1.2f + i * 0.1f, 0.6f); yield return new WaitForSeconds(0.28f); }
            AudioFx.Play("solve");
            if (Hud != null) Hud.Flash(new Color(1f, 0.6f, 0.25f, 0.3f), 0.5f);
            if (act == 0)
            {
                s.SetFlag("forge_sword_" + (Forge.SwordLevel(s) + 1));
                if (Hud != null) Hud.ShowCaption(Forge.SwordName(s) + "!   More damage, a quicker charge.", 3.5f);
                yield return Say(Forge.SwordLevel(s) >= Forge.MaxSword ? "There. Lantern-light in the steel. That's the finest blade I've ever made." : "There. Feel the edge on that.");
            }
            else if (act == 1)
            {
                s.SetFlag("forge_armor_" + (Forge.ArmorLevel(s) + 1));
                if (Hud != null) Hud.ShowCaption("Armor reinforced!   +1 heart.", 3.5f);
                var pc = Player();
                if (pc != null) pc.Heal(1);
                yield return Say("Snug. That'll turn a claw or two.");
            }
            else
            {
                s.SetFlag("forge_knives_1");
                if (Hud != null) Hud.ShowCaption("Knives honed!   Each throw hits harder.", 3.5f);
                yield return Say("Balanced and sharp. Don't catch them by the blade.");
            }
        }
    }
}
