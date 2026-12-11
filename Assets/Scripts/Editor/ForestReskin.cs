using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class ForestReskin
{
    const string ForestScene = "Assets/Scenes/ForestPath.unity";
    const string Png = "Assets/Tiles/forest_pack.png";
    const int MX0 = -16, MX1 = 15, MY0 = -8, MY1 = 54;
    const string LayoutPath = "Assets/Maps/Forest/forest_layout.json";

    [System.Serializable] class Layout { public int[] fx, fy; public string[] ft; public string[] pn; public float[] px, py; public int[] po; }

    static readonly Dictionary<string, (int x, int y, int w, int h, bool bottom)> Parts = new Dictionary<string, (int, int, int, int, bool)>
    {
        { "grass0", (0, 0, 32, 32, false) }, { "grass1", (32, 0, 32, 32, false) }, { "grass2", (64, 0, 32, 32, false) },
        { "dirt0", (96, 0, 32, 32, false) }, { "dirt1", (128, 0, 32, 32, false) }, { "dirt2", (160, 0, 32, 32, false) }, { "dirt3", (224, 32, 32, 32, false) },
        { "pine", (3, 161, 56, 95, true) }, { "tree", (64, 160, 96, 96, true) },
        { "stump", (13, 263, 36, 25, true) }, { "bigstump", (68, 266, 88, 54, true) },
        { "rock", (1, 130, 14, 13, true) }, { "rock2", (18, 136, 13, 8, true) }, { "pebble", (3, 149, 10, 10, true) },
        { "bush", (97, 131, 15, 13, true) }, { "bush2", (113, 131, 14, 13, true) }, { "log", (114, 144, 29, 15, true) },
        { "mushrooms", (81, 146, 14, 12, true) }, { "mushroom", (99, 151, 5, 8, true) }, { "sapling", (149, 147, 8, 12, true) },
        { "flowerO", (35, 138, 12, 5, true) }, { "flowerO2", (49, 133, 8, 5, true) }, { "flowerB", (68, 137, 7, 5, true) },
        { "flowerC", (87, 133, 8, 5, true) }, { "flowerP", (22, 150, 8, 5, true) }, { "flowerP2", (33, 146, 9, 7, true) },
        { "flowerY", (51, 155, 8, 5, true) }, { "flowerY2", (56, 150, 8, 5, true) }, { "flowerC2", (66, 148, 8, 5, true) },
    };

    static bool Walkable(int x, int y) =>
        (x >= -3 && x <= 2 && y >= -1 && y <= 36) ||
        (x >= -7 && x <= 6 && y >= 37 && y <= 46) ||
        (x >= -1 && x <= 0 && y >= 47 && y <= 54);
    static bool Dirt(int x, int y) =>
        (x >= -1 && x <= 0 && y >= -1 && y <= 54) || (x >= -3 && x <= 2 && y >= 39 && y <= 44);

    [MenuItem("Tools/Prologue/Re-skin Forest Path")]
    public static void Menu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorUtility.DisplayDialog("Forest", "Stop Play mode first.", "OK"); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Apply();
    }

    public static void Apply()
    {
        try
        {
            var sprites = Slice();
            var tiles = new Dictionary<string, TileBase>();
            foreach (var n in new[] { "grass0", "grass1", "grass2", "dirt0", "dirt1", "dirt2", "dirt3" }) tiles[n] = MakeTile(n, sprites[n]);

            var scene = EditorSceneManager.OpenScene(ForestScene, OpenSceneMode.Single);
            var grid = GameObject.Find("Grid").transform;
            var floor = grid.Find("Floor").GetComponent<Tilemap>();
            var decor = grid.Find("Decor").GetComponent<Tilemap>();
            var furn = grid.Find("Furniture").GetComponent<Tilemap>();
            var old = GameObject.Find("ForestDressing");
            if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject("ForestDressing").transform;

            var lay = JsonUtility.FromJson<Layout>(System.IO.File.ReadAllText(LayoutPath));
            for (int x = MX0 - 2; x <= MX1 + 2; x++)
                for (int y = MY0 - 2; y <= MY1 + 2; y++)
                {
                    var c = new Vector3Int(x, y, 0);
                    decor.SetTile(c, null);
                    furn.SetTile(c, null);
                }
            for (int i = 0; i < lay.fx.Length; i++)
                floor.SetTile(new Vector3Int(lay.fx[i], lay.fy[i], 0), tiles[lay.ft[i]]);
            for (int i = 0; i < lay.pn.Length; i++)
                Prop(root, sprites[lay.pn[i]], new Vector2(lay.px[i], lay.py[i]), false, lay.po[i]);

            var gate = MakeTile("gatebush", sprites["bush"]);
            ((Tile)gate).colliderType = Tile.ColliderType.Grid;
            EditorUtility.SetDirty(gate);
            furn.SetTile(new Vector3Int(-1, 47, 0), gate);
            furn.SetTile(new Vector3Int(0, 47, 0), gate);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("ForestReskin: Forest Path dressed with the forest tileset.");
        }
        catch (System.Exception ex) { Debug.LogError("ForestReskin: failed - " + ex); }
    }

    static bool NearRoute(int x, int y, int d)
    {
        for (int dx = -d; dx <= d; dx++)
            for (int dy = -d; dy <= d; dy++)
                if (Walkable(x + dx, y + dy)) return true;
        return false;
    }

    static void Prop(Transform root, Sprite s, Vector2 pos, bool collide, int fixedOrder)
    {
        var go = new GameObject(s.name);
        go.transform.SetParent(root, false);
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        sr.sortingOrder = fixedOrder > 0 ? fixedOrder : 5000 - Mathf.RoundToInt(pos.y * 20f);
        if (!collide) return;
        var col = go.AddComponent<BoxCollider2D>();
        float w = s.rect.width / 32f, h = s.rect.height / 32f;
        col.size = new Vector2(Mathf.Max(0.3f, w * 0.7f), Mathf.Clamp(h * 0.3f, 0.15f, 0.5f));
        col.offset = new Vector2(0f, col.size.y / 2f);
    }

    static TileBase MakeTile(string name, Sprite s)
    {
        string path = $"{PixelImport.TileDir}/forest_{name}.asset";
        var t = AssetDatabase.LoadAssetAtPath<Tile>(path);
        if (t == null)
        {
            t = ScriptableObject.CreateInstance<Tile>();
            AssetDatabase.CreateAsset(t, path);
        }
        t.sprite = s;
        t.colliderType = Tile.ColliderType.None;
        EditorUtility.SetDirty(t);
        return t;
    }

    static Dictionary<string, Sprite> Slice()
    {
        AssetDatabase.ImportAsset(Png, ImportAssetOptions.ForceSynchronousImport);
        var imp = (TextureImporter)AssetImporter.GetAtPath(Png);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Multiple;
        imp.spritePixelsPerUnit = 32f;
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        imp.SaveAndReimport();
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Png);

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var dp = factory.GetSpriteEditorDataProviderFromObject(imp);
        dp.InitSpriteEditorDataProvider();
        var rects = Parts.Select(p => new SpriteRect
        {
            name = p.Key,
            spriteID = GUID.Generate(),
            rect = new Rect(p.Value.x, tex.height - p.Value.y - p.Value.h, p.Value.w, p.Value.h),
            alignment = p.Value.bottom ? SpriteAlignment.BottomCenter : SpriteAlignment.Center,
            pivot = p.Value.bottom ? new Vector2(0.5f, 0f) : new Vector2(0.5f, 0.5f),
        }).ToArray();
        dp.SetSpriteRects(rects);
        dp.GetDataProvider<ISpriteNameFileIdDataProvider>()?.SetNameFileIdPairs(rects.Select(x => new SpriteNameFileIdPair(x.name, x.spriteID)).ToList());
        dp.Apply();
        imp.SaveAndReimport();
        return AssetDatabase.LoadAllAssetsAtPath(Png).OfType<Sprite>().ToDictionary(s => s.name, s => s);
    }
}
