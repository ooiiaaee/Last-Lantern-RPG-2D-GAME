using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    public string title = "The Last Lantern";
    public string firstScene = "House";

    class Item
    {
        public RectTransform rt;
        public Image img;
        public Func<string> text;
        public Action<int> stepper;
        public string hint;
        public Action pick;
        public Func<float> get;
        public Action<float> set;
        public float homeX;
    }
    class Drift { public RectTransform rt; public float speed, width; }
    class Twinkle { public Image img; public float phase, rate; }

    static readonly Color32 C0 = new Color32(13, 27, 42, 255), C1 = new Color32(27, 47, 69, 255), C2 = new Color32(47, 74, 102, 255),
                            C3 = new Color32(74, 106, 138, 255), C4 = new Color32(109, 143, 174, 255), C5 = new Color32(143, 176, 204, 255),
                            C6 = new Color32(180, 207, 228, 255), C7 = new Color32(224, 238, 250, 255);
    const int W = 320, H = 180, Ground = 62, BarH = 20;
    const float Px = 6f;

    readonly List<Item> items = new List<Item>();
    readonly List<Drift> drifts = new List<Drift>();
    readonly List<Twinkle> twinkles = new List<Twinkle>();
    readonly List<GameObject> pageExtras = new List<GameObject>();
    RectTransform root, canvasRoot, stage;
    CanvasScaler scaler;
    Image fade, footer, heading, lanternGlow, eyeL, eyeR;
    int sel;
    bool busy;
    Vector2 lastMouse;
    Action back;
    float menuTop;

    void Awake()
    {
        Time.timeScale = 1f;
        var canvasGo = new GameObject("MenuCanvas", typeof(Canvas), typeof(CanvasScaler));
        canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        root = canvasRoot = (RectTransform)canvasGo.transform;

        stage = new GameObject("Stage", typeof(RectTransform)).GetComponent<RectTransform>();
        stage.SetParent(canvasRoot, false);
        stage.anchorMin = stage.anchorMax = new Vector2(0.5f, 0.5f);
        stage.sizeDelta = new Vector2(1920f, 1080f);
        root = stage;
        BuildScene();
        root = canvasRoot;
        FitScreen();

        string t1 = title, t2 = "";
        int cut = title.Length > 10 ? title.LastIndexOf(' ') : -1;
        if (cut > 0) { t1 = title.Substring(0, cut); t2 = title.Substring(cut + 1); }
        float y = 330f;
        Label(t1, 10, C0, new Vector2(-800, y));
        if (t2.Length > 0) { y -= 104f; Label(t2, 10, C0, new Vector2(-800, y)); }
        menuTop = y - 112f;

        heading = Label("", 4, C0, new Vector2(-740, menuTop));
        footer = Label("", 3, C4, new Vector2(-800, -492));

        fade = MakeImage(root, Color.black);
        Stretch((RectTransform)fade.transform);

        ShowMain();
        StartCoroutine(FadeTo(0f, 1.4f, null));
    }

    void ShowMain()
    {
        bool has = GameState.AnySave;
        Clear("", null);
        if (has)
        {
            int last = GameState.LatestSlot;
            pageExtras.Add(Label("File " + (last + 1) + "   " + GameState.SlotSummary(last), 3, C5, new Vector2(300, -492)).gameObject);
            Add(() => "Continue Game", "carry on from your last save", ContinueGame);
            Add(() => "Load Game", "pick a save file", () => ShowFiles(false));
            Add(() => "New Game", "start a new story in a save file", () => ShowFiles(true));
        }
        else Add(() => "New Game", "begin the story", () => StartNew(0));
        if (PlayerPrefs.GetInt("game_cleared", 0) == 1)
        {
            Add(() => "Boss Rush", "every boss, back to back, against the clock" + (PlayerPrefs.HasKey("rush_best") ? "   (best " + BossRush.FormatTime(PlayerPrefs.GetFloat("rush_best")) + ")" : ""), () => Leave(BossRush.Begin));
            int done = -1;
            for (int i = 0; i < GameState.SlotCount; i++) if (GameState.SlotFlag(i, "game_complete")) { done = i; break; }
            if (done >= 0) { int n = done; Add(() => "New Game+", "start the story again, keeping your forge upgrades and charms", () => ShowNewGamePlus(n)); }
        }
        Add(() => "Settings", "music, sound and display", ShowSettings);
        Add(() => "Quit", "close the game", Quit);
        Layout(0f);
    }

    void ShowFiles(bool forNew)
    {
        Clear(forNew ? "New Game - choose a file" : "Load Game", ShowMain);
        for (int i = 0; i < GameState.SlotCount; i++)
        {
            int n = i;
            bool used = GameState.SlotHasSave(n);
            string when = GameState.SlotTime(n);
            string hint = used ? ("saved " + (when.Length > 0 ? when : "earlier") + (forNew ? "  -  this will be erased" : "")) : (forNew ? "start here" : "nothing saved here yet");
            Add(() => "File " + (n + 1) + "   " + (used ? GameState.SlotSummary(n) : "- empty -"), hint, () =>
            {
                if (forNew) { if (used) ShowOverwrite(n); else StartNew(n); }
                else if (used) LoadFile(n);
                else AudioFx.Play("menu", 0.6f);
            });
        }
        Add(() => "Back", "return to the title", ShowMain);
        Layout(-58f);
    }

    void ShowOverwrite(int n)
    {
        Clear("Erase File " + (n + 1) + " and start over?", () => ShowFiles(true));
        Add(() => "No", "keep this save", () => ShowFiles(true));
        Add(() => "Yes", "erase it and begin again", () => StartNew(n));
        Layout(-58f);
    }

    void ShowSettings()
    {
        Clear("Settings", ShowMain);
        Add(() => "Music  < " + Mathf.RoundToInt(AudioFx.Music01 * 100f) + "% >", "A / D, or click left or right, to change", null, () => AudioFx.Music01, v => AudioFx.SetVolumes(v, AudioFx.Sfx01, true));
        Add(() => "Sound  < " + Mathf.RoundToInt(AudioFx.Sfx01 * 100f) + "% >", "A / D, or click left or right, to change", null, () => AudioFx.Sfx01, v => { AudioFx.SetVolumes(AudioFx.Music01, v, true); AudioFx.Play("coin"); });
        foreach (var o in GameOptions.All())
        {
            var opt = o;
            Add(() => opt.Label, TouchControls.Enabled ? "tap to change" : "A / D, or click, to change", () => opt.step(1));
            items[items.Count - 1].stepper = opt.step;
        }
        Add(() => "Back", "return to the title", ShowMain);
        Layout(-58f);
    }

    void ContinueGame() => LoadFile(GameState.LatestSlot);

    void LoadFile(int n)
    {
        var s = GameState.Instance;
        s.Slot = n;
        if (!s.HasSave) { StartNew(n); return; }
        Leave(() => { if (!s.LoadSave()) { s.NewGame(); SceneManager.LoadScene(firstScene); } });
    }

    void ShowNewGamePlus(int n)
    {
        Clear("New Game+ in File " + (n + 1) + "?", ShowMain);
        Add(() => "Begin again", "the story restarts - forge upgrades, charms, shield and gold stay; enemies grow tougher", () => Leave(() =>
        {
            var s = GameState.Instance;
            s.Slot = n;
            s.ReadSave();
            s.NewGamePlus();
            SceneManager.LoadScene(firstScene);
        }));
        Add(() => "Back", "return to the title", ShowMain);
        Layout(-58f);
    }

    void StartNew(int n) => Leave(() =>
    {
        var s = GameState.Instance;
        s.Slot = n;
        s.NewGame();
        SceneManager.LoadScene(firstScene);
    });

    void Quit() => Leave(() =>
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    });

    void Leave(Action then)
    {
        busy = true;
        AudioFx.Play("pickup");
        StartCoroutine(FadeTo(1f, 0.9f, then));
    }

    IEnumerator FadeTo(float target, float time, Action then)
    {
        fade.gameObject.SetActive(true);
        fade.transform.SetAsLastSibling();
        float from = fade.color.a;
        for (float t = 0f; t < time; t += Time.unscaledDeltaTime) { fade.color = new Color(0, 0, 0, Mathf.Lerp(from, target, t / time)); yield return null; }
        fade.color = new Color(0, 0, 0, target);
        if (target <= 0f) fade.gameObject.SetActive(false);
        then?.Invoke();
    }

    int pressed = -1;

    IEnumerator PickSoon(Item it)
    {
        busy = true;
        float t = 0f;
        while (t < 0.16f)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Sin(t / 0.16f * Mathf.PI);
            it.rt.localScale = Vector3.one * (1f + 0.12f * k);
            yield return null;
        }
        it.rt.localScale = Vector3.one;
        busy = false;
        it.pick?.Invoke();
    }

    void Clear(string head, Action onBack)
    {
        pressed = -1;
        foreach (var it in items) Destroy(it.rt.gameObject);
        foreach (var g in pageExtras) Destroy(g);
        items.Clear(); pageExtras.Clear();
        sel = 0;
        back = onBack;
        SetText(heading, head, 4, 3);
    }

    void Add(Func<string> text, string hint, Action pick, Func<float> get = null, Action<float> set = null)
    {
        var img = Label(text(), 5, C0, Vector2.zero);
        items.Add(new Item { rt = (RectTransform)img.transform, img = img, text = text, hint = hint, pick = pick, get = get, set = set, homeX = -740f });
    }

    void Layout(float offset)
    {
        float gap = items.Count > 7 ? 48f : 58f;
        for (int i = 0; i < items.Count; i++) items[i].rt.anchoredPosition = new Vector2(items[i].homeX, menuTop + offset - i * gap);
    }

    Image Label(string text, int scale, Color color, Vector2 pos, int style = 3)
    {
        var img = MakeImage(root, color);
        var rt = (RectTransform)img.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = pos;
        SetText(img, text, scale, style);
        return img;
    }

    static void SetText(Image img, string text, int scale, int style)
    {
        img.enabled = !string.IsNullOrEmpty(text);
        if (!img.enabled) return;
        var sp = PixelFont.Render(text, style);
        if (img.sprite == sp) return;
        img.sprite = sp;
        ((RectTransform)img.transform).sizeDelta = new Vector2(sp.rect.width * scale, sp.rect.height * scale);
    }

    void FitScreen()
    {
        float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
        scaler.matchWidthOrHeight = aspect >= 16f / 9f ? 1f : 0f;
        var size = canvasRoot.rect.size;
        if (size.x < 1f || size.y < 1f) return;
        float k = Mathf.Max(size.x / 1920f, size.y / 1080f);
        stage.localScale = new Vector3(k, k, 1f);
    }

    void Update()
    {
        FitScreen();
        float dt = Time.unscaledDeltaTime, now = Time.unscaledTime;
        foreach (var d in drifts)
        {
            var p = d.rt.anchoredPosition;
            p.x += d.speed * dt;
            if (p.x > 960f + d.width) p.x = -960f - d.width;
            d.rt.anchoredPosition = new Vector2(Mathf.Round(p.x / Px) * Px + (p.x - Mathf.Round(p.x / Px) * Px), p.y);
        }
        foreach (var tw in twinkles)
        {
            float a = Mathf.Round(Mathf.Clamp01(0.5f + 0.7f * Mathf.Sin(now * tw.rate + tw.phase)) * 3f) / 3f;
            var c = tw.img.color; c.a = a; tw.img.color = c;
        }
        float flick = 0.55f + 0.12f * Mathf.Sin(now * 9f) + 0.1f * Mathf.Sin(now * 23f);
        lanternGlow.color = new Color(C7.r / 255f, C7.g / 255f, C7.b / 255f, Mathf.Round(flick * 6f) / 6f);
        bool open = (now % 5.3f) > 0.18f;
        eyeL.enabled = eyeR.enabled = open;

        if (busy || items.Count == 0) return;

        Vector2 m = Input.mousePosition;
        int hover = -1;
        for (int i = 0; i < items.Count; i++)
            if (RectTransformUtility.RectangleContainsScreenPoint(items[i].rt, m)) hover = i;
        bool touch = TouchControls.Enabled;
        bool touchPick = false;
        if (touch)
        {
            if (Input.GetMouseButtonDown(0) && hover >= 0) { pressed = hover; if (sel != hover) { sel = hover; AudioFx.Play("blip", 1.2f); } }
            if (Input.GetMouseButtonUp(0))
            {
                touchPick = pressed >= 0 && hover == pressed;
                pressed = -1;
            }
        }
        else if (hover >= 0 && (m - lastMouse).sqrMagnitude > 0.5f && hover != sel) { sel = hover; AudioFx.Play("blip", 1.2f); }
        lastMouse = m;

        if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow) || Pad.NavY < 0) { sel = (sel - 1 + items.Count) % items.Count; AudioFx.Play("blip", 1.2f); }
        if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow) || Pad.NavY > 0) { sel = (sel + 1) % items.Count; AudioFx.Play("blip", 1.2f); }
        if ((Input.GetKeyDown(KeyCode.Escape) || Pad.Back) && back != null) { AudioFx.Play("blip", 0.8f); back(); return; }

        var it = items[sel];
        bool click = touch ? touchPick : Input.GetMouseButtonDown(0) && hover == sel;
        if (it.set != null)
        {
            float v = it.get();
            if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) it.set(Mathf.Clamp01(v - 0.1f));
            if (Pad.Confirm) it.set(v >= 0.99f ? 0f : Mathf.Clamp01(v + 0.1f));
            if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) it.set(Mathf.Clamp01(v + 0.1f));
            if (click && RectTransformUtility.ScreenPointToLocalPointInRectangle(it.rt, m, null, out var lp))
                it.set(Mathf.Clamp01(Mathf.Round((v + (lp.x < it.rt.rect.width * 0.5f ? -0.1f : 0.1f)) * 10f) / 10f));
        }
        else if (it.stepper != null && (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)))
        {
            AudioFx.Play("menu", 1.2f);
            it.stepper(Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow) ? -1 : 1);
        }
        else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space) || Pad.Confirm || click)
        {
            AudioFx.Play("menu", 1.3f);
            if (touch) { StartCoroutine(PickSoon(it)); return; }
            it.pick?.Invoke();
            return;
        }

        for (int i = 0; i < items.Count; i++)
        {
            var x = items[i];
            bool on = i == sel, down = i == pressed;
            SetText(x.img, x.text(), 5, on ? 4 : 3);
            x.img.color = on ? (Color)C7 : (Color)C0;
            var p = x.rt.anchoredPosition;
            float sway = on ? Mathf.Round(Mathf.Sin(now * 2.4f) * 2f) * 3f : 0f;
            p.x = Mathf.MoveTowards(p.x, x.homeX + (down ? 30f : on ? 18f + sway : 0f), dt * 160f);
            x.rt.anchoredPosition = p;
            x.rt.localScale = Vector3.one * Mathf.MoveTowards(x.rt.localScale.x, down ? 1.08f : 1f, dt * 1.5f);
        }
        SetText(footer, items[sel].hint, 3, 3);
    }

    class Art
    {
        public readonly Color32[] px = new Color32[W * H];
        public void Set(int x, int y, Color32 c) { if (x >= 0 && y >= 0 && x < W && y < H) px[y * W + x] = c; }
        public Color32 Get(int x, int y) => x >= 0 && y >= 0 && x < W && y < H ? px[y * W + x] : new Color32(0, 0, 0, 0);
        public void Rect(int x0, int y0, int x1, int y1, Color32 c) { for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) Set(x, y, c); }
        public void Ellipse(float cx, float cy, float rx, float ry, Func<float, float, int, int, Color32?> shade)
        {
            for (int y = Mathf.FloorToInt(cy - ry); y <= Mathf.CeilToInt(cy + ry); y++)
                for (int x = Mathf.FloorToInt(cx - rx); x <= Mathf.CeilToInt(cx + rx); x++)
                {
                    float nx = (x + 0.5f - cx) / rx, ny = (y + 0.5f - cy) / ry;
                    if (nx * nx + ny * ny > 1f) continue;
                    var c = shade(nx, ny, x, y);
                    if (c.HasValue) Set(x, y, c.Value);
                }
        }
        public void Line(float x0, float y0, float x1, float y1, int thick, Color32 c)
        {
            int n = Mathf.CeilToInt(Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), 1f));
            for (int i = 0; i <= n; i++)
            {
                int x = Mathf.RoundToInt(Mathf.Lerp(x0, x1, i / (float)n)), y = Mathf.RoundToInt(Mathf.Lerp(y0, y1, i / (float)n));
                for (int dx = 0; dx < thick; dx++) for (int dy = 0; dy < Mathf.Max(1, thick - 1); dy++) Set(x + dx - thick / 2, y + dy, c);
            }
        }
        public Sprite ToSprite()
        {
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 16f);
        }
    }

    static Color32 Mix(Color32 a, Color32 b, float t) => Color32.Lerp(a, b, t);

    static Color32 Sky(int x, int y)
    {
        float t = Mathf.Clamp01((y - Ground) / (float)(H - BarH - Ground)) * 4f;
        Color32[] bands = { C6, Mix(C6, C5, 0.5f), C5, Mix(C5, C4, 0.5f), C4 };
        int i = Mathf.Min(3, Mathf.FloorToInt(t));
        float f = t - i;
        bool upper = f > 0.75f ? true : f > 0.5f && (x + y) % 2 == 0;
        return bands[upper ? i + 1 : i];
    }

    void BuildScene()
    {
        var rng = new System.Random(7);

        var sky = new Art();
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) sky.Set(x, y, Sky(x, y));
        sky.Ellipse(108, 124, 9, 9, (nx, ny, x, y) => C7);
        sky.Ellipse(112, 127, 8.5f, 8.5f, (nx, ny, x, y) => Sky(x, y));
        Layer(sky);

        var cloudSprites = new Sprite[4];
        for (int i = 0; i < cloudSprites.Length; i++) cloudSprites[i] = MakeCloud(11 + i * 7);
        for (int i = 0; i < 5; i++)
        {
            float s = (0.7f + (float)rng.NextDouble() * 0.6f) * Px;
            AddDrift(cloudSprites[rng.Next(cloudSprites.Length)], new Vector2(64 * s, 28 * s),
                     new Vector2(-900f + i * 420f + rng.Next(-80, 80), 120f + rng.Next(0, 230)), 8f + (float)rng.NextDouble() * 8f, new Color(1f, 1f, 1f, 0.55f));
        }

        var mid = new Art();
        Color32 far = Mix(C5, C4, 0.6f), haze = Mix(C4, C3, 0.45f);
        for (int x = 0; x < W; x++) { int top = Ground + 5 + Mathf.RoundToInt(3f * Mathf.Sin(x * 0.03f)); for (int y = Ground - 4; y < top; y++) mid.Set(x, y, far); }
        for (int x = -4; x < W + 4; x += rng.Next(5, 10))
        {
            int h = rng.Next(12, 30), b = Ground + 4;
            for (int dy = 0; dy < h; dy++) { int half = Mathf.RoundToInt((h - dy) * 0.24f + (dy % 5 == 0 ? 1.4f : 0f)); for (int dx = -half; dx <= half; dx++) mid.Set(x + dx, b + dy, far); }
        }
        mid.Ellipse(44, 106, 30, 15, (nx, ny, x, y) => ny > -0.35f ? haze : (Color32?)null);
        for (int x = 16; x <= 72; x += 4) mid.Line(x, 100, x + ((x - 44) / 9), 96 - rng.Next(0, 4), 2, haze);
        for (int y = Ground - 4; y < 102; y++) { int half = 7 + Mathf.RoundToInt(Mathf.Max(0, 72 - y) * 0.35f) + (y % 7 == 0 ? 1 : 0); for (int dx = -half; dx <= half; dx++) mid.Set(44 + dx, y, haze); }
        mid.Line(36, 88, 20, 74, 3, haze); mid.Line(20, 74, 16, 64, 2, haze);
        mid.Line(52, 88, 68, 76, 3, haze); mid.Line(68, 76, 74, 66, 2, haze);
        Color32 bark = C3;
        Branch(mid, rng, 134, Ground - 2, 92f, 28f, 5, 5, bark);
        for (int x = 200; x < 246; x += 5) { mid.Rect(x, Ground - 2, x, Ground + 9, bark); mid.Set(x, Ground + 10, bark); }
        mid.Rect(200, Ground + 3, 245, Ground + 3, bark); mid.Rect(200, Ground + 7, 245, Ground + 7, bark);
        for (int x = 292; x < W; x += 5) { mid.Rect(x, Ground - 2, x, Ground + 8, bark); }
        mid.Rect(292, Ground + 4, W - 1, Ground + 4, bark);
        Layer(mid);

        eyeL = Dot(37, 92, 3, 2, C7); eyeR = Dot(49, 92, 3, 2, C7);

        var fogSprite = MakeFog();
        for (int i = 0; i < 4; i++)
            AddDrift(fogSprite, new Vector2(160 * Px, 24 * Px), new Vector2(-960f + i * 640f, (Ground - 90 + 10 + (i % 2) * 14) * Px), 14f + i * 5f, new Color(C6.r / 255f, C6.g / 255f, C6.b / 255f, 0.5f));

        var near = new Art();
        int[,] bayer = { { 0, 8, 2, 10 }, { 12, 4, 14, 6 }, { 3, 11, 1, 9 }, { 15, 7, 13, 5 } };
        for (int y = BarH; y < Ground - 14; y++)
            for (int x = 0; x < W; x++)
            {
                float t = (y - BarH) / (float)(Ground - 14 - BarH);
                near.Set(x, y, t * 16f > bayer[y % 4, x % 4] + (y % 2 == 0 ? 2 : 0) ? C3 : C5);
            }
        near.Rect(0, Ground - 14, W - 1, Ground - 5, C2);
        for (int row = 0; row < 3; row++)
        {
            int y0 = Ground - 14 + row * 3;
            near.Rect(0, y0, W - 1, y0, C1);
            for (int x = (row % 2) * 4 + rng.Next(0, 2); x < W; x += 8) near.Rect(x, y0, x, y0 + 2, C1);
        }
        near.Rect(0, Ground - 5, W - 1, Ground - 5, C3);
        near.Rect(0, Ground - 4, W - 1, Ground - 1, C0);
        for (int x = 0; x < W; x++) { int h = rng.Next(0, 4); near.Rect(x, Ground, x, Ground + h, C0); if (rng.Next(9) == 0) near.Set(x, Ground + h + 1, C0); }

        for (int y = Ground - 2; y < 112; y++)
        {
            float cx = 268f + Mathf.Sin((y - Ground) * 0.06f) * 5f;
            float half = 9f - (y - Ground) * 0.07f + (y < Ground + 9 ? (Ground + 9 - y) * 1.1f : 0f);
            for (int x = Mathf.RoundToInt(cx - half); x <= Mathf.RoundToInt(cx + half); x++)
                near.Set(x, y, x < cx - half + 2.2f && y > Ground + 6 ? C1 : C0);
        }
        near.Line(266, 104, 236, 122, 4, C0); near.Line(270, 108, 296, 130, 4, C0); near.Line(268, 100, 214, 108, 3, C0); near.Line(272, 96, 304, 106, 3, C0);
        float[,] crowns = { { 248, 128, 36, 13 }, { 294, 138, 30, 12 }, { 216, 110, 26, 9 }, { 304, 110, 22, 9 }, { 264, 150, 28, 8 }, { 204, 134, 18, 7 }, { 230, 146, 18, 6 } };
        for (int pass = 0; pass < 2; pass++)
            for (int i = 0; i < crowns.GetLength(0); i++)
            {
                if (pass == 0) { near.Ellipse(crowns[i, 0], crowns[i, 1] - 1, crowns[i, 2] * 0.86f, crowns[i, 3] * 0.8f, (nx, ny, x, y) => ny < -0.3f ? C0 : C1); continue; }
                int clumps = Mathf.RoundToInt(crowns[i, 2] * 0.9f);
                for (int k = 0; k < clumps; k++)
                {
                    float ang = (float)rng.NextDouble() * Mathf.PI * 2f, u = Mathf.Sqrt((float)rng.NextDouble());
                    float cx = crowns[i, 0] + Mathf.Cos(ang) * crowns[i, 2] * 0.85f * u, cy = crowns[i, 1] + Mathf.Sin(ang) * crowns[i, 3] * 0.8f * u;
                    float r = 3.5f + (float)rng.NextDouble() * 3.5f;
                    near.Ellipse(cx, cy, r, r * 0.8f, (nx, ny, x, y) =>
                    {
                        if (ny > 0.45f && nx < 0.5f) return (x + y) % 2 == 0 ? C3 : C2;
                        if (ny > 0.05f) return (x + y) % 2 == 0 ? C2 : C1;
                        return ny < -0.55f ? C0 : C1;
                    });
                }
            }
        for (int i = 0; i < 16; i++)
        {
            int x = rng.Next(196, 318), y = 100 + rng.Next(0, 30);
            if (near.Get(x, y).a == 0) continue;
            while (y > 60 && near.Get(x, y).a != 0) y--;
            near.Rect(x, y - rng.Next(4, 13), x, y, C0);
        }

        const int lx = 186;
        near.Rect(lx, Ground, lx + 1, Ground + 20, C0); near.Rect(lx, Ground + 20, lx + 8, Ground + 21, C0); near.Rect(lx + 6, Ground + 17, lx + 6, Ground + 20, C0);
        near.Rect(lx + 3, Ground + 9, lx + 9, Ground + 17, C0); near.Rect(lx + 4, Ground + 11, lx + 8, Ground + 15, C7); near.Rect(lx + 6, Ground + 11, lx + 6, Ground + 15, C0);
        near.Rect(lx + 2, Ground + 17, lx + 10, Ground + 17, C0); near.Rect(lx + 4, Ground + 18, lx + 8, Ground + 18, C0);

        const int wx = 170;
        near.Ellipse(wx, Ground + 2, 9, 4, (nx, ny, x, y) => ny > 0.3f && nx > -0.2f ? C1 : C0);
        for (int y = Ground + 4; y <= Ground + 13; y++) { int half = 6 - (y - Ground - 4) / 3; near.Rect(wx - half, y, wx + half, y, C0); near.Set(wx + half, y, C2); }
        near.Rect(wx - 6, Ground + 1, wx - 4, Ground + 3, C0); near.Rect(wx + 4, Ground + 1, wx + 7, Ground + 3, C0);
        near.Ellipse(wx + 0.5f, Ground + 18, 6, 6, (nx, ny, x, y) => nx > 0.55f ? C2 : C0);
        near.Rect(wx, Ground + 24, wx + 2, Ground + 25, C0); near.Set(wx + 2, Ground + 26, C0);
        near.Rect(wx, Ground + 18, wx + 1, Ground + 19, C7); near.Rect(wx + 4, Ground + 18, wx + 4, Ground + 19, C7);
        near.Rect(wx - 10, Ground + 12, wx - 5, Ground + 13, C2); near.Rect(wx - 12, Ground + 11, wx - 10, Ground + 12, C2);
        Layer(near);

        lanternGlow = MakeImage(root, C7);
        lanternGlow.sprite = PixelIcons.ExitGlow;
        var grt = (RectTransform)lanternGlow.transform;
        grt.anchorMin = grt.anchorMax = new Vector2(0.5f, 0.5f);
        grt.anchoredPosition = new Vector2((192.5f - W / 2f) * Px, (Ground + 13.5f - H / 2f) * Px);
        grt.sizeDelta = new Vector2(26 * Px, 26 * Px);

        var plus = MakePlus();
        for (int i = 0; i < 34; i++)
        {
            bool inTree = i % 3 == 0;
            int x = inTree ? rng.Next(200, 316) : rng.Next(4, 316), y = inTree ? rng.Next(104, 152) : rng.Next(Ground + 24, H - BarH - 4);
            bool big = rng.Next(5) == 0;
            var img = MakeImage(root, C7);
            if (big) img.sprite = plus;
            var rt = (RectTransform)img.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2((x - W / 2f) * Px, (y - H / 2f) * Px);
            rt.sizeDelta = big ? new Vector2(5 * Px, 5 * Px) : new Vector2(Px, Px);
            twinkles.Add(new Twinkle { img = img, phase = (float)rng.NextDouble() * 6.28f, rate = 0.5f + (float)rng.NextDouble() * 1.8f });
        }

        foreach (bool top in new[] { true, false })
        {
            var bar = MakeImage(canvasRoot, C0);
            var rt = (RectTransform)bar.transform;
            rt.anchorMin = new Vector2(0, top ? 1 : 0); rt.anchorMax = new Vector2(1, top ? 1 : 0);
            rt.pivot = new Vector2(0.5f, top ? 1 : 0);
            rt.offsetMin = new Vector2(0, top ? -BarH * Px : 0); rt.offsetMax = new Vector2(0, top ? 0 : BarH * Px);
        }
        var line = MakeImage(canvasRoot, C2);
        var lrt = (RectTransform)line.transform;
        lrt.anchorMin = lrt.anchorMax = new Vector2(0.5f, 0f);
        lrt.anchoredPosition = new Vector2(0, 22f);
        lrt.sizeDelta = new Vector2(1640, Px * 0.5f);
    }

    static void Branch(Art a, System.Random rng, float x, float y, float angle, float len, int thick, int depth, Color32 c)
    {
        float rad = angle * Mathf.Deg2Rad, x1 = x + Mathf.Cos(rad) * len, y1 = y + Mathf.Sin(rad) * len;
        a.Line(x, y, x1, y1, Mathf.Max(1, thick), c);
        if (depth <= 0) return;
        int kids = depth > 3 ? 2 : rng.Next(2, 4);
        for (int i = 0; i < kids; i++)
            Branch(a, rng, x1, y1, angle + rng.Next(-48, 49) + (i == 0 ? -14 : 14), len * (0.58f + (float)rng.NextDouble() * 0.2f), thick - 1, depth - 1, c);
    }

    void Layer(Art art)
    {
        var img = MakeImage(root, Color.white);
        img.sprite = art.ToSprite();
        var rt = (RectTransform)img.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(W * Px, H * Px);
    }

    Image Dot(int x, int y, int w, int h, Color32 c)
    {
        var img = MakeImage(root, c);
        var rt = (RectTransform)img.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = Vector2.zero;
        rt.anchoredPosition = new Vector2((x - W / 2f) * Px, (y - H / 2f) * Px);
        rt.sizeDelta = new Vector2(w * Px, h * Px);
        return img;
    }

    void AddDrift(Sprite sprite, Vector2 size, Vector2 pos, float speed, Color tint)
    {
        var img = MakeImage(root, tint);
        img.sprite = sprite;
        var rt = (RectTransform)img.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
        drifts.Add(new Drift { rt = rt, speed = speed, width = size.x * 0.5f });
    }

    static Sprite MakeCloud(int seed)
    {
        const int w = 64, h = 28, baseY = 4;
        var rng = new System.Random(seed);
        var inside = new bool[w, h];
        int n = rng.Next(4, 7);
        for (int k = 0; k < n; k++)
        {
            float u = k / (float)(n - 1);
            float r = Mathf.Max(4.5f, (5f + (float)rng.NextDouble() * 7f) * (1.15f - Mathf.Abs(u - 0.5f) * 1.3f));
            float cx = 11f + (w - 22f) * u, cy = baseY + r * 0.55f;
            for (int y = baseY; y < h; y++)
                for (int x = 0; x < w; x++)
                    if ((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy) <= r * r) inside[x, y] = true;
        }
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Color32 c = new Color32(0, 0, 0, 0);
                if (inside[x, y]) c = (y < baseY + 3 || (y < baseY + 5 && (x + y) % 2 == 0)) ? C6 : C7;
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
    }

    static Sprite MakeFog()
    {
        const int w = 160, h = 24;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float body = 1f - Mathf.Abs(y - h / 2f) / (h / 2f);
                float along = 0.5f + 0.5f * Mathf.Sin(x * Mathf.PI * 2f / w * 2f + 1f) * Mathf.Sin(x * Mathf.PI / w);
                float d = body * (0.45f + 0.75f * along) * Mathf.Sin(x * Mathf.PI / w);
                bool on = d > 0.62f || (d > 0.4f && (x + y) % 2 == 0) || (d > 0.25f && x % 2 == 0 && y % 2 == 0);
                tex.SetPixel(x, y, on ? Color.white : new Color(0, 0, 0, 0));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
    }

    static Sprite MakePlus()
    {
        var tex = new Texture2D(5, 5, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 5; y++) for (int x = 0; x < 5; x++) tex.SetPixel(x, y, (x == 2 || y == 2) ? Color.white : new Color(0, 0, 0, 0));
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 5, 5), new Vector2(0.5f, 0.5f), 16f);
    }

    static void Stretch(RectTransform rt) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; }

    static Image MakeImage(Transform parent, Color color)
    {
        var go = new GameObject("Image", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }
}

public static partial class PixelFont
{
    static readonly Dictionary<char, string> Serif = new Dictionary<char, string>
    {
        { 'A', "...X...|...X...|..X.X..|..X.X..|.X...X.|.XXXXX.|.X...X.|X.....X|XX...XX" },
        { 'B', "XXXXX..|.X...X.|.X...X.|.X...X.|.XXXX..|.X...X.|.X...X.|.X...X.|XXXXX.." },
        { 'C', "..XXX.X|.X...XX|X.....X|X......|X......|X......|X.....X|.X...X.|..XXX.." },
        { 'D', "XXXXX..|.X...X.|.X....X|.X....X|.X....X|.X....X|.X....X|.X...X.|XXXXX.." },
        { 'E', "XXXXXXX|.X....X|.X.....|.X..X..|.XXXX..|.X..X..|.X.....|.X....X|XXXXXXX" },
        { 'F', "XXXXXXX|.X....X|.X.....|.X..X..|.XXXX..|.X..X..|.X.....|.X.....|XXX...." },
        { 'G', "..XXX.X|.X...XX|X.....X|X......|X......|X...XXX|X....X.|.X...X.|..XXXX." },
        { 'H', "XXX.XXX|.X...X.|.X...X.|.X...X.|.XXXXX.|.X...X.|.X...X.|.X...X.|XXX.XXX" },
        { 'I', "XXX|.X.|.X.|.X.|.X.|.X.|.X.|.X.|XXX" },
        { 'J', "..XXX|...X.|...X.|...X.|...X.|...X.|...X.|X..X.|.XX.." },
        { 'K', "XXX.XXX|.X..X..|.X.X...|.XX....|.XX....|.X.X...|.X..X..|.X...X.|XXX..XX" },
        { 'L', "XXX....|.X.....|.X.....|.X.....|.X.....|.X.....|.X.....|.X....X|XXXXXXX" },
        { 'M', "XX.....XX|.XX...XX.|.X.X.X.X.|.X.X.X.X.|.X..X..X.|.X..X..X.|.X.....X.|.X.....X.|XXX...XXX" },
        { 'N', "XX...XXX|.XX...X.|.X.X..X.|.X.X..X.|.X..X.X.|.X..X.X.|.X...XX.|.X...XX.|XXX...X." },
        { 'O', "..XXX..|.X...X.|X.....X|X.....X|X.....X|X.....X|X.....X|.X...X.|..XXX.." },
        { 'P', "XXXXX..|.X...X.|.X...X.|.X...X.|.XXXX..|.X.....|.X.....|.X.....|XXX...." },
        { 'Q', "..XXX..|.X...X.|X.....X|X.....X|X.....X|X.....X|X..X..X|.X..XX.|..XXX.X" },
        { 'R', "XXXXX..|.X...X.|.X...X.|.X...X.|.XXXX..|.X.X...|.X..X..|.X...X.|XXX..XX" },
        { 'S', ".XXX.X|X...XX|X....X|.X....|..XX..|....X.|X....X|XX...X|X.XXX." },
        { 'T', "XXXXXXX|X..X..X|...X...|...X...|...X...|...X...|...X...|...X...|..XXX.." },
        { 'U', "XXX.XXX|.X...X.|.X...X.|.X...X.|.X...X.|.X...X.|.X...X.|.X...X.|..XXX.." },
        { 'V', "XXX.XXX|.X...X.|.X...X.|.X...X.|..X.X..|..X.X..|..X.X..|...X...|...X..." },
        { 'W', "XXX...XXX|.X.....X.|.X.....X.|.X..X..X.|.X..X..X.|.X.X.X.X.|.X.X.X.X.|..X...X..|..X...X.." },
        { 'X', "XX...XX|.X...X.|..X.X..|..X.X..|...X...|..X.X..|..X.X..|.X...X.|XX...XX" },
        { 'Y', "XX...XX|.X...X.|..X.X..|..X.X..|...X...|...X...|...X...|...X...|..XXX.." },
        { 'Z', "XXXXXXX|X....X.|....X..|....X..|...X...|..X....|..X....|.X....X|XXXXXXX" },
    };
    static readonly Dictionary<char, string> Small = new Dictionary<char, string>
    {
        { '0', "01110|10001|10011|10101|11001|10001|01110" }, { '1', "00100|01100|00100|00100|00100|00100|01110" },
        { '2', "01110|10001|00001|00010|00100|01000|11111" }, { '3', "11110|00001|00001|01110|00001|00001|11110" },
        { '4', "00010|00110|01010|10010|11111|00010|00010" }, { '5', "11111|10000|11110|00001|00001|10001|01110" },
        { '6', "00110|01000|10000|11110|10001|10001|01110" }, { '7', "11111|00001|00010|00100|01000|01000|01000" },
        { '8', "01110|10001|10001|01110|10001|10001|01110" }, { '9', "01110|10001|10001|01111|00001|00010|01100" },
        { '.', "00000|00000|00000|00000|00000|01100|01100" }, { ',', "00000|00000|00000|00000|01100|00100|01000" },
        { '!', "00100|00100|00100|00100|00100|00000|00100" }, { '?', "01110|10001|00001|00010|00100|00000|00100" },
        { ':', "00000|01100|01100|00000|01100|01100|00000" }, { '-', "00000|00000|00000|11111|00000|00000|00000" },
        { '\'', "00100|00100|01000|00000|00000|00000|00000" }, { '/', "00001|00010|00010|00100|01000|01000|10000" },
        { '%', "11001|11010|00010|00100|01000|01011|10011" }, { '<', "00010|00100|01000|10000|01000|00100|00010" },
        { '>', "01000|00100|00010|00001|00010|00100|01000" }, { '~', "00000|00000|01000|10101|00010|00000|00000" },
    };
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    public static Sprite RenderFancy(string text)
    {
        text = (text ?? "").ToUpperInvariant();
        string key = "fancy|" + text;
        if (cache.TryGetValue(key, out var s) && s != null) return s;
        var rows = new List<string[]>(); var xs = new List<int>(); var tops = new List<int>();
        int w = 0;
        foreach (char ch in text)
        {
            string g; int top = 0;
            if (!Serif.TryGetValue(ch, out g)) { if (Small.TryGetValue(ch, out g)) top = 1; else { w += 5; continue; } }
            var r = g.Split('|');
            rows.Add(r); xs.Add(w); tops.Add(top);
            w += r[0].Length + 2;
        }
        const int pad = 3, gh = 10;
        int W = Mathf.Max(1, w) + pad * 2, H = gh + pad * 2;
        var fill = new bool[W, H];
        for (int i = 0; i < rows.Count; i++)
            for (int r = 0; r < rows[i].Length; r++)
                for (int c = 0; c < rows[i][r].Length; c++)
                {
                    char p = rows[i][r][c];
                    if (p != 'X' && p != '1') continue;
                    int x = pad + xs[i] + c, y = pad + tops[i] + r;
                    fill[x, y] = true; fill[x + 1, y] = true;
                }
        Color32[] grad =
        {
            new Color32(255, 244, 200, 255), new Color32(255, 230, 150, 255), new Color32(250, 212, 112, 255), new Color32(242, 192, 86, 255),
            new Color32(232, 170, 66, 255), new Color32(218, 148, 52, 255), new Color32(198, 124, 42, 255), new Color32(176, 102, 34, 255),
            new Color32(150, 82, 28, 255), new Color32(124, 66, 24, 255),
        };
        bool F(int x, int y) => x >= 0 && y >= 0 && x < W && y < H && fill[x, y];
        var px = new Color32[W * H];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                Color32 c = new Color32(0, 0, 0, 0);
                if (F(x, y))
                {
                    c = grad[Mathf.Clamp(y - pad, 0, grad.Length - 1)];
                    if (!F(x, y - 1)) c = new Color32(255, 252, 232, 255);
                    else if (!F(x + 1, y) && !F(x, y + 1)) c = grad[grad.Length - 1];
                }
                else
                {
                    bool edge = false;
                    for (int dy = -1; dy <= 1 && !edge; dy++) for (int dx = -1; dx <= 1 && !edge; dx++) if (F(x + dx, y + dy)) edge = true;
                    if (edge) c = new Color32(26, 14, 8, 255);
                    else if (F(x - 2, y - 2) || F(x - 1, y - 2) || F(x - 2, y - 1)) c = new Color32(8, 4, 2, 150);
                }
                px[(H - 1 - y) * W + x] = c;
            }
        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        tex.SetPixels32(px);
        tex.Apply();
        s = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 16f);
        cache[key] = s;
        return s;
    }

    static readonly Dictionary<char, string> Blade = new Dictionary<char, string>
    {
        { 'A', "..XX..|.XXXX.|XX..XX|XX..XX|XXXXXX|XX..XX|XX..XX|XX..XX" },
        { 'B', "XXXXX.|XX..XX|XX.XX.|XXXX..|XX.XX.|XX..XX|XX..XX|XXXXX." },
        { 'C', ".XXXX.|XX..XX|XX....|XX....|XX....|XX....|XX..XX|.XXXX." },
        { 'D', "XXXX..|XX.XX.|XX..XX|XX..XX|XX..XX|XX..XX|XX.XX.|XXXX.." },
        { 'E', "XXXXXX|XX....|XX....|XXXXX.|XX....|XX....|XX....|XXXXXX" },
        { 'F', "XXXXXX|XX....|XX....|XXXXX.|XX....|XX....|XX....|XX...." },
        { 'G', ".XXXX.|XX..XX|XX....|XX....|XX.XXX|XX..XX|XX..XX|.XXXX." },
        { 'H', "XX..XX|XX..XX|XX..XX|XXXXXX|XX..XX|XX..XX|XX..XX|XX..XX" },
        { 'I', "XXXX|.XX.|.XX.|.XX.|.XX.|.XX.|.XX.|XXXX" },
        { 'J', "...XX|...XX|...XX|...XX|...XX|XX.XX|XX.XX|.XXX." },
        { 'K', "XX..XX|XX.XX.|XXXX..|XXX...|XXXX..|XX.XX.|XX..XX|XX..XX" },
        { 'L', "XX....|XX....|XX....|XX....|XX....|XX....|XX....|XXXXXX" },
        { 'M', "XX...XX|XXX.XXX|XXXXXXX|XX.X.XX|XX...XX|XX...XX|XX...XX|XX...XX" },
        { 'N', "XX..XX|XXX.XX|XXXXXX|XX.XXX|XX..XX|XX..XX|XX..XX|XX..XX" },
        { 'O', ".XXXX.|XX..XX|XX..XX|XX..XX|XX..XX|XX..XX|XX..XX|.XXXX." },
        { 'P', "XXXXX.|XX..XX|XX..XX|XXXXX.|XX....|XX....|XX....|XX...." },
        { 'Q', ".XXXX.|XX..XX|XX..XX|XX..XX|XX..XX|XX.XXX|XX..XX|.XXX.X" },
        { 'R', "XXXXX.|XX..XX|XX..XX|XXXXX.|XX.XX.|XX..XX|XX..XX|XX..XX" },
        { 'S', ".XXXXX|XX....|XX....|.XXXX.|....XX|....XX|....XX|XXXXX." },
        { 'T', "XXXXXX|..XX..|..XX..|..XX..|..XX..|..XX..|..XX..|..XX.." },
        { 'U', "XX..XX|XX..XX|XX..XX|XX..XX|XX..XX|XX..XX|XX..XX|.XXXX." },
        { 'V', "XX..XX|XX..XX|XX..XX|XX..XX|XX..XX|.XXXX.|.XXXX.|..XX.." },
        { 'W', "XX...XX|XX...XX|XX...XX|XX.X.XX|XXXXXXX|XXX.XXX|XX...XX|XX...XX" },
        { 'X', "XX..XX|XX..XX|.XXXX.|..XX..|.XXXX.|XX..XX|XX..XX|XX..XX" },
        { 'Y', "XX..XX|XX..XX|XX..XX|.XXXX.|..XX..|..XX..|..XX..|..XX.." },
        { 'Z', "XXXXXX|....XX|...XX.|..XX..|.XX...|XX....|XX....|XXXXXX" },
        { '\'', "XX|XX|X.|..|..|..|..|.." },
        { '-', "....|....|....|XXXX|....|....|....|...." },
    };

    public class BossStyle
    {
        public Color32 main, low, outline;
        public Color accent, epithet;
    }

    static Color32 C(int r, int g, int b) => new Color32((byte)r, (byte)g, (byte)b, 255);

    public static BossStyle StyleFor(string name)
    {
        string n = (name ?? "").ToUpperInvariant();
        if (n.Contains("BLIGHT") || n.Contains("SPORE"))
            return new BossStyle { main = C(196, 226, 112), low = C(130, 168, 72), outline = C(26, 22, 30), accent = new Color(0.62f, 0.78f, 0.38f), epithet = new Color(0.86f, 0.9f, 0.78f) };
        if (n.Contains("CRYPT") || n.Contains("GUARD"))
            return new BossStyle { main = C(232, 226, 206), low = C(170, 164, 150), outline = C(22, 20, 24), accent = new Color(0.62f, 0.6f, 0.56f), epithet = new Color(0.86f, 0.84f, 0.8f) };
        if (n.Contains("WARDEN") || n.Contains("FLAME"))
            return new BossStyle { main = C(244, 160, 76), low = C(196, 92, 52), outline = C(28, 14, 16), accent = new Color(0.86f, 0.5f, 0.28f), epithet = new Color(0.92f, 0.84f, 0.76f) };
        return new BossStyle { main = C(236, 232, 222), low = C(176, 170, 160), outline = C(20, 18, 24), accent = new Color(0.7f, 0.68f, 0.64f), epithet = new Color(0.88f, 0.86f, 0.82f) };
    }

    public static Sprite RenderBoss(string text)
    {
        var st = StyleFor(text);
        text = (text ?? "").ToUpperInvariant();
        string key = "boss|" + text;
        if (cache.TryGetValue(key, out var s) && s != null) return s;
        var rows = new List<string[]>(); var xs = new List<int>();
        int w = 0;
        foreach (char ch in text)
        {
            if (!Blade.TryGetValue(ch, out var g)) { w += 4; continue; }
            var r = g.Split('|');
            rows.Add(r); xs.Add(w);
            w += r[0].Length + 1;
        }
        const int pad = 2, gh = 8;
        int W = Mathf.Max(1, w) + pad * 2 + 1, H = gh + pad * 2 + 1;
        var fill = new bool[W, H];
        for (int i = 0; i < rows.Count; i++)
            for (int r = 0; r < rows[i].Length; r++)
                for (int c = 0; c < rows[i][r].Length; c++)
                    if (rows[i][r][c] == 'X') fill[pad + xs[i] + c, pad + r] = true;
        bool F(int x, int y) => x >= 0 && y >= 0 && x < W && y < H && fill[x, y];
        bool O(int x, int y) => F(x, y) || F(x - 1, y) || F(x + 1, y) || F(x, y - 1) || F(x, y + 1);
        var px = new Color32[W * H];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                Color32 c = new Color32(0, 0, 0, 0);
                if (F(x, y)) c = y - pad >= gh - 2 ? st.low : st.main;
                else if (O(x, y)) c = st.outline;
                else if (O(x - 1, y - 1)) c = new Color32(0, 0, 0, 140);
                px[(H - 1 - y) * W + x] = c;
            }
        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        tex.SetPixels32(px);
        tex.Apply();
        s = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 16f);
        cache[key] = s;
        return s;
    }

    public static Sprite Render(string text, int style = 3)
    {
        text = (text ?? "").ToUpperInvariant();
        string key = style + "|" + text;
        if (cache.TryGetValue(key, out var s) && s != null) return s;
        bool shadow = style == 4;

        var rows = new List<string[]>(); var xs = new List<int>(); var tops = new List<int>();
        int w = 0;
        foreach (char ch in text)
        {
            string g; int top = 0;
            if (!Serif.TryGetValue(ch, out g)) { if (Small.TryGetValue(ch, out g)) top = 1; else { w += 4; continue; } }
            var r = g.Split('|');
            rows.Add(r); xs.Add(w); tops.Add(top);
            w += r[0].Length + 1;
        }
        w = Mathf.Max(1, w) + 1;
        const int h = 10;
        var fill = new bool[w, h];
        for (int i = 0; i < rows.Count; i++)
            for (int r = 0; r < rows[i].Length; r++)
                for (int c = 0; c < rows[i][r].Length; c++)
                {
                    char p = rows[i][r][c];
                    if (p == 'X' || p == '1') fill[xs[i] + c, h - 1 - tops[i] - r] = true;
                }
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (fill[x, y]) px[y * w + x] = new Color32(255, 255, 255, 255);
                else if (shadow && x >= 1 && y + 1 < h && fill[x - 1, y + 1]) px[y * w + x] = new Color32(16, 30, 46, 255);
            }
        tex.SetPixels32(px);
        tex.Apply();
        s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
        cache[key] = s;
        return s;
    }
}
