using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class CursedLandBuilder
{
    const string Scene = "Assets/Scenes/CursedLand.unity";
    const string CursedPng = "Assets/Tiles/cursed.png";

    const string Sand = "cursed_0", Sand2 = "cursed_1", Cracked = "cursed_2", Bones = "cursed_3", BloodGrass = "cursed_4",
                 Gate = "cursed_7", RedRock = "cursed_11", DeadTree = "cursed_12", Skulls = "cursed_13", Crystal = "cursed_14",
                 Sand3 = "cursed_15";

    const int MX0 = -8, MX1 = 66, MY0 = -14, MY1 = 14;
    static bool Walkable(int x, int y) =>
        (x >= -3 && x <= -1 && y >= -1 && y <= 0) ||
        (x >= 0 && x <= 14 && y >= -4 && y <= 4) ||
        (x >= 15 && x <= 30 && y >= -8 && y <= 8) ||
        (x >= 31 && x <= 40 && y >= -6 && y <= 6) ||
        (x == 41 && y >= -1 && y <= 1) ||
        (x >= 42 && x <= 56 && y >= -7 && y <= 7) ||
        (x == 57 && y >= -1 && y <= 1) ||
        (x >= 58 && x <= 62 && y >= -3 && y <= 3);

    [MenuItem("Tools/Chapter 2/Build Cursed Land")]
    public static void BuildMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Chapter 2", "Stop Play mode first, then run this again.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Build();
    }

    public static void Build()
    {
        try
        {
            Debug.Log("CursedLandBuilder: starting");
            PixelImport.EnsureTiles(CursedPng, "cursed", i => i == 7 || i == 11 || i == 12 || i == 14);
            var cursed = PixelImport.SliceGrid(CursedPng, "cursed", false);
            var blockSprite = PixelImport.SliceGrid(CursedPng, "cursed", false)[8];
            var brute = PixelImport.SliceGrid("Assets/Sprites/Enemies/blighted_sheet.png", "blighted_sheet", true, 64);
            var ring = PixelImport.SliceGrid("Assets/Sprites/UI/target_ring.png", "target_ring", false)[0];
            var items = PixelImport.SliceGrid("Assets/Sprites/UI/items.png", "items", false);
            var stone = PixelImport.SliceGrid("Assets/Sprites/Village/save_stone.png", "save_stone", true);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(42, 14, 18, 255);
            camGo.transform.position = new Vector3(1f, 0.5f, -10f);

            var grid = new GameObject("Grid", typeof(Grid));
            var floor = Map(grid, "Floor", 0);
            var decor = Map(grid, "Decor", 1);
            var walls = Map(grid, "Walls", 1);
            var furn = Map(grid, "Furniture", 2);
            var blockers = Map(grid, "Blockers", 0);
            blockers.GetComponent<TilemapRenderer>().enabled = false;

            var rng = new System.Random(33);
            for (int x = MX0; x <= MX1; x++)
                for (int y = MY0; y <= MY1; y++)
                {
                    double r = rng.NextDouble();
                    floor.SetTile(P(x, y), T(r < 0.12 ? Cracked : r < 0.45 ? Sand2 : r < 0.75 ? Sand : Sand3));
                }
            for (int x = 42; x <= 56; x++)
                for (int y = -7; y <= 7; y++)
                    if (rng.NextDouble() < 0.6) floor.SetTile(P(x, y), T(Cracked));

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
                    if (edge || r < 0.6) furn.SetTile(P(x, y), T(r < 0.5 ? RedRock : r < 0.8 ? DeadTree : Crystal));
                }

            for (int i = 0; i < 70; i++)
            {
                int x = rng.Next(0, 63), y = rng.Next(-8, 9);
                if (!Walkable(x, y) || (x >= 31 && x <= 41) || x == 57) continue;
                decor.SetTile(P(x, y), T(rng.NextDouble() < 0.5 ? Bones : BloodGrass));
            }
            foreach (var p in new[] { (5, 3, Skulls), (9, -3, RedRock), (18, 5, DeadTree), (22, -5, RedRock), (26, 2, Crystal),
                                       (20, -1, Skulls), (28, -7, DeadTree), (45, 5, Crystal), (53, -5, Crystal) })
                furn.SetTile(P(p.Item1, p.Item2), T(p.Item3));
            EnsureCollider(furn);
            EnsureCollider(walls);
            EnsureCollider(blockers);

            var breakables = new GameObject("Breakables").transform;
            var red = new Color(1f, 0.7f, 0.68f);
            foreach (var b in new[] { ("pot", 3, -3), ("crate", 11, 3), ("pot", 12, 3), ("pot", 17, -7), ("crate", 29, -7),
                                      ("pot", 30, 7), ("crate", 33, -5), ("pot", 39, 5), ("pot", 61, -2), ("crate", 61, 2) })
                BreakablesBuild.Make(b.Item1, b.Item2, b.Item3, breakables, red);

            var gateCells = new[] { P(41, -1), P(41, 0), P(41, 1) };
            var shrineGateCells = new[] { P(57, -1), P(57, 0), P(57, 1) };
            foreach (var c in gateCells) walls.SetTile(c, T(Gate));
            foreach (var c in shrineGateCells) walls.SetTile(c, T(Gate));

            var plateA = Plate(cursed, new Vector2(37.5f, 3.5f));
            var plateB = Plate(cursed, new Vector2(37.5f, -2.5f));
            Block(blockSprite, new Vector2(34.5f, 3.5f));
            Block(blockSprite, new Vector2(34.5f, -2.5f));
            var gate = new GameObject("PuzzleGate").AddComponent<PuzzleGate>();
            gate.plates = new[] { plateA, plateB };
            gate.walls = walls;
            gate.gateCells = gateCells;
            var rune = new GameObject("ResetRune");
            rune.transform.position = new Vector3(32.5f, 5.1f, 0f);
            rune.AddComponent<SpriteRenderer>().sprite = stone[2];
            rune.AddComponent<YSort>();
            var rbody = rune.AddComponent<BoxCollider2D>();
            rbody.size = new Vector2(0.55f, 0.3f);
            rbody.offset = new Vector2(0f, 0.2f);
            var rtalk = new GameObject("Interact");
            rtalk.transform.SetParent(rune.transform, false);
            var rtc = rtalk.AddComponent<CircleCollider2D>();
            rtc.isTrigger = true;
            rtc.radius = 1.1f;
            rtc.offset = new Vector2(0f, 0.4f);
            var reset = rtalk.AddComponent<PuzzleReset>();
            reset.promptText = "Press E to touch the rune stone";
            reset.speakerName = "Rune Stone";

            var ws = new GameObject("Waystone");
            ws.transform.position = new Vector3(14.5f, 3f, 0f);
            ws.AddComponent<SpriteRenderer>().sprite = stone[0];
            var wa = ws.AddComponent<SpriteFrameAnimator>();
            wa.frames = stone;
            wa.fps = 4f;
            ws.AddComponent<YSort>();
            var wcol = ws.AddComponent<BoxCollider2D>();
            wcol.size = new Vector2(0.55f, 0.3f);
            wcol.offset = new Vector2(0f, 0.2f);
            var wtalk = new GameObject("Interact");
            wtalk.transform.SetParent(ws.transform, false);
            var wtc = wtalk.AddComponent<CircleCollider2D>();
            wtc.isTrigger = true;
            wtc.radius = 1.1f;
            wtc.offset = new Vector2(0f, 0.4f);
            var save = wtalk.AddComponent<SavePoint>();
            save.promptText = "Press E to rest and save";
            save.speakerName = "Waystone";

            var parent = new GameObject("Enemies");
            var spider = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Spider.prefab");
            var wisp = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Wisp.prefab");
            foreach (var pos in new[] { new Vector2(9.5f, 2.1f), new Vector2(12.5f, -2.9f), new Vector2(24.5f, 6.1f) })
                Chaser(spider, parent.transform, pos);
            foreach (var pos in new[] { new Vector2(21.5f, -4.9f), new Vector2(27.5f, 3.1f) })
                Shooter(wisp, parent.transform, pos, cursed[10]);

            var boss = new GameObject("MiniBoss");
            boss.transform.position = new Vector3(50f, 0f, 0f);
            boss.transform.localScale = Vector3.one * 1.35f;
            var bsr = boss.AddComponent<SpriteRenderer>();
            bsr.sprite = brute[0];
            var banim = boss.AddComponent<SpriteFrameAnimator>();
            banim.frames = brute.Take(2).ToArray();
            banim.fps = 3f;
            boss.AddComponent<YSort>();
            var brb = boss.AddComponent<Rigidbody2D>();
            brb.gravityScale = 0f;
            brb.freezeRotation = true;
            brb.mass = 80f;
            brb.interpolation = RigidbodyInterpolation2D.Interpolate;
            var bcol = boss.AddComponent<CapsuleCollider2D>();
            bcol.direction = CapsuleDirection2D.Horizontal;
            bcol.size = new Vector2(1.3f, 0.5f);
            bcol.offset = new Vector2(0f, 0.3f);
            var be = boss.AddComponent<BruteEnemy>();
            be.displayName = "Blighted Sporeling";
            be.idleFrames = brute.Skip(0).Take(2).ToArray();
            be.telegraphFrames = brute.Skip(2).Take(2).ToArray();
            be.slamFrames = brute.Skip(4).Take(2).ToArray();
            be.hurtFrames = brute.Skip(6).Take(2).ToArray();
            be.maxHealth = 80;
            be.moveSpeed = 1.5f;
            be.attackRange = 2.3f;
            be.slamRadius = 2.0f;
            be.telegraphTime = 0.75f;
            be.recoverTime = 0.8f;
            be.attackCooldown = 0.9f;
            be.chargeEnabled = true;
            be.chargeSpeed = 8.5f;
            be.burstEnabled = true;
            be.boltSprite = cursed[10];
            be.baseColor = Color.white;
            be.ringSprite = ring;
            be.leapEnabled = true;
            be.leapFromPhase = 2;
            be.leapRadius = 1.5f;
            be.phase2At = 0.5f;
            be.enragePhase = 2;
            be.enragePace = 1.25f;
            be.enrageColor = new Color(1f, 0.8f, 0.75f);
            be.aiEnabled = false;

            var arena = new GameObject("BossArena");
            arena.transform.position = new Vector3(45f, 0f, 0f);
            var acol = arena.AddComponent<BoxCollider2D>();
            acol.isTrigger = true;
            acol.size = new Vector2(2f, 14f);
            var ba = arena.AddComponent<BossArena>();
            ba.boss = be;
            ba.walls = walls;
            ba.sealTile = T(Gate);
            ba.sealCells = gateCells;
            ba.rewardGateCells = shrineGateCells;
            ba.lanternSprite = items[5];
            ba.phaseCaptions = new[] { "Its bone spines bristle - watch the ground for the red ring!" };

            var shrine = new GameObject("ShrinePedestal");
            shrine.transform.position = new Vector3(60.5f, -0.4f, 0f);
            shrine.AddComponent<SpriteRenderer>().sprite = cursed[9];
            shrine.AddComponent<YSort>();
            var scol = shrine.AddComponent<BoxCollider2D>();
            scol.size = new Vector2(0.6f, 0.4f);
            var potion = ItemPickup.Spawn(new Vector3(59.5f, 2f, 0f), ItemPickup.Kind.Potion, 1, new[] { items[2] });
            potion.name = "ShrinePotion";

            ChestBuild.Make(new Vector2(59.5f, -2.4f), "cursed_shrine", "shield", "apple", "bread");
            var spawn = new GameObject("Spawn_west");
            spawn.transform.position = new Vector3(0.6f, -0.4f, 0f);
            spawn.AddComponent<SpawnPoint>().id = "west";
            var exit = new GameObject("Exit_Village");
            exit.transform.position = new Vector3(-2.6f, 0f, 0f);
            var ecol = exit.AddComponent<BoxCollider2D>();
            ecol.isTrigger = true;
            ecol.size = new Vector2(0.8f, 2f);
            var se = exit.AddComponent<SceneExit>();
            se.targetScene = "Village";
            se.spawnId = "east";

            var kit = new GameObject("StartingKit").AddComponent<StartingKit>();
            kit.flags = new[] { "lantern_quest" };

            var player = Scene1Setup.SetupPlayer(new Vector3(0.6f, -0.4f, 0f));
            VillageBuilder.SetupPlayerCombat(player);

            var follow = camGo.AddComponent<CameraFollow>();
            follow.target = player.transform;
            follow.useBounds = true;
            follow.boundsMin = new Vector2(MX0, MY0);
            follow.boundsMax = new Vector2(MX1 + 1, MY1 + 1);

            var hud = new GameObject("PrologueHUD").AddComponent<PrologueHUD>();
            hud.showMovementTutorial = false;
            hud.showHealthOnStart = true;
            hud.startCaption = "Chapter 2:  The Cursed Land";
            hud.screenTint = new Color(0.55f, 0.05f, 0.08f, 0.12f);

            var menu = new GameObject("GameMenu").AddComponent<GameMenuUI>();
            menu.coinIcon = items[0];
            menu.potionIcon = items[2];
            menu.locketIcon = items[3];
            menu.shieldIcon = items[4];
            menu.lanternIcon = items[5];
            menu.swordIcon = VillageBuilder.SwordIcon();
            VillageBuilder.SetCryptIcons(menu);

            EditorSceneManager.SaveScene(scene, Scene);

            var list = EditorBuildSettings.scenes.Where(s => s.path != Scene).ToList();
            list.Add(new EditorBuildSettingsScene(Scene, true));
            EditorBuildSettings.scenes = list.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("CursedLandBuilder: done. CursedLand.unity saved and added to the build list.");
        }
        catch (System.Exception ex)
        {
            Debug.LogError("CursedLandBuilder: failed - " + ex);
        }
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
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.9f, 0.9f);
        col.offset = Vector2.zero;
        go.AddComponent<PushBlock>();
    }

    static void Chaser(GameObject prefab, Transform parent, Vector2 pos)
    {
        if (prefab == null) return;
        var e = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        e.name = "Chaser";
        e.transform.position = pos;
        var ai = e.GetComponent<EnemyAI>();
        if (ai != null) { ai.moveSpeed = 3.3f; ai.chaseRadius = 6.5f; }
        var sr = e.GetComponent<SpriteRenderer>();
        if (sr != null) sr.color = new Color(1f, 0.65f, 0.65f);
        var eh = e.GetComponent<EnemyHealth>();
        if (eh != null) { eh.maxHealth = 4; eh.goldDrop = 5; }
    }

    static void Shooter(GameObject prefab, Transform parent, Vector2 pos, Sprite bolt)
    {
        if (prefab == null) return;
        var e = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        e.name = "Shooter";
        e.transform.position = pos;
        var ai = e.GetComponent<EnemyAI>();
        if (ai != null) Object.DestroyImmediate(ai);
        var sh = e.AddComponent<ShooterAI>();
        sh.boltSprite = bolt;
        var sr = e.GetComponent<SpriteRenderer>();
        if (sr != null) sr.color = new Color(1f, 0.7f, 0.85f);
        var eh = e.GetComponent<EnemyHealth>();
        if (eh != null) { eh.maxHealth = 3; eh.goldDrop = 6; eh.potionChance = 0.3f; }
    }

    static Vector3Int P(int x, int y) => new Vector3Int(x, y, 0);

    static TileBase T(string name)
    {
        var t = AssetDatabase.LoadAssetAtPath<TileBase>($"{PixelImport.TileDir}/{name}.asset");
        if (t == null) Debug.LogWarning($"CursedLandBuilder: missing tile asset {name}");
        return t;
    }

    static TileBase BlockerTile()
    {
        string path = $"{PixelImport.TileDir}/blocker.asset";
        var existing = AssetDatabase.LoadAssetAtPath<Tile>(path);
        if (existing != null) return existing;
        var tile = ScriptableObject.CreateInstance<Tile>();
        var source = T("terrain_9") as Tile;
        tile.sprite = source != null ? source.sprite : null;
        tile.colliderType = Tile.ColliderType.Grid;
        AssetDatabase.CreateAsset(tile, path);
        return tile;
    }

    static Tilemap Map(GameObject grid, string name, int sortingOrder)
    {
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
