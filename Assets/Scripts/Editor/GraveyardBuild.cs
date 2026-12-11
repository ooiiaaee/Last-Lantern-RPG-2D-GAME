using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class GraveyardBuild
{
    public const string CryptPng = "Assets/Tiles/crypt.png";
    public const string Crypt2Png = "Assets/Tiles/crypt2.png";

    public static void EnsureCryptTiles()
    {
        PixelImport.EnsureTiles(CryptPng, "crypt", i => i == 5 || i == 6 || i == 10 || i == 11 || i == 14);
        PixelImport.EnsureTiles(Crypt2Png, "crypt2", i => i != 6);
    }

    public static Sprite[] Crypt() => PixelImport.SliceGrid(CryptPng, "crypt", false);
    public static Sprite[] Crypt2() => PixelImport.SliceGrid(Crypt2Png, "crypt2", false);

    public static void Build(Tilemap decor, Tilemap furn)
    {
        EnsureCryptTiles();
        var crypt = Crypt();
        var crypt2 = Crypt2();

        for (int x = -18; x <= -10; x++)
            for (int y = 8; y <= 13; y++) { decor.SetTile(P(x, y), null); furn.SetTile(P(x, y), null); }
        for (int x = -16; x <= -12; x++)
            for (int y = 14; y <= 15; y++) furn.SetTile(P(x, y), null);

        foreach (int x in new[] { -18, -17, -16, -15, -14, -11, -10 }) furn.SetTile(P(x, 8), T("crypt2_5"));
        foreach (var g in new[] { (-18, 12, 3), (-17, 12, 4), (-16, 12, 3), (-18, 10, 4), (-17, 10, 3), (-16, 10, 4), (-11, 12, 3), (-11, 10, 4) })
        {
            furn.SetTile(P(g.Item1, g.Item2), T("crypt2_" + g.Item3));
            decor.SetTile(P(g.Item1, g.Item2 - 1), T("crypt2_6"));
        }
        furn.SetTile(P(-12, 13), T("crypt_14"));
        furn.SetTile(P(-16, 13), T("crypt_14"));
        decor.SetTile(P(-10, 13), T("cursed_3"));

        var entranceSprite = PixelImport.SliceGrid("Assets/Sprites/Village/crypt_entrance.png", "crypt_entrance", true, 64)[0];
        var entrance = new GameObject("CryptEntrance");
        entrance.transform.position = new Vector3(-14f, 12f, 0f);
        entrance.AddComponent<SpriteRenderer>().sprite = entranceSprite;
        entrance.AddComponent<YSort>();
        var ecol = entrance.AddComponent<BoxCollider2D>();
        ecol.size = new Vector2(2f, 1.4f);
        ecol.offset = new Vector2(0f, 1.3f);

        var exit = new GameObject("Exit_Graveyard");
        exit.transform.position = new Vector3(-14f, 12.35f, 0f);
        var xcol = exit.AddComponent<BoxCollider2D>();
        xcol.isTrigger = true;
        xcol.size = new Vector2(0.9f, 0.5f);
        var se = exit.AddComponent<SceneExit>();
        se.targetScene = "Graveyard";
        se.spawnId = "village";

        var spawn = new GameObject("Spawn_crypt");
        spawn.transform.position = new Vector3(-14f, 11.3f, 0f);
        spawn.AddComponent<SpawnPoint>().id = "crypt";
    }

    static Vector3Int P(int x, int y) => new Vector3Int(x, y, 0);

    static TileBase T(string name)
    {
        var t = AssetDatabase.LoadAssetAtPath<TileBase>($"{PixelImport.TileDir}/{name}.asset");
        if (t == null) Debug.LogWarning($"GraveyardBuild: missing tile asset {name}");
        return t;
    }
}
