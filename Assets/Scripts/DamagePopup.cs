using System.Collections.Generic;
using UnityEngine;

public class DamagePopup : MonoBehaviour
{
    SpriteRenderer sr;
    Color color;
    Vector3 velocity;
    float age, size;

    public static readonly Color Normal = new Color(1f, 0.97f, 0.9f), Finisher = new Color(1f, 0.62f, 0.25f),
                                 Critical = new Color(1f, 0.86f, 0.3f), Dodge = new Color(0.6f, 0.88f, 1f);

    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    static Sprite SpriteFor(string text)
    {
        if (cache.TryGetValue(text, out var s) && s != null) return s;
        var glyphs = PixelFont.DrawText(text, Color.white, 0, TextAnchor.MiddleCenter, 1f, out int w, out int h);
        int W = w + 2, H = h + 2;
        var px = new Color32[W * H];
        var edge = new Color32(26, 15, 30, 255);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (glyphs[y * w + x].a == 0) continue;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int i = (y + 1 + dy) * W + x + 1 + dx;
                        if (px[i].a == 0) px[i] = edge;
                    }
            }
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (glyphs[y * w + x].a > 0) px[(y + 1) * W + x + 1] = new Color32(255, 255, 255, 255);
        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        tex.SetPixels32(px);
        tex.Apply();
        s = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 22f);
        cache[text] = s;
        return s;
    }

    public static void Show(Vector3 at, string text, Color color, float size = 1f)
    {
        var go = new GameObject("Popup");
        go.transform.position = at + new Vector3(Random.Range(-0.15f, 0.15f), 0f, 0f);
        var p = go.AddComponent<DamagePopup>();
        p.size = size;
        p.color = color;
        p.velocity = new Vector3(Random.Range(-0.4f, 0.4f), 2.4f, 0f);
        p.sr = go.AddComponent<SpriteRenderer>();
        p.sr.sprite = SpriteFor(text);
        p.sr.sortingOrder = 32002;
        p.sr.color = color;
        go.transform.localScale = Vector3.one * 0.5f * size;
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        age += dt;
        transform.position += velocity * dt;
        velocity *= 1f - Mathf.Min(1f, 4.5f * dt);
        float s = age < 0.09f ? Mathf.Lerp(0.5f, 1.3f, age / 0.09f) : Mathf.Lerp(1.3f, 1f, Mathf.Min(1f, (age - 0.09f) / 0.12f));
        transform.localScale = Vector3.one * s * size;
        float a = age < 0.5f ? 1f : 1f - (age - 0.5f) / 0.35f;
        var c = color; c.a = Mathf.Clamp01(a);
        sr.color = c;
        if (age > 0.85f) Destroy(gameObject);
    }
}
