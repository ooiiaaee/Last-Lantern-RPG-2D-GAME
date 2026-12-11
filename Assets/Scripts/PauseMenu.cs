using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(-500)]
public class PauseMenu : MonoBehaviour
{
    public static bool Paused { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded += (s, m) => Attach();
        Attach();
    }

    static void Attach()
    {
        Paused = false;
        if (Time.timeScale == 0f) Time.timeScale = 1f;
        if (SceneManager.GetActiveScene().name == "MainMenu") return;
        if (FindFirstObjectByType<PauseMenu>() != null) return;
        new GameObject("PauseMenu").AddComponent<PauseMenu>();
    }

    static readonly Color Ink = new Color(0.95f, 0.92f, 0.84f, 1f);
    static readonly Color Hot = new Color(1f, 0.8f, 0.4f, 1f);
    static readonly Color Dim = new Color(0.62f, 0.6f, 0.68f, 1f);
    static readonly Color Gold = new Color(0.88f, 0.69f, 0.31f, 1f);
    static readonly Color Panel = new Color(0.08f, 0.07f, 0.12f, 0.97f);

    GameObject root;
    RectTransform window;
    readonly List<Text> rows = new List<Text>();
    Image highlight, divider;
    Text titleText;
    Font font;
    string[] labels;
    int sel, page;
    bool lockedBefore;
    float music, sfx;
    List<GameOptions.Option> options;
    int Back => labels.Length - 1;
    bool IsSlider(int i) => page == 1 && i < 2;
    bool IsOption(int i) => page == 1 && i >= 2 && i < Back;
    bool padSide;

    void Awake() => Build();

    void Update()
    {
        if (!Paused)
        {
            if ((Input.GetKeyDown(KeyCode.Escape) || Pad.Pause || TouchControls.PauseDown) && CanPause()) Open();
            return;
        }
        Time.timeScale = 0f;
        if (Input.GetKeyDown(KeyCode.Escape) || Pad.Back) { if (page == 1) ShowMain(); else Close(); return; }
        if (Pad.Pause) { Close(); return; }

        int n = labels.Length;
        if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow) || Pad.NavY < 0) { sel = (sel - 1 + n) % n; Tick(); Refresh(); }
        if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow) || Pad.NavY > 0) { sel = (sel + 1) % n; Tick(); Refresh(); }
        int hover = -1;
        for (int i = 0; i < rows.Count; i++)
            if (rows[i].gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)rows[i].transform, Input.mousePosition, null)) hover = i;
        if (hover >= 0 && hover != sel && (Input.GetAxisRaw("Mouse X") != 0f || Input.GetAxisRaw("Mouse Y") != 0f)) { sel = hover; Tick(); Refresh(); }

        if (Input.GetMouseButtonDown(0) && hover >= 0 && hover != sel) { sel = hover; Refresh(); }
        if (IsOption(sel))
        {
            int d = (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) ? -1 : (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) ? 1 : 0;
            if ((Input.GetMouseButtonDown(0) && hover == sel) || Pad.Confirm || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space)) d = 1;
            if (Input.GetMouseButtonDown(1) && hover == sel) d = -1;
            float hx = Input.GetAxisRaw("Horizontal"); if (Mathf.Abs(hx) > 0.6f && !padSide && d == 0) d = hx > 0f ? 1 : -1; padSide = Mathf.Abs(hx) > 0.6f;
            if (d != 0) { options[sel - 2].step(d); AudioFx.Play("menu", 1f + d * 0.1f); Labels(); Refresh(); }
            return;
        }
        if (IsSlider(sel))
        {
            int d = (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) ? -1 : (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) ? 1 : 0;
            if (Input.GetMouseButtonDown(0) && hover == sel) d = (sel == 0 ? music : sfx) >= 0.99f ? -10 : 1;
            if (Pad.Confirm) d = 1;
            float hx = Input.GetAxisRaw("Horizontal"); if (Mathf.Abs(hx) > 0.6f && !padSide) d = hx > 0f ? 1 : -1; padSide = Mathf.Abs(hx) > 0.6f;
            if (Input.GetMouseButtonDown(1) && hover == sel) d = -1;
            if (d != 0) Adjust(sel, d);
            return;
        }
        bool click = Input.GetMouseButtonDown(0) && hover == sel;
        if (click || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space) || Pad.Confirm) Choose();
    }

    bool CanPause()
    {
        if (ChestUI.IsOpen || GameMenuUI.MenuOpen) return false;
        var hud = PrologueHUD.Instance;
        if (hud != null && (hud.DialogueOpen || hud.InCutscene())) return false;
        var p = GameObject.FindWithTag("Player");
        var pc = p != null ? p.GetComponent<PlayerCombat>() : null;
        return pc == null || pc.Health > 0;
    }

    void Open()
    {
        Paused = true;
        var p = GameObject.FindWithTag("Player");
        var pc = p != null ? p.GetComponent<PlayerCombat>() : null;
        lockedBefore = pc != null && pc.InputLocked;
        PlayerLock.Set(true);
        Time.timeScale = 0f;
        AudioFx.Play("menu", 0.8f);
        music = AudioFx.Music01; sfx = AudioFx.Sfx01;
        root.SetActive(true);
        ShowMain();
    }

    void Close()
    {
        Paused = false;
        Time.timeScale = 1f;
        if (!lockedBefore) PlayerLock.Set(false);
        PrologueHUD.DialogueClosedFrame = Time.frameCount;
        AudioFx.Play("menu", 0.6f);
        root.SetActive(false);
    }

    void ShowMain() { page = 0; sel = 0; labels = new[] { "Resume", "Settings", "Quit to Title" }; Refresh(); }
    void ShowSettings() { page = 1; sel = 0; Labels(); Refresh(); }

    void Labels()
    {
        if (options == null) options = GameOptions.All();
        var l = new List<string> { "Music  <  " + Mathf.RoundToInt(music * 100f) + "%  >", "Sound  <  " + Mathf.RoundToInt(sfx * 100f) + "%  >" };
        foreach (var o in options) l.Add(o.Label);
        l.Add("Back");
        labels = l.ToArray();
    }

    void Adjust(int which, int d)
    {
        if (which == 0) music = Mathf.Clamp01(Mathf.Round((music + d * 0.1f) * 10f) / 10f);
        else sfx = Mathf.Clamp01(Mathf.Round((sfx + d * 0.1f) * 10f) / 10f);
        AudioFx.SetVolumes(music, sfx, true);
        AudioFx.Play("menu", 1f + d * 0.1f);
        Labels(); Refresh();
    }

    void Choose()
    {
        AudioFx.Play("menu", 1.2f);
        if (page == 1) { if (sel == Back) ShowMain(); else if (IsSlider(sel)) Adjust(sel, 1); return; }
        if (sel == 0) Close();
        else if (sel == 1) ShowSettings();
        else
        {
            Paused = false;
            Time.timeScale = 1f;
            if (PrologueHUD.Instance != null) PrologueHUD.Instance.FadeOutAndLoad("MainMenu", 0.6f);
            else SceneManager.LoadScene("MainMenu");
            root.SetActive(false);
        }
    }

    void Tick() => AudioFx.Play("menu", 1.35f, 0.4f);

    void Build()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var canvasGo = new GameObject("PauseCanvas", typeof(Canvas), typeof(CanvasScaler));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 400;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        root = canvasGo;

        var dim = Img(canvasGo.transform, "Dim", null, new Color(0.02f, 0.02f, 0.05f, 0.6f));
        var drt = (RectTransform)dim.transform;
        drt.anchorMin = Vector2.zero; drt.anchorMax = Vector2.one; drt.offsetMin = drt.offsetMax = Vector2.zero;

        var edge = Img(canvasGo.transform, "Edge", null, Gold);
        window = (RectTransform)edge.transform;
        var win = Img(window, "Window", null, Panel);
        var wrt = (RectTransform)win.transform;
        wrt.anchorMin = Vector2.zero; wrt.anchorMax = Vector2.one;
        wrt.offsetMin = new Vector2(4f, 4f); wrt.offsetMax = new Vector2(-4f, -4f);

        titleText = Label(window, 66);
        titleText.text = "Paused";
        titleText.color = Gold;
        divider = Img(window, "Divider", null, new Color(Gold.r, Gold.g, Gold.b, 0.6f));
        ((RectTransform)divider.transform).sizeDelta = new Vector2(220f, 3f);

        highlight = Img(window, "Highlight", null, new Color(Gold.r, Gold.g, Gold.b, 0.16f));
        for (int i = 0; i < 10; i++) rows.Add(Label(window, 44));
        root.SetActive(false);
    }

    Text Label(Transform parent, int size)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
        go.AddComponent<PixelTextView>();
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(1000f, 80f);
        var t = go.GetComponent<Text>();
        t.font = font;
        t.fontSize = size;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    void Refresh()
    {
        int n = labels.Length;
        float gap = n > 4 ? 64f : 84f;
        float w = page == 1 ? 900f : 620f;
        float h = 240f + (n - 1) * gap;
        window.sizeDelta = new Vector2(w, h);
        float top = h * 0.5f;
        ((RectTransform)titleText.transform).anchoredPosition = new Vector2(0f, top - 70f);
        ((RectTransform)divider.transform).anchoredPosition = new Vector2(0f, top - 120f);
        for (int i = 0; i < rows.Count; i++)
        {
            bool on = i < n;
            rows[i].gameObject.SetActive(on);
            if (!on) continue;
            ((RectTransform)rows[i].transform).anchoredPosition = new Vector2(0f, top - 170f - i * gap);
            ((RectTransform)rows[i].transform).sizeDelta = new Vector2(w - 80f, gap - 12f);
            rows[i].text = labels[i];
            rows[i].color = i == sel ? Hot : (page == 1 && i == Back ? Dim : Ink);
        }
        var hrt = (RectTransform)highlight.transform;
        hrt.sizeDelta = new Vector2(w - 80f, gap - 12f);
        hrt.anchoredPosition = new Vector2(0f, top - 170f - sel * gap);
    }

    static Image Img(Transform parent, string name, Sprite sprite, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        return img;
    }
}
