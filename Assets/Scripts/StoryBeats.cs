using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class StoryBeats : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        SceneManager.sceneLoaded += OnLoaded;
        OnLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    static void OnLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!GameState.Exists || BossRush.Active) return;
        if (scene.name != "CursedLand" && scene.name != "Village" && scene.name != "SkyIslands") return;
        if (FindFirstObjectByType<StoryBeats>() != null) return;
        new GameObject("StoryBeats").AddComponent<StoryBeats>();
    }

    static GameState S => GameState.Instance;

    IEnumerator Start()
    {
        yield return null;
        yield return null;
        string scene = SceneManager.GetActiveScene().name;
        if (scene == "CursedLand") yield return CursedLand();
        else if (scene == "Village") yield return VillageLamps();
        else if (scene == "SkyIslands")
        {
            StartCoroutine(WardenCamp());
            yield return LookBack();
        }
    }

    static Transform Player() { var p = GameObject.FindWithTag("Player"); return p != null ? p.transform : null; }

    static bool Calm()
    {
        var hud = PrologueHUD.Instance;
        if (hud != null && hud.DialogueOpen) return false;
        var p = Player();
        var move = p != null ? p.GetComponent<PlayerMovement>() : null;
        return move != null && move.enabled;
    }

    static IEnumerator WaitCalm(float seconds)
    {
        float calmFor = 0f;
        while (calmFor < seconds)
        {
            calmFor = Calm() ? calmFor + Time.deltaTime : 0f;
            yield return null;
        }
    }

    static IEnumerator Talk(string speaker, Sprite face, params string[] lines)
    {
        var hud = PrologueHUD.Instance;
        if (hud == null) yield break;
        bool done = false;
        hud.PlayDialogue(speaker, face, lines, () => done = true);
        while (!done) yield return null;
    }

    static bool Solid(Vector2 p, float r = 0.45f)
    {
        foreach (var c in Physics2D.OverlapCircleAll(p, r))
            if (!c.isTrigger && !c.CompareTag("Player")) return true;
        return false;
    }

    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    static Sprite Art(string key, string[] rows, Dictionary<char, Color32> pal, float ppu = 16f)
    {
        if (cache.TryGetValue(key, out var s) && s != null) return s;
        int h = rows.Length, w = 0;
        foreach (var r in rows) w = Mathf.Max(w, r.Length);
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < h; y++)
        {
            string row = rows[h - 1 - y].PadRight(w, '.');
            for (int x = 0; x < w; x++)
                tex.SetPixel(x, y, pal.TryGetValue(row[x], out var c) ? (Color)c : new Color(0, 0, 0, 0));
        }
        tex.Apply();
        s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), ppu);
        cache[key] = s;
        return s;
    }

    static Sprite Glow()
    {
        if (cache.TryGetValue("glow", out var s) && s != null) return s;
        const int n = 32;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                float a = Mathf.Clamp01(1f - d);
                a = Mathf.Round(a * a * 4f) / 4f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        s = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 16f);
        cache["glow"] = s;
        return s;
    }

    static SpriteRenderer Prop(string name, Sprite sprite, Vector2 at, bool collide)
    {
        var go = new GameObject(name);
        go.transform.position = at;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 5000 - Mathf.RoundToInt(at.y * 20f);
        if (collide)
        {
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(Mathf.Min(1f, sprite.rect.width / sprite.pixelsPerUnit * 0.7f), 0.3f);
            col.offset = new Vector2(0f, 0.15f);
        }
        return sr;
    }

    public static Sprite Watcher => Art("watcher", new[]
    {
        "....OOOOO.....",
        "...OCCCCCO....",
        "..OCCDDDCCO...",
        "..OCDOOODCO...",
        "..OCDEOEDCO...",
        "..OCDOOODCO...",
        "...OCDDDCO....",
        "..OCCCCCCCO...",
        ".OCCCCCCCCCO..",
        ".OCCDCCCDCCO..",
        ".OCDCCCCCDCOO.",
        "OCCDCCCCCDCLO.",
        "OCCDCCCCCDOLLO",
        "OCCDCCCCCDOFLO",
        "OCCDCCCCCDOFLO",
        ".OCDCCCCCDOLLO",
        ".OCDCCCCCDCOO.",
        ".OCDCCCCCDCO..",
        ".OCCDCCCDCCO..",
        "OCCCDCCCDCCCO.",
        "ODDDDDDDDDDDO.",
        ".OOOOOOOOOOO..",
    }, new Dictionary<char, Color32>
    {
        { 'O', new Color32(10, 8, 14, 255) }, { 'C', new Color32(38, 31, 54, 255) }, { 'D', new Color32(24, 19, 35, 255) },
        { 'E', new Color32(255, 96, 64, 255) }, { 'L', new Color32(70, 64, 82, 255) }, { 'F', new Color32(132, 70, 176, 255) },
    });

    static readonly Dictionary<char, Color32> CrowPal = new Dictionary<char, Color32>
    {
        { 'O', new Color32(12, 10, 16, 255) }, { 'B', new Color32(42, 40, 56, 255) }, { 'H', new Color32(78, 76, 104, 255) },
        { 'E', new Color32(236, 226, 200, 255) }, { 'Y', new Color32(92, 84, 76, 255) }, { 'P', new Color32(226, 214, 180, 255) },
    };

    public static Sprite Crow => Art("crow", new[]
    {
        "....OOO.....",
        "...OBHBO....",
        "..OBEBBBO...",
        "OYYBBBBBO...",
        "..OBBHBBBO..",
        "..OBBBHBBBO.",
        "...OBBBBBBBO",
        "....OBBPPOO.",
        ".....OYOY...",
        "....OY.OY...",
    }, CrowPal);

    static Sprite CrowFlap => Art("crow_flap", new[]
    {
        "OO........OO",
        "OBO......OBO",
        ".OBO.OOOOBO.",
        "..OBBHBBBO..",
        "..OBEBBBO...",
        "OYYBBBBBO...",
        "..OBBBBBBO..",
        "...OBBBBBBO.",
        "....OBBBBOO.",
        "............",
    }, CrowPal);

    public static Sprite Book => Art("journal", new[]
    {
        "OOOOOOOOOOO.",
        "OBBBBBBBBBPO",
        "OBGGGGGGGBPO",
        "OBBBBBBBBBPO",
        "OBBBBGBBBBPO",
        "OBBBBBBBBBPO",
        "OBBBBBBBBBPO",
        "ODDDDDDDDDPO",
        "OOOOOOOOOOOO",
    }, new Dictionary<char, Color32>
    {
        { 'O', new Color32(34, 22, 16, 255) }, { 'B', new Color32(112, 68, 40, 255) }, { 'D', new Color32(84, 50, 30, 255) },
        { 'G', new Color32(214, 170, 82, 255) }, { 'P', new Color32(232, 220, 190, 255) },
    });

    static Sprite ColdFire => Art("cold_fire", new[]
    {
        "....SS..SS....",
        "..SSAAAAAASS..",
        ".SALLAAALLAAS.",
        "SAAALLALLAAAAS",
        "SAAAALLLAAAAAS",
        ".SAAAAAAAAAAS.",
        "..SSAAAAAASS..",
        "....SS..SS....",
    }, new Dictionary<char, Color32>
    {
        { 'S', new Color32(116, 112, 108, 255) }, { 'A', new Color32(66, 62, 62, 255) }, { 'L', new Color32(46, 32, 26, 255) },
    });

    static Sprite Bedroll => Art("bedroll", new[]
    {
        ".OOOOOOOOOOOOOO.",
        "OWWOGGGGGGGGGGGO",
        "OWWOGRGGGGGGRGGO",
        "OWWOGGGGGGGGGGGO",
        "OWWOGGGGRGGGGGGO",
        ".OOOOOOOOOOOOOO.",
    }, new Dictionary<char, Color32>
    {
        { 'O', new Color32(30, 24, 22, 255) }, { 'W', new Color32(200, 190, 170, 255) }, { 'G', new Color32(74, 88, 70, 255) },
        { 'R', new Color32(110, 60, 50, 255) },
    });

    static Sprite LampPost => Art("lamp_post", new[]
    {
        "..OOOO..",
        ".OLLLLO.",
        "OLYYYYLO",
        "OLYWWYLO",
        "OLYYYYLO",
        ".OLLLLO.",
        "..OPPO..",
        "...PP...",
        "...PP...",
        "...PP...",
        "...PP...",
        "...PP...",
        "...PP...",
        "...PP...",
        "...PP...",
        "..OPPO..",
        ".OPPPPO.",
        "OOOOOOOO",
    }, new Dictionary<char, Color32>
    {
        { 'O', new Color32(30, 22, 18, 255) }, { 'L', new Color32(78, 58, 38, 255) }, { 'Y', new Color32(255, 206, 112, 255) },
        { 'W', new Color32(255, 246, 214, 255) }, { 'P', new Color32(92, 68, 46, 255) },
    });

    IEnumerator CursedLand()
    {
        while (!S.HasItem("shrine_lantern_1")) yield return null;
        if (S.HasFlag("told_lantern_1")) yield break;
        yield return WaitCalm(1.5f);
        if (!S.HasFlag("warden_glimpse1")) yield return Glimpse();
        yield return new WaitForSeconds(1.2f);
        yield return WaitCalm(0.5f);
        yield return CrowLetter();
    }

    IEnumerator Glimpse()
    {
        var p = Player(); var cam = Camera.main;
        if (p == null || cam == null) yield break;
        Vector2 from = p.position, at = from;
        float halfH = cam.orthographicSize * 0.75f, halfW = halfH * cam.aspect;
        bool found = false;
        foreach (var d in new[] { new Vector2(1f, 0.6f), new Vector2(-1f, 0.6f), new Vector2(0.3f, 1f), new Vector2(-0.3f, 1f), Vector2.right, Vector2.left })
        {
            for (float dist = 6.5f; dist >= 4f && !found; dist -= 0.5f)
            {
                var c = from + d.normalized * dist;
                Vector2 camPos = cam.transform.position;
                if (Mathf.Abs(c.x - camPos.x) > halfW || Mathf.Abs(c.y - camPos.y) > halfH) continue;
                if (Solid(c) || Solid(c + Vector2.up * 0.8f)) continue;
                at = c; found = true;
            }
            if (found) break;
        }
        if (!found) { S.SetFlag("warden_glimpse1"); yield break; }

        var sr = Prop("Watcher", Watcher, at, false);
        sr.flipX = at.x > from.x;
        sr.color = new Color(1f, 1f, 1f, 0f);
        var glow = new GameObject("DarkFlame").AddComponent<SpriteRenderer>();
        glow.sprite = Glow();
        glow.transform.SetParent(sr.transform, false);
        glow.transform.localPosition = new Vector3(sr.flipX ? -0.35f : 0.35f, 0.5f, 0f);
        glow.transform.localScale = Vector3.one * 0.7f;
        glow.color = new Color(0.55f, 0.25f, 0.8f, 0f);
        glow.sortingOrder = sr.sortingOrder + 1;

        AudioFx.Play("seal", 0.55f, 0.6f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 1.2f) { sr.color = new Color(1f, 1f, 1f, t * 0.95f); glow.color = new Color(0.55f, 0.25f, 0.8f, t * 0.5f); yield return null; }
        var hud = PrologueHUD.Instance;
        if (hud != null) hud.ShowCaption("Someone is standing at the edge of the clearing... watching. Their lantern gives no light.", 3.5f);
        float until = Time.time + 4f;
        while (Time.time < until && Vector2.Distance(Player() != null ? (Vector2)Player().position : from, at) > 3f)
        {
            glow.color = new Color(0.55f, 0.25f, 0.8f, 0.4f + 0.15f * Mathf.Sin(Time.time * 5f));
            yield return null;
        }
        AudioFx.Play("seal", 0.4f, 0.5f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.5f)
        {
            sr.color = new Color(1f, 1f, 1f, 0.95f * (1f - t));
            glow.color = new Color(0.55f, 0.25f, 0.8f, 0.6f * (1f - t));
            glow.transform.localScale = Vector3.one * (0.7f + t);
            yield return null;
        }
        Destroy(sr.gameObject);
        if (hud != null) hud.ShowCaption("...and then they're gone. So is the name you almost had.", 3f);
        S.SetFlag("warden_glimpse1");
        yield return new WaitForSeconds(1.5f);
    }

    IEnumerator CrowLetter()
    {
        var p = Player();
        if (p == null) yield break;
        var crow = Prop("ElderCrow", Crow, (Vector2)p.position + new Vector2(-7f, 5f), false);
        Vector2 land = (Vector2)p.position + new Vector2(1.1f, 0.2f);
        if (Solid(land, 0.25f)) land = (Vector2)p.position + new Vector2(-1.1f, 0.2f);
        Vector2 start = crow.transform.position;
        AudioFx.Play("swing", 1.6f, 0.4f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 1.3f)
        {
            float e = 1f - (1f - t) * (1f - t);
            crow.transform.position = Vector2.Lerp(start, land, e) + new Vector2(0f, Mathf.Sin(t * Mathf.PI) * 1.2f);
            crow.sprite = (int)(Time.time * 10f) % 2 == 0 ? CrowFlap : Crow;
            crow.sortingOrder = 6000;
            yield return null;
        }
        crow.sprite = Crow;
        crow.flipX = land.x > p.position.x;
        crow.sortingOrder = 5000 - Mathf.RoundToInt(land.y * 20f);
        AudioFx.Play("step", 1.4f, 0.5f);
        yield return new WaitForSeconds(0.4f);

        PlayerLock.Set(true);
        yield return Talk("Elder's Crow", Crow,
            "A black crow lands beside you. There's a scrap of paper tied to its leg, written in the Elder's shaky hand.",
            "\"I felt it from the village - the first lantern burns again! The whole square breathed easier tonight.\"",
            "\"The second was kept in the crypt beneath the Old Graveyard, north-west of the village.\"",
            "\"Hold your lantern up to the pedestal by the crypt door, and it will open. Rest at a waystone first.\"",
            "\"And come and see me when you pass by. There is something I should have told you a long time ago.\"");
        PlayerLock.Set(false);
        S.SetFlag("told_lantern_1");
        S.SetFlag("chapter2_done");

        AudioFx.Play("swing", 1.7f, 0.35f);
        Vector2 from = crow.transform.position, to = from + new Vector2(crow.flipX ? -9f : 9f, 7f);
        crow.flipX = !crow.flipX;
        crow.sortingOrder = 6000;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 1.4f)
        {
            crow.transform.position = Vector2.Lerp(from, to, t * t);
            crow.sprite = (int)(Time.time * 10f) % 2 == 0 ? CrowFlap : Crow;
            yield return null;
        }
        Destroy(crow.gameObject);
    }

    IEnumerator VillageLamps()
    {
        yield return new WaitForSeconds(0.2f);
        int lit = (S.HasItem("shrine_lantern_1") ? 1 : 0) + (S.HasItem("shrine_lantern_2") ? 1 : 0) + (S.HasItem("shrine_lantern_3") || S.HasFlag("curse_lifted") ? 1 : 0);
        int count = lit * 3;
        if (count == 0) yield break;
        var placed = new List<Vector2>();
        float[] aims = { 0.45f, 0.62f, 0.3f, 0.75f, 0.2f, 0.52f, 0.85f, 0.38f, 0.68f };
        for (int i = 0; i < count; i++)
        {
            var spot = FishingPond.FindOpenSpot(1, 1, aims[i % aims.Length], placed);
            if (spot == null) break;
            Vector2 at = (Vector2)spot.Value + new Vector2(0f, -0.4f);
            placed.Add(at);
            var post = Prop("VillageLamp", LampPost, at, true);
            var glow = new GameObject("Glow").AddComponent<SpriteRenderer>();
            glow.sprite = Glow();
            glow.transform.SetParent(post.transform, false);
            glow.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            glow.transform.localScale = Vector3.one * 1.6f;
            glow.sortingOrder = post.sortingOrder + 1;
            post.gameObject.AddComponent<Flicker>().glow = glow;
        }
        if (S.Stat("village_lamps") < count && placed.Count > 0)
        {
            S.SetStat("village_lamps", count);
            yield return WaitCalm(0.8f);
            var hud = PrologueHUD.Instance;
            if (hud != null)
                hud.ShowCaption(lit == 1 ? "Someone has lit the old lamps around the square again."
                              : lit == 2 ? "More lamps burn in the village tonight. People are coming out of their houses."
                              : "Every lamp in the village is lit. It hasn't looked like this in years.", 3.5f);
        }
    }

    class Flicker : MonoBehaviour
    {
        public SpriteRenderer glow;
        float seed;
        void Start() => seed = Random.value * 10f;
        void Update()
        {
            if (glow == null) return;
            float n = Mathf.PerlinNoise(seed, Time.time * 2.2f);
            glow.color = new Color(1f, 0.78f, 0.42f, 0.22f + 0.12f * n);
        }
    }

    IEnumerator WardenCamp()
    {
        while (!S.HasFlag("sky_gauntlet")) yield return null;
        Vector2 fire = new Vector2(39.5f, 4.2f);
        foreach (var c in new[] { fire, new Vector2(34.5f, 4.2f), new Vector2(39.5f, -4.5f), new Vector2(33.5f, -4.5f) })
            if (!Solid(c, 0.9f)) { fire = c; break; }
        Prop("ColdCampfire", ColdFire, fire + new Vector2(0f, -0.2f), true).sortingOrder = 1;
        Prop("Bedroll", Bedroll, fire + new Vector2(1.8f, -0.25f), false).sortingOrder = 1;
        var book = Prop("WardenJournal", Book, fire + new Vector2(-1.4f, -0.15f), false);
        var talk = new GameObject("Interact");
        talk.transform.SetParent(book.transform, false);
        var tc = talk.AddComponent<CircleCollider2D>(); tc.isTrigger = true; tc.radius = 1.2f;
        var j = talk.AddComponent<WardenJournal>();
        j.promptText = "Press E to read the journal";
        j.speakerName = "Worn Journal";
        j.portrait = Book;
    }

    IEnumerator LookBack()
    {
        while (!S.HasFlag("altar_lit")) yield return null;
        if (S.HasFlag("sky_breather") || S.HasFlag("curse_lifted")) yield break;
        yield return WaitCalm(1.2f);
        var hud = PrologueHUD.Instance;
        var cam = Camera.main;
        var follow = cam != null ? cam.GetComponent<CameraFollow>() : null;
        var p = Player();
        if (hud == null || follow == null || p == null) { S.SetFlag("sky_breather"); yield break; }

        PlayerLock.Set(true);
        hud.Letterbox(true);
        var eye = new GameObject("LookBack").transform;
        eye.position = p.position;
        var oldTarget = follow.target;
        float oldSmooth = follow.smoothTime;
        follow.target = eye;
        follow.smoothTime = 0.5f;
        Vector2 from = p.position, to = new Vector2(2f, -3f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 4.5f)
        {
            float e = t * t * (3f - 2f * t);
            eye.position = Vector2.Lerp(from, to, e);
            yield return null;
        }
        yield return Talk("", null,
            "The wind drops. For the first time since the forest, everything is quiet.",
            "Far below, past the drifting islands, a few warm lights flicker in the valley. The village.",
            "Somewhere down there is home - and a second bed that somebody used to sleep in.",
            "Three lanterns burn behind you. Whoever waits at the top of the stair... he's waiting for you.");
        for (float t = 0f; t < 1f; t += Time.deltaTime / 2f)
        {
            float e = t * t * (3f - 2f * t);
            eye.position = Vector2.Lerp(to, p.position, e);
            yield return null;
        }
        follow.target = oldTarget != null ? oldTarget : p;
        follow.smoothTime = oldSmooth;
        Destroy(eye.gameObject);
        hud.Letterbox(false);
        PlayerLock.Set(false);
        S.SetFlag("sky_breather");
    }
}

public class WardenJournal : Interactable
{
    protected override IEnumerator Interact()
    {
        if (State.HasFlag("warden_journal"))
        {
            yield return Say("You turn to the last page again. The writing shakes.",
                             "\"It did not leave. It is in the creatures now - in the gentle ones first. I'm sorry. Don't come up the stair.\"");
            yield break;
        }
        yield return Say(
            "A worn journal lies beside a long-cold fire. The cover is stamped with the village's lantern crest.",
            "\"Little brother - if you're reading this, you came after all. You won't remember me. The Elder promised he'd see to that.\"",
            "\"The lanterns burn on what we remember. Every autumn they burn brighter, and every autumn the village forgets a little more.\"",
            "\"And the brighter they burn, the more the dark comes to them. They don't keep it away. They call it.\"",
            "\"So I put them out, and fed my own flame instead. Only mine. Let it eat me, and leave them be.\"",
            "The last page is smudged, as if it was written in a hurry...",
            "\"It did not leave. It is in the creatures now - in the gentle ones first. I'm sorry. I'm so sorry. Don't come up the stair.\"");
        State.SetFlag("warden_journal");
        if (Hud != null) Hud.ShowCaption("The Warden's journal. It was written to you.", 3f);
    }
}
