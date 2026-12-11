using UnityEditor;
using UnityEngine;

public static class CryptDress
{
    const string Dir = "Assets/Sprites/Undead";

    public static void Dress()
    {
        var root = new GameObject("UndeadDressing").transform;
        void P(string name, float x, float y, bool collide = true) => Place(root, name, new Vector2(x, y), collide);

        P("graveone", 3.5f, 4.15f); P("gravethree", 4.5f, 4.2f); P("gravefive", 6.1f, 4.15f);
        P("pilesculls", 1.4f, -1.6f); P("bonesnine", 8.6f, 0.6f); P("bonesone", 6.8f, -3.2f, false); P("bonesthree", 2.2f, 0.4f, false);

        P("deadarmone", 19.5f, 4.35f); P("gravetwo", 17.2f, 4.6f); P("gravefour", 21.8f, 4.6f);
        P("bonesseven", 14.3f, 2.2f); P("bonessix", 24.2f, 2.6f); P("bonesfour", 18.0f, -4.3f, false); P("bonesfive", 22.6f, -2.8f, false);
        P("deadarmtwo", 14.4f, -4.4f);

        P("gravesix", 48.6f, 4.3f); P("graveone", 52.4f, 4.3f); P("bonesthree", 51.2f, -3.6f, false); P("bonesone", 49.4f, 0.8f, false);

        P("lich", 65.5f, 4.4f);
        P("ruinone", 58.7f, 2.6f); P("ruinthree", 72.1f, -3.6f); P("pilesculls", 71.6f, 3.2f);
        P("bonesnine", 62.3f, -6.5f); P("bonessix", 69.4f, -6.4f); P("deadarmone", 59.2f, -4.4f);
        P("bonesfour", 63.0f, 5.6f, false); P("bonesone", 67.8f, -2.8f, false); P("bonesfive", 61.6f, 1.4f, false);
        P("rockone", 72.4f, 6.0f);
    }

    static void Place(Transform root, string name, Vector2 pos, bool collide)
    {
        var s = Import($"{Dir}/u_{name}.png");
        if (s == null) { Debug.LogWarning("CryptDress: missing " + name); return; }
        var go = new GameObject(name);
        go.transform.SetParent(root, false);
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        sr.sortingOrder = 5000 - Mathf.RoundToInt(pos.y * 20f);
        float w = s.rect.width, h = s.rect.height;
        if (!collide || w * h < 260f) return;
        var col = go.AddComponent<BoxCollider2D>();
        float fw = Mathf.Max(8f, w * 0.6f), fh = Mathf.Min(Mathf.Max(h * 0.22f, 6f), 28f);
        col.size = new Vector2(fw, fh) / 32f;
        col.offset = new Vector2(0f, fh / 2f / 32f);
    }

    static Sprite Import(string path)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return null;
        bool dirty = imp.textureType != TextureImporterType.Sprite || imp.spriteImportMode != SpriteImportMode.Single ||
                     !Mathf.Approximately(imp.spritePixelsPerUnit, 32f) || imp.filterMode != FilterMode.Point;
        var st = new TextureImporterSettings();
        imp.ReadTextureSettings(st);
        if (st.spriteAlignment != (int)SpriteAlignment.BottomCenter) dirty = true;
        if (dirty)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 32f;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            imp.ReadTextureSettings(st);
            st.spriteAlignment = (int)SpriteAlignment.BottomCenter;
            imp.SetTextureSettings(st);
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
