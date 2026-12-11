using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class SkyIslandsBuilder
{
    const string Scene = "Assets/Scenes/SkyIslands.unity";
    const int MX0 = -9, MX1 = 62, MY0 = -12, MY1 = 12;

    static readonly RectInt[] Islands =
    {
        new RectInt(-5, -5, 11, 10),
        new RectInt(12, -6, 11, 13),
        new RectInt(29, -7, 15, 15),
        new RectInt(50, -4, 9, 10),
    };
    static readonly (int x0, int x1)[] Bridges = { (6, 11), (23, 28), (44, 49) };

    static bool OnIsland(int x, int y) => Islands.Any(r => x >= r.xMin && x < r.xMax && y >= r.yMin && y < r.yMax);
    static bool OnBridge(int x, int y) => (y == -1 || y == 0) && Bridges.Any(b => x >= b.x0 && x <= b.x1);

    [MenuItem("Tools/Chapter 4/Build Flying Islands")]
    public static void Menu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorUtility.DisplayDialog("Chapter 4", "Stop Play mode first.", "OK"); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Build();
    }

    public static void Build()
    {
        try
        {
            GraveyardBuild.EnsureCryptTiles();
            var crypt = GraveyardBuild.Crypt();
            var crypt2 = GraveyardBuild.Crypt2();
            var cursed = PixelImport.SliceGrid("Assets/Tiles/cursed.png", "cursed", false);
            var items = PixelImport.SliceGrid("Assets/Sprites/UI/items.png", "items", false);
            var stone = PixelImport.SliceGrid("Assets/Sprites/Village/save_stone.png", "save_stone", true);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(58, 74, 124, 255);

            var grid = new GameObject("Grid", typeof(Grid));
            var under = Map(grid, "Underside", 0);
            var floor = Map(grid, "Floor", 0);
            var decor = Map(grid, "Decor", 1);
            var walls = Map(grid, "Walls", 1);
            var blockers = Map(grid, "Blockers", 0);
            blockers.GetComponent<TilemapRenderer>().enabled = false;

            var rng = new System.Random(4);
            for (int x = MX0; x <= MX1; x++)
                for (int y = MY0; y <= MY1; y++)
                {
                    if (!OnIsland(x, y)) continue;
                    double r = rng.NextDouble();
                    floor.SetTile(P(x, y), T(r < 0.12 ? "terrain_2" : r < 0.55 ? "terrain_1" : "terrain_0"));
                    if (!OnIsland(x, y - 1))
                    {
                        under.SetTile(P(x, y - 1), T("crypt2_1"));
                        if (!OnIsland(x, y - 2)) under.SetTile(P(x, y - 2), T("crypt2_0"));
                    }
                    if (rng.NextDouble() < 0.05) decor.SetTile(P(x, y), T(rng.NextDouble() < 0.5 ? "terrain2_20" : "terrain2_24"));
                }
            var blocker = AssetDatabase.LoadAssetAtPath<TileBase>($"{PixelImport.TileDir}/blocker.asset");
            for (int x = MX0 - 1; x <= MX1 + 1; x++)
                for (int y = MY0 - 1; y <= MY1 + 1; y++)
                {
                    if (OnIsland(x, y)) continue;
                    bool near = false;
                    for (int dx = -1; dx <= 1 && !near; dx++)
                        for (int dy = -1; dy <= 1; dy++)
                            if (OnIsland(x + dx, y + dy) || OnBridge(x + dx, y + dy)) { near = true; break; }
                    if (near || OnBridge(x, y)) blockers.SetTile(P(x, y), blocker);
                }
            EnsureCollider(walls);
            EnsureCollider(blockers);

            var clouds = new GameObject("Clouds").transform;
            var cBig = Nature("Sky/cloud_big"); var cSmall = Nature("Sky/cloud_small");
            for (int i = 0; i < 46; i++)
            {
                float x = (float)(MX0 + rng.NextDouble() * (MX1 - MX0)), y = (float)(MY0 + rng.NextDouble() * (MY1 - MY0));
                if (OnIsland(Mathf.FloorToInt(x), Mathf.FloorToInt(y)) || OnIsland(Mathf.FloorToInt(x), Mathf.FloorToInt(y) + 2)) continue;
                var c = new GameObject("Cloud");
                c.transform.SetParent(clouds, false);
                c.transform.position = new Vector3(x, y, 0f);
                var sr = c.AddComponent<SpriteRenderer>();
                sr.sprite = rng.NextDouble() < 0.5 ? cBig : cSmall;
                sr.sortingOrder = -5;
                sr.color = new Color(1f, 1f, 1f, 0.55f + (float)rng.NextDouble() * 0.35f);
            }

            var bridgeTile = T("terrain2_23");
            SkyBridge MakeBridge(string name, int b, string flag)
            {
                var go = new GameObject(name).AddComponent<SkyBridge>();
                go.floor = floor; go.blockers = blockers; go.bridgeTile = bridgeTile; go.doneFlag = flag;
                var cells = new List<Vector3Int>();
                for (int x = Bridges[b].x0; x <= Bridges[b].x1; x++) { cells.Add(P(x, -1)); cells.Add(P(x, 0)); }
                go.cells = cells.ToArray();
                return go;
            }

            var stairTop = Prop("Sky/sky_stair", new Vector2(0f, -5.9f), false);
            stairTop.GetComponent<SpriteRenderer>().sortingOrder = -2;
            Exit("Exit_Village", new Vector2(0f, -5.4f), new Vector2(1.6f, 0.5f), "Village", "sky");
            Spawn("stair", new Vector2(0f, -3.8f));
            Waystone(stone, new Vector2(-3.5f, -2.5f));
            var plateA = Plate(cursed, new Vector2(3.5f, 2.5f));
            var plateB = Plate(cursed, new Vector2(3.5f, -1.5f));
            Block(cursed[8], new Vector2(-1.5f, 2.5f));
            Block(cursed[8], new Vector2(-1.5f, -1.5f));
            var rune0 = Prop("", new Vector2(-4f, 3.4f), true, cursed[9]);
            var rtalk = new GameObject("Interact");
            rtalk.transform.SetParent(rune0.transform, false);
            var rtc = rtalk.AddComponent<CircleCollider2D>(); rtc.isTrigger = true; rtc.radius = 1.1f;
            var reset = rtalk.AddComponent<PuzzleReset>(); reset.promptText = "Press E to touch the rune stone"; reset.speakerName = "Rune Stone";
            var b1 = MakeBridge("Bridge1", 0, "sky_bridge1");
            b1.plates = new[] { plateA, plateB };
            Prop("pine_mid", new Vector2(-4.2f, 0.6f), true);
            Prop("bush_berry", new Vector2(4.6f, -4.2f), true);

            var runes = new List<RuneStone>();
            foreach (var (pos, id) in new[] { (new Vector2(13.5f, 5.0f), "sky_rune_a"), (new Vector2(21.5f, 5.0f), "sky_rune_b"), (new Vector2(17.5f, -5.2f), "sky_rune_c") })
            {
                var rs = Prop("", pos, true, cursed[9]);
                rs.name = "RuneStone";
                var t = new GameObject("Interact");
                t.transform.SetParent(rs.transform, false);
                var tc = t.AddComponent<CircleCollider2D>(); tc.isTrigger = true; tc.radius = 1.1f;
                var r = t.AddComponent<RuneStone>();
                r.promptText = "Press E to touch the rune";
                r.speakerName = "Rune Stone";
                r.litFlag = id;
                r.stone = rs.GetComponent<SpriteRenderer>();
                runes.Add(r);
            }
            var b2 = MakeBridge("Bridge2", 1, "sky_bridge2");
            b2.runes = runes.ToArray();
            b2.requireFlag = "sky_bridge1";
            Prop("oak_fruit", new Vector2(12.8f, -4.6f), true);
            Prop("pine_big", new Vector2(21.6f, -3.8f), true);
            var enemies = new GameObject("Enemies").transform;
            var skeleton = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Skeleton.prefab");
            var bat = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Bat.prefab");
            var spider = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Spider.prefab");
            var beetle = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Beetle.prefab");
            var ghost = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Ghost.prefab");
            foreach (var (prefab, pos) in new[] { (skeleton, new Vector2(15f, 1f)), (skeleton, new Vector2(20f, -2f)), (bat, new Vector2(18f, 3f)) })
                if (prefab != null) ((GameObject)PrefabUtility.InstantiatePrefab(prefab, enemies)).transform.position = pos;
            ChestBuild.Make(new Vector2(13.5f, -1.6f), "sky_island2", "bread", "apple", "shield");

            var lockGo = new GameObject("RoomLock");
            lockGo.transform.position = new Vector3(36.5f, 0.5f, 0f);
            var lcol = lockGo.AddComponent<BoxCollider2D>();
            lcol.isTrigger = true;
            lcol.size = new Vector2(9f, 11f);
            var rl = lockGo.AddComponent<RoomLock>();
            rl.walls = walls;
            rl.sealTile = T("crypt_6");
            rl.sealCells = new[] { P(28, -1), P(28, 0), P(44, -1), P(44, 0) };
            rl.spawnPoints = new[] { Marker(new Vector2(31.5f, 5.5f)), Marker(new Vector2(41.5f, -5.5f)), Marker(new Vector2(41.5f, 5.5f)), Marker(new Vector2(31.5f, -5.5f)), Marker(new Vector2(36.5f, 6f)) };
            foreach (var t in rl.spawnPoints) t.SetParent(lockGo.transform, true);
            GameObject Or(GameObject a, GameObject b) => a != null ? a : b;
            rl.wave1 = new[] { Or(spider, skeleton), Or(spider, skeleton), Or(spider, skeleton), Or(bat, skeleton) };
            rl.wave2 = new[] { skeleton, skeleton, Or(beetle, skeleton), Or(beetle, skeleton) };
            rl.wave3 = new[] { Or(ghost, skeleton), Or(spider, skeleton), skeleton, Or(ghost, skeleton), Or(spider, skeleton) };
            rl.clearedFlag = "sky_gauntlet";
            rl.rewardItem = "";
            var hint = new GameObject("GauntletHint");
            hint.transform.position = new Vector3(30f, 0f, 0f);
            var hcol = hint.AddComponent<BoxCollider2D>(); hcol.isTrigger = true; hcol.size = new Vector2(1f, 4f);
            hint.AddComponent<CaptionTrigger>().text = "The wind howls across this island... something is gathering here.";
            var b3 = MakeBridge("Bridge3", 2, "sky_bridge3");
            b3.requireFlag = "sky_gauntlet";
            b3.openText = "The last bridge of light reaches out toward the shrine.";
            Prop("rock_moss", new Vector2(30.6f, 6.2f), true);
            Prop("rock_moss", new Vector2(42.4f, -6.4f), true);

            var lantern = ItemPickup.Spawn(new Vector3(54.5f, 1.2f, 0f), ItemPickup.Kind.Item, 1, new[] { items[5] });
            lantern.name = "LanternIII";
            lantern.itemId = "shrine_lantern_3";
            lantern.questId = "lanterns";
            lantern.hideIfOwned = true;
            lantern.message = "Shrine Lantern III!   All three lanterns are yours. Set them in the altar.";
            var altar = new GameObject("LanternAltar");
            altar.transform.position = new Vector3(54.5f, 3.6f, 0f);
            var spots = new List<SpriteRenderer>();
            foreach (float dx in new[] { -1f, 0f, 1f })
            {
                var s = Prop("", new Vector2(54.5f + dx, 3.8f + (dx == 0f ? 0.25f : 0f)), true, crypt2[7]);
                s.transform.SetParent(altar.transform, true);
                spots.Add(s.GetComponent<SpriteRenderer>());
            }
            var at = new GameObject("Interact");
            at.transform.SetParent(altar.transform, false);
            var atc = at.AddComponent<CircleCollider2D>(); atc.isTrigger = true; atc.radius = 1.6f;
            var la = at.AddComponent<LanternAltar>();
            la.promptText = "Press E to examine the altar";
            la.speakerName = "Altar";
            la.lanternSpots = spots.ToArray();
            la.litSprite = crypt[15];
            var way = Prop("Sky/sky_stair", new Vector2(54.5f, 5.0f), false);
            way.name = "Exit_Final";
            var wt = new GameObject("Trigger");
            wt.transform.SetParent(way.transform, false);
            wt.transform.localPosition = new Vector3(0f, 0.2f, 0f);
            var wtc = wt.AddComponent<BoxCollider2D>(); wtc.isTrigger = true; wtc.size = new Vector2(1.4f, 0.6f);
            var fin = wt.AddComponent<SceneExit>();
            fin.targetScene = "Summit";
            fin.spawnId = "arrive";
            way.SetActive(false);
            la.wayOpen = way;
            Prop("pine_mid", new Vector2(50.8f, 4.4f), true);
            Prop("pine_mid", new Vector2(58.2f, 4.4f), true);
            Prop("bush_big", new Vector2(57.6f, -3.4f), true);

            var kit = new GameObject("StartingKit").AddComponent<StartingKit>();
            kit.flags = new[] { "lantern_quest", "told_lantern_1", "lantern1_placed", "told_lantern_2", "dash_attack" };
            kit.items = new[] { "shrine_lantern_1", "shrine_lantern_2", "knives" };

            var player = Scene1Setup.SetupPlayer(new Vector3(0f, -3.8f, 0f));
            VillageBuilder.SetupPlayerCombat(player);
            var follow = camGo.AddComponent<CameraFollow>();
            follow.target = player.transform;
            follow.useBounds = true;
            follow.boundsMin = new Vector2(MX0, MY0);
            follow.boundsMax = new Vector2(MX1 + 1, MY1 + 1);
            camGo.transform.position = new Vector3(0f, -2f, -10f);

            var hud = new GameObject("PrologueHUD").AddComponent<PrologueHUD>();
            hud.showMovementTutorial = false;
            hud.showHealthOnStart = true;
            hud.startCaption = "The Flying Islands";
            hud.screenTint = new Color(0.75f, 0.85f, 1f, 0.06f);

            var menu = new GameObject("GameMenu").AddComponent<GameMenuUI>();
            menu.coinIcon = items[0]; menu.potionIcon = items[2]; menu.locketIcon = items[3]; menu.shieldIcon = items[4]; menu.lanternIcon = items[5];
            menu.swordIcon = VillageBuilder.SwordIcon();
            VillageBuilder.SetCryptIcons(menu);

            EditorSceneManager.SaveScene(scene, Scene);
            var list = EditorBuildSettings.scenes.Where(s => s.path != Scene).ToList();
            list.Add(new EditorBuildSettingsScene(Scene, true));
            EditorBuildSettings.scenes = list.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("SkyIslandsBuilder: SkyIslands.unity saved.");
        }
        catch (System.Exception ex) { Debug.LogError("SkyIslandsBuilder: failed - " + ex); }
    }

    static GameObject Prop(string path, Vector2 pos, bool collide, Sprite sprite = null)
    {
        var s = sprite != null ? sprite : Nature(path);
        var go = new GameObject(string.IsNullOrEmpty(path) ? "Prop" : path.Replace("Sky/", ""));
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        sr.sortingOrder = 5000 - Mathf.RoundToInt(pos.y * 20f);
        if (collide && s != null)
        {
            var col = go.AddComponent<BoxCollider2D>();
            bool centred = s.pivot.y > 1f;
            col.size = new Vector2(Mathf.Clamp(s.rect.width / 32f * 0.45f, 0.35f, 1.2f), 0.35f);
            col.offset = new Vector2(0f, centred ? -0.3f : 0.17f);
        }
        return go;
    }

    static Sprite Nature(string path)
    {
        string full = path.Contains("/") ? $"Assets/Sprites/{path}.png" : $"Assets/Sprites/Nature/{path}.png";
        var imp = AssetImporter.GetAtPath(full) as TextureImporter;
        if (imp == null) return null;
        var st = new TextureImporterSettings();
        imp.ReadTextureSettings(st);
        if (imp.spriteImportMode != SpriteImportMode.Single || st.spriteAlignment != (int)SpriteAlignment.BottomCenter || !Mathf.Approximately(imp.spritePixelsPerUnit, 32f))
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
        return AssetDatabase.LoadAssetAtPath<Sprite>(full);
    }

    static PressurePlate Plate(Sprite[] cursed, Vector2 pos)
    {
        var go = new GameObject("PressurePlate");
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = cursed[5];
        sr.sortingOrder = 1;
        var p = go.AddComponent<PressurePlate>();
        p.offSprite = cursed[5];
        p.onSprite = cursed[6];
        return p;
    }

    static void Block(Sprite sprite, Vector2 pos)
    {
        var go = new GameObject("PushBlock");
        go.transform.position = pos;
        go.AddComponent<SpriteRenderer>().sprite = sprite;
        var ys = go.AddComponent<YSort>();
        ys.yOffset = -0.5f;
        var rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.bodyType = RigidbodyType2D.Kinematic;
        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.9f, 0.9f);
        go.AddComponent<PushBlock>();
    }

    static void Waystone(Sprite[] stone, Vector2 pos)
    {
        var ws = new GameObject("Waystone");
        ws.transform.position = pos;
        ws.AddComponent<SpriteRenderer>().sprite = stone[0];
        var wa = ws.AddComponent<SpriteFrameAnimator>();
        wa.frames = stone;
        wa.fps = 4f;
        ws.AddComponent<YSort>();
        var wcol = ws.AddComponent<BoxCollider2D>();
        wcol.size = new Vector2(0.55f, 0.3f);
        wcol.offset = new Vector2(0f, 0.2f);
        var talk = new GameObject("Interact");
        talk.transform.SetParent(ws.transform, false);
        var tc = talk.AddComponent<CircleCollider2D>();
        tc.isTrigger = true;
        tc.radius = 1.1f;
        tc.offset = new Vector2(0f, 0.4f);
        var save = talk.AddComponent<SavePoint>();
        save.promptText = "Press E to rest and save";
        save.speakerName = "Waystone";
    }

    static SceneExit Exit(string name, Vector2 pos, Vector2 size, string scene, string spawn)
    {
        var go = new GameObject(name);
        go.transform.position = pos;
        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = size;
        var se = go.AddComponent<SceneExit>();
        se.targetScene = scene;
        se.spawnId = spawn;
        return se;
    }

    static void Spawn(string id, Vector2 pos)
    {
        var s = new GameObject("Spawn_" + id);
        s.transform.position = pos;
        s.AddComponent<SpawnPoint>().id = id;
    }

    static Transform Marker(Vector2 pos) { var m = new GameObject("Spawn"); m.transform.position = pos; return m.transform; }
    static Vector3Int P(int x, int y) => new Vector3Int(x, y, 0);
    static TileBase T(string name) => AssetDatabase.LoadAssetAtPath<TileBase>($"{PixelImport.TileDir}/{name}.asset");

    static Tilemap Map(GameObject grid, string name, int order)
    {
        var go = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
        go.transform.SetParent(grid.transform, false);
        go.GetComponent<TilemapRenderer>().sortingOrder = order;
        return go.GetComponent<Tilemap>();
    }

    static void EnsureCollider(Tilemap map)
    {
        if (map.GetComponent<TilemapCollider2D>() == null) map.gameObject.AddComponent<TilemapCollider2D>();
    }
}
