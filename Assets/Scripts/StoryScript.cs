using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class StoryScript : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        SceneManager.sceneLoaded += OnLoaded;
        OnLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    static GameState S => GameState.Exists ? GameState.Instance : null;
    static bool Flag(string f) => S != null && S.HasFlag(f);

    static void OnLoaded(Scene scene, LoadSceneMode mode)
    {
        if (BossRush.Active) return;
        switch (scene.name)
        {
            case "House": House(); break;
            case "ForestPath": Forest(); break;
            case "Village": Village(); break;
            case "Crypt": Crypt(); break;
            case "Summit": Summit(); break;
        }
    }

    static StoryScript Runner()
    {
        var r = FindFirstObjectByType<StoryScript>();
        return r != null ? r : new GameObject("StoryScript").AddComponent<StoryScript>();
    }

    static void CaptionLater(float delay, string text, float seconds)
    {
        Runner().StartCoroutine(CaptionRoutine(delay, text, seconds));
    }

    static IEnumerator CaptionRoutine(float delay, string text, float seconds)
    {
        yield return new WaitForSeconds(delay);
        while (PrologueHUD.Instance != null && PrologueHUD.Instance.DialogueOpen) yield return null;
        if (PrologueHUD.Instance != null) PrologueHUD.Instance.ShowCaption(text, seconds);
    }

    const string ReturnHome = "Home. The second bed is still made. You don't look at it for long.";

    static void House()
    {
        var hud = FindFirstObjectByType<PrologueHUD>();
        string ReturnHome = !Flag("curse_lifted") ? StoryScript.ReturnHome
                          : KeptBrother ? "Home. Your brother is asleep in the second bed. Finally."
                          : "Home. It's very quiet.";
        foreach (var pa in FindObjectsByType<PrologueAftermath>(FindObjectsSortMode.None))
            if (!string.IsNullOrEmpty(pa.returnCaption) && pa.returnCaption.StartsWith("Home.")) pa.returnCaption = ReturnHome;
        if (hud != null && !string.IsNullOrEmpty(hud.startCaption) && hud.startCaption.StartsWith("Home.")) hud.startCaption = ReturnHome;

        if (!Flag("prologue_encounter") && !Flag("story_woke"))
        {
            if (S != null) S.SetFlag("story_woke");
            CaptionLater(1.2f, "Morning. The house is quiet.", 3f);
        }

        SecondBed();
        Drawing();
        if (Flag("curse_lifted"))
        {
            foreach (var e in FindObjectsByType<EpilogueHome>(FindObjectsSortMode.None)) e.epilogue = KeptBrother ? HomeKeep : HomeLight;
            var look = GameObject.Find("SecondBedLook");
            if (look != null && look.TryGetComponent(out InspectSpot spot))
            {
                spot.lines = spot.linesAgain = KeptBrother
                    ? new[] { "Your brother's bed. Slept in. Unmade, like always.", "You leave it that way." }
                    : new[] { "A second bed, neatly made.", "You've never known whose it is. You make it every morning anyway." };
                if (KeptBrother && look.transform.parent == null)
                {
                    var bed = GameObject.Find("SecondBed");
                    if (bed != null && bed.TryGetComponent(out SpriteRenderer bsr)) bsr.color = Color.white;
                }
            }
        }
    }

    static void SecondBed()
    {
        if (GameObject.Find("SecondBed") != null) return;
        GameObject bed = null, lamp = null;
        foreach (var sr in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
        {
            if (sr.sprite == null) continue;
            string n = sr.gameObject.name, sn = sr.sprite.name;
            if (bed == null && (n == "props_7" || sn == "props_7")) bed = sr.gameObject;
            if (lamp == null && (n == "interior_17" || sn == "interior_17")) lamp = sr.gameObject;
        }
        if (bed == null) return;
        var bsr = bed.GetComponent<SpriteRenderer>();
        Bounds bb = bsr.bounds;
        float left = lamp != null ? lamp.GetComponent<SpriteRenderer>().bounds.max.x + 0.08f : bb.max.x + 0.7f;
        if (left + bb.size.x > -0.05f) left = -0.05f - bb.size.x;

        var copy = Instantiate(bed, bed.transform.parent);
        copy.name = "SecondBed";
        copy.transform.position = bed.transform.position + new Vector3(left - bb.min.x, 0f, 0f);
        var csr = copy.GetComponent<SpriteRenderer>();
        csr.color = new Color(0.86f, 0.84f, 0.82f, 1f);
        foreach (var mb in copy.GetComponents<MonoBehaviour>())
            if (!(mb is YSort)) Destroy(mb);
        foreach (var c in copy.GetComponents<Collider2D>()) c.enabled = true;

        var cb = csr.bounds;
        Spot("SecondBedLook", new Vector2(cb.center.x, cb.min.y - 0.25f), new Vector2(cb.size.x, 0.6f),
            "Press E to look",
            "story_second_bed",
            new[]
            {
                "A second bed. Neatly made. Dust on the blanket.",
                "...Whose is this?",
                "You can't remember. That's strange. You feel like you should.",
            },
            new[] { "The second bed. Still made. Still dusty." });
    }

    static void Drawing()
    {
        if (GameObject.Find("WallDrawing") != null) return;
        var sprite = PixelIcons.Art("drawing_pinned");
        if (sprite == null) return;
        var door = GameObject.Find("Door");
        float x = door != null ? door.transform.position.x + 1.6f : 2.1f;
        var go = new GameObject("WallDrawing");
        go.transform.position = new Vector3(x, 2.35f, 0f);
        go.transform.localScale = new Vector3(1.5f, 1.5f, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        GameObject bed = GameObject.Find("props_7");
        if (bed != null && bed.TryGetComponent(out SpriteRenderer bsr)) sr.sortingLayerID = bsr.sortingLayerID;
        go.AddComponent<YSort>();

        Spot("DrawingLook", new Vector2(x, 1.75f), new Vector2(0.9f, 0.6f),
            "Press E to look",
            "story_drawing",
            new[]
            {
                "A child's drawing. Two stick figures holding a lantern. One tall, one small.",
                "The tall one's face has been scribbled out.",
            },
            new[] { "Two figures and a lantern. The tall one has no face." });
    }

    static void Spot(string name, Vector2 at, Vector2 size, string prompt, string flag, string[] first, string[] again)
    {
        var go = new GameObject(name);
        go.transform.position = at;
        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = size;
        var spot = go.AddComponent<InspectSpot>();
        spot.promptText = prompt;
        spot.speakerName = "";
        spot.flag = flag;
        spot.lines = first;
        spot.linesAgain = again;
    }

    static void Forest()
    {
        foreach (var e in FindObjectsByType<EncounterTrigger>(FindObjectsSortMode.None))
            e.lines = new[]
            {
                "...!",
                "A kid? You shouldn't be out here alone. Not anymore.",
                "I came looking for my sister. She went east, after the lanterns, and she -",
                "...",
                "Why can't I remember her name?",
            };
        foreach (var f in FindObjectsByType<FightDirector>(FindObjectsSortMode.None))
            f.endingNarration = new[]
            {
                "The creature was gone. Only a mark remained on the ground - pulsing, like a heartbeat.",
                "It pointed east. Past the forest. Past the village. Toward the land the old songs called cursed.",
                "That same night, a shrine lantern flickered... and went out.",
                "And somewhere in that dark, someone who had sworn to keep it lit sat down beside it...",
                "...and said a name you no longer remember.",
            };
        if (!Flag("prologue_encounter") && !Flag("story_door"))
        {
            if (S != null) S.SetFlag("story_door");
            CaptionLater(1.5f, "The door sticks, like always. Like someone used to fix it.", 3.5f);
        }
    }

    static int Stage()
    {
        if (S == null) return 0;
        if (S.HasItem("shrine_lantern_2") || S.HasItem("shrine_lantern_3")) return 2;
        return S.HasItem("shrine_lantern_1") ? 1 : 0;
    }

    public static bool KeptBrother => Flag("ending_keep");

    static readonly System.Collections.Generic.Dictionary<string, string[][]> Changes = new System.Collections.Generic.Dictionary<string, string[][]>
    {
        ["Maiden"] = new[]
        {
            new[] { "The sporelings in my garden are calmer since the light came back.", "...I planted berries yesterday. I don't know why. I don't even like berries." },
            new[] { "Everyone's so happy about the lights. They're singing in the square.", "...Then why do I keep crying?" },
            new[] { "I remembered my brother this morning. He's been gone three winters.", "It hurts. But I'd rather miss him properly than not at all.", "Welcome home." },
            new[] { "It's so dark at night now. But the little ones are gentle again.", "We light candles. It's enough. Welcome home - both of you." },
        },
        ["Pip"] = new[]
        {
            new[] { "Hey! Did you see my - my...", "...", "Who was I waiting for?", "I'll just stay a bit longer. In case I remember." },
            new[] { "I'm not waiting for anyone. I just like the gate.", "...Do you ever feel like you forgot something really, really important?" },
            new[] { "My dad came home! He was in the Cursed Land the whole time - he said he forgot the way back!", "He says thank you. ...He asked who you were with, up on the hill.", "You were by yourself. Weren't you?" },
            new[] { "Dad's not coming back. Is he.", "...That's okay. Your brother came back. So people CAN come back.", "I'll keep waiting. It's not so bad, now I know that." },
        },
        ["Old Maren"] = new[]
        {
            new[] { "The lantern on the hill is burning again! I went up to sing to it...", "...I could only find two verses this time.", "Two. I had three yesterday. Didn't I?" },
            new[] { "One verse left, dear. I sing it every night, so it can't take that one too.", "Bring them all home. Whatever it costs. ...That's what we always said." },
            new[] { "Listen! It came back to me this morning - all four verses!", "There's a line in the last one about two brothers carrying a lantern up the hill.", "Isn't that lovely? I don't know who it's about." },
            new[] { "The lanterns are dark for good, they say. The song went with them.", "So I'm writing a new one. It isn't very good yet.", "Come back and hear it, dear. Bring your brother." },
        },
        ["Guard"] = new[]
        {
            new[] { "Funny. My list says ten names now.", "I could swear it was eleven this morning." },
            new[] { "Nine names. I've stopped counting.", "The stair north-east is glowing. Whatever you're doing up there - finish it." },
            new[] { "Twelve names on my list. All twelve came back to me. Eleven came home.", "...The twelfth I can't read. The ink's run." },
            new[] { "I burned my list. Started a new one: people who came home.", "It's got one name on it so far. Your brother's." },
        },
        ["Villager?"] = new[]
        {
            new[] { "It's louder now. The lantern on the hill...", "It's hungry. Can't you hear it chewing?" },
            new[] { "Names, names... one of them's yours, you know.", "Well. Half of yours." },
            new[] { "It's quiet. No more names. Except one, very faint...", "It sounds like it's saying goodbye." },
            new[] { "The whispering stopped. All of it.", "...It's lonely, isn't it. A quiet head." },
        },
    };

    static void ApplyChanges(TalkNPC npc, string key)
    {
        if (key == null || !Changes.TryGetValue(key, out var c)) return;
        int st = Stage();
        if (st > 0) npc.linesAfterFlag = c[st - 1];
        npc.epilogueLines = KeptBrother ? c[3] : c[2];
    }

    static bool Starts(string[] lines, string prefix) => lines != null && lines.Length > 0 && lines[0] != null && lines[0].StartsWith(prefix);

    static void Village()
    {
        foreach (var npc in FindObjectsByType<TalkNPC>(FindObjectsSortMode.None))
        {
            string key = npc.speakerName == "Villager" ? (Starts(npc.lines, "You're back!") ? "Maiden" : null) : npc.speakerName;
            switch (npc.speakerName)
            {
                case "Villager":
                    if (!Starts(npc.lines, "You're back!")) break;
                    npc.lines = new[]
                    {
                        "You're back! We heard the noise from the forest... was it one of them?",
                        "They used to be gentle, the sporelings. My little brother fed them berries from his hand.",
                        "...",
                        "...I don't have a little brother.",
                        "Sorry. I don't know why I said that. Go and see the Elder - north end of the square.",
                    };
                    npc.linesAfterFlag = new[] { "The Elder sent you after the lanterns? Then may the light keep you.", "...Keep yourself, too." };
                    break;

                case "Villager?":
                    npc.lines = new[]
                    {
                        "The lanterns... can you hear them? They're whispering.",
                        "Not words. Names. Hundreds of names.",
                        "Heh... sorry. Sorry. What were we talking about?",
                    };
                    break;

                case "Pip":
                    npc.lines = new[]
                    {
                        "Are you gonna fight monsters? Can I come?",
                        "...Mum says no.",
                        "I'm waiting for my dad. He went to fix the lanterns with the lantern-keeper.",
                        "That was ages ago. But he promised. So I'm waiting.",
                    };
                    npc.linesAfterFlag = new[] { "When the lanterns are lit again, Dad'll come home. That's how it works, right?", "...Right?" };
                    npc.wantHint = "...Hey, you don't have an apple, do you? I've been waiting since breakfast.";
                    npc.wantThanks = new[]
                    {
                        "An apple! You're the best!",
                        "Here - I found these by the well.",
                        "If you see my dad out there... tell him I'm still at the gate.",
                    };
                    break;

                case "Old Maren":
                    npc.lines = new[]
                    {
                        "When I was a girl the lanterns burned every night, and we sang to them on the hill.",
                        "There was a song. Four verses. I can still sing three.",
                        "The last one's gone, dear.",
                        "Some nights I go looking for it... and there's just a quiet place where it used to be.",
                    };
                    npc.linesAfterFlag = new[] { "Bring them home, dear. I'd like to hear the singing one more time.", "...Maybe the last verse will come back with them." };
                    npc.wantThanks = new[]
                    {
                        "Oh, bless you, dear. Still warm.",
                        "Take this - my mother's tonic. And you have your brother's eyes, you know.",
                        "...",
                        "Your brother. Did you have one?",
                        "Oh, listen to me. Old women and their muddles.",
                    };
                    break;

                case "Guard":
                    npc.lines = new[]
                    {
                        "This road runs east to the Cursed Land. My orders are to turn people back.",
                        "I keep a list. Everyone who's gone east. Eleven names.",
                        "...There used to be twelve. I don't remember crossing one out.",
                        "Go and see the Elder first. If the Elder says you go, you go.",
                    };
                    break;
            }
            ApplyChanges(npc, key);
        }

        foreach (var elder in FindObjectsByType<ElderNPC>(FindObjectsSortMode.None))
        {
            elder.intro = new[]
            {
                "You made it back... and with a sword, no less. Sit with me a moment.",
                "Something has crept out of the Cursed Land. Creatures that never harmed anyone now bare their teeth.",
                "Long ago, three shrine lanterns were lit to hold that dark back. One by one, they have gone out.",
                "If they're lit again and brought home, the curse will lift. I am too old to walk those roads.",
            };
            elder.whyMe = new[]
            {
                "Because you stood your ground against one of the changed ones - and you won.",
                "...And because it was always going to be one of you two.",
                "...",
                "One of the young ones, I mean. Never mind an old man.",
            };
            elder.accepted = new[]
            {
                "Thank you, child. Take this potion - and visit the shop before you go.",
                "The first lantern lies in the Cursed Land, east of the village. Rest at the waystone if you need to.",
                "Child...",
                "If the lantern shows you anything strange out there - a face, a voice you almost know...",
                "...don't follow it. Just bring the light home.",
            };
            elder.afterFirstLantern = new[]
            {
                "The first lantern burns again. I felt it... and Maren came to me in tears. Another verse, gone. Everything has its price, child.",
                "The second was kept in the old crypt beneath the graveyard, where the dead were laid to rest.",
                "The graveyard is at the north-west corner of the village. Hold the lantern up to the pedestal by the crypt door.",
                "Rest, heal, and when you are ready - the crypt awaits. Be careful. The dead do not sleep soundly anymore.",
            };
            elder.afterSecondLantern = new[]
            {
                "Two lanterns, burning together. The whole square is singing... the songs they still remember.",
                "The gravekeeper spoke to you? ...Whatever he told you about me, child - I had my reasons. I still believe that.",
                "The last lantern was carried up to the islands that drift above the void.",
                "The old stair at the north-east of the village has begun to glow. Climb it. He'll be at the top. ...Whoever waits there, I mean.",
            };
        }
    }

    static void Crypt()
    {
        foreach (var g in FindObjectsByType<GhostNPC>(FindObjectsSortMode.None))
        {
            g.intro = new[]
            {
                "...You can see me? Then you carry a lantern's light. It has been so long since anyone did.",
                "I kept this graveyard once. I carved every name on every stone - so the lanterns couldn't take them.",
            };
            g.whyHere = new[]
            {
                "Because someone has to remember. The lanterns can eat a song, a face, a name...",
                "...but not what's carved in stone. So I stay, and I keep the names.",
            };
            g.reveal = new[]
            {
                "The lanterns did not fail on their own. They were put out, one by one. By their keeper.",
                "He found out what they burn on. Not oil, child. Us. What we remember.",
                "He came down here with a light that burned black - his own memories, burning instead of ours. He bound the Guardian to keep this lantern dark.",
                "...You have his eyes, you know. Hm. I've said too much. Light all three, and he will be waiting for you.",
            };
            g.after = new[]
            {
                "The Guardian waits beyond the next hall. Rest at the stone first.",
                "Strike when it lowers its mace. And when the ground glows red... don't be standing there.",
            };
        }
    }

    static void Summit()
    {
        foreach (var d in FindObjectsByType<SummitDirector>(FindObjectsSortMode.None))
        {
            d.intro = new[]
            {
                "So. You came after all. Of course you did. You never could stay home.",
                "...You don't know me. Good. That was the point.",
                "I kept those lanterns since I was younger than you. Every autumn they burned brighter - and every autumn the village forgot a little more.",
                "Mother's face. Father's voice. Maren's song. They ate it all... and the dark came to the glow, like moths.",
                "So I put them out, and fed my own flame instead. It's been eating me ever since. There isn't much left.",
            };
            d.question = "Will you let me finish what I started?";
            d.options = new[] { "No. I'm taking the light home.", "...Who are you?" };
            d.protector = new[]
            {
                "Nobody. Not anymore.",
                "...You used to ride on my shoulders up the hill, every autumn. You held the lantern. You never once dropped it.",
            };
            d.begin = new[] { "Then show me your light is stronger than what's left of me." };
            d.defeat = new[]
            {
                "...It's... quiet. The flame is out. I can hear the wind again.",
                "You got tall.",
                "Listen. The last lantern needs something to burn on. Something big enough to last a hundred years - so it never feeds on them again.",
                "Me. Everything you have of me. The Elder took most of it, that night... but some came back up here. Didn't it?",
            };
        }
    }

    public const string FinalQuestion = "Let the lantern burn on your memory of him?";
    public static readonly string[] FinalOptions = { "Let it burn. Save them.", "No. I just found you." };
    public static readonly string[] FarewellLight =
    {
        "Good. That's my little brother.",
        "Don't be sad. You won't even know to be.",
        "Take the light home. And fix that door - it sticks.",
    };
    public static readonly string[] FarewellKeep =
    {
        "...You stubborn little -",
        "Then they stay dark. All three, forever. Nothing taken from anyone ever again... and nothing given back.",
        "...Okay. Okay. Help me up. Let's go home.",
    };
    public static readonly string[] EndingLight =
    {
        "The black flame guttered out. Across the valley, every shrine lantern flared at once - brighter than they had ever burned.",
        "In the village, an old woman woke up singing. A boy at the gate saw his father coming up the road.",
        "Everything the lanterns had ever taken came home that night. Everything but one.",
        "You walked down the stair alone. You were sure you had always been alone.",
    };
    public static readonly string[] EndingKeep =
    {
        "The black flame guttered out. Across the valley, the three shrine lanterns went cold - and stayed cold.",
        "In the forest, in the red sands, in the crypt, the changed creatures stopped... and remembered what they were.",
        "The village never got back what the lanterns had taken. But nothing would ever be taken again.",
        "Two figures came down the stair together, one leaning on the other.",
    };

    static readonly string[] HomeLight =
    {
        "You laid the old sword on the table... and, for the first time in a long while, left it there.",
        "There's a second bed by the lamp. You've never known whose it is. You make it every morning anyway.",
        "On the hill, the three lanterns burn on. They will never need feeding again.",
        "Every autumn the whole village climbs the hill to light them, and sings all four verses of Maren's song.",
        "There's a line in it about two brothers carrying a lantern up the hill.",
        "Nobody can remember who they were.",
    };
    static readonly string[] HomeKeep =
    {
        "You laid the old sword on the table... and, for the first time in a long while, left it there.",
        "Your brother slept for three days straight. On the fourth, he fixed the door.",
        "The lanterns on the hill stay dark. The nights are long now, and the village is quieter than it used to be.",
        "But the creatures are gentle again, and nothing is taken from anyone anymore.",
        "Every autumn, the two of you climb the hill anyway, with one small lantern of your own.",
        "It burns on oil. Just oil.",
    };
}

public class InspectSpot : Interactable
{
    [TextArea] public string[] lines;
    [TextArea] public string[] linesAgain;
    public string flag = "";

    protected override IEnumerator Interact()
    {
        bool seen = !string.IsNullOrEmpty(flag) && State.HasFlag(flag);
        yield return Say(seen && linesAgain != null && linesAgain.Length > 0 ? linesAgain : lines);
        if (!string.IsNullOrEmpty(flag)) State.SetFlag(flag);
    }
}
