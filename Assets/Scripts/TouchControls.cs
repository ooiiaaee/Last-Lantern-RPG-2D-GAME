using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(-600)]
public class TouchControls : MonoBehaviour
{
    public static bool Enabled => Application.isMobilePlatform || (Application.isEditor && PlayerPrefs.GetInt("touch_test", 0) == 1);
    public static bool Active { get; private set; }
    public static Vector2 Move { get; private set; }
    public static bool AttackDown { get; private set; }
    public static bool AttackHeld { get; private set; }
    public static bool RollDown { get; private set; }
    public static bool UseDown { get; private set; }
    public static bool RunHeld { get; private set; }
    public static bool PauseDown { get; private set; }
    public static bool InteractDown { get; private set; }
    public static bool LightDown { get; private set; }
    public static bool LightLongPress { get; private set; }
    public static bool BlockHeld { get; private set; }
    public static bool PointerOnControls { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded += (s, m) => Attach();
        Attach();
    }

    static void Attach()
    {
        if (SceneManager.GetActiveScene().name == "MainMenu") return;
        if (FindFirstObjectByType<TouchControls>() != null) return;
        new GameObject("TouchControls").AddComponent<TouchControls>();
    }

    static readonly (string, string)[] Rewrites =
    {
        ("Left-click moves a stack   -   right-click moves one", "Tap a stack to move it"),
        ("<color=#F2C462>Left-click</color> when you're ready.", "<color=#F2C462>Tap</color> when you're ready."),
        ("<color=#F2C462>Left-click</color> to keep talking.", "<color=#F2C462>Tap</color> to keep talking."),
        ("Run with <color=#F2C462>SHIFT</color>, then attack to dash-strike.", "Hold <color=#F2C462>RUN</color>, then tap ATTACK to dash-strike."),
        ("hold Shift to run, then attack.", "hold RUN, then tap ATTACK."),
        ("Right-click out in the world to throw", "Tap USE to throw"),
        ("Hold it on the hotbar, then left-click to swing", "Pick it on the hotbar, then tap ATTACK to swing"),
        ("Hold food on the hotbar and <color=#F2C462>right-click</color> to eat it.", "Pick food on the hotbar and tap <color=#F2C462>USE</color> to eat it."),
        ("Eat it when you're hurt - right-click with it in hand.", "Eat it when you're hurt - pick it on the hotbar and tap USE."),
        ("Press H to drink one when you're hurt.", "Pick it on the hotbar and tap USE to drink one when you're hurt."),
        ("Press TAB to open your inventory", "Tap the ! button to open your bag"),
        ("  (short range, low damage)", ""),
        ("Hold C to block", "Hold BLOCK to block"),
        ("Hover over an item to see what it is.", "Tap an item to see what it is."),
        ("Click one to pick it up, then click a slot to move it there.", "Tap it again, then tap a slot, to move it there."),
        ("hold C to block", "hold BLOCK to block"),
        ("Your old chest! Walk up to it and press <color=#F2C462>E</color> to open it.", "Your old chest! Walk up to it and tap the <color=#F2C462>big button</color> - it opens things when you're close."),
        ("Press <color=#F2C462>TAB</color> to look in your bag. Press it again to close.", "Tap the <color=#F2C462>!</color> button (top-right) to look in your bag. Tap it again to close."),
        ("Press <color=#F2C462>SPACE</color> to roll out of the way.", "Tap <color=#F2C462>ROLL</color> to roll out of the way."),
        ("Press SPACE to dodge-roll through its attack", "Tap ROLL to dodge through its attack"),
        ("   [E]", ""),
        ("Low on hearts? Press <color=#F2C462>H</color> to drink a potion.", "Low on hearts? Pick a potion on the hotbar and tap <color=#F2C462>USE</color>."),
        ("Press <color=#F2C462>1</color>-<color=#F2C462>0</color> or <color=#F2C462>scroll</color> to change what you hold.", "Tap a slot on the <color=#F2C462>hotbar</color> to change what you hold."),
    };

    public static string Adapt(string text)
    {
        if (!Enabled || string.IsNullOrEmpty(text)) return text;
        string s = text;

        foreach (var (pc, phone) in Rewrites)
            if (s.Contains(pc)) s = s.Replace(pc, phone);

        const string Tag = @"(?:<color=[^>]*>)?";
        s = Regex.Replace(s, @"WASD\s*/\s*Arrows to move", "Use the joystick to move");
        s = Regex.Replace(s, @"W A S D|WASD", "the joystick");
        s = Regex.Replace(s, @"(Press\s+)?J\s*(/|or)\s*Left\s*Click", "Tap ATTACK", RegexOptions.IgnoreCase);
        s = Regex.Replace(s, @"\s*\(or K\)", "");
        s = Regex.Replace(s, @"\b(hold)((?:</color>)?\s+)left[- ]click", "$1$2ATTACK", RegexOptions.IgnoreCase);
        s = Regex.Replace(s, @"(^|[.!?]\s+)(" + Tag + @")left[- ]click", "$1$2Tap ATTACK", RegexOptions.IgnoreCase);
        s = Regex.Replace(s, @"left[- ]click", "tap ATTACK", RegexOptions.IgnoreCase);
        s = Regex.Replace(s, @"(^|[.!?]\s+)(" + Tag + @")right[- ]click", "$1$2Tap USE", RegexOptions.IgnoreCase);
        s = Regex.Replace(s, @"right[- ]click", "tap USE", RegexOptions.IgnoreCase);
        s = Regex.Replace(s, @"\bPress(\s+" + Tag + @")(TAB|Tab)\b", "Tap$1the ! button");
        s = Regex.Replace(s, @"\bpress(\s+" + Tag + @")(TAB|Tab)\b", "tap$1the ! button");
        s = Regex.Replace(s, @"\b(TAB|Tab)\b", "the ! button");
        s = Regex.Replace(s, @"\bShift\b|\bSHIFT\b", "RUN");
        s = Regex.Replace(s, @"\bPress H\b", "Tap USE");
        s = Regex.Replace(s, @"\bpress H\b", "tap USE");
        s = Regex.Replace(s, @"\bPress E\b", "Tap");
        s = Regex.Replace(s, @"\bpress E\b", "tap");
        s = Regex.Replace(s, @"(toward|at) the mouse", "the way you're facing");
        s = Regex.Replace(s, @"\b([Pp])ress(\s+" + Tag + @")(SPACE|Space)\b", m => (m.Groups[1].Value == "P" ? "Tap" : "tap") + m.Groups[2].Value + "ROLL");
        s = Regex.Replace(s, @"\b([Pp])ress\s+(?:<color=[^>]*>)?E(?:</color>)?\b", m => m.Groups[1].Value == "P" ? "Tap" : "tap");
        s = Regex.Replace(s, @"\s*\[[A-Z]\]", "");
        return s;
    }

    class Btn
    {
        public string name;
        public RectTransform rt;
        public Image bg, icon;
        public int finger = int.MinValue;
        public bool down;
        public float radius;
    }

    readonly List<Btn> buttons = new List<Btn>();
    Btn attack, roll, run, use, pause, light, block;
    float lightPressedAt; bool lightLongFired;
    RectTransform safe, stickBase, stickKnob;
    CanvasGroup group;
    Canvas canvas;
    int stickFinger = int.MinValue;
    Vector2 stickOrigin, stickHome;
    const float StickRadius = 110f;

    void Awake()
    {
        Build();
    }

    void Build()
    {
        var go = new GameObject("TouchCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
        go.transform.SetParent(transform, false);
        canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 300;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        group = go.GetComponent<CanvasGroup>();
        group.blocksRaycasts = false; group.interactable = false;

        safe = new GameObject("SafeArea", typeof(RectTransform)).GetComponent<RectTransform>();
        safe.SetParent(go.transform, false);
        ApplySafeArea();

        stickBase = Circle("StickBase", Ring(), new Vector2(0f, 0f), new Vector2(0f, 0f), 260f, new Color(1f, 1f, 1f, 0.28f));
        stickKnob = Circle("StickKnob", Disc(), new Vector2(0f, 0f), new Vector2(0f, 0f), 120f, new Color(1f, 1f, 1f, 0.45f));
        stickKnob.SetParent(stickBase, false);
        stickKnob.anchorMin = stickKnob.anchorMax = new Vector2(0.5f, 0.5f);
        stickKnob.anchoredPosition = Vector2.zero;
        stickHome = new Vector2(250f, 250f);
        stickBase.anchoredPosition = stickHome;

        swordIcon = Icon(SwordRows);
        talkIcon = Icon(TalkRows);
        attack = Button("ATTACK", swordIcon, new Vector2(1f, 0f), new Vector2(-190f, 190f), 210f);
        roll = Button("ROLL", Icon(RollRows), new Vector2(1f, 0f), new Vector2(-420f, 120f), 140f);
        run = Button("RUN", Icon(RunRows), new Vector2(1f, 0f), new Vector2(-400f, 330f), 125f);
        use = Button("USE", Icon(UseRows), new Vector2(1f, 0f), new Vector2(-170f, 430f), 125f);
        pause = Button("PAUSE", Icon(PauseRows), new Vector2(0f, 1f), new Vector2(70f, -160f), 90f);
        light = Button("LIGHT", LanternPowers.PowerIcon(0), new Vector2(1f, 0f), new Vector2(-615f, 300f), 120f);
        block = Button("BLOCK", Icon(ShieldRows), new Vector2(1f, 0f), new Vector2(-640f, 105f), 125f);
    }

    void ApplySafeArea()
    {
        var r = Screen.safeArea;
        float w = Mathf.Max(1, Screen.width), h = Mathf.Max(1, Screen.height);
        safe.anchorMin = new Vector2(r.xMin / w, r.yMin / h);
        safe.anchorMax = new Vector2(r.xMax / w, r.yMax / h);
        safe.offsetMin = safe.offsetMax = Vector2.zero;
    }

    RectTransform Circle(string name, Sprite sprite, Vector2 anchor, Vector2 pos, float size, Color color)
    {
        var img = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        img.transform.SetParent(safe, false);
        img.sprite = sprite; img.color = color; img.raycastTarget = false;
        var rt = (RectTransform)img.transform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(size, size);
        return rt;
    }

    Btn Button(string name, Sprite icon, Vector2 anchor, Vector2 pos, float size)
    {
        var b = new Btn { name = name, radius = size * 0.5f };
        b.rt = Circle(name, Disc(), anchor, pos, size, new Color(0.08f, 0.06f, 0.12f, 0.5f));
        b.bg = b.rt.GetComponent<Image>();
        var ring = Circle(name + "Ring", Ring(), anchor, pos, size, new Color(0.95f, 0.9f, 0.78f, 0.55f));
        ring.SetParent(b.rt, false);
        ring.anchorMin = ring.anchorMax = new Vector2(0.5f, 0.5f); ring.anchoredPosition = Vector2.zero;
        b.icon = new GameObject("Icon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        b.icon.transform.SetParent(b.rt, false);
        b.icon.sprite = icon; b.icon.raycastTarget = false;
        var irt = (RectTransform)b.icon.transform;
        irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 0.5f);
        irt.sizeDelta = Vector2.one * size * 0.5f;
        buttons.Add(b);
        return b;
    }

    struct Finger { public int id; public Vector2 pos; public TouchPhase phase; }
    readonly List<Finger> fingers = new List<Finger>();

    void Gather()
    {
        fingers.Clear();
        for (int i = 0; i < Input.touchCount; i++)
        {
            var t = Input.GetTouch(i);
            fingers.Add(new Finger { id = t.fingerId, pos = t.position, phase = t.phase });
        }
        if (Input.touchCount == 0 && Application.isEditor)
        {
            if (Input.GetMouseButtonDown(0)) fingers.Add(new Finger { id = -1, pos = Input.mousePosition, phase = TouchPhase.Began });
            else if (Input.GetMouseButton(0)) fingers.Add(new Finger { id = -1, pos = Input.mousePosition, phase = TouchPhase.Moved });
            else if (Input.GetMouseButtonUp(0)) fingers.Add(new Finger { id = -1, pos = Input.mousePosition, phase = TouchPhase.Ended });
        }
    }

    bool ShouldShow()
    {
        if (!Enabled || PauseMenu.Paused || ChestUI.IsOpen) return false;
        var hud = PrologueHUD.Instance;
        if (hud != null && (hud.DialogueOpen || hud.InCutscene())) return false;
        if (GameMenuUI.MenuOpen) return false;
        var p = GameObject.FindWithTag("Player");
        var pc = p != null ? p.GetComponent<PlayerCombat>() : null;
        return pc == null || pc.Health > 0;
    }

    void Update()
    {
        if (Application.isEditor && Input.GetKeyDown(KeyCode.F9))
        {
            PlayerPrefs.SetInt("touch_test", Enabled ? 0 : 1);
            if (PrologueHUD.Instance != null) PrologueHUD.Instance.ShowCaption(Enabled ? "Touch controls: on (F9)" : "Touch controls: off (F9)", 1.5f);
        }

        AttackDown = RollDown = UseDown = PauseDown = InteractDown = LightDown = LightLongPress = false;
        if (light != null) { light.rt.gameObject.SetActive(LanternPowers.AnyUnlocked); light.icon.sprite = LanternPowers.PowerIcon(LanternPowers.Selected); }
        if (block != null) block.rt.gameObject.SetActive(GameState.Exists && GameState.Instance.hasShield);
        foreach (var b in buttons) b.down = false;
        bool show = ShouldShow();
        canvas.enabled = Enabled;
        if (!show)
        {
            Release();
            Active = false;
            group.alpha = Mathf.MoveTowards(group.alpha, Enabled ? 0f : 0f, Time.unscaledDeltaTime * 6f);
            return;
        }
        Active = true;
        group.alpha = Mathf.MoveTowards(group.alpha, 1f, Time.unscaledDeltaTime * 6f);
        ApplySafeArea();
        Gather();

        float scale = canvas.scaleFactor;
        foreach (var f in fingers)
        {
            if (f.phase == TouchPhase.Began)
            {
                Btn hit = null;
                foreach (var b in buttons)
                {
                    if (!b.rt.gameObject.activeInHierarchy) continue;
                    Vector2 c = RectTransformUtility.WorldToScreenPoint(null, b.rt.position);
                    if (Vector2.Distance(c, f.pos) <= b.radius * scale * 1.15f) { hit = b; break; }
                }
                if (hit != null) { hit.finger = f.id; hit.down = true; }
                else if (stickFinger == int.MinValue && f.pos.x < Screen.width * 0.45f && !GameMenuUI.OverHotbar(f.pos))
                {
                    stickFinger = f.id;
                    stickOrigin = f.pos;
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(safe, f.pos, null, out var local);
                    stickBase.anchorMin = stickBase.anchorMax = new Vector2(0.5f, 0.5f);
                    stickBase.anchoredPosition = local;
                }
            }
            else if (f.phase == TouchPhase.Ended || f.phase == TouchPhase.Canceled)
            {
                if (f.id == stickFinger) ReleaseStick();
                foreach (var b in buttons) if (b.finger == f.id) b.finger = int.MinValue;
            }
            else if (f.id == stickFinger)
            {
                Vector2 d = (f.pos - stickOrigin) / scale;
                if (d.magnitude > StickRadius) d = d.normalized * StickRadius;
                stickKnob.anchoredPosition = d;
                Vector2 v = d / StickRadius;
                Move = v.magnitude < 0.2f ? Vector2.zero : v;
            }
        }
        if (fingers.Count == 0) Release();

        var hud = PrologueHUD.Instance;
        bool canUse = hud != null && hud.PromptVisible;
        InteractDown = canUse && attack.down;
        AttackDown = !canUse && attack.down;
        AttackHeld = !canUse && attack.finger != int.MinValue;
        attack.icon.sprite = canUse ? talkIcon : swordIcon;
        RollDown = roll.down; UseDown = use.down; PauseDown = pause.down;
        BlockHeld = block.finger != int.MinValue;
        if (light.down) { lightPressedAt = Time.unscaledTime; lightLongFired = false; }
        bool lightHeld = light.finger != int.MinValue;
        if (lightHeld && !lightLongFired && Time.unscaledTime - lightPressedAt > 0.5f) { lightLongFired = true; LightLongPress = true; }
        if (!lightHeld && lightWasHeld && !lightLongFired) LightDown = true;
        lightWasHeld = lightHeld;
        RunHeld = run.finger != int.MinValue;
        PointerOnControls = stickFinger != int.MinValue;
        foreach (var b in buttons) if (b.finger != int.MinValue) PointerOnControls = true;

        foreach (var b in buttons)
        {
            bool held = b.finger != int.MinValue;
            Color idle = new Color(0.08f, 0.06f, 0.12f, 0.5f);
            if (b == attack && canUse) idle = new Color(0.85f, 0.62f, 0.22f, 0.45f + 0.15f * Mathf.Sin(Time.unscaledTime * 5f));
            b.bg.color = held ? new Color(0.95f, 0.75f, 0.35f, 0.6f) : idle;
            b.rt.localScale = Vector3.one * (held ? 0.92f : 1f);
        }
    }

    void ReleaseStick()
    {
        stickFinger = int.MinValue;
        Move = Vector2.zero;
        stickKnob.anchoredPosition = Vector2.zero;
        stickBase.anchorMin = stickBase.anchorMax = Vector2.zero;
        stickBase.anchoredPosition = stickHome;
    }

    void Release()
    {
        ReleaseStick();
        foreach (var b in buttons) b.finger = int.MinValue;
        AttackHeld = RunHeld = BlockHeld = false;
        lightWasHeld = false;
        PointerOnControls = false;
    }

    void OnDestroy() { Active = false; Move = Vector2.zero; AttackHeld = RunHeld = PointerOnControls = false; }

    static Sprite ring, disc;

    static Sprite Ring() => ring != null ? ring : ring = MakeCircle(true);
    static Sprite Disc() => disc != null ? disc : disc = MakeCircle(false);

    static Sprite MakeCircle(bool hollow)
    {
        const int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                float a = hollow ? Mathf.Clamp01((1f - Mathf.Abs(d - 0.92f) / 0.06f)) : Mathf.Clamp01((1f - d) * 20f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 64f);
    }

    static readonly string[] SwordRows = { "........XX", ".......XWX", "......XWX.", ".....XWX..", "X...XWX...", ".X.XWX....", "..XWX.....", "..XX......", ".X..X.....", "X........." };
    static readonly string[] RollRows = { "...XXXX...", "..X....X..", ".X......X.", "X........X", "X.....XXXX", "X......XX.", ".X......X.", "..X.......", "...XXX....", ".........." };
    static readonly string[] RunRows = { "..........", "X...X.....", ".X...X....", "..X...X...", "...X...X..", "..X...X...", ".X...X....", "X...X.....", "..........", ".........." };
    static readonly string[] UseRows = { "...XXXX...", "....XX....", "...XWWX...", "..XWWWWX..", "..XWWWWX..", "..XXXXXX..", "..XXXXXX..", "...XXXX...", "..........", ".........." };
    Sprite swordIcon, talkIcon;
    bool lightWasHeld;
    static readonly string[] ShieldRows = { "..........", ".XXXXXXXX.", ".XWWXWWWX.", ".XWWXWWWX.", ".XXXXXXXX.", ".XWWXWWWX.", "..XWXWWX..", "...XXXX...", "..........", ".........." };
    static readonly string[] TalkRows = { "..........", ".XXXXXXXX.", "XWWWWWWWWX", "XWXWWXWWXX", "XWXWWXWWXX", "XWWWWWWWWX", ".XXXXXXXX.", "..XX......", ".X........", ".........." };
    static readonly string[] PauseRows = { "..........", "..XX..XX..", "..XX..XX..", "..XX..XX..", "..XX..XX..", "..XX..XX..", "..XX..XX..", "..XX..XX..", "..........", ".........." };

    static Sprite Icon(string[] rows)
    {
        int h = rows.Length, w = rows[0].Length;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                char c = rows[h - 1 - y][x];
                tex.SetPixel(x, y, c == 'X' ? new Color(0.97f, 0.93f, 0.84f, 1f) : c == 'W' ? new Color(1f, 0.85f, 0.5f, 1f) : new Color(0, 0, 0, 0));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
    }
}
