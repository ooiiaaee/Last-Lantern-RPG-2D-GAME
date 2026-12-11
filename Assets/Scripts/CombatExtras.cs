using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class Foes
{
    public static List<(Transform t, IDamageable d, bool boss)> Near(Vector2 at, float radius)
    {
        var list = new List<(Transform, IDamageable, bool)>();
        foreach (var e in Object.FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None))
            if (e.Health > 0 && Vector2.Distance(e.transform.position, at) <= radius) list.Add((e.transform, e, false));
        foreach (var b in Object.FindObjectsByType<BruteEnemy>(FindObjectsSortMode.None))
            if (b.aiEnabled && b.Health > 0 && Vector2.Distance(b.transform.position, at) <= radius + 0.8f) list.Add((b.transform, b, true));
        return list;
    }

    static Sprite ring, disc;
    public static Sprite Ring() => ring != null ? ring : ring = Circle(true);
    public static Sprite Disc() => disc != null ? disc : disc = Circle(false);
    static Sprite Circle(bool hollow)
    {
        const int n = 48;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                float a = hollow ? (d > 0.86f && d <= 1f ? 1f : 0f) : (d <= 1f ? Mathf.Round((1f - d * d) * 3f) / 3f * 0.9f + 0.1f : 0f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, d <= 1f ? a : 0f));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
    }

    public static void Pulse(Vector3 at, float radius, Color color, float time = 0.35f)
    {
        var go = new GameObject("Pulse");
        go.transform.position = at;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Ring();
        sr.sortingOrder = 9200;
        sr.color = color;
        go.AddComponent<PulseFx>().Init(radius, time, color);
    }

    class PulseFx : MonoBehaviour
    {
        float r, time, t; Color c; SpriteRenderer sr;
        public void Init(float radius, float duration, Color color) { r = radius; time = duration; c = color; sr = GetComponent<SpriteRenderer>(); }
        void Update()
        {
            t += Time.deltaTime;
            float k = t / time;
            transform.localScale = Vector3.one * r * 2f * Mathf.Lerp(0.2f, 1f, 1f - (1f - k) * (1f - k));
            sr.color = new Color(c.r, c.g, c.b, c.a * (1f - k));
            if (t >= time) Destroy(gameObject);
        }
    }
}

public class Stunned : MonoBehaviour
{
    float until;
    EnemyAI ai; MobSpecial special; Rigidbody2D rb; SpriteRenderer sr; EnemyHealth health;

    public static void Apply(GameObject enemy, float seconds)
    {
        if (enemy == null || enemy.GetComponent<BruteEnemy>() != null) return;
        var s = enemy.GetComponent<Stunned>();
        if (s == null) s = enemy.AddComponent<Stunned>();
        s.until = Mathf.Max(s.until, Time.time + seconds);
        DamagePopup.Show(enemy.transform.position + new Vector3(0f, 0.9f, 0f), "Stunned", DamagePopup.Dodge, 0.8f);
    }

    void Awake()
    {
        ai = GetComponent<EnemyAI>(); special = GetComponent<MobSpecial>(); rb = GetComponent<Rigidbody2D>();
        sr = GetComponentInChildren<SpriteRenderer>(); health = GetComponent<EnemyHealth>();
    }

    void Update()
    {
        if (health != null && health.Health <= 0) { Destroy(this); return; }
        if (Time.time >= until)
        {
            if (ai != null) ai.enabled = true;
            if (special != null) special.enabled = true;
            if (sr != null) sr.color = Color.white;
            Destroy(this);
            return;
        }
        if (ai != null) ai.enabled = false;
        if (special != null) special.enabled = false;
        if (rb != null) rb.linearVelocity = Vector2.zero;
        if (sr != null) sr.color = Color.Lerp(Color.white, new Color(0.6f, 0.8f, 1f), Mathf.PingPong(Time.time * 6f, 1f));
    }
}

public class LanternPowers : MonoBehaviour
{
    public static readonly string[] Names = { "Flare", "Ward", "Beacon" };
    static readonly string[] Needs = { "shrine_lantern_1", "shrine_lantern_2", "shrine_lantern_3" };
    static readonly float[] Cooldowns = { 12f, 20f, 14f };
    static int selected;
    static readonly float[] readyAt = new float[3];

    public static bool Unlocked(int i) => GameState.Exists && (GameState.Instance.HasItem(Needs[i]) || BossRush.Active);
    public static bool AnyUnlocked => Unlocked(0) || Unlocked(1) || Unlocked(2);
    public static int Selected => selected;
    public static float Charge(int i) => Mathf.Clamp01(1f - (readyAt[i] - Time.time) / (Cooldowns[i] * Charms.Cooldown));

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded += (s, m) => Attach();
        Attach();
    }

    static void Attach()
    {
        var p = GameObject.FindWithTag("Player");
        if (p == null) return;
        if (p.GetComponent<LanternPowers>() == null) p.AddComponent<LanternPowers>();
        if (p.GetComponent<ShieldBlock>() == null) p.AddComponent<ShieldBlock>();
        if (p.GetComponent<HymnRegen>() == null) p.AddComponent<HymnRegen>();
    }

    PlayerCombat combat;
    PlayerAnimator anim;
    Rigidbody2D rb;
    Image widgetIcon, widgetFill;
    Text widgetKey;
    GameObject widget;

    void Start()
    {
        combat = GetComponent<PlayerCombat>();
        anim = GetComponentInChildren<PlayerAnimator>();
        rb = GetComponent<Rigidbody2D>();
        if (!Unlocked(selected)) for (int i = 0; i < 3; i++) if (Unlocked(i)) { selected = i; break; }
        BuildWidget();
    }

    Vector2 Dir()
    {
        var mv = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        if (TouchControls.Active && TouchControls.Move != Vector2.zero) mv = TouchControls.Move;
        if (mv.sqrMagnitude > 0.01f) return mv.normalized;
        return anim != null ? anim.Facing : Vector2.down;
    }

    void Update()
    {
        for (int i = 0; i < 3; i++)
            if (Unlocked(i) && !GameState.Instance.HasFlag("power_seen_" + i))
            {
                GameState.Instance.SetFlag("power_seen_" + i);
                selected = i;
                if (PrologueHUD.Instance != null)
                    PrologueHUD.Instance.ShowCaption("The lantern lends you its light - new power: " + Names[i] + (TouchControls.Enabled ? "  (the LIGHT button)" : "  (press Q)"), 4.5f);
            }
        UpdateWidget();
        if (!AnyUnlocked || combat == null || combat.InputLocked || combat.Health <= 0 || PauseMenu.Paused) return;

        bool switchPressed = Input.GetKeyDown(KeyCode.Z) || TouchControls.LightLongPress || (widget != null && widget.activeSelf && Input.GetMouseButtonDown(0) && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)widget.transform, Input.mousePosition, null));
        if (switchPressed)
        {
            for (int k = 1; k <= 3; k++) { int n = (selected + k) % 3; if (Unlocked(n)) { selected = n; break; } }
            AudioFx.Play("menu", 1.2f);
            if (PrologueHUD.Instance != null) PrologueHUD.Instance.ShowCaption("Lantern power: " + Names[selected], 1.2f);
        }
        bool cast = Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.JoystickButton5) || TouchControls.LightDown;
        if (!cast || !Unlocked(selected)) return;
        if (Time.time < readyAt[selected]) { AudioFx.Play("menu", 0.6f, 0.5f); return; }
        readyAt[selected] = Time.time + Cooldowns[selected] * Charms.Cooldown;
        GameState.Instance.AddStat("powers");
        if (selected == 0) Flare();
        else if (selected == 1) StartCoroutine(Ward());
        else StartCoroutine(Beacon());
    }

    void Flare()
    {
        Vector2 at = transform.position + new Vector3(0f, 0.4f, 0f);
        AudioFx.Play("seal", 1.6f, 0.9f);
        if (PrologueHUD.Instance != null) PrologueHUD.Instance.Flash(new Color(1f, 0.95f, 0.75f, 0.35f), 0.3f);
        Foes.Pulse(at, 3.2f, new Color(1f, 0.85f, 0.45f, 0.9f), 0.4f);
        Foes.Pulse(at, 2.2f, new Color(1f, 1f, 0.9f, 0.6f), 0.3f);
        foreach (var f in Foes.Near(at, 3.2f))
        {
            f.d.TakeHit(2, ((Vector2)f.t.position - at).normalized);
            if (!f.boss) Stunned.Apply(f.t.gameObject, 2f);
        }
    }

    IEnumerator Ward()
    {
        AudioFx.Play("potion", 0.8f, 0.8f);
        var bubble = new GameObject("Ward");
        bubble.transform.SetParent(transform, false);
        bubble.transform.localPosition = new Vector3(0f, 0.45f, 0f);
        var sr = bubble.AddComponent<SpriteRenderer>();
        sr.sprite = Foes.Disc();
        sr.sortingOrder = 9100;
        bool mine = !combat.Invulnerable;
        combat.Invulnerable = true;
        for (float t = 0f; t < 3.5f; t += Time.deltaTime)
        {
            float k = t / 3.5f;
            bubble.transform.localScale = Vector3.one * (1.9f + 0.1f * Mathf.Sin(t * 8f));
            sr.color = new Color(0.65f, 0.85f, 1f, (k > 0.75f ? (Mathf.PingPong(t * 10f, 1f) > 0.5f ? 0.35f : 0.1f) : 0.3f));
            foreach (var p in FindObjectsByType<Projectile>(FindObjectsSortMode.None))
                if (Vector2.Distance(p.transform.position, bubble.transform.position) < 1.1f) { Debris.Burst(p.transform.position, new Color(0.7f, 0.85f, 1f), 4); Destroy(p.gameObject); }
            yield return null;
        }
        if (mine && combat != null) combat.Invulnerable = false;
        Destroy(bubble);
    }

    IEnumerator Beacon()
    {
        Vector2 dir = Dir();
        AudioFx.Play("swing", 0.6f, 1f);
        bool mine = !combat.Invulnerable;
        combat.Invulnerable = true;
        PlayerLock.Set(true);
        Vector2 from = rb.position;
        float dist = 4.5f, lastFire = 0f;
        foreach (var h in Physics2D.RaycastAll(from + new Vector2(0f, 0.2f), dir, dist))
            if (!h.collider.isTrigger && h.rigidbody != rb && h.collider.GetComponent<EnemyHealth>() == null && h.collider.GetComponent<BruteEnemy>() == null) { dist = Mathf.Max(0f, h.distance - 0.4f); break; }
        for (float t = 0f; t < 0.2f; t += Time.deltaTime)
        {
            float k = t / 0.2f;
            rb.MovePosition(from + dir * dist * k);
            if (dist * k - lastFire >= 0.5f) { lastFire = dist * k; FireTrail.Make(from + dir * lastFire); }
            yield return null;
        }
        rb.MovePosition(from + dir * dist);
        FireTrail.Make(from + dir * dist);
        PlayerLock.Set(false);
        yield return new WaitForSeconds(0.15f);
        if (mine && combat != null) combat.Invulnerable = false;
    }

    void BuildWidget()
    {
        var canvasGo = new GameObject("LanternPowerUI", typeof(Canvas), typeof(CanvasScaler));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 85;
        var sc = canvasGo.GetComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;

        Image Img(Transform parent, string name, Color c)
        {
            var img = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            img.transform.SetParent(parent, false);
            img.color = c; img.raycastTarget = false;
            return img;
        }

        var bg = Img(canvasGo.transform, "Power", Color.white);
        bg.sprite = PixelIcons.DialogPanel; bg.type = Image.Type.Sliced;
        widget = bg.gameObject;
        widgetFrame = bg;
        var rt = bg.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0f);
        rt.anchoredPosition = new Vector2(-40f, 40f);
        rt.sizeDelta = new Vector2(112f, 112f);

        widgetIcon = Img(bg.transform, "Icon", Color.white);
        widgetIcon.rectTransform.sizeDelta = new Vector2(63f, 63f);

        widgetFill = Img(bg.transform, "Recharge", new Color(0.05f, 0.03f, 0.08f, 0.72f));
        var frt = widgetFill.rectTransform;
        frt.anchorMin = frt.anchorMax = new Vector2(0.5f, 0.5f);
        frt.pivot = new Vector2(0.5f, 0f);

        var badge = Img(bg.transform, "KeyBadge", new Color(0.93f, 0.78f, 0.45f, 1f));
        var brt = badge.rectTransform;
        brt.anchorMin = brt.anchorMax = new Vector2(0f, 1f);
        brt.anchoredPosition = new Vector2(10f, -10f);
        brt.sizeDelta = new Vector2(36f, 36f);
        var keyGo = new GameObject("Key", typeof(RectTransform), typeof(Text));
        keyGo.transform.SetParent(badge.transform, false);
        keyGo.AddComponent<PixelTextView>();
        var key = keyGo.GetComponent<Text>();
        key.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        key.fontSize = 24; key.alignment = TextAnchor.MiddleCenter; key.color = new Color(0.16f, 0.1f, 0.06f, 1f);
        key.horizontalOverflow = HorizontalWrapMode.Overflow;
        key.text = "Q";
        key.rectTransform.sizeDelta = new Vector2(36f, 36f);

        var nameGo = new GameObject("Name", typeof(RectTransform), typeof(Text), typeof(Shadow));
        nameGo.transform.SetParent(bg.transform, false);
        nameGo.AddComponent<PixelTextView>();
        widgetKey = nameGo.GetComponent<Text>();
        widgetKey.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        widgetKey.fontSize = 24; widgetKey.alignment = TextAnchor.LowerCenter; widgetKey.color = new Color(0.94f, 0.91f, 0.84f, 1f);
        widgetKey.horizontalOverflow = HorizontalWrapMode.Overflow;
        nameGo.GetComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.8f);
        var nrt = widgetKey.rectTransform;
        nrt.anchorMin = nrt.anchorMax = new Vector2(0.5f, 1f);
        nrt.pivot = new Vector2(0.5f, 0f);
        nrt.anchoredPosition = new Vector2(0f, 8f);
        nrt.sizeDelta = new Vector2(240f, 30f);
    }

    Image widgetFrame;

    void UpdateWidget()
    {
        if (widget == null) return;
        var hud = PrologueHUD.Instance;
        bool show = AnyUnlocked && !TouchControls.Enabled && !(hud != null && (hud.DialogueOpen || hud.InCutscene())) && !GameMenuUI.MenuOpen;
        widget.SetActive(show);
        if (!show) return;
        widgetIcon.sprite = PowerIcon(selected);
        float c = Charge(selected);
        bool ready = c >= 1f;
        widgetFill.enabled = !ready;
        widgetFill.rectTransform.sizeDelta = new Vector2(63f, 63f * (1f - c));
        widgetFill.rectTransform.anchoredPosition = new Vector2(0f, -31.5f + 63f * c);
        widgetIcon.color = ready ? Color.white : new Color(0.75f, 0.75f, 0.8f, 1f);
        float glow = ready ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f) : 0f;
        widgetFrame.color = Color.Lerp(Color.white, new Color(1f, 0.85f, 0.55f, 1f), glow * 0.6f);
        widgetKey.text = Names[selected] + (CountUnlocked() > 1 ? "   Z: switch" : "");
    }

    static int CountUnlocked() { int n = 0; for (int i = 0; i < 3; i++) if (Unlocked(i)) n++; return n; }

    static readonly Sprite[] icons = new Sprite[3];
    public static Sprite PowerIcon(int i)
    {
        if (icons[i] != null) return icons[i];
        string[][] art =
        {
            new[] { "....X....", ".X..X..X.", "..X.X.X..", "...XXX...", "XXXXWXXXX", "...XXX...", "..X.X.X..", ".X..X..X.", "....X...." },
            new[] { "..XXXXX..", ".X.....X.", "X..WWW..X", "X.W...W.X", "X.W.X.W.X", "X.W...W.X", "X..WWW..X", ".X.....X.", "..XXXXX.." },
            new[] { "....X....", "...XWX...", "...XWX...", "..XWWWX..", "..XWWWX..", ".XWWXWWX.", ".XWX.XWX.", "XWX...XWX", "XX.....XX" },
        };
        var rows = art[i];
        var tex = new Texture2D(9, 9, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        Color gold = new Color(1f, 0.78f, 0.35f), white = new Color(1f, 0.96f, 0.85f);
        if (i == 1) gold = new Color(0.6f, 0.85f, 1f);
        if (i == 2) gold = new Color(1f, 0.5f, 0.2f);
        for (int y = 0; y < 9; y++)
            for (int x = 0; x < 9; x++)
            {
                char ch = rows[8 - y][x];
                tex.SetPixel(x, y, ch == 'X' ? gold : ch == 'W' ? white : new Color(0, 0, 0, 0));
            }
        tex.Apply();
        return icons[i] = Sprite.Create(tex, new Rect(0, 0, 9, 9), new Vector2(0.5f, 0.5f), 9f);
    }
}

public class FireTrail : MonoBehaviour
{
    float life = 3f, nextTick;
    SpriteRenderer sr;

    public static void Make(Vector2 at)
    {
        var go = new GameObject("Fire");
        go.transform.position = at;
        go.AddComponent<FireTrail>();
    }

    void Start()
    {
        sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = LanternPowers.PowerIcon(2);
        sr.sortingOrder = 4;
        transform.localScale = Vector3.one * 0.8f;
    }

    void Update()
    {
        life -= Time.deltaTime;
        float f = 0.8f + 0.2f * Mathf.Sin(Time.time * 18f + transform.position.x * 3f);
        sr.color = new Color(1f, 0.7f + 0.3f * f, 0.5f, Mathf.Clamp01(life / 0.6f));
        transform.localScale = new Vector3(0.8f, 0.8f * f, 1f);
        if (Time.time >= nextTick)
        {
            nextTick = Time.time + 0.5f;
            foreach (var e in Foes.Near(transform.position, 0.7f)) e.d.TakeHit(1, Vector2.up);
        }
        if (life <= 0f) Destroy(gameObject);
    }
}

public class ShieldBlock : MonoBehaviour
{
    PlayerCombat combat;
    PlayerMovement move;
    PlayerAnimator anim;
    Stamina stamina;
    SpriteRenderer shield;
    float raisedAt = -10f;
    bool raised;

    public static bool Holding => Input.GetKey(KeyCode.C) || Input.GetKey(KeyCode.JoystickButton9) || TouchControls.BlockHeld;

    void Start()
    {
        combat = GetComponent<PlayerCombat>();
        move = GetComponent<PlayerMovement>();
        anim = GetComponentInChildren<PlayerAnimator>();
        stamina = GetComponent<Stamina>();
        var go = new GameObject("ShieldUp");
        go.transform.SetParent(transform, false);
        shield = go.AddComponent<SpriteRenderer>();
        shield.sprite = ShieldSprite();
        shield.sortingOrder = 8000;
        shield.enabled = false;
        PlayerCombat.BlockHook = TryBlock;
    }

    void OnDestroy() { if (PlayerCombat.BlockHook == (System.Func<PlayerCombat, Vector2, bool>)TryBlock) PlayerCombat.BlockHook = null; }

    bool CanBlock => GameState.Exists && GameState.Instance.hasShield && combat != null && !combat.InputLocked && combat.Health > 0 && !combat.IsRolling;

    void Update()
    {
        bool want = CanBlock && Holding;
        if (want && !raised) raisedAt = Time.time;
        raised = want;
        shield.enabled = raised;
        if (!raised) return;
        if (move != null) move.Slow(0.4f, 0.1f);
        Vector2 f = anim != null ? anim.Facing : Vector2.down;
        shield.transform.localPosition = new Vector3(f.x * 0.42f, 0.42f + f.y * 0.3f, f.y > 0.5f ? 0.01f : -0.01f);
        shield.sortingOrder = f.y > 0.5f ? -1 : 8000;
    }

    bool TryBlock(PlayerCombat pc, Vector2 source)
    {
        if (!raised) return false;
        Vector2 f = anim != null ? anim.Facing : Vector2.down;
        Vector2 to = (source - (Vector2)transform.position).normalized;
        if (Vector2.Dot(f, to) < 0.1f) return false;
        bool parry = Time.time - raisedAt < 0.22f;
        Vector2 at = (Vector2)transform.position + new Vector2(0f, 0.5f) + f * 0.4f;
        var cam = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
        if (parry)
        {
            AudioFx.Play("click", 1.4f, 1f);
            AudioFx.Play("seal", 1.8f, 0.5f);
            Foes.Pulse(at, 1.2f, new Color(1f, 0.95f, 0.7f, 1f), 0.25f);
            DamagePopup.Show(at + new Vector2(0f, 0.4f), "Parry!", DamagePopup.Critical, 1.3f);
            if (cam != null) cam.Shake(0.1f, 0.12f);
            foreach (var e in Foes.Near(source, 1.8f))
            {
                if (e.boss) e.d.TakeHit(3, -to);
                else Stunned.Apply(e.t.gameObject, 1.6f);
            }
            pc.GrantCrit();
            GameState.Instance.AddStat("parries");
            return true;
        }
        if (stamina != null && !stamina.TrySpend(12f))
        {
            DamagePopup.Show(at, "Guard broken", DamagePopup.Finisher, 0.9f);
            raisedAt = -10f;
            return false;
        }
        AudioFx.Play("hit", 1.5f, 0.6f);
        Debris.Burst(at, new Color(0.7f, 0.5f, 0.3f), 4);
        DamagePopup.Show(at + new Vector2(0f, 0.3f), "Blocked", DamagePopup.Normal, 0.8f);
        if (cam != null) cam.Shake(0.05f, 0.08f);
        return true;
    }

    static Sprite sprite;
    static Sprite ShieldSprite()
    {
        if (sprite != null) return sprite;
        string[] rows = { ".XXXXXX.", "XBBABBBX", "XBBABBBX", "XAAAAAAX", "XBBABBBX", "XBBABBBX", ".XBABBX.", "..XXXX.." };
        var tex = new Texture2D(8, 8, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        for (int y = 0; y < 8; y++)
            for (int x = 0; x < 8; x++)
            {
                char c = rows[7 - y][x];
                tex.SetPixel(x, y, c == 'X' ? new Color(0.18f, 0.12f, 0.08f) : c == 'A' ? new Color(0.62f, 0.62f, 0.66f) : c == 'B' ? new Color(0.6f, 0.4f, 0.22f) : new Color(0, 0, 0, 0));
            }
        tex.Apply();
        return sprite = Sprite.Create(tex, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 16f);
    }
}

public class HymnRegen : MonoBehaviour
{
    PlayerCombat combat;
    float timer;
    void Start() => combat = GetComponent<PlayerCombat>();
    void Update()
    {
        if (combat == null || !Charms.Regen || combat.Health <= 0 || combat.Health >= combat.maxHealth) { timer = 0f; return; }
        if (Foes.Near(transform.position, 6f).Count > 0) { timer = 0f; return; }
        timer += Time.deltaTime;
        if (timer < 25f) return;
        timer = 0f;
        combat.Heal(1);
        DamagePopup.Show(transform.position + new Vector3(0f, 1f, 0f), "+1", new Color(0.6f, 1f, 0.6f), 0.9f);
    }
}

public class EliteMob : MonoBehaviour
{
    EnemyHealth health;
    SpriteRenderer glow;
    bool announced;

    public static void Roll(GameObject mob)
    {
        if (!GameState.Exists || !GameState.Instance.HasFlag("prologue_done") || mob.GetComponent<EnemyHealth>() == null) return;
        if (SceneManager.GetActiveScene().name == "Village" && !GameState.Instance.HasFlag("lantern_quest")) return;
        float chance = GameState.Instance.HasFlag("ngplus") ? 0.18f : 0.085f;
        if (Random.value < chance) mob.AddComponent<EliteMob>();
    }

    IEnumerator Start()
    {
        health = GetComponent<EnemyHealth>();
        yield return null;
        if (health == null || health.Health <= 0) yield break;
        health.ResetHealth(health.maxHealth * 3);
        health.goldDrop *= 3;
        transform.localScale *= 1.2f;
        var g = new GameObject("EliteGlow");
        g.transform.SetParent(transform, false);
        g.transform.localPosition = new Vector3(0f, 0.4f, 0f);
        glow = g.AddComponent<SpriteRenderer>();
        glow.sprite = Foes.Disc();
        var body = GetComponentInChildren<SpriteRenderer>();
        glow.sortingLayerID = body != null ? body.sortingLayerID : 0;
        glow.sortingOrder = body != null ? body.sortingOrder - 1 : 0;
        health.OnDied += Reward;
    }

    void Update()
    {
        if (glow != null)
        {
            float p = 0.5f + 0.5f * Mathf.Sin(Time.time * 4f);
            glow.color = new Color(1f, 0.78f, 0.3f, 0.25f + 0.2f * p);
            glow.transform.localScale = Vector3.one * (1.6f + 0.2f * p);
        }
        if (!announced)
        {
            var player = GameObject.FindWithTag("Player");
            if (player != null && Vector2.Distance(player.transform.position, transform.position) < 6f)
            {
                announced = true;
                DamagePopup.Show(transform.position + new Vector3(0f, 1.2f, 0f), "Elite!", DamagePopup.Critical, 1.2f);
            }
        }
    }

    void Reward()
    {
        Vector3 at = transform.position + new Vector3(0f, 0.2f, 0f);
        string charm = Random.value < 0.5f ? Charms.Missing("charm_magnet", "charm_feather", "charm_fang", "charm_pebble") : null;
        if (charm != null) Charms.Drop(at, charm);
        else ItemPickup.Spawn(at + new Vector3(0.4f, 0f, 0f), ItemPickup.Kind.Potion, 1, new[] { GameMenuUI.Icon("potion") });
    }
}
