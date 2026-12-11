using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class HomeLinkBuild
{
    const string HouseScene = "Assets/Scenes/House.unity";
    const string ForestScene = "Assets/Scenes/ForestPath.unity";

    [MenuItem("Tools/Prologue/Link House - Forest - Village")]
    public static void Menu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorUtility.DisplayDialog("Link", "Stop Play mode first.", "OK"); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Patch();
    }

    public static void Patch()
    {
        try
        {
            PatchForest();
            Debug.Log("HomeLinkBuild: done. House <-> Forest Path <-> Village are linked.");
        }
        catch (System.Exception ex) { Debug.LogError("HomeLinkBuild: failed - " + ex); }
    }

    static void PatchForest()
    {
        var scene = EditorSceneManager.OpenScene(ForestScene, OpenSceneMode.Single);
        foreach (var n in new[] { "PrologueAftermath", "Exit_House", "Exit_Village", "Spawn_south", "Spawn_north", "Spawn_house", "HomeCottage", "Exit_Home" })
        { var old = GameObject.Find(n); if (old != null) Object.DestroyImmediate(old); }

        var floor = Map("Floor"); var furn = Map("Furniture"); var blockers = Map("Blockers");
        var path = T("terrain2_18");
        var pine = T("outdoor_10");
        var blocker = AssetDatabase.LoadAssetAtPath<TileBase>($"{PixelImport.TileDir}/blocker.asset");

        for (int y = 47; y <= 54; y++)
        {
            for (int x = -1; x <= 0; x++) { furn.SetTile(P(x, y), null); blockers.SetTile(P(x, y), null); floor.SetTile(P(x, y), path); }
            foreach (int x in new[] { -2, 1 }) { blockers.SetTile(P(x, y), blocker); if (!furn.HasTile(P(x, y))) furn.SetTile(P(x, y), pine); }
        }
        var gate = new[] { P(-1, 47), P(0, 47) };
        foreach (var c in gate) { furn.SetTile(c, T("props_8")); blockers.SetTile(c, blocker); }

        var go = new GameObject("PrologueAftermath");
        var pa = go.AddComponent<PrologueAftermath>();
        pa.disable = new[] { "Creature", "EncounterZone", "HostileForm", "FightDirector", "CombatTutorial", "RustySword" }
            .Select(n => FindIncludingInactive(n)).Where(g => g != null).ToArray();
        pa.maps = new[] { furn, blockers };
        pa.openCells = gate;
        pa.returnCaption = "The forest path. It's quiet now.";

        Spawn("south", new Vector2(0f, 0.6f));
        Spawn("north", new Vector2(0f, 51.5f));
        Exit("Exit_Village", new Vector2(0f, 54.6f), new Vector2(2f, 0.8f), "Village", "south", Vector2.down);
        BuildHomeYard(floor, furn, blockers, blocker);

        var follow = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
        if (follow != null) { follow.boundsMax = new Vector2(follow.boundsMax.x, Mathf.Max(follow.boundsMax.y, 56f)); EditorUtility.SetDirty(follow); }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static void RemoveOldYard(Tilemap floor, Tilemap furn, Tilemap blockers, TileBase blocker)
    {
        var decor = Map("Decor");
        var grass = T("terrain_0");
        for (int x = -8; x <= 6; x++)
            for (int y = -8; y <= -2; y++)
            {
                decor.SetTile(P(x, y), null);
                floor.SetTile(P(x, y), grass);
                blockers.SetTile(P(x, y), blocker);
                furn.SetTile(P(x, y), T((x + y) % 3 == 0 ? "props_10" : "outdoor_10"));
            }
        var dirt = T("terrain2_4");
        for (int x = -1; x <= 0; x++) floor.SetTile(P(x, -1), dirt);
    }

    static void BuildHomeYard(Tilemap floor, Tilemap furn, Tilemap blockers, TileBase blocker)
    {
        var decor = Map("Decor");
        const int X0 = -7, X1 = 5, Y0 = -7, Y1 = -2;
        for (int x = X0 - 1; x <= X1 + 1; x++)
            for (int y = Y0 - 1; y <= Y1; y++)
            {
                bool inside = x >= X0 && x <= X1 && y >= Y0;
                furn.SetTile(P(x, y), null);
                decor.SetTile(P(x, y), null);
                blockers.SetTile(P(x, y), inside ? null : blocker);
                if (!inside) furn.SetTile(P(x, y), T((x + y) % 3 == 0 ? "props_10" : "outdoor_10"));
            }
        var dirt = T("terrain2_4");
        for (int x = -4; x <= 0; x++) for (int y = -7; y <= -6; y++) floor.SetTile(P(x, y), dirt);
        for (int x = -1; x <= 0; x++) for (int y = -5; y <= -1; y++) floor.SetTile(P(x, y), dirt);
        foreach (var p in new[] { (3, -4, "outdoor_0"), (-6, -3, "outdoor_8"), (-6, -7, "outdoor_8"), (4, -7, "outdoor_5"), (2, -2, "outdoor_2"), (-2, -3, "props_0") })
            furn.SetTile(P(p.Item1, p.Item2), T(p.Item3));
        foreach (var p in new[] { (-5, -7), (1, -5), (4, -2), (-7, -5) }) decor.SetTile(P(p.Item1, p.Item2), T("terrain_2"));

        var sprite = PixelImport.SliceGrid("Assets/Sprites/Village/cottage_red.png", "cottage_red", true, 96)[0];
        var house = new GameObject("HomeCottage");
        house.transform.position = new Vector3(-3.5f, -5.5f, 0f);
        house.AddComponent<SpriteRenderer>().sprite = sprite;
        house.AddComponent<YSort>();
        var col = house.AddComponent<BoxCollider2D>();
        col.size = new Vector2(2.6f, 1.25f);
        col.offset = new Vector2(0f, 0.65f);

        var door = new GameObject("Exit_House");
        door.transform.position = new Vector3(-3.5f, -5.45f, 0f);
        var dcol = door.AddComponent<BoxCollider2D>();
        dcol.isTrigger = true;
        dcol.size = new Vector2(0.9f, 0.5f);
        var se = door.AddComponent<SceneExit>();
        se.targetScene = "House";
        se.spawnId = "door";
        Spawn("house", new Vector2(-3.5f, -6.6f));

        var follow = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
        if (follow != null) { follow.boundsMin = new Vector2(follow.boundsMin.x, Mathf.Min(follow.boundsMin.y, Y0 - 2)); EditorUtility.SetDirty(follow); }
    }

    static void PatchHouse()
    {
        var scene = EditorSceneManager.OpenScene(HouseScene, OpenSceneMode.Single);
        foreach (var n in new[] { "PrologueAftermath", "Spawn_door" })
        { var old = GameObject.Find(n); if (old != null) Object.DestroyImmediate(old); }
        Spawn("door", new Vector2(0.5f, 0.25f));
        var go = new GameObject("PrologueAftermath");
        var pa = go.AddComponent<PrologueAftermath>();
        pa.disable = new GameObject[0];
        var door = Object.FindObjectsByType<DoorTrigger>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
        if (door != null)
        {
            pa.doorMarker = door.marker;
            door.spawnId = "house";
            EditorUtility.SetDirty(door);
        }
        pa.returnCaption = "Home. It feels smaller than it did this morning.";
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static GameObject FindIncludingInactive(string name) =>
        Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
              .Where(t => t.name == name && t.parent == null).Select(t => t.gameObject).FirstOrDefault();

    static void Spawn(string id, Vector2 pos)
    {
        var s = new GameObject("Spawn_" + id);
        s.transform.position = pos;
        s.AddComponent<SpawnPoint>().id = id;
    }

    static void Exit(string name, Vector2 pos, Vector2 size, string scene, string spawn, Vector2 push)
    {
        var e = new GameObject(name);
        e.transform.position = pos;
        var col = e.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = size;
        var se = e.AddComponent<SceneExit>();
        se.targetScene = scene;
        se.spawnId = spawn;
        se.requireFlag = "prologue_done";
        se.pushBack = push;
    }

    static Tilemap Map(string name)
    {
        var t = GameObject.Find("Grid").transform.Find(name);
        return t.GetComponent<Tilemap>();
    }

    static Vector3Int P(int x, int y) => new Vector3Int(x, y, 0);

    static TileBase T(string name)
    {
        var t = AssetDatabase.LoadAssetAtPath<TileBase>($"{PixelImport.TileDir}/{name}.asset");
        if (t == null) Debug.LogWarning($"HomeLinkBuild: missing tile asset {name}");
        return t;
    }
}
