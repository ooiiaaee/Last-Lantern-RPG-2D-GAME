using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class FinaleBuilder
{
    const string ForestScene = "Assets/Scenes/ForestPath.unity";
    const string HouseScene = "Assets/Scenes/House.unity";

    [MenuItem("Tools/Prologue/Add P6 (Sword Fight) + Y-Sort Fix")]
    public static void BuildMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Prologue", "Stop Play mode first, then run this again.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        BuildAll();
    }

    public static void BuildAll()
    {
        try
        {
            Debug.Log("FinaleBuilder: starting");
            var swordSet = PixelImport.SliceGrid("Assets/Sprites/Player/player_sword_sheet.png", "player_sword_sheet", true);
            var slashes = PixelImport.SliceGrid("Assets/Sprites/Player/sword_actions.png", "sword_actions", true);
            var pickup = PixelImport.SliceGrid("Assets/Sprites/UI/sword_pickup.png", "sword_pickup", false);
            var mark = PixelImport.SliceGrid("Assets/Sprites/UI/ground_mark.png", "ground_mark", false);
            if (swordSet.Length < 24 || slashes.Length < 12 || pickup.Length < 2 || mark.Length < 4)
            {
                Debug.LogError($"FinaleBuilder: unexpected sprite counts ({swordSet.Length}, {slashes.Length}, {pickup.Length}, {mark.Length})");
                return;
            }

            FixHouse();
            FixForest(swordSet, slashes, pickup, mark);
            FixEnemyPrefabs();

            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(HouseScene, OpenSceneMode.Single);
            Debug.Log("FinaleBuilder: done. Play from House for the full prologue.");
        }
        catch (System.Exception ex)
        {
            Debug.LogError("FinaleBuilder: failed - " + ex);
        }
    }

    static void FixHouse()
    {
        var scene = EditorSceneManager.OpenScene(HouseScene, OpenSceneMode.Single);
        var player = GameObject.FindWithTag("Player");
        if (player != null && player.GetComponent<YSort>() == null) player.AddComponent<YSort>();
        foreach (var door in Object.FindObjectsByType<DoorTrigger>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            door.autoEnter = true;
            EditorUtility.SetDirty(door);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("FinaleBuilder: house updated (Y-sort, auto door)");
    }

    static void FixForest(Sprite[] swordSet, Sprite[] slashes, Sprite[] pickup, Sprite[] mark)
    {
        var scene = EditorSceneManager.OpenScene(ForestScene, OpenSceneMode.Single);

        var player = GameObject.FindWithTag("Player");
        if (player == null) { Debug.LogError("FinaleBuilder: no Player in ForestPath"); return; }
        if (player.GetComponent<YSort>() == null) player.AddComponent<YSort>();
        var pc = player.GetComponent<PlayerCombat>();
        if (pc == null) pc = player.AddComponent<PlayerCombat>();
        pc.swordWalkSet = swordSet;
        pc.slashDown = Take(slashes, 0, 2);
        pc.slashUp = Take(slashes, 2, 2);
        pc.slashLeft = Take(slashes, 4, 2);
        pc.slashRight = Take(slashes, 6, 2);
        pc.chargedDown = Take(slashes, 8, 1);
        pc.chargedUp = Take(slashes, 9, 1);
        pc.chargedLeft = Take(slashes, 10, 1);
        pc.chargedRight = Take(slashes, 11, 1);
        pc.hasSword = false;
        EditorUtility.SetDirty(pc);

        var creature = GameObject.Find("Creature");
        if (creature != null && creature.GetComponent<YSort>() == null) creature.AddComponent<YSort>();

        var brute = Object.FindObjectsByType<BruteEnemy>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
        if (brute == null) { Debug.LogError("FinaleBuilder: no HostileForm (BruteEnemy) in ForestPath - run Add P4-P5 first"); return; }
        if (brute.GetComponent<YSort>() == null) brute.gameObject.AddComponent<YSort>();
        brute.chargeEnabled = false;
        EditorUtility.SetDirty(brute);

        foreach (var old in Object.FindObjectsByType<SwordPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Object.DestroyImmediate(old.gameObject);
        foreach (var old in Object.FindObjectsByType<FightDirector>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Object.DestroyImmediate(old.gameObject);

        var sword = new GameObject("RustySword");
        sword.transform.position = new Vector3(-5.5f, 45.5f, 0f);
        var ssr = sword.AddComponent<SpriteRenderer>();
        ssr.sprite = pickup[0];
        ssr.sortingOrder = 3;
        var sanim = sword.AddComponent<SpriteFrameAnimator>();
        sanim.frames = pickup;
        sanim.fps = 3f;
        var scol = sword.AddComponent<CircleCollider2D>();
        scol.isTrigger = true;
        scol.radius = 0.5f;
        var sp = sword.AddComponent<SwordPickup>();
        sword.SetActive(false);

        var director = new GameObject("FightDirector").AddComponent<FightDirector>();
        director.brute = brute;
        director.swordPickup = sp;
        director.markFrames = mark;

        var tutorial = Object.FindObjectsByType<CombatTutorial>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
        if (tutorial != null)
        {
            tutorial.director = director;
            tutorial.step2 = "2/3   Press J or Left Click to punch  (short range, low damage)";
            EditorUtility.SetDirty(tutorial);
        }
        else Debug.LogWarning("FinaleBuilder: no CombatTutorial found - run Add P4-P5 first");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("FinaleBuilder: forest updated (Y-sort, sword, P6 director)");
    }

    static void FixEnemyPrefabs()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/Enemies" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var root = PrefabUtility.LoadPrefabContents(path);
            if (root.GetComponent<SpriteRenderer>() != null && root.GetComponent<YSort>() == null)
            {
                root.AddComponent<YSort>();
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static Sprite[] Take(Sprite[] all, int start, int count) => all.Skip(start).Take(count).ToArray();
}
