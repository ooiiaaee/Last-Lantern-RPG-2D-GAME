using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class InteriorProp
{
    static readonly Dictionary<string, Texture2D> readable = new Dictionary<string, Texture2D>();
    static Transform parent;

    public static void Reset() { parent = null; readable.Clear(); }

    static Transform Parent()
    {
        if (parent == null) parent = new GameObject("InteriorFurniture").transform;
        return parent;
    }

    static Sprite SpriteOf(string tile)
    {
        var t = AssetDatabase.LoadAssetAtPath<Tile>($"{PixelImport.TileDir}/{tile}.asset");
        if (t == null || t.sprite == null) Debug.LogWarning($"InteriorProp: missing tile {tile}");
        return t != null ? t.sprite : null;
    }

    static RectInt Opaque(Sprite s)
    {
        string path = AssetDatabase.GetAssetPath(s.texture);
        if (!readable.TryGetValue(path, out var tex))
        {
            tex = new Texture2D(2, 2);
            tex.LoadImage(File.ReadAllBytes(path));
            readable[path] = tex;
        }
        var r = s.rect;
        int x0 = int.MaxValue, y0 = int.MaxValue, x1 = -1, y1 = -1;
        for (int y = 0; y < (int)r.height; y++)
            for (int x = 0; x < (int)r.width; x++)
                if (tex.GetPixel((int)r.x + x, (int)r.y + y).a > 0.1f)
                {
                    if (x < x0) x0 = x; if (y < y0) y0 = y; if (x > x1) x1 = x; if (y > y1) y1 = y;
                }
        if (x1 < 0) return new RectInt(0, 0, (int)r.width, (int)r.height);
        return new RectInt(x0, y0, x1 - x0 + 1, y1 - y0 + 1);
    }

    static Vector2 Make(string tile, float left, float bottom, float scale, float colliderDepth)
    {
        var s = SpriteOf(tile);
        if (s == null) return Vector2.zero;
        var o = Opaque(s);
        float ppu = s.pixelsPerUnit;
        Vector2 pivotPx = s.pivot;
        Vector2 size = new Vector2(o.width, o.height) * scale / ppu;
        var pos = new Vector2(left - (o.x - pivotPx.x) * scale / ppu, bottom - (o.y - pivotPx.y) * scale / ppu);

        var go = new GameObject(tile);
        go.transform.SetParent(Parent(), false);
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * scale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        var ys = go.AddComponent<YSort>();
        ys.yOffset = bottom - pos.y;
        sr.sortingOrder = ys.baseOrder - Mathf.RoundToInt(bottom * ys.precision);
        if (tile == "props_2" || tile == "furniture2_15")
        {
            var talk = new GameObject("Interact");
            talk.transform.SetParent(go.transform, false);
            var tc = talk.AddComponent<CircleCollider2D>();
            tc.isTrigger = true;
            tc.radius = 1.0f / scale;
            var lc = talk.AddComponent<LootChest>();
            lc.promptText = "Press E to open the chest";
            lc.speakerName = "Chest";
            lc.chest = sr;
            lc.openSprite = SpriteOf("furniture2_15");
            lc.chestId = $"{UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}_{Mathf.RoundToInt(left * 10)}_{Mathf.RoundToInt(bottom * 10)}";
        }
        var col = go.AddComponent<BoxCollider2D>();
        float depth = Mathf.Min(colliderDepth, size.y);
        col.size = new Vector2(size.x * 0.92f, depth) / scale;
        col.offset = new Vector2(left + size.x / 2f - pos.x, bottom + depth / 2f - pos.y) / scale;
        return size;
    }

    public static float BackWall(string tile, float x, float wallY, float scale, bool? alignLeft)
    {
        var s = SpriteOf(tile);
        if (s == null) return x;
        var o = Opaque(s);
        Vector2 size = new Vector2(o.width, o.height) * scale / s.pixelsPerUnit;
        float depth = Mathf.Min(size.y * 0.55f, 1.1f);
        float left = alignLeft == true ? x : alignLeft == false ? x - size.x : x - size.x / 2f;
        Make(tile, left, wallY - depth, scale, depth + 0.05f);
        return alignLeft == false ? left : left + size.x;
    }

    public static void SideWall(string tile, float wallX, float y, float scale, bool leftWall)
    {
        var s = SpriteOf(tile);
        if (s == null) return;
        var o = Opaque(s);
        float w = o.width * scale / s.pixelsPerUnit;
        Make(tile, leftWall ? wallX : wallX - w, y, scale, 0.45f);
    }

    public static void Free(string tile, float cx, float y, float scale)
    {
        var s = SpriteOf(tile);
        if (s == null) return;
        var o = Opaque(s);
        float w = o.width * scale / s.pixelsPerUnit;
        Make(tile, cx - w / 2f, y, scale, 0.4f);
    }
}
