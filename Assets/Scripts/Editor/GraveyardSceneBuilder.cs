using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class GraveyardSceneBuilder
{
    const string Scene = "Assets/Scenes/Graveyard.unity";
    const int MX0 = -14, MX1 = 14, MY0 = -12, MY1 = 14;
    static bool Walkable(int x, int y) => (x >= -11 && x <= 11 && y >= -8 && y <= 11) || (x >= -1 && x <= 0 && y >= -12 && y <= -9);

    [MenuItem("Tools/Chapter 3/Build Old Graveyard")]
    public static void Menu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorUtility.DisplayDialog("Graveyard", "Stop Play mode first.", "OK"); return; }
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
            var items = PixelImport.SliceGrid("Assets/Sprites/UI/items.png", "items", false);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(24, 34, 30, 255);

            var grid = new GameObject("Grid", typeof(Grid));
            var floor = Map(grid, "Floor", 0);
            var decor = Map(grid, "Decor", 1);
            var furn = Map(grid, "Furniture", 2);
            var blockers = Map(grid, "Blockers", 0);
            blockers.GetComponent<TilemapRenderer>().enabled = false;

            OwnDress.Apply("Assets/Maps/Own/graveyard.json", floor, decor, furn, new RectInt(MX0, MY0, MX1 - MX0, MY1 - MY0), false, false, "Woods");

            var blocker = AssetDatabase.LoadAssetAtPath<TileBase>($"{PixelImport.TileDir}/blocker.asset");
            for (int x = MX0 - 1; x <= MX1 + 1; x++)
                for (int y = MY0 - 1; y <= MY1 + 1; y++)
                {
                    if (Walkable(x, y)) continue;
                    bool edge = false;
                    for (int dx = -1; dx <= 1 && !edge; dx++)
                        for (int dy = -1; dy <= 1; dy++)
                            if (Walkable(x + dx, y + dy)) { edge = true; break; }
                    if (edge) blockers.SetTile(P(x, y), blocker);
                }

            foreach (int x in new[] { -9, -7, -5, -3, 3, 5, 7, 9 })
                foreach (int y in new[] { -6, -4, -2, 4, 6 })
                {
                    if (x == -3 && y == 6) continue;
                    furn.SetTile(P(x, y), T((x + y) % 4 != 0 ? "crypt2_3" : "crypt2_4"));
                    decor.SetTile(P(x, y - 1), T("crypt2_6"));
                }
            for (int x = -11; x <= 11; x++) if (x != -1 && x != 0) furn.SetTile(P(x, -8), T("crypt2_5"));
            furn.SetTile(P(-3, 9), T("crypt_14"));
            furn.SetTile(P(3, 9), T("crypt_14"));
            foreach (var d in new[] { (-6, 9, "cursed_3"), (7, 9, "cursed_13"), (-8, 0, "cursed_3"), (6, -7, "cursed_3"), (10, 4, "cursed_13") })
                decor.SetTile(P(d.Item1, d.Item2), T(d.Item3));
            EnsureCollider(furn);
            EnsureCollider(blockers);

            var urns = new GameObject("Breakables").transform;
            var grey = new Color(0.78f, 0.8f, 0.9f);
            foreach (var b in new[] { (-10, 10), (10, 10), (-10, -7), (8, 0) }) BreakablesBuild.Make("pot", b.Item1, b.Item2, urns, grey);

            var entranceSprite = PixelImport.SliceGrid("Assets/Sprites/Village/crypt_entrance.png", "crypt_entrance", true, 64)[0];
            var entrance = new GameObject("CryptEntrance");
            entrance.transform.position = new Vector3(0f, 9.4f, 0f);
            entrance.AddComponent<SpriteRenderer>().sprite = entranceSprite;
            entrance.AddComponent<YSort>();
            var ecol = entrance.AddComponent<BoxCollider2D>();
            ecol.size = new Vector2(2f, 1.4f);
            ecol.offset = new Vector2(0f, 1.3f);
            var seal = new GameObject("CryptSeal");
            seal.transform.SetParent(entrance.transform, false);
            seal.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            seal.transform.localScale = new Vector3(1.1f, 1.05f, 1f);
            seal.AddComponent<SpriteRenderer>().sprite = crypt[6];
            var exit = Exit("Exit_Crypt", new Vector2(0f, 9.75f), new Vector2(0.9f, 0.5f), "Crypt", "entrance");
            exit.requireFlag = "lantern1_placed";
            exit.blockedText = "Glowing bars seal the crypt door. There's an empty pedestal beside it.";
            exit.pushBack = Vector2.down;

            var ped = new GameObject("LanternPedestal");
            ped.transform.position = new Vector3(1.8f, 9.1f, 0f);
            var psr = ped.AddComponent<SpriteRenderer>();
            psr.sprite = crypt2[7];
            var ys = ped.AddComponent<YSort>();
            ys.yOffset = -0.4f;
            var pcol = ped.AddComponent<BoxCollider2D>();
            pcol.size = new Vector2(0.55f, 0.3f);
            pcol.offset = new Vector2(0f, -0.3f);
            var talk = new GameObject("Interact");
            talk.transform.SetParent(ped.transform, false);
            var tcol = talk.AddComponent<CircleCollider2D>();
            tcol.isTrigger = true;
            tcol.radius = 1.2f;
            var lp = talk.AddComponent<LanternPedestal>();
            lp.promptText = "Press E to examine the pedestal";
            lp.speakerName = "Pedestal";
            lp.pedestal = psr;
            lp.unlitSprite = crypt2[7];
            lp.litSprite = crypt[15];
            lp.seal = seal;

            ChestBuild.Make(new Vector2(10.5f, 8.6f), "graveyard", "bread", "apple", "shield");
            var enemies = new GameObject("Enemies").transform;
            var skeleton = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Skeleton.prefab");
            var ghost = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Ghost.prefab");
            foreach (var (prefab, x, y) in new[] { (skeleton, -6f, -3f), (skeleton, 6f, 5f), (skeleton, -6f, 5.2f), (ghost, 6f, -3f) })
            {
                if (prefab == null) continue;
                var e = (GameObject)PrefabUtility.InstantiatePrefab(prefab, enemies);
                e.transform.position = new Vector3(x, y, 0f);
            }

            Exit("Exit_Village", new Vector2(0f, -11.6f), new Vector2(2f, 0.8f), "Village", "crypt");
            Spawn("village", new Vector2(0f, -10.2f));
            Spawn("crypt", new Vector2(0f, 8.2f));
            var kit = new GameObject("StartingKit").AddComponent<StartingKit>();
            kit.flags = new[] { "lantern_quest" };

            var player = Scene1Setup.SetupPlayer(new Vector3(0f, -10.2f, 0f));
            VillageBuilder.SetupPlayerCombat(player);
            var follow = camGo.AddComponent<CameraFollow>();
            follow.target = player.transform;
            follow.useBounds = true;
            follow.boundsMin = new Vector2(MX0, MY0);
            follow.boundsMax = new Vector2(MX1 + 1, MY1 + 1);
            camGo.transform.position = new Vector3(0f, -8f, -10f);

            var hud = new GameObject("PrologueHUD").AddComponent<PrologueHUD>();
            hud.showMovementTutorial = false;
            hud.showHealthOnStart = true;
            hud.startCaption = "The Old Graveyard";
            hud.screenTint = new Color(0.08f, 0.1f, 0.24f, 0.16f);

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
            Debug.Log("GraveyardSceneBuilder: Graveyard.unity saved.");
        }
        catch (System.Exception ex) { Debug.LogError("GraveyardSceneBuilder: failed - " + ex); }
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
