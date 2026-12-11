using UnityEngine;
using UnityEngine.UI;

public class ChestUI : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    static readonly Color GoldText = new Color(0.88f, 0.69f, 0.31f, 1f), Cream = new Color(0.94f, 0.91f, 0.84f, 1f), Muted = new Color(0.72f, 0.68f, 0.8f, 1f);
    static void Skin(RectTransform rt, Sprite sprite) { var img = rt.GetComponent<Image>(); img.sprite = sprite; img.type = Image.Type.Sliced; img.color = Color.white; }
    static readonly Color Paper = new Color(0.98f, 0.88f, 0.66f, 1f), SlotCol = new Color(0.86f, 0.68f, 0.43f, 1f),
                          Ink = new Color(0.26f, 0.15f, 0.08f, 1f), WoodDark = new Color(0.24f, 0.13f, 0.07f, 1f), Wood = new Color(0.47f, 0.29f, 0.15f, 1f);
    const int Cols = 10;

    class Slot { public RectTransform rt; public Image bg, icon; public Text count; }

    string chestId;
    Font font;
    Slot[] chest, inv;
    Text info, note;
    float noteUntil;
    int openedFrame;

    public static bool Open(string chestId)
    {
        if (IsOpen) return false;
        if (FindFirstObjectByType<GameMenuUI>() == null) new GameObject("GameMenu").AddComponent<GameMenuUI>();
        var go = new GameObject("ChestUI");
        var ui = go.AddComponent<ChestUI>();
        ui.chestId = chestId;
        ui.Build();
        IsOpen = true;
        Time.timeScale = 0f;
        return true;
    }

    void Close()
    {
        AudioFx.Play("chest", 1.2f, 0.7f);
        IsOpen = false;
        Time.timeScale = 1f;
        PrologueHUD.DialogueClosedFrame = Time.frameCount;
        Destroy(gameObject);
    }

    void OnDestroy() { if (IsOpen) { IsOpen = false; Time.timeScale = 1f; } }

    void Update()
    {
        var s = GameState.Instance;
        if (Time.frameCount > openedFrame + 1 && (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Tab) || Pad.Back)) { Close(); return; }
        if (Time.frameCount > openedFrame + 1 && Input.GetMouseButtonDown(0))
        {
            Vector2 mp = Input.mousePosition;
            bool onX = RectTransformUtility.RectangleContainsScreenPoint(closeBtn, mp, null);
            bool outside = !RectTransformUtility.RectangleContainsScreenPoint(panelRt, mp, null) && !onX;
            if (onX || outside) { Close(); return; }
        }
        if (closeBtn != null)
        {
            bool hot = RectTransformUtility.RectangleContainsScreenPoint(closeBtn, Input.mousePosition, null);
            closeImg.color = hot ? new Color(1f, 0.7f, 0.6f, 1f) : Color.white;
        }

        int hc = Hover(chest), hi = Hover(inv);
        bool left = Input.GetMouseButtonDown(0), right = Input.GetMouseButtonDown(1);
        string hoverId = null;

        if (hc >= 0)
        {
            var c = s.ChestGet(chestId, hc);
            if (c != null)
            {
                hoverId = c.id;
                if (left || right)
                {
                    if (!s.CanReceive(c.id)) Note("Your bag is full.");
                    else
                    {
                        int n = left ? c.count : 1;
                        string id = c.id;
                        s.ChestRemove(chestId, hc, n);
                        s.Receive(id, n);
                        AudioFx.Play(id == "gold" ? "coin" : "pickup", 1f, 0.7f);
                    }
                }
            }
        }
        else if (hi >= 0)
        {
            string id = s.GetSlot(InvIndex(hi));
            if (!string.IsNullOrEmpty(id))
            {
                hoverId = id;
                if (left || right)
                {
                    if (!GameState.CanStore(id)) Note("Better keep that with you.");
                    else if (!s.ChestHasRoom(chestId, id)) Note("The chest is full.");
                    else
                    {
                        int n = s.RemoveFromPlayer(id, left);
                        if (n > 0) { s.ChestAdd(chestId, id, n); AudioFx.Play("menu", 0.9f); }
                    }
                }
            }
        }

        info.text = string.IsNullOrEmpty(hoverId) ? "" : GameMenuUI.NameOf(hoverId);
        if (note.gameObject.activeSelf && Time.unscaledTime > noteUntil) note.gameObject.SetActive(false);
        Refresh(s);
    }

    void Note(string text)
    {
        note.text = text;
        note.gameObject.SetActive(true);
        noteUntil = Time.unscaledTime + 1.6f;
        AudioFx.Play("menu", 0.6f);
    }

    static int InvIndex(int ui) => ui < GameState.BackpackSize ? ui + GameState.HotbarSize : ui - GameState.BackpackSize;

    int Hover(Slot[] slots)
    {
        for (int i = 0; i < slots.Length; i++)
            if (RectTransformUtility.RectangleContainsScreenPoint(slots[i].rt, Input.mousePosition, null)) return i;
        return -1;
    }

    void Refresh(GameState s)
    {
        for (int i = 0; i < chest.Length; i++)
        {
            var c = s.ChestGet(chestId, i);
            Show(chest[i], c != null ? c.id : null, c != null ? c.count : 0);
        }
        for (int i = 0; i < inv.Length; i++)
        {
            string id = s.GetSlot(InvIndex(i));
            int n = string.IsNullOrEmpty(id) ? 0 : (id == "potion" || GameState.IsStack(id)) ? s.Count(id) : 1;
            Show(inv[i], id, n);
        }
    }

    static void Show(Slot slot, string id, int count)
    {
        var sp = string.IsNullOrEmpty(id) ? null : GameMenuUI.Icon(id);
        slot.icon.sprite = sp;
        slot.icon.enabled = sp != null;
        slot.count.text = count > 1 ? count.ToString() : "";
        bool over = RectTransformUtility.RectangleContainsScreenPoint(slot.rt, Input.mousePosition, null);
        slot.bg.sprite = over ? PixelIcons.SlotSelected : PixelIcons.Slot;
        slot.bg.color = Color.white;
    }

    void Build()
    {
        openedFrame = Time.frameCount;
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var dim = Box(transform, Vector2.zero, new Vector2(4000, 4000), new Color(0f, 0f, 0f, 0.45f), false);
        var panel = Box(transform, Vector2.zero, new Vector2(1200, 840), Wood, false);
        Skin(panel, PixelIcons.DialogPanel);
        ParchmentScope.On(gameObject);
        panelRt = panel;
        var paper = Box(panel, Vector2.zero, new Vector2(1140, 760), new Color(0f, 0f, 0f, 0f), false);

        Label(paper, "Chest", new Vector2(-516, 340), 44, TextAnchor.MiddleLeft, GoldText);
        info = Label(paper, "", new Vector2(516, 340), 32, TextAnchor.MiddleRight, Cream);
        chest = Grid(paper, GameState.ChestSize, 250f);
        Label(paper, "Inventory", new Vector2(-516, 62), 44, TextAnchor.MiddleLeft, GoldText);
        inv = new Slot[GameState.InventorySize];
        var backpack = Grid(paper, GameState.BackpackSize, -28f);
        var hotbar = Grid(paper, GameState.HotbarSize, -256f);
        for (int i = 0; i < backpack.Length; i++) inv[i] = backpack[i];
        for (int i = 0; i < hotbar.Length; i++) inv[backpack.Length + i] = hotbar[i];
        Label(paper, TouchControls.Adapt("Left-click moves a stack   -   right-click moves one"), new Vector2(0, -338), 28, TextAnchor.MiddleCenter, Muted);
        note = Label(paper, "", new Vector2(0, 62), 36, TextAnchor.MiddleCenter, new Color(0.95f, 0.45f, 0.4f, 1f));
        note.gameObject.SetActive(false);

        closeBtn = Box(panel, new Vector2(586f, 416f), new Vector2(104f, 104f), Wood, false);
        Skin(closeBtn, PixelIcons.DialogPanel);
        closeImg = closeBtn.GetComponent<Image>();
        var x = Label(closeBtn, "X", Vector2.zero, 56, TextAnchor.MiddleCenter, GoldText);
        ((RectTransform)x.transform).sizeDelta = new Vector2(104f, 104f);
        x.fontStyle = FontStyle.Bold;
        Refresh(GameState.Instance);
    }

    RectTransform panelRt, closeBtn;
    Image closeImg;

    Slot[] Grid(RectTransform parent, int count, float topY)
    {
        var slots = new Slot[count];
        const float size = 96f, gap = 8f;
        float left = -((Cols - 1) * (size + gap)) * 0.5f;
        for (int i = 0; i < count; i++)
        {
            var rt = Box(parent, new Vector2(left + (i % Cols) * (size + gap), topY - (i / Cols) * (size + gap)), new Vector2(size, size), SlotCol, false);
            Skin(rt, PixelIcons.Slot);
            var icon = Box(rt, Vector2.zero, new Vector2(72, 72), Color.white, false).GetComponent<Image>();
            icon.preserveAspect = true;
            var count2 = Label(rt, "", new Vector2(-8, -30), 30, TextAnchor.MiddleRight, Color.white);
            count2.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.9f);
            ((RectTransform)count2.transform).sizeDelta = new Vector2(80, 36);
            slots[i] = new Slot { rt = rt, bg = rt.GetComponent<Image>(), icon = icon, count = count2 };
        }
        return slots;
    }

    static RectTransform Box(Transform parent, Vector2 pos, Vector2 size, Color color, bool outlined)
    {
        var go = new GameObject("Box", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        if (outlined)
        {
            var o = go.AddComponent<Outline>();
            o.effectColor = WoodDark; o.effectDistance = new Vector2(4, 4); o.useGraphicAlpha = false;
        }
        return rt;
    }

    Text Label(Transform parent, string text, Vector2 pos, int size, TextAnchor align, Color color)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
        go.AddComponent<PixelTextView>();
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(1000, 50);
        if (align == TextAnchor.MiddleLeft) rt.pivot = new Vector2(0f, 0.5f);
        if (align == TextAnchor.MiddleRight) rt.pivot = new Vector2(1f, 0.5f);
        var t = go.GetComponent<Text>();
        t.font = font; t.fontSize = size; t.alignment = align; t.color = color; t.text = text;
        t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }
}
