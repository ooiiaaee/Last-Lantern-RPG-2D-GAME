using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class PixelImport
{
    public const int Cell = 32;
    public const string TileDir = "Assets/Tiles/TileAssets";

    public static Sprite[] SliceGrid(string path, string prefix, bool pivotBottom) => SliceGrid(path, prefix, pivotBottom, Cell);

    public static Sprite[] SliceGrid(string path, string prefix, bool pivotBottom, int cell)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError($"PixelImport: can't find {path}");
            return new Sprite[0];
        }

        bool dirty = false;
        if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; dirty = true; }
        if (importer.spriteImportMode != SpriteImportMode.Multiple) { importer.spriteImportMode = SpriteImportMode.Multiple; dirty = true; }
        if (!Mathf.Approximately(importer.spritePixelsPerUnit, Cell)) { importer.spritePixelsPerUnit = Cell; dirty = true; }
        if (importer.filterMode != FilterMode.Point) { importer.filterMode = FilterMode.Point; dirty = true; }
        if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
        if (importer.mipmapEnabled) { importer.mipmapEnabled = false; dirty = true; }
        if (dirty) importer.SaveAndReimport();

        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        int cols = tex.width / cell, rows = tex.height / cell;
        var align = pivotBottom ? SpriteAlignment.BottomCenter : SpriteAlignment.Center;
        var pivot = pivotBottom ? new Vector2(0.5f, 0f) : new Vector2(0.5f, 0.5f);

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var dp = factory.GetSpriteEditorDataProviderFromObject(importer);
        dp.InitSpriteEditorDataProvider();

        var rects = dp.GetSpriteRects();
        bool gridOk = rects.Length == cols * rows &&
                      rects.All(r => Mathf.Approximately(r.rect.width, cell) && Mathf.Approximately(r.rect.height, cell));
        bool changed = false;

        if (gridOk)
        {
            foreach (var r in rects)
                if (r.alignment != align) { r.alignment = align; r.pivot = pivot; changed = true; }
            if (changed) dp.SetSpriteRects(rects);
        }
        else
        {
            var list = new List<SpriteRect>();
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                    list.Add(new SpriteRect
                    {
                        name = $"{prefix}_{r * cols + c}",
                        spriteID = GUID.Generate(),
                        rect = new Rect(c * cell, tex.height - (r + 1) * cell, cell, cell),
                        alignment = align,
                        pivot = pivot,
                    });
            rects = list.ToArray();
            dp.SetSpriteRects(rects);
            var names = dp.GetDataProvider<ISpriteNameFileIdDataProvider>();
            names?.SetNameFileIdPairs(rects.Select(x => new SpriteNameFileIdPair(x.name, x.spriteID)).ToList());
            changed = true;
        }

        if (changed)
        {
            dp.Apply();
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
            .OrderByDescending(s => s.rect.y).ThenBy(s => s.rect.x).ToArray();
    }

    public static void EnsureTiles(string pngPath, string sheet, System.Func<int, bool> collides)
    {
        var sprites = SliceGrid(pngPath, sheet, false);
        EnsureFolder(TileDir);
        for (int i = 0; i < sprites.Length; i++)
        {
            string path = $"{TileDir}/{sheet}_{i}.asset";
            if (AssetDatabase.LoadAssetAtPath<TileBase>(path) != null) continue;
            var tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = sprites[i];
            tile.colliderType = collides(i) ? Tile.ColliderType.Sprite : Tile.ColliderType.None;
            AssetDatabase.CreateAsset(tile, path);
        }
        AssetDatabase.SaveAssets();
    }

    public static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }
}
