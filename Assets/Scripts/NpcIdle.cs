using System.Collections.Generic;
using UnityEngine;

public static class NpcIdle
{
    static readonly Dictionary<string, (string seq, float fps)> Loops = new Dictionary<string, (string, float)>
    {
        { "baker",    ("0000111100002000111100000000", 8f) },
        { "child",    ("00110011000033330020000033330000", 8f) },
        { "farmhand", ("00001111000011110200111100001111", 8f) },
        { "guard",    ("00000000111111110000200011111111", 8f) },
        { "granny",   ("000000111111000020001111113344550000", 6f) },
        { "maiden",   ("0000111100001111000020001111", 8f) },
        { "smith",    ("000011110000333300003333000020001111", 8f) },
        { "stranger", ("00001111000011110000232300001111", 6f) },
        { "elder",    ("0000000011111111000002001111111", 7f) },
    };
    static readonly Dictionary<string, Sprite[]> cache = new Dictionary<string, Sprite[]>();

    public static Sprite[] For(Sprite first, out float fps)
    {
        fps = 0f;
        if (first == null || first.texture == null) return null;
        string tex = first.texture.name;
        if (!tex.StartsWith("npc_")) return null;
        string name = tex.Substring(4);
        if (!Loops.TryGetValue(name, out var loop)) return null;
        fps = loop.fps;
        if (cache.TryGetValue(name, out var seq)) return seq;

        var sheet = Resources.Load<Texture2D>("Art/idle_" + name);
        if (sheet == null) { cache[name] = null; return null; }
        sheet.filterMode = FilterMode.Point;
        int n = sheet.width / 32;
        var poses = new Sprite[n];
        for (int i = 0; i < n; i++)
        {
            poses[i] = Sprite.Create(sheet, new Rect(i * 32, 0, 32, 32), new Vector2(0.5f, 0f), 32, 0, SpriteMeshType.FullRect);
            poses[i].name = "idle_" + name + "_" + i;
        }
        seq = new Sprite[loop.seq.Length];
        for (int i = 0; i < seq.Length; i++) seq[i] = poses[Mathf.Clamp(loop.seq[i] - '0', 0, n - 1)];
        cache[name] = seq;
        return seq;
    }
}
