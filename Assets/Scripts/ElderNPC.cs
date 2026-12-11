using System.Collections;
using UnityEngine;

public class ElderNPC : Interactable
{
    [TextArea] public string[] intro =
    {
        "You made it back... and with a sword, no less. Sit with me a moment.",
        "Something has spread out of the Cursed Land. Creatures that never harmed anyone now bare their teeth.",
        "Long ago, three shrine lanterns were lit to hold that land's darkness back. One by one, they have gone dark.",
        "If the lanterns are relit and brought home, the curse will lift. I am too old to walk those roads.",
    };
    public string question = "Will you find the three lanterns?";
    public string[] options = { "I'll find them.", "Why me?" };
    [TextArea] public string[] whyMe =
    {
        "Because you stood your ground against one of the changed ones - and you won.",
        "No one else here has done that.",
    };
    [TextArea] public string[] accepted =
    {
        "Thank you. Take this potion - and visit the shop before you go.",
        "The first lantern lies in the Cursed Land, east of the village. Rest at the waystone if you need to.",
    };
    [TextArea] public string[] afterQuest =
    {
        "The first lantern waits in the Cursed Land, past the forest to the east.",
        "Don't forget: press Tab to check your quests.",
    };

    [TextArea] public string[] afterFirstLantern =
    {
        "The first lantern... it burns again! I can feel the air growing lighter already.",
        "Two remain. The second was kept in the old crypt beneath the graveyard, where the dead were laid to rest.",
        "The graveyard is at the north-west corner of the village. Hold the lantern up to the pedestal by the crypt door.",
        "Rest, heal, and when you are ready - the crypt awaits. Be careful. The dead do not sleep soundly anymore.",
    };

    [TextArea] public string[] afterSecondLantern =
    {
        "Two lanterns, burning together... I never thought I would see it again.",
        "A ghost spoke to you? Of our protector?  ...I had feared it. I had hoped I was only an old man jumping at shadows.",
        "The last lantern was carried up to the islands that drift above the void.",
        "The old stair at the north-east of the village has begun to glow. Climb it - and face whatever waits at the top.",
    };

    void Awake()
    {
        Fix(whyMe, "with nothing but your fists.", "Because you stood your ground against one of the changed ones - and you won.");
        Fix(accepted, "beyond the forest, in the Cursed Land itself.", "in the Cursed Land, east of the village.");
    }

    static void Fix(string[] lines, string oldPart, string newText)
    {
        if (lines == null) return;
        for (int i = 0; i < lines.Length; i++)
            if (lines[i] != null && lines[i].Contains(oldPart))
                lines[i] = oldPart.EndsWith("itself.") ? lines[i].Replace(oldPart, newText) : newText;
    }

    protected override IEnumerator Interact()
    {
        if (State.HasFlag("curse_lifted") && State.HasFlag("epilogue_welcome"))
        {
            bool kept = StoryScript.KeptBrother;
            if (State.HasFlag("game_complete"))
                yield return Say(kept ? "He came by this morning. Didn't say a word. Just fixed my shutter and left." : "The lanterns burned all night. Come up the hill with us in the autumn - we'll light them together.",
                                 kept ? "...It's a start. More than I deserve." : "...You have a good face for lantern-light, child. You always did.");
            else
                yield return Say(kept ? "Go home. He'll be waiting. Don't keep him waiting - not again." : "Still here? Go on home. The village will still be standing in the morning - I promise.");
            yield break;
        }
        if (State.HasFlag("curse_lifted"))
        {
            if (StoryScript.KeptBrother)
                yield return Say("The hill is dark. And you brought him home.",
                                 "I took you from each other, child. I fed the last of that lantern with everything you had of him, so you wouldn't follow him into the dark.",
                                 "I thought forgetting would be kinder. It never is. I'm sorry.",
                                 "Go home. Both of you.");
            else
                yield return Say("The lanterns are burning on the hill, and they'll never need feeding again. Maren has her song back. Pip has his father.",
                                 "...You don't remember him. Do you. Anything at all.",
                                 "No. Good. That was what he wanted. ...That is what I keep telling myself.",
                                 "Go home, rest. You've earned the quiet.");
            State.SetFlag("epilogue_elder");
            yield break;
        }
        if (State.HasItem("shrine_lantern_2"))
        {
            if (!State.HasFlag("told_lantern_2"))
            {
                yield return Say(afterSecondLantern);
                State.SetFlag("told_lantern_2");
                State.SetFlag("chapter3_done");
            }
            else yield return Say(afterSecondLantern[2], afterSecondLantern[3]);
            yield break;
        }
        if (State.HasItem("shrine_lantern_1") && !State.HasFlag("told_lantern_1"))
        {
            yield return Say(afterFirstLantern);
            State.SetFlag("told_lantern_1");
            State.SetFlag("chapter2_done");
            yield break;
        }
        if (State.HasFlag("told_lantern_1") && !State.HasFlag("elder_keeper"))
        {
            yield return Say("You came. Good. Sit - my crow found you, then. The first lantern... I can feel it from here.",
                             "There is something I should have told you before you left.",
                             "The lanterns had a keeper once. The village's protector. I raised him myself, after his parents passed.",
                             "He was young - younger than you'd think. He sat up with those lanterns every night of his life.",
                             "He vanished the night the first lantern went dark. I told myself the dark took him.");
            int pick = 0;
            yield return Ask("...", State.HasFlag("warden_glimpse1")
                                    ? new[] { "I saw someone out there. Their lantern gave no light.", "What was he like?" }
                                    : new[] { "Do you think he's still alive?", "What was he like?" }, i => pick = i);
            if (pick == 0)
                yield return Say(State.HasFlag("warden_glimpse1") ? "...A lantern that gave no light." : "...I stopped letting myself hope, a long time ago.",
                                 "No. No, it can't be him. Forget I said anything.",
                                 "The crypt, child. The second lantern is what matters now.");
            else
                yield return Say("Brave. Stubborn. He'd sit up all night by the lanterns, as if he could hold the dark back with his own two hands.",
                                 "Every autumn he'd carry a little one up the hill on his shoulders. The little one held the lantern. Never dropped it once.",
                                 "...I don't know why I'm telling you this.",
                                 "...Go on, now. The crypt beneath the Old Graveyard. The second lantern is what matters.");
            State.SetFlag("elder_keeper");
            yield break;
        }
        if (State.HasFlag("told_lantern_1")) { yield return Say(afterFirstLantern[1], afterFirstLantern[2], afterFirstLantern[3]); yield break; }
        if (State.HasFlag("lantern_quest")) { yield return Say(afterQuest); yield break; }

        int choice = 0;
        if (intro != null && intro.Length >= 4)
        {
            yield return Say(intro[0], intro[1]);
            yield return Ask("...", new[] { "What happened to them?", "One of them attacked me in the forest." }, i => choice = i);
            if (choice == 0)
                yield return Say("Gentle things - foxes, beetles, the little slimes. Overnight their eyes went red as embers.");
            else
                yield return Say("Then you've seen it for yourself. That poor creature was one of ours once, you know. Just a mushroom-sprite from the glade.");
            var rest = new string[intro.Length - 2];
            System.Array.Copy(intro, 2, rest, 0, rest.Length);
            yield return Say(rest);
            choice = 0;
        }
        else yield return Say(intro);
        yield return Ask(question, options, i => choice = i);
        if (choice == 1)
        {
            yield return Say(whyMe);
            yield return Ask(question, new[] { options[0] }, i => choice = i);
        }
        yield return Say(accepted);
        State.SetFlag("lantern_quest");
        State.AddPotion();
        State.StartQuest("lanterns", "The Three Lanterns", "Find the three shrine lanterns that hold back the curse. The Elder says the first lies in the Cursed Land.", 3);
    }
}
