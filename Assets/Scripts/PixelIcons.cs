using System.Collections.Generic;
using UnityEngine;

public static class PixelIcons
{
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    static readonly string[] HeartPattern =
    {
        "..OOO...OOO..",
        ".OHHRO.ORRRO.",
        "OHWHRRORRRRRO",
        "OHHRRRRRRRRRO",
        "ORRRRRRRRRRRO",
        "ORRRRRRRRRRDO",
        ".ORRRRRRRRDO.",
        "..ORRRRRRDO..",
        "...ORRRRDO...",
        "....ORRDO....",
        ".....ODO.....",
        "......O......",
    };

    public static Sprite HeartFull => Make("heart_full", HeartPattern, new Dictionary<char, Color32>
    {
        { 'O', new Color32(43, 18, 34, 255) }, { 'R', new Color32(222, 52, 76, 255) }, { 'D', new Color32(158, 28, 58, 255) },
        { 'H', new Color32(255, 120, 130, 255) }, { 'W', new Color32(255, 236, 236, 255) },
    });

    public static Sprite HeartEmpty => Make("heart_empty", HeartPattern, new Dictionary<char, Color32>
    {
        { 'O', new Color32(43, 18, 34, 255) }, { 'R', new Color32(74, 52, 78, 230) }, { 'D', new Color32(58, 40, 62, 230) },
        { 'H', new Color32(92, 70, 98, 230) }, { 'W', new Color32(110, 88, 118, 230) },
    });

    public static Sprite QuestBadge => Make("quest_badge", new[]
    {
        "....OOOOOO....",
        "..OOGGGGGGOO..",
        ".OGGGGKKGGGGO.",
        ".OGGGKKKKGGGO.",
        "OGGGGKKKKGGGGO",
        "OGGGGKKKKGGGGO",
        "OGGGGKKKKGGGGO",
        "OGGGGGKKGGGGGO",
        "OGGGGGKKGGGGGO",
        "OGGGGGGGGGGGGO",
        ".OGGGGKKGGGGO.",
        ".OGGGGKKGGGGO.",
        "..OODGGGGDOO..",
        "....OOOOOO....",
    }, new Dictionary<char, Color32>
    {
        { 'O', new Color32(43, 26, 18, 255) }, { 'G', new Color32(236, 184, 70, 255) }, { 'D', new Color32(186, 130, 40, 255) },
        { 'K', new Color32(52, 30, 16, 255) },
    });

    public static Sprite Arrow => Make("quest_arrow", new[]
    {
        ".....OO.....",
        "....OGGO....",
        "...OGGGGO...",
        "..OGGGGGGO..",
        ".OGGGGGGGGO.",
        "OGGGGGGGGGGO",
        "OOOOGGGGOOOO",
        "...OGGGGO...",
        "...OGGGGO...",
        "...ODDDDO...",
        "...OOOOOO...",
    }, new Dictionary<char, Color32>
    {
        { 'O', new Color32(43, 26, 18, 255) }, { 'G', new Color32(250, 210, 90, 255) }, { 'D', new Color32(200, 150, 50, 255) },
    });

    public static Sprite Apple => Make("apple", new[]
    {
        "......OO.....",
        ".....OSO.LL..",
        "..OOO.OOLLO..",
        ".ORRRROORRRO.",
        "ORHHRRRRRRRRO",
        "ORHRRRRRRRRRO",
        "ORRRRRRRRRRDO",
        "ORRRRRRRRRRDO",
        ".ORRRRRRRRDO.",
        ".ORRRRRRRDDO.",
        "..OORRRRDOO..",
        "....OOOOO....",
    }, new Dictionary<char, Color32>
    {
        { 'O', new Color32(43, 18, 24, 255) }, { 'R', new Color32(210, 52, 52, 255) }, { 'D', new Color32(150, 30, 40, 255) },
        { 'H', new Color32(255, 150, 140, 255) }, { 'S', new Color32(110, 70, 40, 255) }, { 'L', new Color32(96, 168, 72, 255) },
    });

    public static Sprite Bread => Make("bread", new[]
    {
        "...OOOOOOO....",
        "..OBBBBBBBOO..",
        ".OBHBBHBBBBBO.",
        "OBBBHBBBHBBBBO",
        "OBBBBBBBBBBBBO",
        "OCBBBBBBBBBBCO",
        "OCCBBBBBBBBCCO",
        ".OCCCCCCCCCCO.",
        "..OOOOOOOOOO..",
    }, new Dictionary<char, Color32>
    {
        { 'O', new Color32(52, 30, 16, 255) }, { 'B', new Color32(214, 156, 84, 255) }, { 'H', new Color32(250, 214, 150, 255) },
        { 'C', new Color32(160, 100, 48, 255) },
    });

    public static Sprite ExitGlow
    {
        get
        {
            if (cache.TryGetValue("exit_glow", out var s) && s != null) return s;
            int w = 32, h = 16;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f - w / 2f) / (w / 2f), dy = (y + 0.5f - h / 2f) / (h / 2f);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = d >= 1f ? 0f : Mathf.Round((1f - d) * 4f) / 4f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
            cache["exit_glow"] = s;
            return s;
        }
    }

    public static Sprite Sparkle => Make("sparkle", new[]
    {
        "...W...",
        "...W...",
        "..WWW..",
        "WWWWWWW",
        "..WWW..",
        "...W...",
        "...W...",
    }, new Dictionary<char, Color32> { { 'W', new Color32(255, 255, 255, 255) } });

    static readonly string[] GemRows =
    {
        "....O....",
        "...OHO...",
        "..OHHBO..",
        ".OHHBBBO.",
        "OHHBBBBDO",
        ".OBBBBDO.",
        "..OBBDO..",
        "...ODO...",
        "....O....",
    };
    public static Sprite TipGem => Make("tip_gem", GemRows, new Dictionary<char, Color32>
    {
        { 'O', new Color32(28, 18, 14, 255) }, { 'H', new Color32(255, 236, 168, 255) }, { 'B', new Color32(242, 186, 74, 255) }, { 'D', new Color32(176, 112, 40, 255) },
    });
    public static Sprite TipGemDone => Make("tip_gem_done", GemRows, new Dictionary<char, Color32>
    {
        { 'O', new Color32(14, 26, 14, 255) }, { 'H', new Color32(214, 255, 190, 255) }, { 'B', new Color32(120, 214, 96, 255) }, { 'D', new Color32(58, 140, 52, 255) },
    });

    public static Sprite TipPanel
    {
        get
        {
            if (cache.TryGetValue("tip_panel", out var s) && s != null) return s;
            const int n = 24;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            Color32 outline = new Color32(8, 6, 10, 250), lit = new Color32(132, 106, 78, 255), rim = new Color32(78, 62, 54, 255),
                    shadow = new Color32(16, 13, 18, 238), fill = new Color32(28, 24, 32, 232);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int dx = Mathf.Min(x, n - 1 - x), dy = Mathf.Min(y, n - 1 - y), d = Mathf.Min(dx, dy);
                    Color32 c;
                    if (dx + dy < 2) c = new Color32(0, 0, 0, 0);
                    else if (d == 0 || dx + dy == 2) c = outline;
                    else if (d == 1) c = y >= n - 2 ? lit : rim;
                    else if (d == 2 && y <= 2) c = shadow;
                    else c = fill;
                    tex.SetPixel(x, y, c);
                }
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 25f, 0, SpriteMeshType.FullRect, new Vector4(6, 6, 6, 6));
            cache["tip_panel"] = s;
            return s;
        }
    }

    public static Sprite ExitArrow => Make("exit_arrow", new[]
    {
        "...O...",
        "..OWO..",
        ".OWWWO.",
        "OWWOWWO",
        "WWO.OWW",
        "OO...OO",
    }, new Dictionary<char, Color32> { { 'O', new Color32(60, 40, 30, 200) }, { 'W', new Color32(255, 240, 200, 255) } });

    public static Sprite DialogPanel
    {
        get
        {
            if (cache.TryGetValue("dialog_panel", out var s) && s != null) return s;
            const int n = 24;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            Color32 ink = new Color32(26, 18, 30, 255), gold = new Color32(224, 176, 80, 255), goldLit = new Color32(250, 222, 140, 255),
                    goldDark = new Color32(160, 108, 50, 255), rim = new Color32(96, 62, 44, 255), inner = new Color32(20, 15, 28, 255);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int dx = Mathf.Min(x, n - 1 - x), dy = Mathf.Min(y, n - 1 - y), d = Mathf.Min(dx, dy);
                    bool topLeft = (dy <= dx) ? y > n / 2 : x < n / 2;
                    Color32 c;
                    if (dx + dy < 2) c = new Color32(0, 0, 0, 0);
                    else if (d == 0 || dx + dy == 2) c = ink;
                    else if (dx <= 4 && dy <= 4)
                        c = (dx == 4 || dy == 4) ? ink : ((dx == 2 && dy == 2) || (x < n / 2 && y > n / 2 && dx + dy <= 4) ? goldLit : gold);
                    else if (d == 1) c = topLeft ? goldLit : goldDark;
                    else if (d == 2) c = gold;
                    else if (d == 3) c = rim;
                    else if (d == 4) c = inner;
                    else
                    {
                        float t = (y - 5) / (float)(n - 11);
                        t = Mathf.Round(t * 4f) / 4f;
                        c = Color32.Lerp(new Color32(28, 21, 40, 245), new Color32(52, 40, 70, 245), t);
                    }
                    tex.SetPixel(x, y, c);
                }
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 25f, 0, SpriteMeshType.FullRect, new Vector4(6, 6, 6, 6));
            cache["dialog_panel"] = s;
            return s;
        }
    }

    static readonly Dictionary<string, Sprite> art = new Dictionary<string, Sprite>();

    public static Sprite Art(string name)
    {
        if (art.TryGetValue(name, out var s)) return s;
        s = Resources.Load<Sprite>("Art/" + name);
        art[name] = s;
        return s;
    }

    public static Sprite ParchmentPanel
    {
        get
        {
            if (cache.TryGetValue("parchment_panel", out var s) && s != null) return s;
            const int n = 24;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            Color32 ink = new Color32(46, 28, 18, 255), edge = new Color32(120, 78, 42, 255), tan = new Color32(196, 150, 92, 255),
                    rim = new Color32(226, 206, 160, 255), shade = new Color32(234, 218, 178, 255), paper = new Color32(240, 226, 190, 255);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int dx = Mathf.Min(x, n - 1 - x), dy = Mathf.Min(y, n - 1 - y), d = Mathf.Min(dx, dy);
                    Color32 c;
                    if (dx + dy < 2) c = new Color32(0, 0, 0, 0);
                    else if (d == 0 || dx + dy == 2) c = ink;
                    else if (d == 1) c = edge;
                    else if (d == 2) c = tan;
                    else if (d == 3) c = rim;
                    else if (d == 4) c = shade;
                    else c = paper;
                    tex.SetPixel(x, y, c);
                }
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 25f, 0, SpriteMeshType.FullRect, new Vector4(6, 6, 6, 6));
            cache["parchment_panel"] = s;
            return s;
        }
    }

    public static Sprite Slot => SlotSprite("slot", false);
    public static Sprite SlotSelected => SlotSprite("slot_sel", true);

    public static Sprite ParchmentSlot => SlotSprite("pslot", false, true);
    public static Sprite ParchmentSlotSelected => SlotSprite("pslot_sel", true, true);

    static Sprite SlotSprite(string key, bool sel, bool paper = false)
    {
        if (cache.TryGetValue(key, out var s) && s != null) return s;
        const int n = 16;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        Color32 ink = paper ? new Color32(46, 28, 18, 255) : new Color32(18, 12, 24, 255);
        Color32 rimLit = paper ? (sel ? new Color32(214, 120, 70, 255) : new Color32(248, 238, 212, 255)) : sel ? new Color32(252, 224, 142, 255) : new Color32(104, 88, 126, 255);
        Color32 rimDark = paper ? (sel ? new Color32(150, 52, 24, 255) : new Color32(160, 120, 76, 255)) : sel ? new Color32(190, 128, 56, 255) : new Color32(64, 52, 82, 255);
        Color32 shade = paper ? (sel ? new Color32(206, 170, 118, 255) : new Color32(200, 174, 132, 255)) : sel ? new Color32(70, 48, 44, 255) : new Color32(26, 19, 36, 255);
        Color32 fill = paper ? (sel ? new Color32(236, 212, 158, 255) : new Color32(224, 204, 164, 255)) : sel ? new Color32(96, 70, 62, 255) : new Color32(50, 40, 66, 255);
        Color32 fillLow = paper ? (sel ? new Color32(230, 204, 148, 255) : new Color32(216, 194, 152, 255)) : sel ? new Color32(84, 60, 56, 255) : new Color32(44, 35, 58, 255);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                int dx = Mathf.Min(x, n - 1 - x), dy = Mathf.Min(y, n - 1 - y), d = Mathf.Min(dx, dy);
                bool topLeft = (dy <= dx) ? y > n / 2 : x < n / 2;
                Color32 c;
                if (dx + dy < 1) c = new Color32(0, 0, 0, 0);
                else if (d == 0) c = ink;
                else if (d == 1) c = topLeft ? rimDark : rimLit;
                else if (d == 2 && topLeft) c = shade;
                else c = y < n / 2 ? fillLow : fill;
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        s = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 25f, 0, SpriteMeshType.FullRect, new Vector4(4, 4, 4, 4));
        cache[key] = s;
        return s;
    }

    public static Sprite NextArrow => Make("next_arrow", new[]
    {
        "OOOOOOOOO",
        "OLLLLLLLO",
        ".OGGGGGO.",
        "..OGGGO..",
        "...ODO...",
        "....O....",
    }, new Dictionary<char, Color32> { { 'O', new Color32(26, 18, 30, 255) }, { 'L', new Color32(250, 222, 140, 255) }, { 'G', new Color32(224, 176, 80, 255) }, { 'D', new Color32(160, 108, 50, 255) } });

    static Sprite Make(string key, string[] rows, Dictionary<char, Color32> palette)
    {
        if (cache.TryGetValue(key, out var s) && s != null) return s;
        int h = rows.Length, w = rows[0].Length;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                char c = rows[h - 1 - y][x];
                tex.SetPixel(x, y, palette.TryGetValue(c, out var col) ? (Color)col : new Color(0, 0, 0, 0));
            }
        tex.Apply();
        s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
        cache[key] = s;
        return s;
    }
}
