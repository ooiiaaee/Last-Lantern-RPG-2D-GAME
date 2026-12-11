using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class HouseBuilder
{
    const string Grass = "terrain_0", Grass2 = "terrain_1", Flowers = "terrain_2",
                 Stone = "terrain_5", Wood = "terrain_7", WallTop = "terrain_9", Wall = "terrain_10", WallBase = "terrain_11";
    const string Barrel = "props_0", Crate = "props_1", Pot = "props_3", Table = "props_4", Chair = "props_5",
                 Bookshelf = "props_6", Bed = "props_7", Bush = "props_8", Rock = "props_9", Tree = "props_10", Stump = "props_11";
    const string Door = "interior_0", Window = "interior_1", Fireplace = "interior_2", Sconce = "interior_3",
                 Plant = "interior_13", Stool = "interior_15", Painting = "interior_16", Lamp = "interior_17",
                 Doormat = "interior_18", Shelf = "interior_19";
    const int PathFirst = 0, WaterFirst = 9;
    const string Cobble = "terrain2_18", TallGrassA = "terrain2_20", Lily = "terrain2_21", FlowerBed = "terrain2_22", TallGrassB = "terrain2_24";
    const string Wardrobe = "furniture2_0", Desk = "furniture2_1", Armchair = "furniture2_2", Stove = "furniture2_3",
                 Counter = "furniture2_4", Cupboard = "furniture2_5", Clock = "furniture2_6", RoundTable = "furniture2_7",
                 Sack = "furniture2_8", Firewood = "furniture2_9", Bucket = "furniture2_10", TallPlant = "furniture2_11",
                 Bench = "furniture2_12", Cushion = "furniture2_14", OpenChest = "furniture2_15";
    const string Well = "outdoor_0", Signpost = "outdoor_1", LampPost = "outdoor_2", FenceH = "outdoor_3", FencePost = "outdoor_4",
                 HayBale = "outdoor_5", Cart = "outdoor_6", Mushrooms = "outdoor_7", FlowerBush = "outdoor_8", Log = "outdoor_9",
                 Pine = "outdoor_10", DeadTree = "outdoor_11", Grave = "outdoor_12", Campfire = "outdoor_13",
                 AppleBarrel = "outdoor_14", Beehive = "outdoor_15";
    const int RugFirst = 4;

    public const int X0 = -9, X1 = 8, Y0 = -6, Y1 = 5;
    public const int FX0 = -14, FX1 = 13, FY0 = -11, FY1 = 10;

    static HashSet<Vector2Int> used;

    [MenuItem("Tools/House/Build House Interior")]
    public static void BuildMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Build House Interior",
                "Unity is in Play mode. Press the Play button again to stop, then run this again.", "OK");
            return;
        }
        if (!EditorUtility.DisplayDialog("Build House Interior",
                "This clears and repaints the Floor, Decor, Walls and Furniture tilemaps in the open scene.\n\nYou can undo it with Ctrl+Z.",
                "Build", "Cancel"))
            return;
        if (BuildHouse()) FrameCamera();
    }

    public static bool BuildHouse()
    {
        PrepareTiles();

        var grid = GameObject.Find("Grid");
        if (grid == null)
        {
            EditorUtility.DisplayDialog("Build House Interior", "No object named 'Grid' in the open scene.", "OK");
            return false;
        }

        var floor = GetOrCreateMap(grid, "Floor", 0);
        var decor = GetOrCreateMap(grid, "Decor", 1);
        var walls = GetOrCreateMap(grid, "Walls", 1);
        var furn = GetOrCreateMap(grid, "Furniture", 2);

        Undo.RegisterCompleteObjectUndo(new Object[] { floor, decor, walls, furn }, "Build House Interior");
        floor.ClearAllTiles(); decor.ClearAllTiles(); walls.ClearAllTiles(); furn.ClearAllTiles();
        used = new HashSet<Vector2Int>();
        var rng = new System.Random(7);

        PaintGround(floor, walls, decor, rng);
        PaintHouse(floor, walls, decor, furn);
        PaintYard(furn);
        PaintForest(furn, rng);
        PaintTallGrass(decor, rng);

        EnsureCollider(walls);
        EnsureCollider(furn);
        EditorSceneManager.MarkSceneDirty(grid.scene);
        Debug.Log("HouseBuilder: house built. Ctrl+Z undoes it.");
        return true;
    }

    static void PrepareTiles()
    {
        PixelImport.EnsureTiles("Assets/Tiles/interior.png", "interior", i => !(i >= 4 && i <= 12) && i != 18);
        PixelImport.EnsureTiles("Assets/Tiles/terrain2.png", "terrain2", i => (i >= 9 && i <= 17) || i == 21);
        PixelImport.EnsureTiles("Assets/Tiles/furniture2.png", "furniture2", i => true);
        PixelImport.EnsureTiles("Assets/Tiles/outdoor.png", "outdoor", i => i != 7);
    }

    static void PaintGround(Tilemap floor, Tilemap walls, Tilemap decor, System.Random rng)
    {
        for (int x = FX0 - 10; x <= FX1 + 10; x++)
            for (int y = FY0 - 10; y <= FY1 + 10; y++)
            {
                double r = rng.NextDouble();
                floor.SetTile(P(x, y), T(r < 0.12 ? Flowers : r < 0.55 ? Grass : Grass2));
            }

        Area9(floor, "terrain2", PathFirst, -3, -10, 6, 4);
        for (int y = FY0 - 10; y <= Y0 - 1; y++)
            for (int x = -1; x <= 0; x++)
                floor.SetTile(P(x, y), T(Cobble));
        for (int x = -8; x <= -5; x++) floor.SetTile(P(x, Y0 - 1), T(FlowerBed));
        for (int x = 4; x <= 7; x++) floor.SetTile(P(x, Y0 - 1), T(FlowerBed));

        Area9(walls, "terrain2", WaterFirst, 9, -9, 4, 4);
        walls.SetTile(P(11, -7), T(Lily));
        Block(9, -9, 4, 4);

        for (int x = FX0; x <= FX1; x++)
        {
            bool corner = x == FX0 || x == FX1;
            walls.SetTile(P(x, FY1), T(corner ? FencePost : FenceH));
            if (x != -1 && x != 0) walls.SetTile(P(x, FY0), T(corner ? FencePost : FenceH));
        }
        for (int y = FY0 + 1; y <= FY1 - 1; y++)
        {
            walls.SetTile(P(FX0, y), T(FencePost));
            walls.SetTile(P(FX1, y), T(FencePost));
        }
    }

    static void PaintHouse(Tilemap floor, Tilemap walls, Tilemap decor, Tilemap furn)
    {
        Block(X0 - 1, Y0 - 1, X1 - X0 + 3, Y1 - Y0 + 3);

        for (int x = X0 + 1; x <= X1 - 1; x++)
            for (int y = Y0 + 1; y <= Y1 - 3; y++)
                floor.SetTile(P(x, y), T(Wood));
        for (int x = 4; x <= 6; x++)
            for (int y = 1; y <= 2; y++)
                floor.SetTile(P(x, y), T(Stone));
        floor.SetTile(P(-1, Y0), T(Stone));
        floor.SetTile(P(0, Y0), T(Stone));

        for (int x = X0; x <= X1; x++)
        {
            walls.SetTile(P(x, Y1), T(WallTop));
            if (x != -1 && x != 0) walls.SetTile(P(x, Y0), T(WallTop));
        }
        for (int y = Y0; y <= Y1; y++)
        {
            walls.SetTile(P(X0, y), T(WallTop));
            walls.SetTile(P(X1, y), T(WallTop));
        }
        for (int x = X0 + 1; x <= X1 - 1; x++)
        {
            walls.SetTile(P(x, Y1 - 1), T(Wall));
            walls.SetTile(P(x, Y1 - 2), T(WallBase));
        }
        walls.SetTile(P(-7, 4), T(Shelf));
        walls.SetTile(P(-4, 4), T(Window));
        walls.SetTile(P(-1, 4), T(Painting));
        walls.SetTile(P(2, 4), T(Window));
        walls.SetTile(P(4, 4), T(Sconce));
        walls.SetTile(P(6, 4), T(Sconce));
        walls.SetTile(P(1, 3), T(Door));
        walls.SetTile(P(5, 3), T(Fireplace));

        PlaceRug(decor, -8, -1);
        PlaceRug(decor, -1, -3);
        decor.SetTile(P(-1, -5), T(Doormat));
        decor.SetTile(P(0, -5), T(Doormat));

        Prop(furn, -8, 2, Bed); Prop(furn, -7, 2, Wardrobe); Prop(furn, -6, 2, TallPlant); Prop(furn, -5, 2, Lamp);
        Prop(furn, -4, 2, Desk); Prop(furn, -3, 2, Bookshelf); Prop(furn, -2, 2, Bookshelf); Prop(furn, 0, 2, Clock);
        Prop(furn, 2, 2, Counter); Prop(furn, 3, 2, Stove); Prop(furn, 7, 2, Cupboard);
        Prop(furn, 6, 1, Firewood); Prop(furn, 7, 1, Bucket); Prop(furn, 4, 0, Armchair);
        Prop(furn, 4, -2, RoundTable); Prop(furn, 5, -2, Cushion); Prop(furn, 7, -1, Plant);
        Prop(furn, -7, 0, Cushion); Prop(furn, -8, -4, OpenChest); Prop(furn, -6, -4, Stool);
        Prop(furn, 0, -2, Table); Prop(furn, -1, -2, Chair); Prop(furn, 1, -2, Chair); Prop(furn, 0, -1, Chair);
        Prop(furn, 7, -5, Crate); Prop(furn, 6, -5, Crate); Prop(furn, 7, -4, Barrel); Prop(furn, 5, -5, Sack); Prop(furn, 4, -5, Pot);
        Prop(furn, -3, -5, Bench); Prop(furn, -4, -5, Lamp); Prop(furn, 2, -5, TallPlant);
    }

    static void PaintYard(Tilemap furn)
    {
        Block(-3, -10, 6, 4);
        Prop(furn, -4, -7, LampPost); Prop(furn, 3, -7, LampPost); Prop(furn, 3, -9, Signpost);
        Prop(furn, -12, -3, Well); Prop(furn, -12, 4, HayBale); Prop(furn, -11, 7, Cart); Prop(furn, -13, 8, Beehive);
        Prop(furn, -11, -8, Campfire); Prop(furn, -12, -10, Log); Prop(furn, -9, -9, Stump);
        Prop(furn, -13, -6, Mushrooms); Prop(furn, 6, 8, Mushrooms);
        Prop(furn, 10, -3, AppleBarrel); Prop(furn, 12, -1, FlowerBush);
        Prop(furn, 10, 4, Grave); Prop(furn, 12, 4, Grave); Prop(furn, 10, 2, Grave); Prop(furn, 12, 2, Grave);
        Prop(furn, 11, 7, DeadTree);
        Prop(furn, -8, 8, Pine); Prop(furn, 4, 9, Pine); Prop(furn, -2, 9, Tree); Prop(furn, 1, 8, Tree);
        Prop(furn, -5, 8, FlowerBush); Prop(furn, 8, 8, FlowerBush); Prop(furn, -10, 9, Bush);
        Prop(furn, 12, -10, Rock); Prop(furn, -6, -10, Rock);
    }

    static void PaintForest(Tilemap furn, System.Random rng)
    {
        for (int x = FX0 - 10; x <= FX1 + 10; x++)
            for (int y = FY0 - 10; y <= FY1 + 10; y++)
            {
                bool inYard = x >= FX0 && x <= FX1 && y >= FY0 && y <= FY1;
                bool onPath = x >= -2 && x <= 1 && y < FY0;
                if (inYard || onPath) continue;
                double r = rng.NextDouble();
                if (r < 0.10) furn.SetTile(P(x, y), T(Pine));
                else if (r < 0.18) furn.SetTile(P(x, y), T(Tree));
                else if (r < 0.21) furn.SetTile(P(x, y), T(Bush));
            }
    }

    static void PaintTallGrass(Tilemap decor, System.Random rng)
    {
        int placed = 0;
        for (int tries = 0; tries < 400 && placed < 40; tries++)
        {
            int x = rng.Next(FX0 + 1, FX1);
            int y = rng.Next(FY0 + 1, FY1);
            var c = new Vector2Int(x, y);
            if (used.Contains(c) || (x >= -2 && x <= 1 && y < Y0)) continue;
            decor.SetTile(P(x, y), T(rng.NextDouble() < 0.5 ? TallGrassA : TallGrassB));
            used.Add(c);
            placed++;
        }
    }

    static Vector3Int P(int x, int y) => new Vector3Int(x, y, 0);

    static TileBase T(string name)
    {
        var t = AssetDatabase.LoadAssetAtPath<TileBase>($"{PixelImport.TileDir}/{name}.asset");
        if (t == null) Debug.LogWarning($"HouseBuilder: missing tile asset {PixelImport.TileDir}/{name}.asset");
        return t;
    }

    static void Prop(Tilemap furn, int x, int y, string tile)
    {
        furn.SetTile(P(x, y), T(tile));
        used.Add(new Vector2Int(x, y));
    }

    static void Block(int left, int bottom, int w, int h)
    {
        for (int x = left; x < left + w; x++)
            for (int y = bottom; y < bottom + h; y++)
                used.Add(new Vector2Int(x, y));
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
            {
                map.SetTile(P(left + col, bottom + 2 - row), T($"interior_{RugFirst + row * 3 + col}"));
                used.Add(new Vector2Int(left + col, bottom + 2 - row));
            }
    }

    static Tilemap GetOrCreateMap(GameObject grid, string name, int sortingOrder)
    {
        var child = grid.transform.Find(name);
        if (child != null && child.TryGetComponent(out Tilemap existing)) return existing;

        var go = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
        Undo.RegisterCreatedObjectUndo(go, "Create " + name);
        go.transform.SetParent(grid.transform, false);
        go.GetComponent<TilemapRenderer>().sortingOrder = sortingOrder;
        return go.GetComponent<Tilemap>();
    }

    static void EnsureCollider(Tilemap map)
    {
        if (map.GetComponent<TilemapCollider2D>() == null)
            Undo.AddComponent<TilemapCollider2D>(map.gameObject);
    }

    static void FrameCamera()
    {
        var cam = Camera.main;
        if (cam == null || !cam.orthographic) return;
        Undo.RecordObject(cam, "Frame House");
        Undo.RecordObject(cam.transform, "Frame House");
        cam.orthographicSize = 9f;
        cam.transform.position = new Vector3(0f, 0f, cam.transform.position.z);
    }
}
