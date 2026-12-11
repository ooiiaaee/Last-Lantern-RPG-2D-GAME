using System.Collections.Generic;
using UnityEngine;

public static class ItemBook
{
    class Entry { public string name, type, desc, hint; }

    static readonly Color32 K = new Color32(28, 18, 20, 255);
    static Color32 C(int r, int g, int b) => new Color32((byte)r, (byte)g, (byte)b, 255);

    static readonly Dictionary<string, Entry> book = new Dictionary<string, Entry>
    {
        { "charm_feather", new Entry { name = "Feather Charm", type = "Charm", hint = "Works while it's in your bag",
            desc = "A grey feather on a cord. Stamina refills 40% faster." } },
        { "charm_fang", new Entry { name = "Wolf Fang", type = "Charm", hint = "Works while it's in your bag",
            desc = "A long white fang. 15% of your hits become criticals." } },
        { "charm_magnet", new Entry { name = "Lodestone", type = "Charm", hint = "Works while it's in your bag",
            desc = "A dark stone that tugs at coins. Gold and drops fly to you from twice as far." } },
        { "charm_hymn", new Entry { name = "Hymn Charm", type = "Charm", hint = "Works while it's in your bag",
            desc = "Granny's old song, folded small. Out of a fight, you slowly heal (1 heart every 25 s)." } },
        { "charm_ember", new Entry { name = "Ember Charm", type = "Charm", hint = "Works while it's in your bag",
            desc = "A coal that never cools, from the Blighted Sporeling's heart. Lantern powers recharge 25% faster." } },
        { "charm_pebble", new Entry { name = "Lucky Pebble", type = "Charm", hint = "Works while it's in your bag",
            desc = "A smooth pebble with a hole in it. Enemies and pots drop 25% more gold." } },

        { "minnow", new Entry { name = "Minnow", type = "Fish", hint = "Use it to eat (+1 heart) - or sell it",
            desc = "A little silver fish. Restores 1 heart. The shop pays 4 gold." } },
        { "silverfin", new Entry { name = "Silverfin", type = "Fish", hint = "Use it to eat (+2 hearts) - or sell it",
            desc = "A bright, quick fish with a blue back. Restores 2 hearts. The shop pays 9 gold." } },
        { "koi", new Entry { name = "Lantern Koi", type = "Fish", hint = "Use it to eat (all hearts) - or sell it",
            desc = "Gold and red, and it glows faintly. Rare. Restores all your hearts. The shop pays 30 gold." } },

        { "fishing_rod", new Entry { name = "Fishing Rod", type = "Tool", hint = "Walk up to the village pond and press E",
            desc = "A bendy willow rod with a red-and-white bobber. For the pond in the village." } },

        { "song_sheet", new Entry { name = "Song Sheet", type = "Quest item", hint = "Bring it to Granny in the village",
            desc = "A yellowed page of music, damp from the graveyard. Granny's lost hymn." } },
        { "iron_ore", new Entry { name = "Iron Ore", type = "Quest item", hint = "The blacksmith wants three",
            desc = "A rough lump of ore, pried from a beetle's shell. The blacksmith can work this." } },
    };

    public static bool Knows(string id) => id != null && book.ContainsKey(id);
    public static string Name(string id) => Knows(id) ? book[id].name : null;
    public static string Type(string id) => Knows(id) ? book[id].type : null;
    public static string Desc(string id) => Knows(id) ? book[id].desc : null;
    public static string Hint(string id) => Knows(id) ? book[id].hint : null;
    public static bool IsCharm(string id) => id != null && id.StartsWith("charm_");
    public static bool IsFish(string id) => id == "minnow" || id == "silverfin" || id == "koi";

    static readonly Dictionary<string, (string[] rows, Dictionary<char, Color32> pal)> Art = new Dictionary<string, (string[], Dictionary<char, Color32>)>
    {
        { "charm_feather", (new[] { "......OOO...", ".....OHHBO..", "....OHHBBDO.", "....OHBSBDO.", "...OHBSBBDO.", "...OHBSB.DO.", "..OHBSBBDO..", "..OHBSBDO...", "..O.BSBDO...", "..OBSBDO....", "...OSDO.....", "..OSO.......", ".OYO........", ".OO........." },
            new Dictionary<char, Color32> { { 'O', new Color32(58, 56, 74, 255) }, { 'H', new Color32(250, 250, 255, 255) }, { 'B', new Color32(206, 210, 224, 255) }, { 'D', new Color32(146, 150, 172, 255) }, { 'S', new Color32(118, 122, 146, 255) }, { 'Y', new Color32(232, 182, 80, 255) } }) },
        { "charm_fang", (new[] { "...CCCCCC...", "..C......C..", "..C......C..", "...C....C...", "....CCCC....", "....OOOOO...", "...OHHBBO...", "...OHBBDO...", "....OHBDO...", "....OHBDO...", ".....OHDO...", ".....OBO....", "......O....." },
            new Dictionary<char, Color32> { { 'C', new Color32(132, 88, 52, 255) }, { 'O', new Color32(64, 48, 42, 255) }, { 'H', new Color32(255, 252, 240, 255) }, { 'B', new Color32(232, 224, 204, 255) }, { 'D', new Color32(176, 164, 144, 255) } }) },
        { "charm_magnet", (new[] { "....OOOO....", "..OODBBDOO..", ".ODBBHHBBDO.", ".OBHHBBSBDO.", "OBBHBSBBBBDO", "OBSBBBBBBBDO", "OBBBBBBYYDDO", ".ODBBBBYYDO.", "..OODDDDOO..", "....OOOO...." },
            new Dictionary<char, Color32> { { 'O', new Color32(26, 26, 38, 255) }, { 'B', new Color32(78, 82, 104, 255) }, { 'D', new Color32(52, 54, 72, 255) }, { 'H', new Color32(132, 138, 166, 255) }, { 'S', new Color32(206, 210, 226, 255) }, { 'Y', new Color32(242, 192, 72, 255) } }) },
        { "charm_hymn", (new[] { "OOOOOOOOOOO.", "OHHHHHHHHBO.", "OLLLLLLLLLO.", "OBBBNBBBBBO.", "OLLLNLLLNLO.", "OBBNNBBBNBO.", "OLLNNLLNNLO.", "OBBBBBBNNBO.", "ORRRRRRRRRO.", "ODDDRRDDDDO.", "OOOOOOOOOOO." },
            new Dictionary<char, Color32> { { 'O', new Color32(92, 64, 40, 255) }, { 'H', new Color32(252, 244, 218, 255) }, { 'B', new Color32(236, 220, 176, 255) }, { 'L', new Color32(196, 176, 140, 255) }, { 'D', new Color32(196, 174, 130, 255) }, { 'N', new Color32(64, 46, 38, 255) }, { 'R', new Color32(204, 62, 62, 255) } }) },
        { "charm_ember", (new[] { ".....OO.....", "....OYO.....", "....OWYO....", "...OYWYO....", "..OYWWYRO...", "..ORYWYRO...", ".ORRYYYRRO..", ".ORRRYRRDO..", ".ODRRRRDDO..", "..ODDDDDO...", "...OOOOO...." },
            new Dictionary<char, Color32> { { 'O', new Color32(64, 22, 18, 255) }, { 'D', new Color32(154, 42, 30, 255) }, { 'R', new Color32(222, 72, 40, 255) }, { 'Y', new Color32(255, 164, 52, 255) }, { 'W', new Color32(255, 236, 152, 255) } }) },
        { "charm_pebble", (new[] { ".....CC.....", "....C..C....", "....C..C....", "...OOOOOO...", "..OHHBBBDO..", ".OHBBOOBBDO.", ".OBBO..OBDO.", ".OBBO..OBDO.", ".OBBBOOBDDO.", "..ODBBBDDO..", "...OOOOOO..." },
            new Dictionary<char, Color32> { { 'C', new Color32(212, 192, 150, 255) }, { 'O', new Color32(48, 62, 52, 255) }, { 'B', new Color32(150, 176, 150, 255) }, { 'H', new Color32(198, 216, 192, 255) }, { 'D', new Color32(104, 128, 108, 255) } }) },
        { "minnow", (new[] { "............", "...OOOOO..OO", "..OHHBBBOOBO", ".OEHBBBBBBO.", ".OBBBBBBDDO.", "..ODDDDDOODO", "...OOOOO..OO" },
            new Dictionary<char, Color32> { { 'O', new Color32(36, 44, 56, 255) }, { 'H', new Color32(226, 234, 240, 255) }, { 'B', new Color32(168, 184, 198, 255) }, { 'D', new Color32(112, 128, 146, 255) }, { 'E', new Color32(20, 20, 26, 255) } }) },
        { "silverfin", (new[] { ".....OO.....", "...OOAAOO.OO", "..OAAAAAAOAO", ".OEHBBBBBBAO", "OHBBBBBBBBO.", ".OBBBBBBDDAO", "..ODDDDDOOAO", "...OOOOO..OO" },
            new Dictionary<char, Color32> { { 'O', new Color32(28, 40, 62, 255) }, { 'A', new Color32(82, 124, 190, 255) }, { 'H', new Color32(236, 242, 248, 255) }, { 'B', new Color32(190, 204, 216, 255) }, { 'D', new Color32(126, 142, 162, 255) }, { 'E', new Color32(16, 16, 24, 255) } }) },
        { "koi", (new[] { ".....OO.....", "...OORROO.OO", "..ORRWWRROWO", ".OEWWWRRRRWO", "ORRRWWWRRRO.", ".ORRRRWWYYWO", "..OYYYYYOOWO", "...OOOOO..OO" },
            new Dictionary<char, Color32> { { 'O', new Color32(70, 28, 20, 255) }, { 'R', new Color32(230, 96, 52, 255) }, { 'W', new Color32(255, 238, 220, 255) }, { 'Y', new Color32(255, 186, 70, 255) }, { 'E', new Color32(20, 16, 16, 255) } }) },
        { "fishing_rod", (new[] { "........OOO.", ".......OBBOL", "......OBBO.L", ".....OBBO..L", "....OBDO...L", "...OBDO....L", "..OGDO....OO", ".OGGO....ORO", ".OGDO....OWO", "OBDO......O.", "ODO.........", "OO.........." },
            new Dictionary<char, Color32> { { 'O', new Color32(40, 28, 24, 255) }, { 'B', new Color32(184, 126, 66, 255) }, { 'D', new Color32(122, 78, 42, 255) }, { 'G', new Color32(156, 156, 168, 255) }, { 'L', new Color32(226, 226, 214, 255) }, { 'R', new Color32(214, 56, 52, 255) }, { 'W', new Color32(244, 244, 240, 255) } }) },
        { "song_sheet", (new[] { "OOOOOOOOO...", "OHHHHHHHOO..", "OLLLLLLLLOO.", "OBBBNBBBBBO.", "OLLLNLLLNLO.", "OBBNNBBBNBO.", "OLLNNLLNNLO.", "OBBBBBBNNBO.", "OLLLLLLLLLO.", "ODDDDDDDDDO.", "OOOOOOOOOOO." },
            new Dictionary<char, Color32> { { 'O', new Color32(96, 74, 52, 255) }, { 'H', new Color32(246, 236, 206, 255) }, { 'B', new Color32(226, 210, 166, 255) }, { 'L', new Color32(190, 170, 130, 255) }, { 'D', new Color32(186, 164, 122, 255) }, { 'N', new Color32(64, 48, 40, 255) } }) },
        { "iron_ore", (new[] { "....OOOO....", "..OOBBBDOO..", ".OBHHBSBBDO.", ".OBHBBSSBDO.", "OBBBRBBBBBDO", "OBSSBBBRRBDO", "OBBSBBBBBDDO", ".ODBBRRBDDO.", "..OODDDDOO..", "....OOOO...." },
            new Dictionary<char, Color32> { { 'O', new Color32(40, 34, 34, 255) }, { 'B', new Color32(112, 104, 100, 255) }, { 'D', new Color32(78, 72, 70, 255) }, { 'H', new Color32(160, 152, 146, 255) }, { 'S', new Color32(196, 202, 214, 255) }, { 'R', new Color32(178, 96, 64, 255) } }) },

    };

    static readonly Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>();
    public static Sprite Icon(string id)
    {
        if (id == null || !Art.ContainsKey(id)) return null;
        if (icons.TryGetValue(id, out var s) && s != null) return s;
        var (rows, pal) = Art[id];
        int h = rows.Length, w = 0;
        foreach (var r in rows) w = Mathf.Max(w, r.Length);
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                string row = rows[h - 1 - y];
                tex.SetPixel(x, y, x < row.Length && pal.TryGetValue(row[x], out var c) ? (Color)c : new Color(0, 0, 0, 0));
            }
        tex.Apply();
        s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
        icons[id] = s;
        return s;
    }
}

public static class Charms
{
    public static readonly string[] All = { "charm_feather", "charm_fang", "charm_magnet", "charm_hymn", "charm_ember", "charm_pebble" };

    static bool Has(string id) => GameState.Exists && GameState.Instance.HasItem(id);
    public static float StaminaRegen => Has("charm_feather") ? 1.4f : 1f;
    public static float CritChance => Has("charm_fang") ? 0.15f : 0f;
    public static float MagnetRange => Has("charm_magnet") ? 2f : 1f;
    public static bool Regen => Has("charm_hymn");
    public static float Cooldown => Has("charm_ember") ? 0.75f : 1f;
    public static float Gold => Has("charm_pebble") ? 1.25f : 1f;

    public static string Missing(params string[] pool)
    {
        var list = new List<string>();
        foreach (var c in pool.Length > 0 ? pool : All) if (!Has(c)) list.Add(c);
        return list.Count > 0 ? list[Random.Range(0, list.Count)] : null;
    }

    public static void Drop(Vector3 at, string id)
    {
        var p = ItemPickup.Spawn(at, ItemPickup.Kind.Item, 1, new[] { ItemBook.Icon(id) });
        p.itemId = id;
        p.message = ItemBook.Name(id) + "!   " + ItemBook.Desc(id);
        p.transform.localScale = Vector3.one * 0.7f;
    }
}
