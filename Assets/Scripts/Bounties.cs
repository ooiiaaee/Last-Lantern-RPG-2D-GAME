using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class BountyBoard : MonoBehaviour
{
    public class Bounty { public string title, stat; public int goal, gold; public bool potion; }

    static readonly Bounty[] Pool =
    {
        new Bounty { title = "Thin the herd - defeat 12 creatures", stat = "kills", goal = 12, gold = 30 },
        new Bounty { title = "Elite hunt - defeat 2 elite foes", stat = "elites", goal = 2, gold = 70, potion = true },
        new Bounty { title = "Fresh catch - catch 3 fish", stat = "fish", goal = 3, gold = 25 },
        new Bounty { title = "Silver for silver - catch a Silverfin", stat = "fish_silverfin", goal = 1, gold = 35 },
        new Bounty { title = "Bone collector - defeat 8 skeletons", stat = "kill_Skeleton", goal = 8, gold = 40 },
        new Bounty { title = "Lights out - defeat 6 wisps", stat = "kill_Wisp", goal = 6, gold = 35 },
        new Bounty { title = "Web cutter - defeat 6 spiders", stat = "kill_Spider", goal = 6, gold = 35 },
        new Bounty { title = "Shield work - parry 3 attacks", stat = "parries", goal = 3, gold = 40, potion = true },
        new Bounty { title = "Clumsy hero - smash 8 pots and crates", stat = "smashed", goal = 8, gold = 20 },
        new Bounty { title = "Ghost story - defeat 5 ghosts", stat = "kill_Ghost", goal = 5, gold = 35 },
        new Bounty { title = "Bat swatter - defeat 6 bats", stat = "kill_Bat", goal = 6, gold = 30 },
        new Bounty { title = "Slime time - defeat 8 slimes", stat = "kill_Slime", goal = 8, gold = 25 },
        new Bounty { title = "Light work - use lantern powers 5 times", stat = "powers", goal = 5, gold = 30 },
        new Bounty { title = "Nimble - make 3 perfect dodges", stat = "dodges", goal = 3, gold = 40, potion = true },
    };
    const int Slots = 3;

    static GameState S => GameState.Instance;
    static int PoolIndex(int slot) => S.Stat("bounty_slot" + slot) - 1;
    static int Progress(int slot) { int i = PoolIndex(slot); return i < 0 ? 0 : Mathf.Max(0, S.Stat(Pool[i].stat) - S.Stat("bounty_base" + slot)); }

    static void Post(int slot)
    {
        var taken = new HashSet<int>();
        for (int k = 0; k < Slots; k++) if (k != slot && PoolIndex(k) >= 0) taken.Add(PoolIndex(k));
        var choices = new List<int>();
        for (int i = 0; i < Pool.Length; i++)
        {
            if (taken.Contains(i)) continue;
            if (Pool[i].stat == "parries" && !S.hasShield) continue;
            if (Pool[i].stat == "powers" && !LanternPowers.AnyUnlocked) continue;
            choices.Add(i);
        }
        int pick = choices[Random.Range(0, choices.Count)];
        S.SetStat("bounty_slot" + slot, pick + 1);
        S.SetStat("bounty_base" + slot, S.Stat(Pool[pick].stat));
    }

    static string Short(Bounty b)
    {
        int i = b.title.IndexOf(" - ");
        string t = i >= 0 ? b.title.Substring(i + 3) : b.title;
        return char.ToUpper(t[0]) + t.Substring(1);
    }

    static void EnsurePosted() { for (int k = 0; k < Slots; k++) if (PoolIndex(k) < 0) Post(k); }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded += (s, m) => Attach();
        Attach();
    }

    static void Attach()
    {
        if (SceneManager.GetActiveScene().name != "Village" || FindFirstObjectByType<BountyBoard>() != null || !GameState.Exists) return;
        new GameObject("BountyBoard").AddComponent<BountyBoard>();
    }

    IEnumerator Start()
    {
        yield return null; yield return null;
        var avoid = new List<Vector2>();
        foreach (var p in FindObjectsByType<FishingPond>(FindObjectsSortMode.None)) avoid.Add(p.transform.position);
        var spot = FishingPond.FindOpenSpot(2, 1, 0.6f, avoid);
        if (spot == null) { Destroy(gameObject); yield break; }
        transform.position = spot.Value;
        var sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = BoardSprite();
        sr.sortingOrder = 4;
        gameObject.AddComponent<YSort>();
        var col = gameObject.AddComponent<BoxCollider2D>();
        col.size = new Vector2(1.6f, 0.4f);
        col.offset = new Vector2(0f, -0.7f);
        var t = new GameObject("Read");
        t.transform.SetParent(transform, false);
        var trig = t.AddComponent<BoxCollider2D>();
        trig.isTrigger = true; trig.size = new Vector2(2.6f, 2.4f); trig.offset = new Vector2(0f, -0.6f);
        var r = t.AddComponent<BountyNotices>();
        r.speakerName = "Bounty Board";
        r.promptText = "Press E to read the bounty board";
    }

    static Sprite BoardSprite()
    {
        string[] rows =
        {
            "..OOOOOOOOOOOOOOOOOOOOOOOOOOOO..",
            ".OWWWWWWWWWWWWWWWWWWWWWWWWWWWWO.",
            "OWBBBBBBBBBBBBBBBBBBBBBBBBBBBBWO",
            "OWBPPPPPPBBBBPPPPPPBBBBPPPPPPBWO",
            "OWBPRPPPPBBBBPPRPPPBBBBPPPPRPBWO",
            "OWBPLLLLPBBBBPLLLLPBBBBPLLLLPBWO",
            "OWBPPPPPPBBBBPPPPPPBBBBPPPPPPBWO",
            "OWBPLLLPPBBBBPLLLPPBBBBPLLLPPBWO",
            "OWBPPPPPPBBBBPPPPPPBBBBPPPPPPBWO",
            "OWBPLLPPPBBBBPLLLLPBBBBPLLPPPBWO",
            "OWBPPPPPPBBBBPPPPPPBBBBPPPPPPBWO",
            "OWBBBBBBBBBBBBBBBBBBBBBBBBBBBBWO",
            "OWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWO",
            ".OOOOOOOOOOOOOOOOOOOOOOOOOOOOOO.",
            "....OWWO..............OWWO......",
            "....OWWO..............OWWO......",
            "....OWWO..............OWWO......",
            "....OWWO..............OWWO......",
            "....OWWO..............OWWO......",
            "....OOOO..............OOOO......",
        };
        int h = rows.Length, w = rows[0].Length;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                char c = x < rows[h - 1 - y].Length ? rows[h - 1 - y][x] : '.';
                Color32 col = c == 'O' ? new Color32(52, 30, 16, 255) : c == 'W' ? new Color32(150, 98, 52, 255) : c == 'B' ? new Color32(112, 72, 40, 255)
                            : c == 'P' ? new Color32(236, 222, 186, 255) : c == 'L' ? new Color32(140, 120, 100, 255) : c == 'R' ? new Color32(200, 60, 60, 255) : new Color32(0, 0, 0, 0);
                tex.SetPixel(x, y, col);
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
    }

    public class BountyNotices : Interactable
    {
        protected override IEnumerator Interact()
        {
            if (!S.HasFlag("lantern_quest")) { yield return Say("The board is bare. Nobody's posted a notice in months."); yield break; }
            if (!S.HasFlag("bounty_intro"))
            {
                S.SetFlag("bounty_intro");
                yield return Say("Fresh notices, pinned up by the watch:  \"Hunters wanted. Rewards paid in coin.\"",
                                 "Each notice counts from the day it goes up. Come back to the board to claim your pay.");
            }
            EnsurePosted();
            while (true)
            {
                var opts = new List<string>();
                for (int k = 0; k < Slots; k++)
                {
                    var b = Pool[PoolIndex(k)];
                    int p = Mathf.Min(Progress(k), b.goal);
                    opts.Add((p >= b.goal ? "Claim: " : "") + Short(b) + "   " + p + "/" + b.goal + "   " + b.gold + "g" + (b.potion ? "+potion" : ""));
                }
                opts.Add("Leave");
                int pick = 0;
                yield return Ask("Bounties   (claimed so far: " + S.Stat("bounties") + ")", opts.ToArray(), i => pick = i);
                if (pick >= Slots) yield break;
                var bounty = Pool[PoolIndex(pick)];
                if (Progress(pick) < bounty.goal) { yield return Say("Not done yet - " + Progress(pick) + " of " + bounty.goal + "."); continue; }
                S.AddGold(bounty.gold);
                if (bounty.potion) S.AddPotion();
                S.AddStat("bounties");
                AudioFx.Play("coin"); AudioFx.Play("solve", 1.2f, 0.6f);
                if (Hud != null) Hud.ShowCaption("Bounty claimed!   +" + bounty.gold + " gold" + (bounty.potion ? " and a potion" : ""), 3f);
                Post(pick);
            }
        }
    }
}
