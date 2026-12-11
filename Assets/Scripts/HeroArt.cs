using System.Collections.Generic;
using UnityEngine;

public static class HeroArt
{
    const int Cell = 32;
    static readonly Dictionary<string, Sprite[,]> grids = new Dictionary<string, Sprite[,]>();

    static Sprite[,] Grid(string name)
    {
        if (grids.TryGetValue(name, out var g)) return g;
        var tex = Resources.Load<Texture2D>("Art/" + name);
        if (tex != null)
        {
            tex.filterMode = FilterMode.Point;
            int cols = tex.width / Cell, rows = tex.height / Cell;
            g = new Sprite[cols, rows];
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                {
                    var rect = new Rect(c * Cell, tex.height - (r + 1) * Cell, Cell, Cell);
                    var s = Sprite.Create(tex, rect, new Vector2(0.5f, 0f), Cell, 0, SpriteMeshType.FullRect);
                    s.name = name + "_" + r + "_" + c;
                    g[c, r] = s;
                }
        }
        grids[name] = g;
        return g;
    }

    static Sprite[] Row(string sheet, int row, int start, int count)
    {
        var g = Grid(sheet);
        if (g == null) return null;
        var r = new Sprite[count];
        for (int i = 0; i < count; i++) r[i] = g[start + i, row];
        return r;
    }

    public static bool Available => Grid("hero_sheet") != null;

    public static Sprite[][] MoveSet(bool sword)
    {
        string s = sword ? "hero_sword_sheet" : "hero_sheet";
        if (Grid(s) == null) return null;
        var set = new Sprite[8][];
        for (int i = 0; i < 4; i++) set[i] = Row(s, i, 0, 4);
        for (int i = 0; i < 4; i++) set[4 + i] = Row(s, 4 + i, 0, 6);
        return set;
    }

    public static Sprite[] Punch(int dir) => Row("hero_actions", 0, dir * 2, 2);
    public static Sprite[] Slash(int dir) => Row("hero_actions", 2, dir * 2, 2);
    public static Sprite[] Charged(int dir) => Row("hero_actions", 3, dir, 1);
    public static Sprite[] Roll() => Row("hero_actions", 1, 0, 4);
}
