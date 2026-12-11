using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public class DayNight : MonoBehaviour
{
    public const float DayLength = 420f;
    static float clock = 0.18f;
    static float lastTick = -1f;

    public static float Clock { get { Tick(); return clock; } }
    public static bool IsNight { get { float c = Clock; return c >= 0.62f && c < 0.9f; } }
    public static bool NightHere => current != null && IsNight;
    static DayNight current;
    void Awake() => current = this;
    void OnDestroy() { if (current == this) current = null; }

    static void Tick()
    {
        if (lastTick < 0f) { lastTick = Time.unscaledTime; return; }
        float dt = Time.unscaledTime - lastTick;
        lastTick = Time.unscaledTime;
        if (Time.timeScale > 0f) clock = Mathf.Repeat(clock + dt / DayLength, 1f);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded += (s, m) => Attach();
        Attach();
    }

    static void Attach()
    {
        string n = SceneManager.GetActiveScene().name;
        if (n != "Village" && n != "ForestPath") return;
        if (FindFirstObjectByType<DayNight>() != null) return;
        new GameObject("DayNight").AddComponent<DayNight>();
    }

    SpriteRenderer tint;
    readonly System.Collections.Generic.List<SpriteRenderer> lamps = new System.Collections.Generic.List<SpriteRenderer>();
    int phase = -1;
    static Sprite white;

    void Start()
    {
        if (white == null)
        {
            var t = new Texture2D(1, 1); t.SetPixel(0, 0, Color.white); t.Apply();
            white = Sprite.Create(t, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        }
        var go = new GameObject("NightTint");
        go.transform.SetParent(transform, false);
        tint = go.AddComponent<SpriteRenderer>();
        tint.sprite = white;
        tint.sortingOrder = 9400;
        foreach (var tm in FindObjectsByType<Tilemap>(FindObjectsSortMode.None))
        {
            tm.CompressBounds();
            foreach (var c in tm.cellBounds.allPositionsWithin)
            {
                var sp = tm.GetSprite(c);
                if (sp == null) continue;
                string n = sp.name;
                bool post = n == "outdoor_2", lamp = n == "interior_17" || n == "interior_3";
                if (!post && !lamp) continue;
                Vector3 at = tm.GetCellCenterWorld(c) + new Vector3(0f, post ? 0.9f : 0.3f, 0f);
                AddLamp(at, post ? 3.2f : 2f);
            }
        }
    }

    void AddLamp(Vector3 at, float size)
    {
        var go = new GameObject("LampLight");
        go.transform.SetParent(transform, false);
        go.transform.position = at;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = PixelIcons.ExitGlow;
        sr.sortingOrder = 9450;
        float native = sr.sprite != null ? Mathf.Max(0.01f, sr.sprite.bounds.size.x) : 1f;
        go.transform.localScale = Vector3.one * (size / native);
        lamps.Add(sr);
    }

    void LateUpdate()
    {
        float c = Clock;
        Color day = new Color(0, 0, 0, 0), dusk = new Color(0.55f, 0.25f, 0.12f, 0.2f), night = new Color(0.05f, 0.07f, 0.22f, 0.5f), dawn = new Color(0.55f, 0.35f, 0.45f, 0.16f);
        Color col; float light;
        if (c < 0.5f) { col = day; light = 0f; }
        else if (c < 0.6f) { float k = (c - 0.5f) / 0.1f; col = Color.Lerp(day, dusk, Mathf.Min(1f, k * 2f)); if (k > 0.5f) col = Color.Lerp(dusk, night, (k - 0.5f) * 2f); light = Mathf.Clamp01((k - 0.5f) * 2f); }
        else if (c < 0.88f) { col = night; light = 1f; }
        else { float k = (c - 0.88f) / 0.12f; col = Color.Lerp(night, dawn, Mathf.Min(1f, k * 2f)); if (k > 0.5f) col = Color.Lerp(dawn, day, (k - 0.5f) * 2f); light = 1f - Mathf.Clamp01(k * 1.5f); }
        tint.color = col;
        var cam = Camera.main;
        if (cam != null)
        {
            tint.transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);
            float h = cam.orthographicSize * 2.2f;
            tint.transform.localScale = new Vector3(h * cam.aspect * 1.1f, h, 1f);
        }
        float flick = 0.85f + 0.15f * Mathf.Sin(Time.time * 7f) * Mathf.Sin(Time.time * 2.3f);
        foreach (var l in lamps) l.color = new Color(1f, 0.78f, 0.4f, 0.55f * light * flick);

        int p = c < 0.5f ? 0 : c < 0.62f ? 1 : c < 0.9f ? 2 : 3;
        if (p != phase)
        {
            if (phase >= 0 && PrologueHUD.Instance != null)
                PrologueHUD.Instance.ShowCaption(p == 1 ? "The sun is going down." : p == 2 ? "Night falls. The lamps are lit." : p == 3 ? "Dawn is breaking." : "Morning.", 2.5f);
            phase = p;
        }
    }

    public static string SleepyLine(string who)
    {
        string[] lines =
        {
            "*yawn* ...It's late, traveler. The lamps are lit - that's how I know I can sleep.",
            "Out walking at this hour? Mind the shadows past the fence.",
            "Mm? Oh... come and see me in the morning.",
            "Listen - can you hear the frogs? Nights used to sound like this all the time.",
        };
        return lines[Mathf.Abs((who ?? "").GetHashCode()) % lines.Length];
    }
}

public class Weather : MonoBehaviour
{
    enum Kind { Dust, Rain, Snow }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded += (s, m) => Attach();
        Attach();
    }

    static void Attach()
    {
        if (FindFirstObjectByType<Weather>() != null) return;
        switch (SceneManager.GetActiveScene().name)
        {
            case "CursedLand": Make(Kind.Dust, 70, true); break;
            case "Graveyard": Make(Kind.Rain, 90, false); break;
            case "Summit": Make(Kind.Snow, 70, false); break;
            case "Village": if (Random.value < 0.3f) Make(Kind.Rain, 70, true); break;
        }
    }

    static void Make(Kind k, int count, bool gusty)
    {
        var w = new GameObject("Weather").AddComponent<Weather>();
        w.kind = k; w.count = count; w.gusty = gusty;
    }

    Kind kind;
    int count;
    bool gusty;
    Transform[] drops;
    SpriteRenderer[] srs;
    Vector2[] vel;
    float strength = 1f, nextGust, gustUntil, nextBolt;
    SpriteRenderer haze;
    static Sprite px;
    Rect[] rooms;

    public static bool Indoors(Vector2 p, Rect[] rooms)
    {
        foreach (var r in rooms) if (r.Contains(p)) return true;
        return false;
    }

    void Start()
    {
        if (px == null)
        {
            var t = new Texture2D(1, 1); t.SetPixel(0, 0, Color.white); t.Apply();
            px = Sprite.Create(t, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 16f);
        }
        drops = new Transform[count]; srs = new SpriteRenderer[count]; vel = new Vector2[count];
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject("Drop");
            go.transform.SetParent(transform, false);
            drops[i] = go.transform;
            srs[i] = go.AddComponent<SpriteRenderer>();
            srs[i].sprite = px;
            srs[i].sortingOrder = 8600;
            Respawn(i, true);
        }
        if (kind == Kind.Dust)
        {
            var h = new GameObject("DustHaze");
            h.transform.SetParent(transform, false);
            haze = h.AddComponent<SpriteRenderer>();
            haze.sprite = px;
            haze.sortingOrder = 8590;
            haze.color = new Color(0.7f, 0.3f, 0.2f, 0f);
        }
        var list = new System.Collections.Generic.List<Rect>();
        foreach (var d in FindObjectsByType<DoorPortal>(FindObjectsSortMode.None))
            if (d.requireDirection == DoorPortal.Direction.Up && d.destinationUsesBounds)
                list.Add(Rect.MinMaxRect(d.destinationBoundsMin.x, d.destinationBoundsMin.y, d.destinationBoundsMax.x, d.destinationBoundsMax.y));
        rooms = list.ToArray();
        nextGust = Time.time + Random.Range(10f, 25f);
        nextBolt = Time.time + Random.Range(15f, 40f);
    }

    void Respawn(int i, bool anywhere)
    {
        var cam = Camera.main;
        float hh = cam != null ? cam.orthographicSize : 6f, hw = hh * (cam != null ? cam.aspect : 1.78f);
        Vector2 c = cam != null ? (Vector2)cam.transform.position : Vector2.zero;
        Vector2 p;
        switch (kind)
        {
            case Kind.Rain:
                p = c + new Vector2(Random.Range(-hw - 2f, hw), anywhere ? Random.Range(-hh, hh) : hh + 1f);
                vel[i] = new Vector2(2.5f, -16f) * Random.Range(0.85f, 1.15f);
                drops[i].localScale = new Vector3(1f, Random.Range(7f, 11f), 1f);
                drops[i].rotation = Quaternion.Euler(0f, 0f, -9f);
                srs[i].color = new Color(0.7f, 0.8f, 0.95f, 0.45f);
                break;
            case Kind.Snow:
                p = c + new Vector2(Random.Range(-hw, hw), anywhere ? Random.Range(-hh, hh) : hh + 0.5f);
                vel[i] = new Vector2(Random.Range(-0.3f, 0.3f), -Random.Range(0.6f, 1.2f));
                drops[i].localScale = Vector3.one * (Random.value < 0.3f ? 3f : 2f);
                srs[i].color = new Color(1f, 1f, 1f, 0.85f);
                break;
            default:
                p = c + new Vector2(anywhere ? Random.Range(-hw, hw) : -hw - 1f, Random.Range(-hh, hh));
                vel[i] = new Vector2(Random.Range(3f, 6f), Random.Range(-0.4f, 0.4f));
                drops[i].localScale = new Vector3(Random.Range(3f, 7f), 1.5f, 1f);
                srs[i].color = new Color(0.85f, 0.45f, 0.3f, 0.5f);
                break;
        }
        drops[i].position = p;
    }

    void Update()
    {
        var cam = Camera.main;
        if (cam == null) return;
        float hh = cam.orthographicSize, hw = hh * cam.aspect;
        Vector2 c = cam.transform.position;
        bool inside = Indoors(c, rooms);
        if (haze != null) haze.enabled = !inside;

        if (gusty)
        {
            if (Time.time > nextGust) { gustUntil = Time.time + Random.Range(10f, 18f); nextGust = gustUntil + Random.Range(20f, 40f); }
            float target = Time.time < gustUntil ? 1f : (kind == Kind.Dust ? 0.15f : 0f);
            strength = Mathf.MoveTowards(strength, target, Time.deltaTime * 0.4f);
        }
        if (haze != null)
        {
            haze.transform.position = new Vector3(c.x, c.y, 0f);
            haze.transform.localScale = new Vector3(hw * 2.4f * 16f, hh * 2.4f * 16f, 1f);
            haze.color = new Color(0.7f, 0.3f, 0.2f, 0.18f * strength * GameOptions.Flash);
        }
        if (kind == Kind.Rain && !gusty && !inside && Time.time > nextBolt)
        {
            nextBolt = Time.time + Random.Range(25f, 50f);
            if (PrologueHUD.Instance != null) PrologueHUD.Instance.Flash(new Color(0.85f, 0.9f, 1f, 0.25f), 0.35f);
            AudioFx.Play("slam", 0.4f, 0.35f);
        }

        for (int i = 0; i < drops.Length; i++)
        {
            bool on = !inside && i < Mathf.CeilToInt(drops.Length * strength);
            srs[i].enabled = on;
            Vector2 p = (Vector2)drops[i].position + vel[i] * (kind == Kind.Dust ? (0.5f + strength) : 1f) * Time.deltaTime;
            if (kind == Kind.Snow) p.x += Mathf.Sin(Time.time * 1.3f + i) * 0.2f * Time.deltaTime;
            drops[i].position = p;
            if (p.y < c.y - hh - 1f || p.x > c.x + hw + 2f || p.x < c.x - hw - 3f || p.y > c.y + hh + 2f) Respawn(i, false);
        }
    }
}
