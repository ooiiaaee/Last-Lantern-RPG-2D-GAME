using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MobSpecial : MonoBehaviour
{
    public enum Kind { None, Leap, Screech, Vanish, Spores, Flare, Charge, Web, Swarm, Volley, BoneThrow }

    public Kind kind;
    public const float Size = 1.35f;
    [SerializeField, HideInInspector] bool setUp;
    [SerializeField, HideInInspector] bool minion;

    public bool Busy { get; private set; }

    EnemyAI ai;
    EnemyHealth hp;
    Rigidbody2D rb;
    SpriteRenderer sr;
    Transform player;
    float nextUse, engagedFor;
    bool summoned;

    void Awake()
    {
        ai = GetComponent<EnemyAI>();
        hp = GetComponent<EnemyHealth>();
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponentInChildren<SpriteRenderer>();
        if (!setUp)
        {
            setUp = true;
            kind = Detect();
            transform.localScale *= Size;
        }
        if (hp != null) hp.OnDied += OnDied;
        nextUse = Time.time + Random.Range(1.5f, 3f);
    }

    Kind Detect()
    {
        string n = ((sr != null && sr.sprite != null ? sr.sprite.name : "") + " " + gameObject.name).ToLowerInvariant();
        if (n.Contains("slime")) return Kind.Leap;
        if (n.Contains("beetle")) return Kind.Charge;
        if (n.Contains("bee") || n.Contains("hornet")) return Kind.Volley;
        if (n.Contains("bat")) return Kind.Screech;
        if (n.Contains("ghost") || n.Contains("wraith")) return Kind.Vanish;
        if (n.Contains("spore") || n.Contains("mushroom")) return Kind.Spores;
        if (n.Contains("wisp")) return Kind.Flare;
        if (n.Contains("spider")) return Kind.Web;
        if (n.Contains("skeleton")) return Kind.BoneThrow;
        if (n.Contains("rat")) return Kind.Swarm;
        return Kind.None;
    }

    static bool Harmless => GameState.Exists && GameState.Instance.HasFlag("curse_lifted");
    bool Dead => hp != null && hp.Health <= 0;

    void Update()
    {
        if (minion || kind == Kind.None || Busy || ai == null || !ai.enabled || Harmless || Dead) return;
        if (player == null) { var p = GameObject.FindWithTag("Player"); if (p == null) return; player = p.transform; }
        if (!ai.Engaged) { engagedFor = 0f; return; }
        engagedFor += Time.deltaTime;
        if (engagedFor < 1.2f || Time.time < nextUse || ai.IsAttacking) return;
        float d = Vector2.Distance(transform.position, player.position);
        if (!InRange(d)) return;
        StartCoroutine(Perform());
    }

    bool InRange(float d)
    {
        switch (kind)
        {
            case Kind.Leap: return d > 1.8f && d < 6f;
            case Kind.Screech: case Kind.Flare: return d < 5f;
            case Kind.Vanish: return d > 1.8f && d < 7f;
            case Kind.Spores: return d < 2.6f;
            case Kind.Charge: return d > 2.2f && d < 7f;
            case Kind.Swarm: return !summoned;
            default: return d > 1.8f && d < 7f;
        }
    }

    IEnumerator Perform()
    {
        Busy = true;
        ai.enabled = false;
        rb.linearVelocity = Vector2.zero;
        switch (kind)
        {
            case Kind.Leap: yield return Leap(); break;
            case Kind.Screech: yield return Telegraph(0.55f); Ring(8, 3.4f, Orb(new Color(0.75f, 0.45f, 1f)), 0f); AudioFx.Play("roar", 1.9f, 0.5f); break;
            case Kind.Vanish: yield return Vanish(); break;
            case Kind.Spores: yield return Telegraph(0.5f); SporeCloud.Spawn(transform.position, 1.6f, 3.5f); AudioFx.Play("break", 0.6f, 0.6f); break;
            case Kind.Flare: yield return Telegraph(0.7f); Ring(10, 4.2f, Orb(new Color(1f, 0.55f, 0.2f)), Random.value * 36f); AudioFx.Play("slam", 1.5f, 0.5f); Shake(0.08f); break;
            case Kind.Charge: yield return Charge(); break;
            case Kind.Web: yield return Telegraph(0.45f); Shoot(WebSprite(), 5f, 0f, 0, 2.5f); AudioFx.Play("knife", 0.6f, 0.6f); break;
            case Kind.Swarm: yield return Swarm(); break;
            case Kind.Volley:
                yield return Telegraph(0.45f);
                foreach (float a in new[] { -18f, 0f, 18f }) Shoot(Stinger(), 6.5f, a, 1, 0f);
                AudioFx.Play("knife", 1.3f, 0.6f);
                break;
            case Kind.BoneThrow:
                yield return Telegraph(0.5f);
                Shoot(Bone(), 5.5f, -6f, 1, 0f, true); AudioFx.Play("swing", 0.8f, 0.6f);
                yield return new WaitForSeconds(0.3f);
                if (!Dead) { Shoot(Bone(), 5.5f, 6f, 1, 0f, true); AudioFx.Play("swing", 0.9f, 0.6f); }
                break;
        }
        if (sr != null) sr.color = Color.white;
        nextUse = Time.time + Random.Range(4.5f, 6.5f);
        if (!Dead) ai.enabled = true;
        Busy = false;
    }

    IEnumerator Telegraph(float time)
    {
        DamagePopup.Show(transform.position + new Vector3(0f, 1.3f, 0f), "!", new Color(1f, 0.35f, 0.3f), 1.2f);
        AudioFx.Play("enemy", 0.6f, 0.8f);
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            if (Dead) yield break;
            rb.linearVelocity = Vector2.zero;
            if (sr != null) sr.color = Color.Lerp(Color.white, new Color(0.8f, 0.4f, 1f), Mathf.PingPong(t * 10f, 1f));
            yield return null;
        }
        if (sr != null) sr.color = Color.white;
    }

    IEnumerator Leap()
    {
        Vector2 from = rb.position;
        Vector2 to = (Vector2)player.position;
        if (Vector2.Distance(from, to) > 5f) to = from + (to - from).normalized * 5f;
        var warn = Warning(to, 1.3f);
        yield return Telegraph(0.65f);
        if (Dead) { Destroy(warn); yield break; }
        AudioFx.Play("swing", 0.5f, 0.7f);
        Vector3 baseScale = transform.localScale;
        for (float t = 0f; t < 0.5f; t += Time.deltaTime)
        {
            float k = t / 0.5f;
            rb.MovePosition(Vector2.Lerp(from, to, k));
            transform.localScale = baseScale * (1f + 0.4f * Mathf.Sin(k * Mathf.PI));
            yield return null;
        }
        transform.localScale = baseScale;
        rb.MovePosition(to);
        Destroy(warn);
        AudioFx.Play("slam", 1.3f, 0.7f);
        Shake(0.12f);
        HurtIfNear(to, 1.3f);
    }

    IEnumerator Vanish()
    {
        yield return Telegraph(0.3f);
        var cols = GetComponents<Collider2D>();
        foreach (var c in cols) c.enabled = false;
        AudioFx.Play("roar", 2.2f, 0.4f);
        for (float t = 0f; t < 0.25f; t += Time.deltaTime) { SetAlpha(1f - 0.85f * t / 0.25f); yield return null; }
        Vector2 from = rb.position;
        Vector2 behind = (Vector2)player.position + ((Vector2)player.position - from).normalized * 1.6f;
        for (float t = 0f; t < 0.45f; t += Time.deltaTime) { rb.MovePosition(Vector2.Lerp(from, behind, t / 0.45f)); yield return null; }
        for (float t = 0f; t < 0.2f; t += Time.deltaTime) { SetAlpha(0.15f + 0.85f * t / 0.2f); yield return null; }
        SetAlpha(1f);
        foreach (var c in cols) c.enabled = true;
        DamagePopup.Show(transform.position + new Vector3(0f, 1.3f, 0f), "!", new Color(1f, 0.35f, 0.3f), 1.2f);
    }

    IEnumerator Charge()
    {
        Vector2 dir = ((Vector2)player.position - rb.position).normalized;
        var lane = Lane(rb.position, dir, 5.5f, 0.7f);
        yield return Telegraph(0.8f);
        Destroy(lane);
        if (Dead) yield break;
        AudioFx.Play("roar", 1.4f, 0.6f);
        bool hit = false;
        for (float t = 0f; t < 0.55f; t += Time.deltaTime)
        {
            rb.linearVelocity = dir * 9f;
            if (!hit && player != null && Vector2.Distance(rb.position, player.position) < 0.85f) hit = HurtIfNear(rb.position, 0.85f);
            yield return new WaitForFixedUpdate();
            if (t > 0.1f && rb.linearVelocity.magnitude < 2f) { Shake(0.1f); AudioFx.Play("stone", 1.2f, 0.6f); break; }
        }
        rb.linearVelocity = Vector2.zero;
        yield return new WaitForSeconds(0.5f);
    }

    IEnumerator Swarm()
    {
        summoned = true;
        yield return Telegraph(0.5f);
        if (Dead) yield break;
        AudioFx.Play("enemy", 1.8f, 0.8f);
        for (int i = 0; i < 2; i++) SpawnMinion(rb.position + new Vector2(i == 0 ? -0.6f : 0.6f, -0.3f), 0.65f);
    }

    void OnDied()
    {
        if (kind != Kind.Leap || minion) return;
        for (int i = 0; i < 2; i++) SpawnMinion((Vector2)transform.position + new Vector2(i == 0 ? -0.45f : 0.45f, 0.1f), 0.6f);
    }

    void SpawnMinion(Vector2 at, float scale)
    {
        var c = Instantiate(gameObject, at, Quaternion.identity);
        c.transform.localScale = transform.localScale * scale;
        var ms = c.GetComponent<MobSpecial>();
        ms.minion = true;
        var eh = c.GetComponent<EnemyHealth>();
        if (eh != null) { eh.ResetHealth(1); eh.goldDrop = 1; eh.potionChance = 0f; eh.appleChance = 0f; }
        var a = c.GetComponent<EnemyAI>();
        if (a != null) a.enabled = true;
        foreach (var col in c.GetComponents<Collider2D>()) col.enabled = true;
        var crb = c.GetComponent<Rigidbody2D>();
        if (crb != null) { crb.bodyType = RigidbodyType2D.Dynamic; crb.linearVelocity = (at - (Vector2)transform.position).normalized * 3f; }
        var csr = c.GetComponentInChildren<SpriteRenderer>();
        if (csr != null) csr.color = Color.white;
    }

    void Ring(int count, float speed, Sprite sprite, float offsetDeg)
    {
        Vector2 c = (Vector2)transform.position + new Vector2(0f, 0.4f);
        for (int i = 0; i < count; i++)
        {
            float a = (offsetDeg + i * 360f / count) * Mathf.Deg2Rad;
            Projectile.Fire(sprite, c, new Vector2(Mathf.Cos(a), Mathf.Sin(a)), speed);
        }
    }

    void Shoot(Sprite sprite, float speed, float angleOffset, int damage, float slow, bool spin = false)
    {
        if (player == null) return;
        Vector2 from = (Vector2)transform.position + new Vector2(0f, 0.4f);
        Vector2 dir = Quaternion.Euler(0f, 0f, angleOffset) * (((Vector2)player.position + new Vector2(0f, 0.4f)) - from).normalized;
        var p = Projectile.Fire(sprite, from, dir, speed, damage);
        p.slowSeconds = slow;
        p.transform.right = dir;
        if (spin) p.gameObject.AddComponent<Spin>();
    }

    bool HurtIfNear(Vector2 at, float radius)
    {
        if (player == null || Vector2.Distance(at, player.position) > radius) return false;
        var pc = player.GetComponent<PlayerCombat>();
        return pc != null && pc.TakeDamage(1, at);
    }

    void SetAlpha(float a)
    {
        if (sr == null) return;
        var c = sr.color; c.a = a; sr.color = c;
    }

    static void Shake(float amount)
    {
        var follow = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
        if (follow != null) follow.Shake(amount, 0.2f);
    }

    static GameObject Warning(Vector2 at, float radius)
    {
        var go = new GameObject("Warning");
        go.transform.position = at;
        go.transform.localScale = new Vector3(radius * 2f, radius * 2f, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = PixelIcons.ExitGlow;
        sr.sortingOrder = 2;
        go.AddComponent<Pulse>().color = new Color(1f, 0.2f, 0.15f, 0.55f);
        return go;
    }

    static GameObject Lane(Vector2 from, Vector2 dir, float length, float width)
    {
        var go = new GameObject("Lane");
        go.transform.position = from;
        go.transform.right = dir;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Pixel();
        sr.sortingOrder = 2;
        go.transform.localScale = new Vector3(length, width, 1f);
        go.AddComponent<Pulse>().color = new Color(1f, 0.2f, 0.15f, 0.35f);
        return go;
    }

    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    static Sprite Make(string key, string[] rows, Dictionary<char, Color> pal, Vector2 pivot)
    {
        if (cache.TryGetValue(key, out var s) && s != null) return s;
        int h = rows.Length, w = rows[0].Length;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                tex.SetPixel(x, y, pal.TryGetValue(rows[h - 1 - y][x], out var c) ? c : new Color(0, 0, 0, 0));
        tex.Apply();
        s = Sprite.Create(tex, new Rect(0, 0, w, h), pivot, 16f);
        cache[key] = s;
        return s;
    }

    static Sprite Pixel() => Make("px", new[] { "W" }, new Dictionary<char, Color> { { 'W', Color.white } }, new Vector2(0f, 0.5f));

    static Sprite Orb(Color c) => Make("orb" + ColorUtility.ToHtmlStringRGB(c), new[]
    {
        "..XX..",
        ".XOOX.",
        "XOWWOX",
        "XOWWOX",
        ".XOOX.",
        "..XX..",
    }, new Dictionary<char, Color> { { 'X', c * 0.55f + new Color(0, 0, 0, 0.45f) }, { 'O', c }, { 'W', Color.Lerp(c, Color.white, 0.75f) } }, new Vector2(0.5f, 0.5f));

    static Sprite WebSprite() => Make("web", new[]
    {
        "W..W..W",
        ".W.W.W.",
        "..WWW..",
        "WWWOWWW",
        "..WWW..",
        ".W.W.W.",
        "W..W..W",
    }, new Dictionary<char, Color> { { 'W', new Color(0.92f, 0.92f, 0.96f) }, { 'O', new Color(0.6f, 0.95f, 0.4f) } }, new Vector2(0.5f, 0.5f));

    static Sprite Stinger() => Make("sting", new[]
    {
        "DD....",
        "DDDDLW",
        "DD....",
    }, new Dictionary<char, Color> { { 'D', new Color(0.12f, 0.08f, 0.06f) }, { 'L', new Color(0.5f, 0.4f, 0.3f) }, { 'W', new Color(0.55f, 1f, 0.3f) } }, new Vector2(0.5f, 0.5f));

    static Sprite Bone() => Make("bone", new[]
    {
        "WW....WW",
        ".WWWWWW.",
        "WW....WW",
    }, new Dictionary<char, Color> { { 'W', new Color(0.86f, 0.8f, 0.66f) } }, new Vector2(0.5f, 0.5f));
}

public class Pulse : MonoBehaviour
{
    public Color color = Color.red;
    SpriteRenderer sr;
    void Awake() => sr = GetComponent<SpriteRenderer>();
    void Update()
    {
        var c = color;
        c.a *= 0.55f + 0.45f * Mathf.Sin(Time.time * 12f);
        sr.color = c;
    }
}

public class Spin : MonoBehaviour
{
    void Update() => transform.Rotate(0f, 0f, 720f * Time.deltaTime);
}

public class SporeCloud : MonoBehaviour
{
    float radius, life, armAt, nextTick;
    SpriteRenderer sr;

    public static void Spawn(Vector2 at, float radius, float seconds)
    {
        var go = new GameObject("SporeCloud");
        go.transform.position = at;
        go.transform.localScale = new Vector3(radius * 2f, radius * 2f, 1f);
        var c = go.AddComponent<SporeCloud>();
        c.radius = radius;
        c.life = seconds;
        c.armAt = Time.time + 0.6f;
        c.sr = go.AddComponent<SpriteRenderer>();
        c.sr.sprite = PixelIcons.ExitGlow;
        c.sr.sortingOrder = 2;
    }

    void Update()
    {
        life -= Time.deltaTime;
        bool armed = Time.time >= armAt;
        float a = Mathf.Clamp01(life / 0.5f) * (armed ? 0.6f + 0.15f * Mathf.Sin(Time.time * 8f) : 0.3f);
        sr.color = new Color(0.55f, 0.95f, 0.35f, a);
        if (Time.frameCount % 7 == 0 && life > 0.3f)
            DamagePopup.Show(transform.position + (Vector3)(Random.insideUnitCircle * radius * new Vector2(1f, 0.5f)), ".", new Color(0.7f, 1f, 0.45f), 0.8f);
        if (life <= 0f) { Destroy(gameObject); return; }
        if (!armed || Time.time < nextTick) return;
        var p = GameObject.FindWithTag("Player");
        if (p == null) return;
        Vector2 d = (Vector2)p.transform.position - (Vector2)transform.position;
        if (d.x * d.x + (d.y * 2f) * (d.y * 2f) > radius * radius) return;
        var pc = p.GetComponent<PlayerCombat>();
        if (pc != null && pc.TakeDamage(1, transform.position)) nextTick = Time.time + 0.9f;
    }
}
