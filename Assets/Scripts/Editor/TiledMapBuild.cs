using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public static class TiledMapBuild
{
    public const float PPU = 32f;

    [Serializable] class MapData { public int width, height, cell; public Group[] groups; public string solid; }
    [Serializable] class Group { public string file; public string mode; public int[] rects; }

    public class Map
    {
        public GameObject root;
        public int widthPx, heightPx;
        public Vector2 W(float px, float py) => new Vector2(px / PPU, (heightPx - py) / PPU);
        public Vector2 SizeUnits => new Vector2(widthPx / PPU, heightPx / PPU);
    }

    public static Map Build(string dir, string name)
    {
        var data = JsonUtility.FromJson<MapData>(File.ReadAllText(Path.Combine(dir, "map.json")));
        var map = new Map { root = new GameObject(name), widthPx = data.width, heightPx = data.height };

        var ground = new GameObject("Ground");
        ground.transform.SetParent(map.root.transform, false);
        var gsr = ground.AddComponent<SpriteRenderer>();
        gsr.sprite = ImportSingle($"{dir}/ground.png");
        gsr.sortingOrder = 0;

        var objects = new GameObject("Objects").transform;
        objects.SetParent(map.root.transform, false);
        for (int gi = 0; gi < data.groups.Length; gi++)
        {
            var g = data.groups[gi];
            bool cells = g.mode == "cells";
            int stride = cells ? 5 : 4;
            string path = $"{dir}/{g.file}";
            string prefix = $"{name}_{gi}";
            var sprites = SliceRects(path, prefix, g.rects, stride);
            for (int i = 0, k = 0; i < g.rects.Length; i += stride, k++)
            {
                int x = g.rects[i], y = g.rects[i + 1], w = g.rects[i + 2], h = g.rects[i + 3];
                if (!sprites.TryGetValue($"{prefix}_{k}", out var sprite)) continue;
                var go = new GameObject(prefix + "_" + k);
                go.transform.SetParent(objects, false);
                go.transform.position = map.W(x + w / 2f, y + h);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                var ys = go.AddComponent<YSort>();
                sr.sortingOrder = ys.baseOrder - Mathf.RoundToInt(go.transform.position.y * ys.precision);

                float fw, fh;
                if (cells)
                {
                    if (g.rects[i + 4] == 0) continue;
                    fw = w; fh = h;
                }
                else
                {
                    if (w * h < 260) continue;
                    fw = Mathf.Max(8f, w * 0.6f);
                    fh = Mathf.Min(Mathf.Max(h * 0.22f, 6f), 28f);
                }
                var col = go.AddComponent<BoxCollider2D>();
                col.size = new Vector2(fw, fh) / PPU;
                col.offset = new Vector2(0f, fh / 2f / PPU);
            }
        }

        var solid = new GameObject("Collision");
        solid.transform.SetParent(map.root.transform, false);
        var rows = data.solid.Split('|');
        float c = data.cell / PPU;
        for (int ry = 0; ry < rows.Length; ry++)
        {
            string row = rows[ry];
            for (int rx = 0; rx < row.Length;)
            {
                if (row[rx] != '1') { rx++; continue; }
                int start = rx;
                while (rx < row.Length && row[rx] == '1') rx++;
                var box = solid.AddComponent<BoxCollider2D>();
                box.size = new Vector2((rx - start) * c, c);
                box.offset = map.W((start + (rx - start) / 2f) * data.cell, (ry + 0.5f) * data.cell);
            }
        }
        var size = map.SizeUnits;
        foreach (var (off, sz) in new[] {
            (new Vector2(size.x / 2f, -0.5f), new Vector2(size.x + 2f, 1f)), (new Vector2(size.x / 2f, size.y + 0.5f), new Vector2(size.x + 2f, 1f)),
            (new Vector2(-0.5f, size.y / 2f), new Vector2(1f, size.y + 2f)), (new Vector2(size.x + 0.5f, size.y / 2f), new Vector2(1f, size.y + 2f)) })
        {
            var b = solid.AddComponent<BoxCollider2D>();
            b.offset = off;
            b.size = sz;
        }
        return map;
    }

    static void Common(TextureImporter imp)
    {
        imp.textureType = TextureImporterType.Sprite;
        imp.spritePixelsPerUnit = PPU;
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        imp.maxTextureSize = 4096;
    }

    static Sprite ImportSingle(string path)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        Common(imp);
        imp.spriteImportMode = SpriteImportMode.Single;
        var s = new TextureImporterSettings();
        imp.ReadTextureSettings(s);
        s.spriteAlignment = (int)SpriteAlignment.BottomLeft;
        s.spriteMeshType = SpriteMeshType.FullRect;
        imp.SetTextureSettings(s);
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static Dictionary<string, Sprite> SliceRects(string path, string prefix, int[] r, int stride)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        Common(imp);
        imp.spriteImportMode = SpriteImportMode.Multiple;
        imp.SaveAndReimport();
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var dp = factory.GetSpriteEditorDataProviderFromObject(imp);
        dp.InitSpriteEditorDataProvider();
        var list = new List<SpriteRect>();
        for (int i = 0, k = 0; i < r.Length; i += stride, k++)
            list.Add(new SpriteRect
            {
                name = $"{prefix}_{k}",
                spriteID = GUID.Generate(),
                rect = new Rect(r[i], tex.height - r[i + 1] - r[i + 3], r[i + 2], r[i + 3]),
                alignment = SpriteAlignment.BottomCenter,
                pivot = new Vector2(0.5f, 0f),
            });
        var rects = list.ToArray();
        dp.SetSpriteRects(rects);
        var names = dp.GetDataProvider<ISpriteNameFileIdDataProvider>();
        names?.SetNameFileIdPairs(rects.Select(x => new SpriteNameFileIdPair(x.name, x.spriteID)).ToList());
        dp.Apply();
        imp.SaveAndReimport();
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(s => s.name, s => s);
    }
}
