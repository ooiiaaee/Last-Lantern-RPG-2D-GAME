using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class BreakablesBuild
{
    const string BeePrefabPath = "Assets/Prefabs/Enemies/Bee.prefab";

    public static string KindOf(string tileName)
    {
        switch (tileName)
        {
            case "props_0": return "barrel";
            case "props_1": return "crate";
            case "props_3": return "pot";
            case "furniture2_8": return "sack";
            case "outdoor_14": return "applebarrel";
            case "outdoor_15": return "beehive";
            default: return null;
        }
    }

    static string TileOf(string kind)
    {
        switch (kind)
        {
            case "barrel": return "props_0";
            case "crate": return "props_1";
            case "pot": return "props_3";
            case "sack": return "furniture2_8";
            case "applebarrel": return "outdoor_14";
            default: return "outdoor_15";
        }
    }

    public static GameObject Make(string kind, int cellX, int cellY, Transform parent, Color? tint = null)
    {
        var tile = AssetDatabase.LoadAssetAtPath<Tile>($"{PixelImport.TileDir}/{TileOf(kind)}.asset");
        var items = PixelImport.SliceGrid("Assets/Sprites/UI/items.png", "items", false);

        var go = new GameObject("Breakable_" + kind);
        go.transform.SetParent(parent, true);
        go.transform.position = new Vector3(cellX + 0.5f, cellY + 0.5f, 0f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = tile != null ? tile.sprite : null;
        if (tint.HasValue) sr.color = tint.Value;
        var ys = go.AddComponent<YSort>();
        ys.yOffset = -0.45f;
        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.7f, 0.45f);
        col.offset = new Vector2(0f, -0.22f);

        Breakable b = kind == "beehive" ? go.AddComponent<Beehive>() : go.AddComponent<Breakable>();
        b.coinFrames = items.Length > 1 ? new[] { items[0], items[1] } : null;
        b.potionSprite = items.Length > 2 ? items[2] : null;
        switch (kind)
        {
            case "barrel": b.hits = 2; b.goldMin = 1; b.goldMax = 4; b.potionChance = 0.12f; break;
            case "crate": b.hits = 2; b.goldMin = 1; b.goldMax = 5; b.potionChance = 0.15f; b.debrisColor = new Color(0.6f, 0.42f, 0.24f); break;
            case "pot": b.hits = 1; b.goldMin = 0; b.goldMax = 3; b.potionChance = 0.1f; b.debrisColor = new Color(0.63f, 0.34f, 0.23f); break;
            case "sack": b.hits = 1; b.goldMin = 0; b.goldMax = 2; b.potionChance = 0.05f; b.debrisColor = new Color(0.8f, 0.72f, 0.54f); break;
            case "applebarrel": b.hits = 2; b.goldMin = 0; b.goldMax = 2; b.potionChance = 0.35f; b.debrisColor = new Color(0.78f, 0.29f, 0.23f); break;
            case "beehive":
                b.hits = 4; b.goldMin = 3; b.goldMax = 8; b.potionChance = 0.5f;
                b.debrisColor = new Color(0.85f, 0.7f, 0.35f);
                b.spawnOnBreak = BeePrefab();
                b.spawnCount = 2;
                break;
        }
        return go;
    }

    public static GameObject BeePrefab()
    {
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(BeePrefabPath);
        if (existing != null) return existing;
        var frames = PixelImport.SliceGrid("Assets/Sprites/Enemies/bee_sheet.png", "bee_sheet", true);
        var items = PixelImport.SliceGrid("Assets/Sprites/UI/items.png", "items", false);
        PixelImport.EnsureFolder("Assets/Prefabs/Enemies");

        var go = new GameObject("Bee");
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = frames.Length > 0 ? frames[0] : null;
        var anim = go.AddComponent<SpriteFrameAnimator>();
        anim.frames = frames;
        anim.fps = 14f;
        go.AddComponent<YSort>();
        var rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        var col = go.AddComponent<CircleCollider2D>();
        col.radius = 0.16f;
        col.offset = new Vector2(0f, 0.45f);
        var ai = go.AddComponent<EnemyAI>();
        ai.moveSpeed = 2.7f;
        ai.chaseRadius = 6f;
        ai.wanderRadius = 1.5f;
        ai.flipToFaceMovement = false;
        var eh = go.AddComponent<EnemyHealth>();
        eh.maxHealth = 1;
        eh.goldDrop = 1;
        eh.potionChance = 0f;
        eh.coinFrames = items.Length > 1 ? new[] { items[0], items[1] } : null;
        go.AddComponent<EnemyContactDamage>();

        var prefab = PrefabUtility.SaveAsPrefabAsset(go, BeePrefabPath);
        Object.DestroyImmediate(go);
        return prefab;
    }
}
