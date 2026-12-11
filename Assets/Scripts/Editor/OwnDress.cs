using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class OwnDress
{
    [System.Serializable] class Layout { public int[] fx, fy; public string[] ft, pn; public float[] px, py; public int[] pc, po; }

    static readonly HashSet<string> TreeTiles = new HashSet<string> { "props_10", "outdoor_10", "props_8" };
    static readonly HashSet<string> GrassTiles = new HashSet<string> { "terrain_0", "terrain_1", "terrain_2" };
    static readonly Dictionary<string, string> TileProps = new Dictionary<string, string>
    {
        { "t_pine", "outdoor_10" }, { "t_tree", "props_10" }, { "t_bush", "props_8" }, { "t_flowerbush", "outdoor_8" },
        { "t_mushrooms", "outdoor_7" }, { "t_log", "outdoor_9" }, { "t_rock", "props_9" }, { "t_stump", "props_11" },
    };

    public static void Apply(string jsonPath, Tilemap floor, Tilemap decor, Tilemap furn, RectInt region, bool onlyOverGrass,
                             bool clearDecor, string rootName, IEnumerable<Vector3Int> keep = null)
    {
        var lay = JsonUtility.FromJson<Layout>(File.ReadAllText(jsonPath));
        var keepSet = new HashSet<Vector3Int>(keep ?? Enumerable.Empty<Vector3Int>());
        for (int x = region.xMin; x <= region.xMax; x++)
            for (int y = region.yMin; y <= region.yMax; y++)
            {
                var c = new Vector3Int(x, y, 0);
                if (keepSet.Contains(c)) continue;
                var t = furn.GetTile(c);
                if (t != null && TreeTiles.Contains(t.name)) furn.SetTile(c, null);
                if (clearDecor) decor.SetTile(c, null);
            }
        for (int i = 0; i < lay.fx.Length; i++)
        {
            var c = new Vector3Int(lay.fx[i], lay.fy[i], 0);
            if (onlyOverGrass)
            {
                var cur = floor.GetTile(c);
                if (cur != null && !GrassTiles.Contains(cur.name)) continue;
            }
            floor.SetTile(c, T(lay.ft[i]));
        }

        var old = GameObject.Find(rootName);
        if (old != null) Object.DestroyImmediate(old);
        var root = new GameObject(rootName).transform;
        for (int i = 0; i < lay.pn.Length; i++)
        {
            string n = lay.pn[i];
            var pos = new Vector2(lay.px[i], lay.py[i]);
            Sprite s = Nature(n);
            bool tileSprite = s == null;
            if (tileSprite)
            {
                var tile = T(TileProps.TryGetValue(n, out var tn) ? tn : n) as Tile;
                s = tile != null ? tile.sprite : null;
            }
            if (s == null) continue;
            var go = new GameObject(n);
            go.transform.SetParent(root, false);
            go.transform.position = tileSprite ? pos + new Vector2(0f, 0.45f) : pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sortingOrder = lay.po[i] > 0 ? lay.po[i] : 5000 - Mathf.RoundToInt(pos.y * 20f);
            if (lay.pc[i] == 0) continue;
            var col = go.AddComponent<BoxCollider2D>();
            float w = s.rect.width / 32f, h = s.rect.height / 32f;
            col.size = new Vector2(Mathf.Clamp(w * 0.45f, 0.35f, 1.4f), Mathf.Clamp(h * 0.18f, 0.2f, 0.45f));
            col.offset = new Vector2(0f, (tileSprite ? -0.45f : 0f) + col.size.y / 2f);
        }
    }

    static Sprite Nature(string name)
    {
        string path = $"Assets/Sprites/Nature/{name}.png";
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return null;
        var st = new TextureImporterSettings();
        imp.ReadTextureSettings(st);
        if (imp.textureType != TextureImporterType.Sprite || imp.spriteImportMode != SpriteImportMode.Single ||
            !Mathf.Approximately(imp.spritePixelsPerUnit, 32f) || imp.filterMode != FilterMode.Point || st.spriteAlignment != (int)SpriteAlignment.BottomCenter)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 32f;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            imp.ReadTextureSettings(st);
            st.spriteAlignment = (int)SpriteAlignment.BottomCenter;
            imp.SetTextureSettings(st);
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static TileBase T(string name) => AssetDatabase.LoadAssetAtPath<TileBase>($"{PixelImport.TileDir}/{name}.asset");
}

public static class OwnArtRestore
{
    [MenuItem("Tools/Restyle/Original Art Everywhere")]
    public static void Menu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorUtility.DisplayDialog("Restyle", "Stop Play mode first.", "OK"); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        RunAll();
    }

    public static void RunAll()
    {
        try
        {
            CryptBuilder.Build();
            VillageBuilder.BuildAll();
            HomeLinkBuild.Patch();
            DressForest();
            RestoreHouse();
            var list = EditorBuildSettings.scenes.Where(s => !s.path.EndsWith("HomeYard.unity") && !s.path.EndsWith("Graveyard.unity")).ToArray();
            EditorBuildSettings.scenes = list;
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene("Assets/Scenes/ForestPath.unity", OpenSceneMode.Single);
            Debug.Log("OwnArtRestore: done - original art everywhere.");
        }
        catch (System.Exception ex) { Debug.LogError("OwnArtRestore: failed - " + ex); }
    }

    public static void DressForest()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/ForestPath.unity", OpenSceneMode.Single);
        foreach (var n in new[] { "ForestDressing" }) { var g = GameObject.Find(n); if (g != null) Object.DestroyImmediate(g); }
        var grid = GameObject.Find("Grid").transform;
        var floor = grid.Find("Floor").GetComponent<Tilemap>();
        var decor = grid.Find("Decor").GetComponent<Tilemap>();
        var furn = grid.Find("Furniture").GetComponent<Tilemap>();
        var gate = new[] { new Vector3Int(-1, 47, 0), new Vector3Int(0, 47, 0) };
        OwnDress.Apply("Assets/Maps/Own/forest.json", floor, decor, furn, new RectInt(-20, -12, 40, 70), false, true, "Woods", gate);
        var bush = AssetDatabase.LoadAssetAtPath<TileBase>($"{PixelImport.TileDir}/props_8.asset");
        foreach (var c in gate) furn.SetTile(c, bush);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    public static void RestoreHouse()
    {
        const string path = "Assets/Scenes/House.unity";
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        foreach (var root in scene.GetRootGameObjects())
            if (root.name != "Main Camera" && root.name != "Player") Object.DestroyImmediate(root);
        EditorSceneManager.SaveScene(scene);

        PrologueBuilder.BuildHouse(PixelImport.SliceGrid("Assets/Sprites/UI/marker_sheet.png", "marker_sheet", false));

        scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        var player = GameObject.FindWithTag("Player");
        if (player != null && player.GetComponent<YSort>() == null) player.AddComponent<YSort>();
        var door = Object.FindFirstObjectByType<DoorTrigger>();
        if (door != null)
        {
            door.targetScene = "ForestPath";
            door.spawnId = "house";
            door.autoEnter = true;
        }
        var spawn = new GameObject("Spawn_door");
        spawn.transform.position = new Vector3(0.5f, 0.25f, 0f);
        spawn.AddComponent<SpawnPoint>().id = "door";
        var after = new GameObject("PrologueAftermath").AddComponent<PrologueAftermath>();
        after.disable = new GameObject[0];
        after.doorMarker = door != null ? door.marker : null;
        after.returnCaption = "Home. It feels smaller than it did this morning.";
        var ep = new GameObject("EpilogueHome").AddComponent<EpilogueHome>();
        ep.swordSprite = VillageBuilder.SwordIcon();
        ep.swordSpot = new Vector2(3f, -0.25f);
        var wallsGo = GameObject.Find("Grid") != null ? GameObject.Find("Grid").transform.Find("Walls") : null;
        ep.walls = wallsGo != null ? wallsGo.GetComponent<UnityEngine.Tilemaps.Tilemap>() : null;
        ep.doorCell = new Vector3Int(0, 2, 0);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }
}
