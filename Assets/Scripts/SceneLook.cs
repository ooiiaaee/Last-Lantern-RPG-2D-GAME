using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public class SceneLook : MonoBehaviour
{
    class Profile
    {
        public Color ground = Color.white, props = Color.white;
        public float vignette = 0.35f;
        public bool sunPatches;
        public Color sun = new Color(1f, 0.93f, 0.7f, 0.07f);
        public float shadow = 0.5f;
    }

    static Profile For(string scene)
    {
        switch (scene)
        {
            case "ForestPath": return new Profile { ground = new Color(0.96f, 1f, 0.95f), props = new Color(0.97f, 1f, 0.97f), vignette = 0.22f, sunPatches = true };
            case "Village": return new Profile { ground = new Color(1f, 1f, 0.97f), props = new Color(1f, 1f, 0.98f), vignette = 0.18f, sunPatches = true };
            case "HomeYard": return new Profile { ground = new Color(1f, 1f, 0.97f), props = new Color(1f, 1f, 0.98f), vignette = 0.2f, sunPatches = true };
            case "House": return new Profile { ground = new Color(1f, 0.97f, 0.92f), props = new Color(1f, 0.98f, 0.95f), vignette = 0.28f, shadow = 0.5f };
            case "CursedLand": return new Profile { ground = new Color(0.8f, 0.66f, 0.62f), props = new Color(0.88f, 0.78f, 0.76f), vignette = 0.5f, shadow = 0.55f };
            case "Graveyard": return new Profile { ground = new Color(0.88f, 0.92f, 0.98f), props = new Color(0.92f, 0.95f, 1f), vignette = 0.38f, shadow = 0.52f };
            case "Crypt": return new Profile { ground = new Color(0.86f, 0.88f, 0.95f), props = new Color(0.9f, 0.92f, 0.98f), vignette = 0.42f, shadow = 0.55f };
            case "SkyIslands": return new Profile { ground = Color.white, props = Color.white, vignette = 0.15f };
            case "Summit": return new Profile { ground = new Color(0.98f, 0.98f, 1f), props = Color.white, vignette = 0.2f };
            default: return null;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded += (s, m) => Attach();
        Attach();
    }

    static void Attach()
    {
        if (FindFirstObjectByType<SceneLook>() != null) return;
        var p = For(SceneManager.GetActiveScene().name);
        if (p == null) return;
        new GameObject("SceneLook").AddComponent<SceneLook>().profile = p;
    }

    Profile profile;
    Camera cam;
    SpriteRenderer vignette;
    readonly List<(Transform owner, Renderer ownerR, Transform shadow, SpriteRenderer sr, Vector2 offset, bool actor)> shadows = new List<(Transform, Renderer, Transform, SpriteRenderer, Vector2, bool)>();
    readonly HashSet<Transform> shadowed = new HashSet<Transform>();
    readonly List<(Transform t, SpriteRenderer sr, Vector2 vel, float phase)> patches = new List<(Transform, SpriteRenderer, Vector2, float)>();
    float nextScan;

    void Start()
    {
        cam = Camera.main;
        foreach (var tm in FindObjectsByType<Tilemap>(FindObjectsSortMode.None)) tm.color *= profile.ground;
        foreach (var sr in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            if (IsProp(sr)) sr.color *= profile.props;
        Scan();
        BuildVignette();
        if (profile.sunPatches) BuildSunPatches();
    }

    static bool IsActor(Component c) =>
        c.CompareTag("Player") || c.GetComponent<PlayerCombat>() != null || c.GetComponent<EnemyHealth>() != null ||
        c.GetComponent<BruteEnemy>() != null || c.GetComponent<TalkNPC>() != null || c.GetComponent<YSort>() != null;

    static bool InsideActor(Transform t)
    {
        for (var p = t.parent; p != null; p = p.parent) if (IsActor(p)) return true;
        return false;
    }

    static bool IsProp(SpriteRenderer sr)
    {
        if (sr == null || sr.sprite == null || !sr.enabled) return false;
        if (sr.sortingOrder < 4 || sr.sortingOrder > 20000) return false;
        if (IsActor(sr) || InsideActor(sr.transform)) return false;
        if (sr.GetComponentInParent<Canvas>() != null) return false;
        string n = sr.gameObject.name.ToLowerInvariant();
        if (n.Contains("marker") || n.Contains("glow") || n.Contains("arrow") || n.Contains("sparkle") || n.Contains("bubble") || n.Contains("bobber")) return false;
        return sr.sprite.bounds.size.y >= 0.7f;
    }

    void Scan()
    {
        foreach (var root in ActorRoots())
        {
            if (root == null || shadowed.Contains(root) || InsideActor(root)) continue;
            var sr = root.GetComponent<SpriteRenderer>();
            if (sr == null || sr.sprite == null) sr = root.GetComponentInChildren<SpriteRenderer>();
            if (sr == null || sr.sprite == null || sr.GetComponentInParent<Canvas>() != null) continue;
            AddShadow(root, sr, true);
        }
        foreach (var sr in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
        {
            if (sr == null || shadowed.Contains(sr.transform) || !IsProp(sr)) continue;
            AddShadow(sr.transform, sr, false);
        }
    }

    static IEnumerable<Transform> ActorRoots()
    {
        var p = GameObject.FindWithTag("Player");
        if (p != null) yield return p.transform;
        foreach (var c in FindObjectsByType<YSort>(FindObjectsSortMode.None)) yield return c.transform;
        foreach (var c in FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None)) yield return c.transform;
        foreach (var c in FindObjectsByType<BruteEnemy>(FindObjectsSortMode.None)) yield return c.transform;
        foreach (var c in FindObjectsByType<TalkNPC>(FindObjectsSortMode.None)) yield return c.transform;
    }

    void AddShadow(Transform root, SpriteRenderer owner, bool actor)
    {
        shadowed.Add(root);
        var b = owner.bounds;
        if (b.size.x < 0.2f) return;
        if (actor)
        {
            var o = Opaque(owner.sprite);
            if (o.width > 0)
            {
                float ppu = owner.sprite.pixelsPerUnit;
                var r = owner.sprite.rect; var piv = owner.sprite.pivot;
                Vector3 lo = owner.transform.TransformPoint(new Vector3((o.xMin - piv.x) / ppu, (o.yMin - piv.y) / ppu, 0f));
                Vector3 hi = owner.transform.TransformPoint(new Vector3((o.xMax - piv.x) / ppu, (o.yMax - piv.y) / ppu, 0f));
                float minX = Mathf.Min(lo.x, hi.x), maxX = Mathf.Max(lo.x, hi.x);
                b = new Bounds(new Vector3((minX + maxX) * 0.5f, b.center.y, 0f), new Vector3(maxX - minX, b.size.y, 0f));
                b.min = new Vector3(b.min.x, Mathf.Min(lo.y, hi.y), 0f);
            }
        }
        float w = actor ? Mathf.Clamp(b.size.x * 0.95f, 0.5f, 2.6f) : Mathf.Clamp(b.size.x * 0.8f, 0.5f, 5f);
        float h = w * (actor ? 0.32f : 0.3f);
        var go = new GameObject("GroundShadow");
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = ShadowSprite();
        sr.sortingOrder = 3;
        sr.color = new Color(0.05f, 0.03f, 0.08f, profile.shadow * (actor ? 1f : 0.85f));
        go.transform.localScale = new Vector3(w / 2f, h / 0.75f, 1f);
        Vector2 feet = new Vector2(b.center.x, b.min.y) - (Vector2)root.position;
        Vector2 offset = feet + (actor ? new Vector2(0f, h * 0.3f) : new Vector2(w * 0.08f, h * 0.15f));
        go.transform.position = (Vector2)root.position + offset;
        shadows.Add((root, owner, go.transform, sr, offset, actor));
    }

    void BuildVignette()
    {
        if (cam == null || profile.vignette <= 0f) return;
        const int W = 64, H = 36;
        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float u = (x + 0.5f) / W * 2f - 1f, v = (y + 0.5f) / H * 2f - 1f;
                float d = Mathf.Sqrt(u * u * 0.85f + v * v);
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.62f, 1.35f, d));
                tex.SetPixel(x, y, new Color(0.03f, 0.02f, 0.05f, a));
            }
        tex.Apply();
        var go = new GameObject("Vignette");
        vignette = go.AddComponent<SpriteRenderer>();
        vignette.sprite = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), W);
        vignette.sortingOrder = 30000;
        vignette.color = new Color(1f, 1f, 1f, profile.vignette);
    }

    void BuildSunPatches()
    {
        if (cam == null) return;
        const int S = 32;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float u = (x + 0.5f) / S * 2f - 1f, v = (y + 0.5f) / S * 2f - 1f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(1f, 0f, Mathf.Sqrt(u * u + v * v))));
            }
        tex.Apply();
        var sprite = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), S / 4f);
        for (int i = 0; i < 6; i++)
        {
            var go = new GameObject("SunPatch");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 3;
            sr.color = profile.sun;
            go.transform.localScale = new Vector3(Random.Range(0.9f, 1.6f), Random.Range(0.5f, 0.8f), 1f);
            go.transform.position = (Vector2)cam.transform.position + new Vector2(Random.Range(-11f, 11f), Random.Range(-6f, 6f));
            patches.Add((go.transform, sr, new Vector2(Random.Range(0.05f, 0.18f), Random.Range(-0.05f, 0.05f)), Random.value * 6f));
        }
    }

    void LateUpdate()
    {
        if (cam == null) cam = Camera.main;
        if (Time.time >= nextScan) { nextScan = Time.time + 1f; Scan(); }

        for (int i = shadows.Count - 1; i >= 0; i--)
        {
            var s = shadows[i];
            if (s.owner == null) { if (s.shadow != null) Destroy(s.shadow.gameObject); shadowed.Remove(s.owner); shadows.RemoveAt(i); continue; }
            bool on = s.owner.gameObject.activeInHierarchy && s.ownerR.enabled;
            if (s.sr.enabled != on) s.sr.enabled = on;
            if (!on || !s.actor) continue;
            var ownerSr = s.ownerR as SpriteRenderer;
            s.shadow.position = (Vector2)s.owner.position + s.offset;
            if (ownerSr != null && ownerSr.sprite != null)
            {
                var sp = ownerSr.sprite; var o = Opaque(sp);
                if (o.width > 0)
                {
                    float cx = (o.xMin + o.xMax) * 0.5f;
                    if (ownerSr.flipX) cx = sp.rect.width - cx;
                    Vector3 f = ownerSr.transform.TransformPoint(new Vector3((cx - sp.pivot.x) / sp.pixelsPerUnit, (o.yMin - sp.pivot.y) / sp.pixelsPerUnit, 0f));
                    s.shadow.position = new Vector3(f.x, f.y + s.shadow.localScale.y * 0.75f * 0.05f, 0f);
                }
            }
            var c = s.sr.color; c.a = profile.shadow * (ownerSr != null ? ownerSr.color.a : 1f); s.sr.color = c;
        }

        if (cam == null) return;
        float hh = cam.orthographicSize, hw = hh * cam.aspect;
        if (vignette != null)
        {
            vignette.transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);
            vignette.transform.localScale = new Vector3(hw * 2f * 1.04f, hh * 2f * 1.04f / (36f / 64f), 1f);
        }
        for (int i = 0; i < patches.Count; i++)
        {
            var p = patches[i];
            p.t.position += (Vector3)(p.vel * Time.deltaTime);
            var c = profile.sun; c.a *= 0.65f + 0.35f * Mathf.Sin(Time.time * 0.7f + p.phase);
            p.sr.color = c;
            Vector2 d = p.t.position - cam.transform.position;
            if (Mathf.Abs(d.x) > hw + 3f || Mathf.Abs(d.y) > hh + 3f)
                p.t.position = (Vector2)cam.transform.position + new Vector2(-Mathf.Sign(d.x) * (hw + 2f), Random.Range(-hh, hh));
        }
    }

    static readonly Dictionary<Texture2D, Texture2D> readable = new Dictionary<Texture2D, Texture2D>();
    static readonly Dictionary<Sprite, RectInt> opaque = new Dictionary<Sprite, RectInt>();

    static RectInt Opaque(Sprite sp)
    {
        if (sp == null) return default;
        if (opaque.TryGetValue(sp, out var known)) return known;
        var src = sp.texture;
        if (!readable.TryGetValue(src, out var copy))
        {
            var rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            Graphics.Blit(src, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            copy = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0);
            copy.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            readable[src] = copy;
        }
        var r = sp.textureRect;
        int x0 = (int)r.x, y0 = (int)r.y, w = (int)r.width, h = (int)r.height;
        var px = copy.GetPixels32();
        int minX = w, maxX = -1, minY = h, maxY = -1;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (px[(y0 + y) * copy.width + x0 + x].a < 128) continue;
                if (x < minX) minX = x; if (x > maxX) maxX = x;
                if (y < minY) minY = y; if (y > maxY) maxY = y;
            }
        var box = maxX < 0 ? default : new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
        opaque[sp] = box;
        return box;
    }

    static Sprite shadowSprite;

    static Sprite ShadowSprite()
    {
        if (shadowSprite != null) return shadowSprite;
        const int W = 32, H = 12;
        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float u = (x + 0.5f) / W * 2f - 1f, v = (y + 0.5f) / H * 2f - 1f;
                float d = u * u + v * v;
                float a = d < 0.55f ? 1f : d < 1f ? (((x + y) & 1) == 0 ? 1f : 0f) : 0f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        shadowSprite = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 16f);
        return shadowSprite;
    }
}
