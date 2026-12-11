using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Scene1Setup
{
    const string ScenePath = "Assets/Scenes/House.unity";
    const string PlayerSheet = "Assets/Sprites/Player/player_sheet.png";
    const string EnemyDir = "Assets/Sprites/Enemies";
    const string PrefabDir = "Assets/Prefabs/Enemies";

    class EnemySpec
    {
        public string sheet, name;
        public int firstFrame, frameCount;
        public float fps, speed, chase;
        public bool flips;
        public Vector2Int[] spawns;
    }

    static readonly EnemySpec[] Enemies =
    {
        new EnemySpec { sheet = "slime", name = "Slime", firstFrame = 2, frameCount = 4, fps = 8, speed = 1.2f, chase = 3.5f,
                        spawns = new[] { new Vector2Int(-7, -9), new Vector2Int(6, -9) } },
        new EnemySpec { sheet = "bat", name = "Bat", frameCount = 4, fps = 10, speed = 2.2f, chase = 5f,
                        spawns = new[] { new Vector2Int(-11, 1) } },
        new EnemySpec { sheet = "ghost", name = "Ghost", frameCount = 4, fps = 6, speed = 1f, chase = 4f,
                        spawns = new[] { new Vector2Int(11, 3) } },
        new EnemySpec { sheet = "rat", name = "Rat", frameCount = 4, fps = 10, speed = 2.5f, chase = 3f, flips = true,
                        spawns = new[] { new Vector2Int(9, -1) } },
        new EnemySpec { sheet = "spider", name = "Spider", frameCount = 4, fps = 10, speed = 2f, chase = 4f,
                        spawns = new[] { new Vector2Int(-9, 6) } },
        new EnemySpec { sheet = "sporeling", name = "Sporeling", frameCount = 4, fps = 6, speed = 0.8f, chase = 2.5f,
                        spawns = new[] { new Vector2Int(-12, -5) } },
        new EnemySpec { sheet = "wisp", name = "Wisp", frameCount = 4, fps = 10, speed = 1.8f, chase = 4f,
                        spawns = new[] { new Vector2Int(-10, -6) } },
        new EnemySpec { sheet = "beetle", name = "Beetle", frameCount = 4, fps = 8, speed = 1f, chase = 3f,
                        spawns = new[] { new Vector2Int(5, 7) } },
    };

    [MenuItem("Tools/House/Setup Scene1 (Player + Enemies)")]
    public static void Setup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Setup Scene1",
                "Unity is in Play mode. Press the Play button again to stop, then run Tools > House > Setup Scene1.", "OK");
            return;
        }
        if (!EditorUtility.DisplayDialog("Setup Scene1",
                "This opens House, rebuilds the house and yard tilemaps, adds the Player, camera follow and enemies, then saves the scene.\n\nContinue?",
                "Set up", "Cancel"))
            return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        RunWithoutPrompt();
    }

    public static void RunWithoutPrompt()
    {
        try
        {
            Debug.Log("Scene1Setup: starting");
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Debug.Log("Scene1Setup: scene opened, building house");
            if (!HouseBuilder.BuildHouse()) { Debug.LogError("Scene1Setup: house build failed (no Grid?)"); return; }

            Debug.Log("Scene1Setup: house built, adding player");
            var player = SetupPlayer(new Vector3(0f, -4f, 0f));
            SetupCamera(player);
            Debug.Log("Scene1Setup: player + camera ready, adding enemies");
            SetupEnemies();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject = player;
            Debug.Log("Scene1Setup: done. Press Play and move with WASD / arrow keys.");
        }
        catch (System.Exception ex)
        {
            Debug.LogError("Scene1Setup: failed - " + ex);
        }
    }

    public static GameObject SetupPlayer(Vector3 position)
    {
        var frames = PixelImport.SliceGrid(PlayerSheet, "player_sheet", true);

        var go = GameObject.FindWithTag("Player");
        if (go == null) go = GameObject.Find("Player");
        if (go == null)
        {
            go = new GameObject("Player");
            Undo.RegisterCreatedObjectUndo(go, "Create Player");
        }
        Undo.RecordObject(go, "Setup Player");
        Undo.RecordObject(go.transform, "Setup Player");
        go.tag = "Player";
        go.transform.position = position;

        var sr = GetOrAdd<SpriteRenderer>(go);
        sr.sprite = frames.Length > 0 ? frames[0] : null;
        sr.sortingOrder = 3;

        var rb = GetOrAdd<Rigidbody2D>(go);
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        var col = GetOrAdd<CapsuleCollider2D>(go);
        col.direction = CapsuleDirection2D.Horizontal;
        col.size = new Vector2(0.45f, 0.25f);
        col.offset = new Vector2(0f, 0.14f);

        GetOrAdd<PlayerMovement>(go);
        GetOrAdd<YSort>(go);
        var anim = GetOrAdd<SpriteFrameAnimator>(go);
        var pa = GetOrAdd<PlayerAnimator>(go);
        if (frames.Length >= 24)
        {
            pa.idleDown = Take(frames, 0, 2); pa.idleUp = Take(frames, 2, 2);
            pa.idleLeft = Take(frames, 4, 2); pa.idleRight = Take(frames, 6, 2);
            pa.walkDown = Take(frames, 8, 4); pa.walkUp = Take(frames, 12, 4);
            pa.walkLeft = Take(frames, 16, 4); pa.walkRight = Take(frames, 20, 4);
            anim.frames = pa.idleDown;
            anim.fps = pa.idleFps;
        }
        else Debug.LogWarning($"Scene1Setup: expected 24 frames in {PlayerSheet}, found {frames.Length}.");

        EditorUtility.SetDirty(pa);
        EditorUtility.SetDirty(anim);
        return go;
    }

    static void SetupCamera(GameObject player)
    {
        var cam = Camera.main;
        if (cam == null) { Debug.LogWarning("Scene1Setup: no Main Camera found."); return; }
        Undo.RecordObject(cam, "Setup Camera");
        Undo.RecordObject(cam.transform, "Setup Camera");
        cam.orthographic = true;
        cam.orthographicSize = 6f;
        cam.backgroundColor = new Color32(31, 62, 38, 255);
        cam.transform.position = new Vector3(player.transform.position.x, player.transform.position.y + 0.5f, -10f);
        var follow = GetOrAdd<CameraFollow>(cam.gameObject);
        follow.target = player.transform;
        EditorUtility.SetDirty(follow);
    }

    static void SetupEnemies()
    {
        PixelImport.EnsureFolder(PrefabDir);

        var old = GameObject.Find("Enemies");
        if (old != null) Undo.DestroyObjectImmediate(old);
        var parent = new GameObject("Enemies");
        Undo.RegisterCreatedObjectUndo(parent, "Create Enemies");

        foreach (var e in Enemies)
        {
            string png = $"{EnemyDir}/{e.sheet}_sheet.png";
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(png) == null)
            {
                Debug.LogWarning($"Scene1Setup: missing {png}, skipping {e.name}.");
                continue;
            }
            var sprites = PixelImport.SliceGrid(png, $"{e.sheet}_sheet", true);
            var frames = sprites.Skip(e.firstFrame).Take(e.frameCount).ToArray();
            var prefab = BuildEnemyPrefab(e, frames);

            foreach (var s in e.spawns)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent.transform);
                inst.transform.position = new Vector3(s.x + 0.5f, s.y + 0.1f, 0f);
                Undo.RegisterCreatedObjectUndo(inst, "Spawn " + e.name);
            }
        }
    }

    static GameObject BuildEnemyPrefab(EnemySpec e, Sprite[] frames)
    {
        var go = new GameObject(e.name);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = frames.Length > 0 ? frames[0] : null;
        sr.sortingOrder = 3;

        var anim = go.AddComponent<SpriteFrameAnimator>();
        anim.frames = frames;
        anim.fps = e.fps;
        go.AddComponent<YSort>();

        var rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        var col = go.AddComponent<CircleCollider2D>();
        col.radius = 0.22f;
        col.offset = new Vector2(0f, 0.22f);

        var ai = go.AddComponent<EnemyAI>();
        ai.moveSpeed = e.speed;
        ai.chaseRadius = e.chase;
        ai.flipToFaceMovement = e.flips;

        var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabDir}/{e.name}.prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }

    static Sprite[] Take(Sprite[] all, int start, int count) => all.Skip(start).Take(count).ToArray();

    static T GetOrAdd<T>(GameObject go) where T : Component
    {
        var c = go.GetComponent<T>();
        if (c == null) c = Undo.AddComponent<T>(go);
        return c;
    }
}
