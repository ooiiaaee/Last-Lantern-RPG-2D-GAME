using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class SummitBuilder
{
    const string Scene = "Assets/Scenes/Summit.unity";
    const int MX0 = -14, MX1 = 14, MY0 = -16, MY1 = 12;
    const float R = 8.6f;

    static bool OnArena(int x, int y) => new Vector2(x + 0.5f, y + 0.5f).magnitude <= R;
    static bool OnBridge(int x, int y) => (x == -1 || x == 0) && y >= -14 && y <= -9;
    static bool Walk(int x, int y) => OnArena(x, y) || OnBridge(x, y);

    [MenuItem("Tools/Chapter 5/Build The Summit")]
    public static void Menu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorUtility.DisplayDialog("Chapter 5", "Stop Play mode first.", "OK"); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Build();
    }

    public static void Build()
    {
        try
        {
            GraveyardBuild.EnsureCryptTiles();
            var items = PixelImport.SliceGrid("Assets/Sprites/UI/items.png", "items", false);
            var warden = PixelImport.SliceGrid("Assets/Sprites/Enemies/warden_sheet.png", "warden_sheet", true, 64);
            var boltSprite = PixelImport.SliceGrid("Assets/Sprites/Enemies/warden_bolt.png", "warden_bolt", false)[0];
            var ring = PixelImport.SliceGrid("Assets/Sprites/UI/target_ring.png", "target_ring", false)[0];

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(40, 34, 70, 255);

            var grid = new GameObject("Grid", typeof(Grid));
            var under = Map(grid, "Underside", 0);
            var floor = Map(grid, "Floor", 0);
            var decor = Map(grid, "Decor", 1);
            var blockers = Map(grid, "Blockers", 0);
            blockers.GetComponent<TilemapRenderer>().enabled = false;

            var rng = new System.Random(55);
            var bridgeCells = new List<Vector3Int>();
            for (int x = MX0; x <= MX1; x++)
                for (int y = MY0; y <= MY1; y++)
                {
                    if (!Walk(x, y)) continue;
                    float d = new Vector2(x + 0.5f, y + 0.5f).magnitude;
                    string t;
                    if (OnBridge(x, y) && !OnArena(x, y)) { t = "terrain2_23"; bridgeCells.Add(P(x, y)); }
                    else if (d <= 3.2f) t = rng.NextDouble() < 0.2 ? "crypt_1" : "crypt_0";
                    else if (d <= 4.6f) t = "terrain2_18";
                    else { double r = rng.NextDouble(); t = r < 0.1 ? "terrain_2" : r < 0.55 ? "terrain_1" : "terrain_0"; }
                    floor.SetTile(P(x, y), T(t));
                    if (!Walk(x, y - 1)) { under.SetTile(P(x, y - 1), T("crypt2_1")); if (!Walk(x, y - 2)) under.SetTile(P(x, y - 2), T("crypt2_0")); }
                    if (d > 5f && !OnBridge(x, y) && rng.NextDouble() < 0.06) decor.SetTile(P(x, y), T(rng.NextDouble() < 0.5 ? "terrain2_20" : "terrain2_24"));
                }
            foreach (var c in bridgeCells) { floor.SetTileFlags(c, TileFlags.None); floor.SetTransformMatrix(c, Matrix4x4.identity); }
            var blocker = AssetDatabase.LoadAssetAtPath<TileBase>($"{PixelImport.TileDir}/blocker.asset");
            for (int x = MX0 - 1; x <= MX1 + 1; x++)
                for (int y = MY0 - 1; y <= MY1 + 1; y++)
                {
                    if (Walk(x, y)) continue;
                    bool near = false;
                    for (int dx = -1; dx <= 1 && !near; dx++)
                        for (int dy = -1; dy <= 1; dy++)
                            if (Walk(x + dx, y + dy)) { near = true; break; }
                    if (near) blockers.SetTile(P(x, y), blocker);
                }
            EnsureCollider(blockers);

            var clouds = new GameObject("Clouds").transform;
            var cBig = LoadSprite("Sky/cloud_big"); var cSmall = LoadSprite("Sky/cloud_small");
            for (int i = 0; i < 40; i++)
            {
                float x = (float)(MX0 + rng.NextDouble() * (MX1 - MX0)), y = (float)(MY0 + rng.NextDouble() * (MY1 - MY0));
                if (new Vector2(x, y + 2f).magnitude < R + 1.5f || (Mathf.Abs(x) < 2f && y < -8f)) continue;
                var c = new GameObject("Cloud");
                c.transform.SetParent(clouds, false);
                c.transform.position = new Vector3(x, y, 0f);
                var sr = c.AddComponent<SpriteRenderer>();
                sr.sprite = rng.NextDouble() < 0.5 ? cBig : cSmall;
                sr.sortingOrder = -5;
                sr.color = new Color(0.85f, 0.8f, 1f, 0.5f + (float)rng.NextDouble() * 0.4f);
            }
            var pillar = (AssetDatabase.LoadAssetAtPath<TileBase>($"{PixelImport.TileDir}/cursed_9.asset") as Tile)?.sprite;
            foreach (var a in new[] { 45f, 135f, 225f, 315f })
            {
                var pos = (Vector2)(Quaternion.Euler(0, 0, a) * Vector2.right) * 4.0f;
                var pg = new GameObject("Pillar");
                pg.transform.position = pos;
                var psr = pg.AddComponent<SpriteRenderer>();
                psr.sprite = pillar;
                psr.color = new Color(0.8f, 0.75f, 0.95f);
                psr.sortingOrder = 5000 - Mathf.RoundToInt((pos.y - 0.4f) * 20f);
                var pcol = pg.AddComponent<BoxCollider2D>();
                pcol.size = new Vector2(0.6f, 0.3f);
                pcol.offset = new Vector2(0f, -0.3f);
            }

            var boss = new GameObject("Warden");
            boss.transform.position = new Vector3(0f, 3.2f, 0f);
            boss.transform.localScale = Vector3.one * 1.35f;
            var bsr = boss.AddComponent<SpriteRenderer>();
            bsr.sprite = warden[0];
            var banim = boss.AddComponent<SpriteFrameAnimator>();
            banim.frames = warden.Take(2).ToArray();
            banim.fps = 2f;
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
            be.displayName = "The Lantern Warden";
            be.idleFrames = warden.Take(2).ToArray();
            be.telegraphFrames = warden.Skip(2).Take(2).ToArray();
            be.slamFrames = warden.Skip(4).Take(2).ToArray();
            be.hurtFrames = new[] { warden[6] };
            be.defeatedSprite = warden[7];
            be.vanishOnDeath = false;
            be.maxHealth = 160;
            be.moveSpeed = 1.6f;
            be.attackRange = 2.4f;
            be.slamRadius = 2.1f;
            be.telegraphTime = 0.7f;
            be.recoverTime = 0.75f;
            be.attackCooldown = 0.8f;
            be.ringSprite = ring;
            be.burstEnabled = true;
            be.burstFromPhase = 1;
            be.boltSprite = boltSprite;
            be.boltTint = Color.white;
            be.burstCount = 10;
            be.chargeEnabled = true;
            be.chargeSpeed = 8f;
            be.minionPool = new[] { "Slime", "Spider", "Skeleton", "Bat", "Beetle", "Rat" }
                .Select(n => AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Enemies/{n}.prefab")).Where(g => g != null).ToArray();
            be.summonFromPhase = 2;
            be.summonCount = 3;
            be.maxMinions = 5;
            be.summonCooldown = 12f;
            be.areaSlamEnabled = true;
            be.areaSlamFromPhase = 2;
            be.areaSlamRadius = 3.0f;
            be.leapEnabled = true;
            be.leapFromPhase = 3;
            be.leapRadius = 1.6f;
            be.phase2At = 0.66f;
            be.phase3At = 0.33f;
            be.enragePhase = 3;
            be.enragePace = 1.3f;
            be.enrageColor = new Color(1f, 0.8f, 0.9f);
            be.aiEnabled = false;

            var collapse = new GameObject("ArenaCollapse").AddComponent<ArenaCollapse>();
            collapse.boss = be;
            collapse.floor = floor; collapse.under = under; collapse.blockers = blockers; collapse.blockerTile = blocker;
            collapse.centre = Vector2.zero;
            collapse.alsoFirst = bridgeCells.ToArray();
            collapse.minX = MX0; collapse.maxX = MX1; collapse.minY = MY0; collapse.maxY = MY1;

            var dir = new GameObject("SummitDirector").AddComponent<SummitDirector>();
            dir.warden = be;
            dir.wardenPortrait = warden[0];

            var spawn = new GameObject("Spawn_arrive");
            spawn.transform.position = new Vector3(0f, -6.5f, 0f);
            spawn.AddComponent<SpawnPoint>().id = "arrive";
            var kit = new GameObject("StartingKit").AddComponent<StartingKit>();
            kit.flags = new[] { "lantern_quest", "told_lantern_1", "lantern1_placed", "told_lantern_2", "dash_attack", "altar_lit" };
            kit.items = new[] { "shrine_lantern_1", "shrine_lantern_2", "shrine_lantern_3", "knives" };

            var player = Scene1Setup.SetupPlayer(new Vector3(0f, -6.5f, 0f));
            VillageBuilder.SetupPlayerCombat(player);
            var follow = camGo.AddComponent<CameraFollow>();
            follow.target = player.transform;
            follow.useBounds = true;
            follow.boundsMin = new Vector2(MX0, MY0);
            follow.boundsMax = new Vector2(MX1 + 1, MY1 + 1);
            camGo.transform.position = new Vector3(0f, -3f, -10f);

            var hud = new GameObject("PrologueHUD").AddComponent<PrologueHUD>();
            hud.showMovementTutorial = false;
            hud.showHealthOnStart = true;
            hud.startCaption = "The Summit";
            hud.screenTint = new Color(0.35f, 0.15f, 0.5f, 0.12f);

            var menu = new GameObject("GameMenu").AddComponent<GameMenuUI>();
            menu.coinIcon = items[0]; menu.potionIcon = items[2]; menu.locketIcon = items[3]; menu.shieldIcon = items[4]; menu.lanternIcon = items[5];
            menu.swordIcon = VillageBuilder.SwordIcon();
            VillageBuilder.SetCryptIcons(menu);

            EditorSceneManager.SaveScene(scene, Scene);
            var list = EditorBuildSettings.scenes.Where(s => s.path != Scene).ToList();
            list.Add(new EditorBuildSettingsScene(Scene, true));
            EditorBuildSettings.scenes = list.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("SummitBuilder: Summit.unity saved.");
        }
        catch (System.Exception ex) { Debug.LogError("SummitBuilder: failed - " + ex); }
    }

    static Sprite LoadSprite(string path)
    {
        string full = $"Assets/Sprites/{path}.png";
        var imp = AssetImporter.GetAtPath(full) as TextureImporter;
        if (imp == null) return null;
        if (imp.spriteImportMode != SpriteImportMode.Single || !Mathf.Approximately(imp.spritePixelsPerUnit, 32f))
        {
            imp.textureType = TextureImporterType.Sprite; imp.spriteImportMode = SpriteImportMode.Single; imp.spritePixelsPerUnit = 32f;
            imp.filterMode = FilterMode.Point; imp.textureCompression = TextureImporterCompression.Uncompressed; imp.mipmapEnabled = false;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(full);
    }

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
