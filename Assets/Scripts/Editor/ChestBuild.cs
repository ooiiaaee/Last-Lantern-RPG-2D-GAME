using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class ChestBuild
{
    public static GameObject Make(Vector2 pos, string id, params string[] loot)
    {
        var closed = (AssetDatabase.LoadAssetAtPath<TileBase>($"{PixelImport.TileDir}/props_2.asset") as Tile)?.sprite;
        var open = (AssetDatabase.LoadAssetAtPath<TileBase>($"{PixelImport.TileDir}/furniture2_15.asset") as Tile)?.sprite;
        var go = new GameObject("Chest");
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = closed;
        var ys = go.AddComponent<YSort>();
        ys.yOffset = -0.4f;
        sr.sortingOrder = 5000 - Mathf.RoundToInt((pos.y - 0.4f) * 20f);
        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.7f, 0.35f);
        col.offset = new Vector2(0f, -0.25f);
        var talk = new GameObject("Interact");
        talk.transform.SetParent(go.transform, false);
        var tc = talk.AddComponent<CircleCollider2D>();
        tc.isTrigger = true;
        tc.radius = 1.0f;
        var lc = talk.AddComponent<LootChest>();
        lc.promptText = "Press E to open the chest";
        lc.speakerName = "Chest";
        lc.chest = sr;
        lc.openSprite = open;
        lc.chestId = id;
        if (loot != null && loot.Length > 0) lc.loot = loot;
        return go;
    }
}
