using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public static class PrologueBuilder
{
    const string HouseScene = "Assets/Scenes/House.unity";
    const string ForestScene = "Assets/Scenes/ForestPath.unity";
    const string MarkerPng = "Assets/Sprites/UI/marker_sheet.png";
    const string BubblePng = "Assets/Sprites/UI/bubble_sheet.png";
    const string CreaturePng = "Assets/Sprites/Enemies/sporeling_sheet.png";

    const string Grass = "terrain_0", Grass2 = "terrain_1", Flowers = "terrain_2",
                 Wood = "terrain_7", WallTop = "terrain_9", Wall = "terrain_10", WallBase = "terrain_11";
    const string Chest = "props_2", Barrel = "props_0", Table = "props_4", Chair = "props_5", Bed = "props_7",
                 Bush = "props_8", Rock = "props_9", Tree = "props_10";
    const string Door = "interior_0", Window = "interior_1", Sconce = "interior_3", Plant = "interior_13",
                 Lamp = "interior_17", Shelf = "interior_19";
    const string TallGrassA = "terrain2_20", TallGrassB = "terrain2_24";
    const string Pine = "outdoor_10", Mushrooms = "outdoor_7", FlowerBush = "outdoor_8", Log = "outdoor_9";

    [MenuItem("Tools/Prologue/Build P1 House + P2 Forest Path")]
    public static void BuildMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Prologue", "Stop Play mode first, then run this again.", "OK");
            return;
        }
        if (!EditorUtility.DisplayDialog("Prologue",
                "This rebuilds House as the one-room prologue house and creates/overwrites Assets/Scenes/ForestPath.unity.\n\nContinue?",
                "Build", "Cancel"))
            return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        BuildAll();
    }

    public static void BuildAll()
    {
        try
        {
            Debug.Log("PrologueBuilder: starting");
            var marker = PixelImport.SliceGrid(MarkerPng, "marker_sheet", false);
            var bubble = PixelImport.SliceGrid(BubblePng, "bubble_sheet", false);
            var creature = PixelImport.SliceGrid(CreaturePng, "sporeling_sheet", true);

            BuildHouse(marker);
            Debug.Log("PrologueBuilder: P1 house saved");
            BuildForest(bubble, creature);
            Debug.Log("PrologueBuilder: P2 forest path saved");
            AddToBuildSettings();

            EditorSceneManager.OpenScene(HouseScene, OpenSceneMode.Single);
            Debug.Log("PrologueBuilder: done. Open House and press Play.");
        }
        catch (System.Exception ex)
        {
            Debug.LogError("PrologueBuilder: failed - " + ex);
        }
    }

    public static void BuildHouse(Sprite[] marker)
    {
        var scene = EditorSceneManager.OpenScene(HouseScene, OpenSceneMode.Single);
        foreach (var n in new[] { "Enemies", "Door", "PrologueHUD" }) DestroyIfExists(n);

        var grid = GameObject.Find("Grid");
        if (grid == null) grid = new GameObject("Grid", typeof(Grid));
        var floor = Map(grid, "Floor", 0);
        var decor = Map(grid, "Decor", 1);
        var walls = Map(grid, "Walls", 1);
        var furn = Map(grid, "Furniture", 2);
        foreach (var m in new[] { floor, decor, walls, furn }) m.ClearAllTiles();

        const int x0 = -5, x1 = 5, y0 = -4, y1 = 4;
        for (int x = x0 + 1; x <= x1 - 1; x++)
            for (int y = y0 + 1; y <= y1 - 3; y++)
                floor.SetTile(P(x, y), T(Wood));
        for (int x = x0; x <= x1; x++) { walls.SetTile(P(x, y1), T(WallTop)); walls.SetTile(P(x, y0), T(WallTop)); }
        for (int y = y0; y <= y1; y++) { walls.SetTile(P(x0, y), T(WallTop)); walls.SetTile(P(x1, y), T(WallTop)); }
        for (int x = x0 + 1; x <= x1 - 1; x++) { walls.SetTile(P(x, y1 - 1), T(Wall)); walls.SetTile(P(x, y1 - 2), T(WallBase)); }
        walls.SetTile(P(-3, 3), T(Window));
        walls.SetTile(P(3, 3), T(Window));
        walls.SetTile(P(-1, 3), T(Sconce));
        walls.SetTile(P(1, 3), T(Sconce));
        walls.SetTile(P(-4, 3), T(Shelf));
        walls.SetTile(P(0, 2), T(Door));

        PlaceRug(decor, -1, -3);

        HouseFurnish.Furnish(furn);
        EnsureCollider(walls);
        EnsureCollider(furn);

        Scene1Setup.SetupPlayer(new Vector3(-3.4f, 0.75f, 0f));

        var cam = Camera.main;
        if (cam != null)
        {
            var follow = cam.GetComponent<CameraFollow>();
            if (follow != null) Object.DestroyImmediate(follow);
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(27, 22, 38, 255);
            cam.transform.position = new Vector3(0.5f, 0.5f, -10f);
        }

        var door = new GameObject("Door");
        door.transform.position = new Vector3(0.5f, 1.5f, 0f);
        var box = door.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(1.4f, 1.2f);
        var dt = door.AddComponent<DoorTrigger>();
        dt.targetScene = "ForestPath";
        var mk = new GameObject("Marker");
        mk.transform.SetParent(door.transform, false);
        mk.transform.localPosition = new Vector3(0f, 1.9f, 0f);
        var msr = mk.AddComponent<SpriteRenderer>();
        msr.sprite = marker.Length > 0 ? marker[0] : null;
        msr.sortingOrder = 6;
        var ma = mk.AddComponent<SpriteFrameAnimator>();
        ma.frames = marker;
        ma.fps = 6f;
        dt.marker = mk;

        var hud = new GameObject("PrologueHUD").AddComponent<PrologueHUD>();
        hud.showMovementTutorial = true;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    const int CX0 = -3, CX1 = 2, CY0 = -1, CY1 = 36;
    const int KX0 = -7, KX1 = 6, KY0 = 37, KY1 = 46;
    const int MX0 = -16, MX1 = 15, MY0 = -8, MY1 = 54;

    static bool Walkable(int x, int y) =>
        (x >= CX0 && x <= CX1 && y >= CY0 && y <= CY1) || (x >= KX0 && x <= KX1 && y >= KY0 && y <= KY1);

    static void BuildForest(Sprite[] bubble, Sprite[] creature)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        camGo.tag = "MainCamera";
        var cam = camGo.GetComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 6f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color32(31, 62, 38, 255);
        camGo.transform.position = new Vector3(0f, 1.5f, -10f);

        var grid = new GameObject("Grid", typeof(Grid));
        var floor = Map(grid, "Floor", 0);
        var decor = Map(grid, "Decor", 1);
        var furn = Map(grid, "Furniture", 2);
        var blockers = Map(grid, "Blockers", 0);
        blockers.GetComponent<TilemapRenderer>().enabled = false;

        var rng = new System.Random(11);
        for (int x = MX0; x <= MX1; x++)
            for (int y = MY0; y <= MY1; y++)
            {
                double r = rng.NextDouble();
                floor.SetTile(P(x, y), T(r < 0.1 ? Flowers : r < 0.55 ? Grass : Grass2));
            }

        Area9(floor, "terrain2", 0, -1, CY0, 2, CY1 - CY0 + 1);
        Area9(floor, "terrain2", 0, -3, 39, 6, 6);

        var blocker = BlockerTile();
        for (int x = MX0; x <= MX1; x++)
            for (int y = MY0; y <= MY1; y++)
            {
                if (Walkable(x, y)) continue;
                bool edge = false;
                for (int dx = -1; dx <= 1 && !edge; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                        if (Walkable(x + dx, y + dy)) { edge = true; break; }
                if (edge) blockers.SetTile(P(x, y), blocker);
                double r = rng.NextDouble();
                if (edge || r < 0.75)
                    furn.SetTile(P(x, y), T(r < 0.45 ? Pine : r < 0.85 ? Tree : Bush));
            }

        foreach (var p in new[] { (-3, 6, Rock), (2, 12, FlowerBush), (-3, 19, Mushrooms), (2, 25, Log), (-3, 31, FlowerBush), (2, 33, Mushrooms) })
            furn.SetTile(P(p.Item1, p.Item2), T(p.Item3));
        for (int i = 0; i < 30; i++)
        {
            int x = rng.Next(KX0, KX1 + 1), y = rng.Next(CY0, KY1 + 1);
            if (!Walkable(x, y) || (x >= -1 && x <= 0) || furn.HasTile(P(x, y))) continue;
            if (y >= 38 && y <= 45 && x >= -4 && x <= 3) continue;
            decor.SetTile(P(x, y), T(rng.NextDouble() < 0.5 ? TallGrassA : TallGrassB));
        }

        EnsureCollider(furn);
        EnsureCollider(blockers);

        var player = Scene1Setup.SetupPlayer(new Vector3(0f, 0.1f, 0f));

        var follow = camGo.AddComponent<CameraFollow>();
        follow.target = player.transform;
        follow.useBounds = true;
        follow.boundsMin = new Vector2(MX0, MY0);
        follow.boundsMax = new Vector2(MX1 + 1, MY1 + 1);

        var c = new GameObject("Creature");
        c.transform.position = new Vector3(0f, 41.1f, 0f);
        var csr = c.AddComponent<SpriteRenderer>();
        csr.sprite = creature.Length > 0 ? creature[0] : null;
        csr.sortingOrder = 3;
        var canim = c.AddComponent<SpriteFrameAnimator>();
        canim.frames = creature;
        canim.fps = 3f;
        var ccol = c.AddComponent<BoxCollider2D>();
        ccol.size = new Vector2(0.6f, 0.4f);
        ccol.offset = new Vector2(0f, 0.2f);

        var b = new GameObject("Bubble");
        b.transform.SetParent(c.transform, false);
        b.transform.localPosition = new Vector3(0.1f, 1.45f, 0f);
        var bsr = b.AddComponent<SpriteRenderer>();
        bsr.sprite = bubble.Length > 0 ? bubble[0] : null;
        bsr.sortingOrder = 7;
        var banim = b.AddComponent<SpriteFrameAnimator>();
        banim.frames = bubble;
        banim.fps = 2f;

        var zone = new GameObject("EncounterZone");
        zone.transform.position = new Vector3(0f, 41.3f, 0f);
        var zcol = zone.AddComponent<BoxCollider2D>();
        zcol.isTrigger = true;
        zcol.size = new Vector2(3.5f, 3.5f);
        var enc = zone.AddComponent<EncounterTrigger>();
        enc.portrait = creature.Length > 0 ? creature[0] : null;

        var hud = new GameObject("PrologueHUD").AddComponent<PrologueHUD>();
        hud.showMovementTutorial = false;

        EditorSceneManager.SaveScene(scene, ForestScene);
    }

    static void AddToBuildSettings()
    {
        var list = EditorBuildSettings.scenes.Where(s => s.path != HouseScene && s.path != ForestScene).ToList();
        list.Insert(0, new EditorBuildSettingsScene(ForestScene, true));
        list.Insert(0, new EditorBuildSettingsScene(HouseScene, true));
        EditorBuildSettings.scenes = list.ToArray();
    }

    static TileBase BlockerTile()
    {
        string path = $"{PixelImport.TileDir}/blocker.asset";
        var existing = AssetDatabase.LoadAssetAtPath<Tile>(path);
        if (existing != null) return existing;
        var source = T(WallTop) as Tile;
        var tile = ScriptableObject.CreateInstance<Tile>();
        tile.sprite = source != null ? source.sprite : null;
        tile.colliderType = Tile.ColliderType.Grid;
        AssetDatabase.CreateAsset(tile, path);
        AssetDatabase.SaveAssets();
        return tile;
    }

    static void DestroyIfExists(string name)
    {
        var go = GameObject.Find(name);
        if (go != null) Object.DestroyImmediate(go);
    }

    static Vector3Int P(int x, int y) => new Vector3Int(x, y, 0);

    static TileBase T(string name)
    {
        var t = AssetDatabase.LoadAssetAtPath<TileBase>($"{PixelImport.TileDir}/{name}.asset");
        if (t == null) Debug.LogWarning($"PrologueBuilder: missing tile asset {name}");
        return t;
    }

    static void Area9(Tilemap map, string sheet, int first, int left, int bottom, int w, int h)
    {
        for (int cx = 0; cx < w; cx++)
            for (int cy = 0; cy < h; cy++)
            {
                int ix = cx == 0 ? 0 : (cx == w - 1 ? 2 : 1);
                int iy = cy == h - 1 ? 0 : (cy == 0 ? 2 : 1);
                map.SetTile(P(left + cx, bottom + cy), T($"{sheet}_{first + iy * 3 + ix}"));
            }
    }

    static void PlaceRug(Tilemap map, int left, int bottom)
    {
        for (int row = 0; row < 3; row++)
            for (int col = 0; col < 3; col++)
                map.SetTile(P(left + col, bottom + 2 - row), T($"interior_{4 + row * 3 + col}"));
    }

    static Tilemap Map(GameObject grid, string name, int sortingOrder)
    {
        var child = grid.transform.Find(name);
        if (child != null && child.TryGetComponent(out Tilemap existing)) return existing;
        var go = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
        go.transform.SetParent(grid.transform, false);
        go.GetComponent<TilemapRenderer>().sortingOrder = sortingOrder;
        return go.GetComponent<Tilemap>();
    }

    static void EnsureCollider(Tilemap map)
    {
        if (map.GetComponent<TilemapCollider2D>() == null) map.gameObject.AddComponent<TilemapCollider2D>();
    }
}
