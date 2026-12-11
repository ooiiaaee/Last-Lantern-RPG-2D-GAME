using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static partial class PixelFont
{
    static readonly Dictionary<char, string> Lower = new Dictionary<char, string>
    {
        { 'a', ".....|.....|.....|.XXX.|....X|.XXXX|X...X|X..XX|.XX.X|.....|....." },
        { 'b', "X....|X....|X....|XXXX.|X...X|X...X|X...X|X...X|XXXX.|.....|....." },
        { 'c', ".....|.....|.....|.XXX.|X...X|X....|X....|X...X|.XXX.|.....|....." },
        { 'd', "....X|....X|....X|.XXXX|X...X|X...X|X...X|X...X|.XXXX|.....|....." },
        { 'e', ".....|.....|.....|.XXX.|X...X|XXXXX|X....|X...X|.XXX.|.....|....." },
        { 'f', "..XX|.X..|.X..|XXX.|.X..|.X..|.X..|.X..|XXX.|....|...." },
        { 'g', ".....|.....|.....|.XXXX|X...X|X...X|X...X|X...X|.XXXX|....X|.XXX." },
        { 'h', "X....|X....|X....|XXXX.|X...X|X...X|X...X|X...X|X...X|.....|....." },
        { 'i', "...|.X.|...|XX.|.X.|.X.|.X.|.X.|XXX|...|..." },
        { 'j', "....|...X|....|..XX|...X|...X|...X|...X|...X|X..X|.XX." },
        { 'k', "X...|X...|X...|X..X|X.X.|XX..|X.X.|X..X|X..X|....|...." },
        { 'l', "XX.|.X.|.X.|.X.|.X.|.X.|.X.|.X.|XXX|...|..." },
        { 'm', ".......|.......|.......|XXX.XX.|X..X..X|X..X..X|X..X..X|X..X..X|X..X..X|.......|......." },
        { 'n', ".....|.....|.....|XXXX.|X...X|X...X|X...X|X...X|X...X|.....|....." },
        { 'o', ".....|.....|.....|.XXX.|X...X|X...X|X...X|X...X|.XXX.|.....|....." },
        { 'p', ".....|.....|.....|XXXX.|X...X|X...X|X...X|X...X|XXXX.|X....|X...." },
        { 'q', ".....|.....|.....|.XXXX|X...X|X...X|X...X|X...X|.XXXX|....X|....X" },
        { 'r', "....|....|....|X.XX|XX..|X...|X...|X...|X...|....|...." },
        { 's', ".....|.....|.....|.XXXX|X....|.XXX.|....X|....X|XXXX.|.....|....." },
        { 't', "....|.X..|.X..|XXXX|.X..|.X..|.X..|.X..|..XX|....|...." },
        { 'u', ".....|.....|.....|X...X|X...X|X...X|X...X|X...X|.XXXX|.....|....." },
        { 'v', ".....|.....|.....|X...X|X...X|X...X|.X.X.|.X.X.|..X..|.....|....." },
        { 'w', ".......|.......|.......|X.....X|X.....X|X..X..X|X..X..X|.X.X.X.|.X.X.X.|.......|......." },
        { 'x', ".....|.....|.....|X...X|.X.X.|..X..|..X..|.X.X.|X...X|.....|....." },
        { 'y', ".....|.....|.....|X...X|X...X|X...X|X...X|X...X|.XXXX|....X|.XXX." },
        { 'z', ".....|.....|.....|XXXXX|...X.|..X..|.X...|X....|XXXXX|.....|....." },
        { '(', "..X|.X.|X..|X..|X..|X..|X..|.X.|..X|...|..." },
        { ')', "X..|.X.|..X|..X|..X|..X|..X|.X.|X..|...|..." },
        { '[', "XX|X.|X.|X.|X.|X.|X.|X.|XX|..|.." },
        { ']', "XX|.X|.X|.X|.X|.X|.X|.X|XX|..|.." },
        { '"', "X.X|X.X|X.X|...|...|...|...|...|...|...|..." },
        { ';', "..|..|..|..|.X|..|..|.X|.X|X.|.." },
        { '+', ".....|.....|.....|..X..|..X..|XXXXX|..X..|..X..|.....|.....|....." },
        { '=', ".....|.....|.....|.....|XXXXX|.....|XXXXX|.....|.....|.....|....." },
        { '*', ".....|.....|X.X.X|.XXX.|XXXXX|.XXX.|X.X.X|.....|.....|.....|....." },
        { '#', ".....|.X.X.|.X.X.|XXXXX|.X.X.|XXXXX|.X.X.|.X.X.|.....|.....|....." },
        { '&', ".XX..|X..X.|X..X.|.XX..|.X...|X.X.X|X..X.|X..XX|.XX.X|.....|....." },
        { '_', ".....|.....|.....|.....|.....|.....|.....|.....|.....|XXXXX|....." },
        { '■', ".....|.....|.....|XXXXX|XXXXX|XXXXX|XXXXX|XXXXX|.....|.....|....." },
        { '□', ".....|.....|.....|XXXXX|X...X|X...X|X...X|XXXXX|.....|.....|....." },
        { '◆', ".....|.....|..X..|.XXX.|XXXXX|XXXXX|.XXX.|..X..|.....|.....|....." },
        { '•', "...|...|...|...|.X.|XXX|.X.|...|...|...|..." },
        { '✓', ".......|.......|......X|.....XX|X...XX.|XX.XX..|.XXX...|..X....|.......|.......|......." },
        { '♥', ".......|.......|.XX.XX.|XXXXXXX|XXXXXXX|.XXXXX.|..XXX..|...X...|.......|.......|......." },
    };

    public const int TextLineHeight = 12;

    struct Glyph { public int w; public bool[,] px; }
    static readonly Dictionary<char, Glyph> glyphs = new Dictionary<char, Glyph>();

    static Glyph GlyphFor(char c)
    {
        if (glyphs.TryGetValue(c, out var g)) return g;
        string src = null; int top = 0;
        if (Lower.TryGetValue(c, out src)) top = 0;
        else if (Serif.TryGetValue(c, out src)) top = 0;
        else if (Small.TryGetValue(c, out src)) top = 2;
        else if (char.IsLetter(c) && Serif.TryGetValue(char.ToUpperInvariant(c), out src)) top = 0;
        if (src == null) { g = new Glyph { w = c == ' ' ? 3 : 4, px = new bool[c == ' ' ? 3 : 4, 11] }; glyphs[c] = g; return g; }
        var rows = src.Split('|');
        int w = rows[0].Length;
        var px = new bool[w, 11];
        for (int r = 0; r < rows.Length && r + top < 11; r++)
            for (int x = 0; x < w && x < rows[r].Length; x++)
                px[x, r + top] = rows[r][x] == 'X' || rows[r][x] == '1';
        g = new Glyph { w = w, px = px };
        glyphs[c] = g;
        return g;
    }

    static string Normalize(string s) => s.Replace('—', '-').Replace('–', '-').Replace('’', '\'').Replace('‘', '\'').Replace('“', '"').Replace('”', '"').Replace("…", "...").Replace('✕', 'X').Replace('►', '>');

    struct Run { public char c; public Color32 col; public bool key; public int padL, padR; }

    public static Color32[] DrawText(string rich, Color baseColor, int wrap, TextAnchor align, float lineSpacing, out int width, out int height)
    {
        var runs = new List<Run>();
        var stack = new Stack<Color32>();
        Color32 cur = baseColor;
        bool inKey = false;
        string s = Normalize(rich ?? "");
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            if (c == '<')
            {
                int end = s.IndexOf('>', i);
                if (end > i)
                {
                    string tag = s.Substring(i + 1, end - i - 1).Trim();
                    string low = tag.ToLowerInvariant();
                    bool known = true;
                    if (low.StartsWith("color="))
                    {
                        string v = tag.Substring(6).Trim('"', '\'', ' ');
                        if (ColorUtility.TryParseHtmlString(v, out var parsed)) { stack.Push(cur); parsed.a *= baseColor.a; cur = parsed; }
                        else stack.Push(cur);
                    }
                    else if (low == "/color") cur = stack.Count > 0 ? stack.Pop() : (Color32)baseColor;
                    else if (low == "key") inKey = true;
                    else if (low == "/key") inKey = false;
                    else if (low.StartsWith("size") || low.StartsWith("/size") || low == "b" || low == "/b" || low == "i" || low == "/i") { }
                    else known = false;
                    if (known) { i = end; continue; }
                }
            }
            runs.Add(new Run { c = c, col = cur, key = inKey });
        }
        for (int k = 0; k < runs.Count; k++)
        {
            if (!runs[k].key) continue;
            var rk = runs[k];
            if (k == 0 || !runs[k - 1].key) rk.padL = 3;
            if (k == runs.Count - 1 || !runs[k + 1].key) rk.padR = 3;
            runs[k] = rk;
        }

        var lines = new List<List<Run>>();
        var line = new List<Run>();
        int lineW = 0;
        int Width(List<Run> r, int from, int to) { int w = 0; for (int k = from; k < to; k++) w += GlyphFor(r[k].c).w + 1 + r[k].padL + r[k].padR + (r[k].key && r[k].padR == 0 ? 1 : 0); return w; }
        int idx = 0;
        while (idx < runs.Count)
        {
            if (runs[idx].c == '\n') { lines.Add(line); line = new List<Run>(); lineW = 0; idx++; continue; }
            int start = idx;
            while (idx < runs.Count && runs[idx].c == ' ') idx++;
            while (idx < runs.Count && runs[idx].c != ' ' && runs[idx].c != '\n') idx++;
            int ww = Width(runs, start, idx);
            if (wrap > 0 && lineW > 0 && lineW + ww > wrap + 1)
            {
                lines.Add(line); line = new List<Run>(); lineW = 0;
                while (start < idx && runs[start].c == ' ') start++;
                ww = Width(runs, start, idx);
            }
            for (int k = start; k < idx; k++) line.Add(runs[k]);
            lineW += ww;
        }
        lines.Add(line);

        int lh = Mathf.Max(TextLineHeight, Mathf.RoundToInt(TextLineHeight * lineSpacing));
        var widths = new int[lines.Count];
        int maxW = 1;
        for (int l = 0; l < lines.Count; l++) { widths[l] = Mathf.Max(0, Width(lines[l], 0, lines[l].Count) - 1); maxW = Mathf.Max(maxW, widths[l]); }
        width = maxW;
        height = Mathf.Max(1, lh * (lines.Count - 1) + 11);
        var buf = new Color32[width * height];
        int hAlign = align == TextAnchor.UpperCenter || align == TextAnchor.MiddleCenter || align == TextAnchor.LowerCenter ? 1
                   : align == TextAnchor.UpperRight || align == TextAnchor.MiddleRight || align == TextAnchor.LowerRight ? 2 : 0;
        for (int l = 0; l < lines.Count; l++)
        {
            int x = hAlign == 0 ? 0 : hAlign == 1 ? (maxW - widths[l]) / 2 : maxW - widths[l];
            int top = l * lh;
            foreach (var r in lines[l])
            {
                var g = GlyphFor(r.c);
                if (r.key)
                {
                    int x0 = x + (r.padL > 0 ? 1 : 0), x1 = x + r.padL + g.w + (r.padR > 0 ? r.padR - 1 : 2);
                    var lip = new Color32((byte)(r.col.r * 0.62f), (byte)(r.col.g * 0.62f), (byte)(r.col.b * 0.62f), r.col.a);
                    for (int bx = x0; bx < x1; bx++)
                        for (int gy = 0; gy < 11; gy++)
                        {
                            bool left = bx == x0 && r.padL > 0, right = bx == x1 - 1 && r.padR > 0;
                            if ((left || right) && (gy == 0 || gy == 10)) continue;
                            int py = height - 1 - (top + gy);
                            if (bx >= 0 && bx < width && py >= 0 && py < height) buf[py * width + bx] = gy >= 10 ? lip : r.col;
                        }
                    x += r.padL;
                    var ink = new Color32(46, 32, 24, r.col.a);
                    for (int gx = 0; gx < g.w; gx++)
                        for (int gy = 0; gy < 10; gy++)
                        {
                            if (!g.px[gx, gy]) continue;
                            int px = x + gx, py = height - 1 - (top + gy + 1);
                            if (px >= 0 && px < width && py >= 0 && py < height) buf[py * width + px] = ink;
                        }
                    x += g.w + 1 + r.padR + (r.padR == 0 ? 1 : 0);
                    continue;
                }
                x += r.padL;
                if (r.col.a > 0)
                    for (int gx = 0; gx < g.w; gx++)
                        for (int gy = 0; gy < 11; gy++)
                        {
                            if (!g.px[gx, gy]) continue;
                            int px = x + gx, py = height - 1 - (top + gy);
                            if (px >= 0 && px < width && py >= 0 && py < height) buf[py * width + px] = r.col;
                        }
                x += g.w + 1;
            }
        }
        return buf;
    }
}

[DisallowMultipleComponent]
public class PixelTextView : MonoBehaviour
{
    Text text;
    Image image;
    RectTransform imgRt;
    Texture2D tex;
    Sprite sprite;
    string key;
    bool paper;
    int paperCheckAt;

    void Awake()
    {
        text = GetComponent<Text>();
        var go = new GameObject("Pixels", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(transform, false);
        image = go.GetComponent<Image>();
        image.raycastTarget = false;
        imgRt = image.rectTransform;
        if (text != null) text.canvasRenderer.SetAlpha(0f);
    }

    readonly List<Shadow> sourceFx = new List<Shadow>(), copyFx = new List<Shadow>();

    void SyncEffects()
    {
        GetComponents(sourceFx);
        while (copyFx.Count < sourceFx.Count)
        {
            var fx = sourceFx[copyFx.Count];
            copyFx.Add(fx is Outline ? image.gameObject.AddComponent<Outline>() : image.gameObject.AddComponent<Shadow>());
        }
        for (int i = 0; i < copyFx.Count; i++)
        {
            bool on = i < sourceFx.Count && sourceFx[i].enabled;
            copyFx[i].enabled = on;
            if (!on) continue;
            copyFx[i].effectColor = sourceFx[i].effectColor;
            var d = sourceFx[i].effectDistance;
            copyFx[i].effectDistance = new Vector2(Mathf.Sign(d.x) * Mathf.Max(2f, Mathf.Abs(d.x)), Mathf.Sign(d.y) * Mathf.Max(2f, Mathf.Abs(d.y)));
            copyFx[i].useGraphicAlpha = true;
        }
    }

    void OnDestroy()
    {
        if (tex != null) Destroy(tex);
        if (sprite != null) Destroy(sprite);
    }

    void LateUpdate()
    {
        if (text == null) return;
        text.canvasRenderer.SetAlpha(0f);
        bool show = text.enabled && !string.IsNullOrEmpty(text.text);
        image.enabled = show;
        if (!show) return;

        SyncEffects();
        var c = text.color;
        string src = text.text;
        if (Time.frameCount >= paperCheckAt) { paperCheckAt = Time.frameCount + 20; paper = GetComponentInParent<ParchmentScope>() != null; }
        if (paper)
        {
            c = Parchment.MapText(c);
            src = Parchment.MapTags(src);
            foreach (var fx in copyFx) fx.enabled = false;
        }
        image.color = new Color(1f, 1f, 1f, c.a);
        int scale = ScaleFor(text.fontSize);
        int wrap = WrapFor(text, scale);
        string k = src + "|" + ColorUtility.ToHtmlStringRGB(c) + "|" + scale + "|" + (int)text.alignment + "|" + wrap + "|" + text.lineSpacing + "|" + text.supportRichText;
        if (k != key)
        {
            key = k;
            var px = PixelFont.DrawText(src, new Color(c.r, c.g, c.b, 1f), wrap, text.alignment, text.lineSpacing, out int w, out int h);
            if (tex == null) tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            else if (tex.width != w || tex.height != h) tex.Reinitialize(w, h);
            tex.SetPixels32(px);
            tex.Apply();
            if (sprite != null) Destroy(sprite);
            sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
            image.sprite = sprite;
            imgRt.sizeDelta = new Vector2(w * scale, h * scale);
        }
        Vector2 a = AnchorOf(text.alignment);
        imgRt.anchorMin = imgRt.anchorMax = imgRt.pivot = a;
        imgRt.anchoredPosition = Vector2.zero;
    }

    public static int ScaleFor(int fontSize) => Mathf.Max(2, Mathf.RoundToInt(fontSize / 11f));
    static int WrapFor(Text t, int scale) => t.horizontalOverflow == HorizontalWrapMode.Wrap ? Mathf.FloorToInt(t.rectTransform.rect.width / scale) : 0;

    public static Vector2 Measure(Text t, string overrideText = null)
    {
        int scale = ScaleFor(t.fontSize);
        PixelFont.DrawText(overrideText ?? t.text, Color.white, WrapFor(t, scale), t.alignment, t.lineSpacing, out int w, out int h);
        return new Vector2(w * scale, h * scale);
    }

    static Vector2 AnchorOf(TextAnchor t)
    {
        float x = (int)t % 3 * 0.5f;
        float y = 1f - (int)t / 3 * 0.5f;
        return new Vector2(x, y);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        var go = new GameObject("PixelTextAttacher");
        DontDestroyOnLoad(go);
        go.hideFlags = HideFlags.HideInHierarchy;
        go.AddComponent<Attacher>();
    }

    class Attacher : MonoBehaviour
    {
        float next;
        void LateUpdate()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + 0.1f;
            foreach (var t in FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t.GetComponent<PixelTextView>() == null) t.gameObject.AddComponent<PixelTextView>();
        }
    }
}
