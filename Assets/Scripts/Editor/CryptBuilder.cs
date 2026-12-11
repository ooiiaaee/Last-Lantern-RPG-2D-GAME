using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class CryptBuilder
{
    const string Scene = "Assets/Scenes/Crypt.unity";
    const string SkeletonPrefabPath = "Assets/Prefabs/Enemies/Skeleton.prefab";

    const string Slab = "crypt_0", Cracked = "crypt_1", Cobweb = "crypt_2", Door = "crypt_5", Bars = "crypt_6",
                 Sarcophagus = "crypt_10", Urn = "crypt_11", Candles = "crypt_14",
                 WallTop = "crypt2_0", WallFace = "crypt2_1", WallNiche = "crypt2_2", Bones = "cursed_3", Skulls = "cursed_13";

    const int MX0 = -3, MX1 = 79, MY0 = -10, MY1 = 10;
    static bool Walkable(int x, int y) =>
        (x >= 0 && x <= 9 && y >= -4 && y <= 4) ||
        (x >= 4 && x <= 5 && y >= -7 && y <= -5) ||
        (x >= 10 && x <= 12 && y >= -1 && y <= 0) ||
        (x >= 13 && x <= 25 && y >= -5 && y <= 5) ||
        (x == 26 && y >= -1 && y <= 0) ||
        (x >= 27 && x <= 44 && y >= -2 && y <= 2) ||
        (x == 45 && y >= -1 && y <= 0) ||
        (x >= 46 && x <= 54 && y >= -4 && y <= 4) ||
        (x >= 55 && x <= 56 && y >= -1 && y <= 0) ||
        (x >= 57 && x <= 73 && y >= -7 && y <= 7) ||
        (x >= 74 && x <= 77 && y >= -1 && y <= 0);

    [MenuItem("Tools/Chapter 3/Build Undead Crypt")]
    public static void BuildMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Chapter 3", "Stop Play mode first, then run this again.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Build();
    }

    public static void Build()
    {
        try
        {
            Debug.Log("CryptBuilder: starting");
            GraveyardBuild.EnsureCryptTiles();
            var crypt = GraveyardBuild.Crypt();
            var cursed = PixelImport.SliceGrid("Assets/Tiles/cursed.png", "cursed", false);
            var items = PixelImport.SliceGrid("Assets/Sprites/UI/items.png", "items", false);
            var stone = PixelImport.SliceGrid("Assets/Sprites/Village/save_stone.png", "save_stone", true);
            var guardian = PixelImport.SliceGrid("Assets/Sprites/Enemies/guardian_sheet.png", "guardian_sheet", true, 64);
            var ghostFrames = PixelImport.SliceGrid("Assets/Sprites/Enemies/ghost_sheet.png", "ghost_sheet", true);
            var ring = PixelImport.SliceGrid("Assets/Sprites/UI/target_ring.png", "target_ring", false)[0];
            var skeleton = SkeletonPrefab(items);
            var ghost = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Ghost.prefab");
            var bat = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Bat.prefab");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(20, 22, 32, 255);
            camGo.transform.position = new Vector3(5f, -3f, -10f);

            var grid = new GameObject("Grid", typeof(Grid));
            var floor = Map(grid, "Floor", 0);
            var decor = Map(grid, "Decor", 1);
            var walls = Map(grid, "Walls", 1);
            var furn = Map(grid, "Furniture", 2);

            var rng = new System.Random(303);
            for (int x = MX0; x <= MX1; x++)
                for (int y = MY0; y <= MY1; y++)
                {
                    if (Walkable(x, y)) floor.SetTile(P(x, y), T(rng.NextDouble() < 0.14 ? Cracked : Slab));
                    else if (Walkable(x, y - 1)) walls.SetTile(P(x, y), T(rng.NextDouble() < 0.12 ? WallNiche : WallFace));
                    else walls.SetTile(P(x, y), T(WallTop));
                }

            foreach (var c in new[] { (0, 4), (9, 4), (13, 5), (25, 5), (46, 4), (54, 4), (57, 7), (73, 7), (27, 2) })
                decor.SetTile(P(c.Item1, c.Item2), T(Cobweb));
            for (int i = 0; i < 40; i++)
            {
                int x = rng.Next(0, 74), y = rng.Next(-7, 8);
                if (!Walkable(x, y) || (x >= 27 && x <= 44) || x == 26 || x == 45 || x == 56 || x == 74) continue;
                decor.SetTile(P(x, y), T(rng.NextDouble() < 0.7 ? Bones : Skulls));
            }
            foreach (var f in new[] { (0, 4, Candles), (9, 4, Candles), (13, 5, Candles), (25, 5, Candles), (13, -5, Urn), (25, -5, Urn),
                                      (46, 4, Candles), (54, 4, Candles), (53, 3, Sarcophagus), (47, 3, Sarcophagus),
                                      (57, 7, Candles), (73, 7, Candles), (57, -7, Candles), (73, -7, Candles),
                                      (60, 6, Sarcophagus), (70, 6, Sarcophagus), (60, -6, Sarcophagus), (70, -6, Sarcophagus) })
                furn.SetTile(P(f.Item1, f.Item2), T(f.Item3));
            EnsureCollider(walls);
            EnsureCollider(furn);

            var breakables = new GameObject("Breakables").transform;
            var tint = new Color(0.75f, 0.82f, 1f);
            foreach (var b in new[] { ("pot", 1, -4), ("pot", 8, -4), ("pot", 24, 4), ("pot", 14, -4), ("pot", 44, -2), ("pot", 44, 2),
                                      ("pot", 47, -4), ("pot", 53, -4), ("crate", 46, -4) })
                BreakablesBuild.Make(b.Item1, b.Item2, b.Item3, breakables, tint);

            var enemies = new GameObject("Enemies").transform;

            Waystone(stone, new Vector2(2.5f, 2f));
            foreach (var pos in new[] { new Vector2(7.5f, 2.5f), new Vector2(8f, -2f) }) Place(skeleton, enemies, pos);
            Spawn("entrance", new Vector2(5f, -3.6f));
            var up = new GameObject("Exit_Graveyard");
            up.transform.position = new Vector3(5f, -6.6f, 0f);
            var ucol = up.AddComponent<BoxCollider2D>();
            ucol.isTrigger = true;
            ucol.size = new Vector2(2f, 0.8f);
            var upExit = up.AddComponent<SceneExit>();
            upExit.targetScene = "Graveyard";
            upExit.spawnId = "crypt";

            ChestBuild.Make(new Vector2(7.5f, 3.6f), "crypt_hall", "bread", "apple", "shield");
            var lockGo = new GameObject("RoomLock");
            lockGo.transform.position = new Vector3(19.5f, 0.2f, 0f);
            var lcol = lockGo.AddComponent<BoxCollider2D>();
            lcol.isTrigger = true;
            lcol.size = new Vector2(7f, 9f);
            var rl = lockGo.AddComponent<RoomLock>();
            rl.walls = walls;
            rl.sealTile = T(Bars);
            rl.sealCells = new[] { P(12, -1), P(12, 0) };
            rl.spawnPoints = new[] { Marker("LockSpawn", new Vector2(15.5f, 3.5f)), Marker("LockSpawn", new Vector2(23.5f, -3.5f)),
                                     Marker("LockSpawn", new Vector2(23.5f, 3.5f)), Marker("LockSpawn", new Vector2(15.5f, -3.5f)) };
            foreach (var t in rl.spawnPoints) t.SetParent(lockGo.transform, true);
            rl.wave1 = new[] { skeleton, skeleton, skeleton };
            rl.wave2 = new[] { skeleton, ghost != null ? ghost : skeleton, skeleton, bat != null ? bat : skeleton };
            rl.rewardSprite = crypt[9];

            var doorCells = new[] { P(26, -1), P(26, 0) };
            foreach (var c in doorCells) walls.SetTile(c, T(Door));
            var door = new GameObject("LockedDoor");
            door.transform.position = new Vector3(25.7f, 0f, 0f);
            var dcol = door.AddComponent<BoxCollider2D>();
            dcol.isTrigger = true;
            dcol.size = new Vector2(1.2f, 2.2f);
            var ld = door.AddComponent<LockedDoor>();
            ld.walls = walls;
            ld.doorCells = doorCells;

            var traps = new List<SpikeTrap>();
            var trapParent = new GameObject("SpikeTraps").transform;
            for (int x = 29; x <= 41; x++)
            {
                if (x == 35) continue;
                for (int y = -2; y <= 2; y++)
                {
                    var go = new GameObject("Spikes");
                    go.transform.SetParent(trapParent, false);
                    go.transform.position = new Vector3(x + 0.5f, y + 0.5f, 0f);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = crypt[3];
                    sr.sortingOrder = 1;
                    var bc = go.AddComponent<BoxCollider2D>();
                    bc.isTrigger = true;
                    bc.size = new Vector2(0.8f, 0.8f);
                    var st = go.AddComponent<SpikeTrap>();
                    st.downSprite = crypt[3];
                    st.upSprite = crypt[4];
                    st.period = 2.4f;
                    st.upTime = 0.9f;
                    st.offset = -(x - 29) * 0.2f;
                    traps.Add(st);
                }
            }
            var barCells = new[] { P(45, -1), P(45, 0) };
            foreach (var c in barCells) walls.SetTile(c, T(Bars));
            var lever = new GameObject("Lever");
            lever.transform.position = new Vector3(43.5f, 2.6f, 0f);
            var lsr = lever.AddComponent<SpriteRenderer>();
            lsr.sprite = crypt[7];
            lever.AddComponent<YSort>();
            var lbody = lever.AddComponent<BoxCollider2D>();
            lbody.size = new Vector2(0.6f, 0.3f);
            lbody.offset = new Vector2(0f, -0.25f);
            var ltalk = new GameObject("Interact");
            ltalk.transform.SetParent(lever.transform, false);
            var ltc = ltalk.AddComponent<CircleCollider2D>();
            ltc.isTrigger = true;
            ltc.radius = 1.0f;
            var lv = ltalk.AddComponent<Lever>();
            lv.promptText = "Press E to pull the lever";
            lv.speakerName = "Lever";
            lv.lever = lsr;
            lv.offSprite = crypt[7];
            lv.onSprite = crypt[8];
            lv.walls = walls;
            lv.openCells = barCells;
            lv.disarm = traps.ToArray();
            var hint = new GameObject("TrapHint");
            hint.transform.position = new Vector3(28f, 0f, 0f);
            var hcol = hint.AddComponent<BoxCollider2D>();
            hcol.isTrigger = true;
            hcol.size = new Vector2(1f, 5f);
            var hc = hint.AddComponent<CaptionTrigger>();
            hc.text = "The floor is full of holes... Watch the rhythm - the spikes rattle before they rise.  (A roll passes over them.)";

            Waystone(stone, new Vector2(48f, -2.2f));
            var g = new GameObject("GhostOfTheGravekeeper");
            g.transform.position = new Vector3(50.5f, 2f, 0f);
            var gsr = g.AddComponent<SpriteRenderer>();
            gsr.sprite = ghostFrames.Length > 0 ? ghostFrames[0] : null;
            gsr.color = new Color(0.75f, 0.95f, 1f, 0.7f);
            var ga = g.AddComponent<SpriteFrameAnimator>();
            ga.frames = ghostFrames;
            ga.fps = 4f;
            g.AddComponent<YSort>();
            var gtalk = new GameObject("Interact");
            gtalk.transform.SetParent(g.transform, false);
            var gtc = gtalk.AddComponent<CircleCollider2D>();
            gtc.isTrigger = true;
            gtc.radius = 1.4f;
            gtc.offset = new Vector2(0f, 0.3f);
            var gn = gtalk.AddComponent<GhostNPC>();
            gn.promptText = "Press E to speak to the ghost";
            gn.speakerName = "Gravekeeper's Ghost";

            ChestBuild.Make(new Vector2(46.8f, 1.4f), "crypt_ghost", "bread", "apple");
            var boss = new GameObject("CryptGuardian");
            boss.transform.position = new Vector3(68f, 0f, 0f);
            boss.transform.localScale = Vector3.one * 1.5f;
            var bsr = boss.AddComponent<SpriteRenderer>();
            bsr.sprite = guardian[0];
            var banim = boss.AddComponent<SpriteFrameAnimator>();
            banim.frames = guardian.Take(2).ToArray();
            banim.fps = 3f;
            boss.AddComponent<YSort>();
            var brb = boss.AddComponent<Rigidbody2D>();
            brb.gravityScale = 0f;
            brb.freezeRotation = true;
            brb.mass = 100f;
            brb.interpolation = RigidbodyInterpolation2D.Interpolate;
            var bcol = boss.AddComponent<CapsuleCollider2D>();
            bcol.direction = CapsuleDirection2D.Horizontal;
            bcol.size = new Vector2(1.1f, 0.45f);
            bcol.offset = new Vector2(0f, 0.25f);
            var be = boss.AddComponent<BruteEnemy>();
            be.displayName = "Crypt Guardian";
            be.idleFrames = guardian.Take(2).ToArray();
            be.telegraphFrames = guardian.Skip(2).Take(2).ToArray();
            be.slamFrames = guardian.Skip(4).Take(2).ToArray();
            be.hurtFrames = new[] { guardian[6] };
            be.enrageIdleFrames = new[] { guardian[7] };
            be.maxHealth = 110;
            be.moveSpeed = 1.25f;
            be.attackRange = 2.4f;
            be.slamRadius = 2.1f;
            be.telegraphTime = 0.85f;
            be.recoverTime = 0.9f;
            be.attackCooldown = 1.0f;
            be.ringSprite = ring;
            be.minionPrefab = skeleton;
            be.summonFromPhase = 2;
            be.summonCount = 2;
            be.maxMinions = 4;
            be.summonCooldown = 11f;
            be.areaSlamEnabled = true;
            be.areaSlamFromPhase = 2;
            be.areaSlamRadius = 3.0f;
            be.leapEnabled = true;
            be.leapFromPhase = 3;
            be.leapRadius = 1.6f;
            be.burstEnabled = true;
            be.burstFromPhase = 3;
            be.boltSprite = cursed[10];
            be.boltTint = new Color(0.65f, 0.95f, 1f);
            be.burstCount = 12;
            be.phase2At = 0.66f;
            be.phase3At = 0.33f;
            be.enragePhase = 3;
            be.enragePace = 1.3f;
            be.enrageColor = new Color(1f, 0.78f, 0.78f);
            be.aiEnabled = false;

            var sealCells = new[] { P(56, -1), P(56, 0) };
            var gateCells = new[] { P(74, -1), P(74, 0) };
            foreach (var c in gateCells) walls.SetTile(c, T(Bars));
            var arena = new GameObject("BossArena");
            arena.transform.position = new Vector3(58.5f, 0f, 0f);
            var acol = arena.AddComponent<BoxCollider2D>();
            acol.isTrigger = true;
            acol.size = new Vector2(1.5f, 14f);
            var ba = arena.AddComponent<BossArena>();
            ba.boss = be;
            ba.bossTitle = "Crypt Guardian";
            ba.walls = walls;
            ba.sealTile = T(Bars);
            ba.sealCells = sealCells;
            ba.rewardGateCells = gateCells;
            ba.lanternSprite = items[5];
            ba.rewardItem = "shrine_lantern_2";
            ba.rewardFlag = "";
            ba.rewardMessage = "Shrine Lantern II!   Two of three lanterns burn again.";
            ba.victoryCaption = "The Guardian crumbles to dust... its blue light gutters out.";
            ba.bonusItem = "knives";
            ba.bonusSprite = crypt[12];
            ba.bonusMessage = "Throwing Knives!   Right-click (or K) to throw. They're on your hotbar too.";
            ba.phaseCaptions = new[] { "The Guardian calls the dead to its side!", "Its eyes burn red - the Guardian is enraged!" };

            Spawn("guardian", new Vector2(72f, -0.4f));
            var outGo = new GameObject("Exit_Village");
            outGo.transform.position = new Vector3(77.4f, 0f, 0f);
            var ocol = outGo.AddComponent<BoxCollider2D>();
            ocol.isTrigger = true;
            ocol.size = new Vector2(0.8f, 2f);
            var oe = outGo.AddComponent<SceneExit>();
            oe.targetScene = "Graveyard";
            oe.spawnId = "crypt";

            var kit = new GameObject("StartingKit").AddComponent<StartingKit>();
            kit.flags = new[] { "lantern_quest", "lantern1_placed", "dash_attack" };
            kit.items = new[] { "shrine_lantern_1" };

            var player = Scene1Setup.SetupPlayer(new Vector3(5f, -3.6f, 0f));
            VillageBuilder.SetupPlayerCombat(player);

            var follow = camGo.AddComponent<CameraFollow>();
            follow.target = player.transform;
            follow.useBounds = true;
            follow.boundsMin = new Vector2(MX0, MY0);
            follow.boundsMax = new Vector2(MX1 + 1, MY1 + 1);

            var hud = new GameObject("PrologueHUD").AddComponent<PrologueHUD>();
            hud.showMovementTutorial = false;
            hud.showHealthOnStart = true;
            hud.startCaption = "Chapter 3:  The Undead Crypt";
            hud.screenTint = new Color(0.05f, 0.08f, 0.22f, 0.22f);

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
            Debug.Log("CryptBuilder: done. Crypt.unity saved and added to the build list.");
        }
        catch (System.Exception ex)
        {
            Debug.LogError("CryptBuilder: failed - " + ex);
        }
    }

    public static GameObject SkeletonPrefab(Sprite[] items)
    {
        var frames = PixelImport.SliceGrid("Assets/Sprites/Enemies/skeleton_sheet.png", "skeleton_sheet", true);
        PixelImport.EnsureFolder("Assets/Prefabs/Enemies");
        var go = new GameObject("Skeleton");
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = frames.Length > 0 ? frames[0] : null;
        var anim = go.AddComponent<SpriteFrameAnimator>();
        anim.frames = frames;
        anim.fps = 6f;
        go.AddComponent<YSort>();
        var rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        var col = go.AddComponent<CircleCollider2D>();
        col.radius = 0.25f;
        col.offset = new Vector2(0f, 0.3f);
        var ai = go.AddComponent<EnemyAI>();
        ai.moveSpeed = 1.9f;
        ai.chaseRadius = 7f;
        ai.wanderRadius = 1.5f;
        ai.windupTime = 0.5f;
        var eh = go.AddComponent<EnemyHealth>();
        eh.maxHealth = 4;
        eh.goldDrop = 3;
        eh.potionChance = 0.15f;
        eh.coinFrames = items.Length > 1 ? new[] { items[0], items[1] } : null;
        eh.potionSprite = items.Length > 2 ? items[2] : null;
        go.AddComponent<EnemyContactDamage>();
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, SkeletonPrefabPath);
        Object.DestroyImmediate(go);
        return prefab;
    }

    static void Place(GameObject prefab, Transform parent, Vector2 pos)
    {
        if (prefab == null) return;
        var e = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        e.transform.position = pos;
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

    static void Spawn(string id, Vector2 pos)
    {
        var s = new GameObject("Spawn_" + id);
        s.transform.position = pos;
        s.AddComponent<SpawnPoint>().id = id;
    }

    static Transform Marker(string name, Vector2 pos)
    {
        var m = new GameObject(name);
        m.transform.position = pos;
        return m.transform;
    }

    static Vector3Int P(int x, int y) => new Vector3Int(x, y, 0);

    static TileBase T(string name)
    {
        var t = AssetDatabase.LoadAssetAtPath<TileBase>($"{PixelImport.TileDir}/{name}.asset");
        if (t == null) Debug.LogWarning($"CryptBuilder: missing tile asset {name}");
        return t;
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
