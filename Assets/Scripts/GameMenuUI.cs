using System.Text;
using UnityEngine;
using UnityEngine.UI;

public class GameMenuUI : MonoBehaviour
{
    public KeyCode toggleKey = KeyCode.Tab;
    public Sprite coinIcon, potionIcon, shieldIcon, lanternIcon, locketIcon, swordIcon, knivesIcon, keyIcon;

    static readonly Color Gold = new Color(0.88f, 0.69f, 0.31f, 1f);

    Font font;
    Text goldText, questText;

    static readonly Color Wood = new Color(0.47f, 0.29f, 0.15f, 0.98f), WoodDark = new Color(0.24f, 0.13f, 0.07f, 1f);
    static readonly Color Paper = new Color(0.98f, 0.88f, 0.66f, 1f), SlotCol = new Color(0.86f, 0.68f, 0.43f, 1f), Ink = new Color(0.26f, 0.15f, 0.08f, 1f);
    readonly Image[] invSlots = new Image[GameState.InventorySize];
    readonly Image[] invIcons = new Image[GameState.InventorySize];
    readonly Text[] invCounts = new Text[GameState.InventorySize];
    RectTransform tabInv, tabQuest, tabMap, tabRecords, bagClose, bagWindow;
    GameObject invPage, questPage, mapPage, recordsPage;
    Text recordsStats, recordsAch, recordsHead;
    AreaMap areaMap;
    Text infoName, infoDesc, statsText;
    Image portrait, heldIcon;
    int page, held = -1, hoverSlot = -1;
    Image infoIcon;
    Text infoType, infoHint, titleText, bagGold;
    readonly System.Collections.Generic.List<Image> heartIcons = new System.Collections.Generic.List<Image>();
    static readonly Color Cream = new Color(0.97f, 0.94f, 0.86f, 1f), GoldText = new Color(0.98f, 0.85f, 0.5f, 1f), Muted = new Color(0.66f, 0.62f, 0.76f, 1f);

    RectTransform canvasRect, badge, arrow;
    GameObject tracker;
    Text trackerTitle, trackerStep;
    RectTransform trackerRule;
    const float TrackerPad = 24f;
    string trackerSized;
    float nextGuide;
    Transform guideTarget;
    static GameMenuUI active;
    GameObject panel;

    GameObject hotbarRoot;
    readonly Image[] slotFrames = new Image[GameState.HotbarSize];
    readonly Image[] slotIcons = new Image[GameState.HotbarSize];
    readonly Text[] slotCounts = new Text[GameState.HotbarSize];
    Text itemName;
    float itemNameUntil;
    int shownSelection = -1;

    static Sprite[] iconCache;

    void Awake()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (coinIcon != null) iconCache = new[] { coinIcon, potionIcon, shieldIcon, lanternIcon, locketIcon, swordIcon, knivesIcon, keyIcon };
        else if (iconCache != null)
        {
            coinIcon = iconCache[0]; potionIcon = iconCache[1]; shieldIcon = iconCache[2]; lanternIcon = iconCache[3];
            locketIcon = iconCache[4]; swordIcon = iconCache[5]; knivesIcon = iconCache[6]; keyIcon = iconCache[7];
        }
        LoadMissingIcons();
        Build();
    }

    void LoadMissingIcons()
    {
        Sprite Find(string sheet, int i)
        {
            foreach (var sp in Resources.LoadAll<Sprite>("Icons/" + sheet)) if (sp.name == $"{sheet}_{i}") return sp;
            return null;
        }
        if (coinIcon == null) coinIcon = Find("icons_items", 0);
        if (potionIcon == null) potionIcon = Find("icons_items", 2);
        if (locketIcon == null) locketIcon = Find("icons_items", 3);
        if (shieldIcon == null) shieldIcon = Find("icons_items", 4);
        if (lanternIcon == null) lanternIcon = Find("icons_items", 5);
        if (swordIcon == null) swordIcon = Find("icons_sword", 0);
        if (keyIcon == null) keyIcon = Find("icons_crypt", 9);
        if (knivesIcon == null) knivesIcon = Find("icons_crypt", 12);
    }

    System.Collections.IEnumerator TabTutorial()
    {
        yield return new WaitForSecondsRealtime(4.5f);
        var s = GameState.Instance;
        var hud = PrologueHUD.Instance;
        if (s.HasFlag("tut_tab") || hud == null) yield break;
        hud.ShowStep("Press TAB to open your inventory");
        while (!s.HasFlag("tut_tab")) yield return null;
        hud.HideStep();
        hud.ShowCaption("Click an item to pick it up and move it. The ! in the corner shows your quests.", 4f);
    }

    void OnEnable() => GameState.Instance.OnChanged += Refresh;
    void OnDisable() { if (GameState.Exists) GameState.Instance.OnChanged -= Refresh; }
    void Start()
    {
        Refresh();
    }

    public static bool MenuOpen => active != null && active.panel != null && active.panel.activeSelf;

    public static bool PointerOverUI()
    {
        if (ChestUI.IsOpen || TouchControls.PointerOnControls) return true;
        if (OverHotbar(Input.mousePosition)) return true;
        if (PrologueHUD.Instance != null && PrologueHUD.Instance.PointerOverPrompt()) return true;
        if (active == null) return false;
        if (active.panel != null && active.panel.activeSelf) return true;
        return active.badge != null && active.badge.gameObject.activeInHierarchy &&
               RectTransformUtility.RectangleContainsScreenPoint(active.badge, Input.mousePosition, null);
    }

    void ShowPage(int p)
    {
        AudioFx.Play("menu", 1.1f, 0.6f);
        page = p; held = -1;
        Refresh();
        if (p == 2 && areaMap != null) areaMap.Show();
        if (p == 3) FillRecords();
    }

    void FillRecords()
    {
        var s = GameState.Instance;
        recordsStats.text = Records.StatsText(s);
        recordsAch.text = Records.AchievementsText(s, out int got);
        recordsHead.text = "Achievements   " + got + " / " + Records.All.Length;
    }

    void Open(int whichPage)
    {
        GameState.Instance.SetFlag("tut_tab");
        AudioFx.Play("menu");
        page = whichPage;
        panel.SetActive(true);
        Time.timeScale = 0f;
        var p = GameObject.FindWithTag("Player");
        var psr = p != null ? p.GetComponent<SpriteRenderer>() : null;
        portrait.sprite = psr != null ? psr.sprite : null;
        portrait.enabled = portrait.sprite != null;
        Refresh();
        if (whichPage == 2 && areaMap != null) areaMap.Show();
        if (whichPage == 3) FillRecords();
    }

    void Close()
    {
        AudioFx.Play("menu", 0.8f);
        held = -1;
        panel.SetActive(false);
        Time.timeScale = 1f;
        Refresh();
    }

    bool Over(RectTransform rt) => rt != null && rt.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(rt, Input.mousePosition, null);

    void UpdateWindow()
    {
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(toggleKey) || Input.GetKeyDown(KeyCode.I) || Pad.Bag || Pad.Back) { Close(); return; }
        if (Input.GetMouseButtonDown(0) && (Over(badge) || Over(bagClose))) { Close(); return; }
        if (Input.GetMouseButtonDown(0) && !Over(bagWindow) && !Over(tabInv) && !Over(tabQuest) && !Over(tabMap) && !Over(tabRecords)) { Close(); return; }
        if (Input.GetMouseButtonDown(0) && Over(tabRecords)) { ShowPage(3); return; }
        if (Input.GetMouseButtonDown(0) && Over(tabInv)) { page = 0; held = -1; Refresh(); return; }
        if (Input.GetMouseButtonDown(0) && Over(tabQuest)) { page = 1; held = -1; Refresh(); return; }
        if (Input.GetMouseButtonDown(0) && Over(tabMap)) { ShowPage(2); return; }
        if (Input.GetKeyDown(KeyCode.M)) { if (page == 2) Close(); else ShowPage(2); return; }
        if (Input.GetKeyDown(KeyCode.JoystickButton4)) { ShowPage((page + 3) % 4); return; }
        if (Input.GetKeyDown(KeyCode.JoystickButton5)) { ShowPage((page + 1) % 4); return; }

        var s = GameState.Instance;
        int hover = -1;
        if (page == 0)
            for (int i = 0; i < GameState.InventorySize; i++)
                if (Over((RectTransform)invSlots[i].transform)) { hover = i; break; }

        string shown = held >= 0 ? s.GetSlot(held) : hover >= 0 ? s.GetSlot(hover) : null;
        hoverSlot = hover;
        if (page == 0) { ShowInfo(shown); PaintSlots(s); }

        if (page == 0 && Input.GetMouseButtonDown(0))
        {
            if (held < 0) { if (hover >= 0 && !string.IsNullOrEmpty(s.GetSlot(hover))) { held = hover; AudioFx.Play("menu", 1.25f, 0.6f); } }
            else
            {
                if (hover >= 0) s.SwapSlots(held, hover);
                held = -1;
                AudioFx.Play("menu", 0.9f, 0.6f);
            }
            Refresh();
        }
        if (Input.GetMouseButtonDown(1))
        {
            string id = hover >= 0 ? s.GetSlot(hover) : null;
            if (held < 0 && !string.IsNullOrEmpty(id))
            {
                var p = GameObject.FindWithTag("Player");
                var pc = p != null ? p.GetComponent<PlayerCombat>() : null;
                if (pc != null && pc.UseItem(id)) { Refresh(); return; }
            }
            held = -1;
            Refresh();
        }

        heldIcon.gameObject.SetActive(held >= 0);
        if (held >= 0)
        {
            heldIcon.sprite = IconFor(s.GetSlot(held));
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, Input.mousePosition, null, out var local);
            ((RectTransform)heldIcon.transform).anchoredPosition = local + new Vector2(18f, -18f);
        }
    }

    void Update()
    {
        active = this;
        if (ChestUI.IsOpen || PauseMenu.Paused) return;
        var hud = PrologueHUD.Instance;
        bool talking = hud != null && hud.DialogueOpen;
        hotbarRoot.SetActive(!talking);
        UpdateGuide(talking);
        if (panel.activeSelf) { UpdateWindow(); return; }
        if (!talking && Input.GetMouseButtonDown(0) && Over(badge)) { Open(1); return; }

        if (!talking && !panel.activeSelf)
        {
            var s = GameState.Instance;
            for (int i = 0; i < GameState.HotbarSize; i++)
            {
                var key = i < 9 ? KeyCode.Alpha1 + i : KeyCode.Alpha0;
                if (Input.GetKeyDown(key)) s.SelectSlot(i);
            }
            if (Input.GetMouseButtonDown(0))
                for (int i = 0; i < GameState.HotbarSize; i++)
                    if (slotFrames[i] != null && Over(slotFrames[i].rectTransform)) { s.SelectSlot(i); AudioFx.Play("menu", 1.2f, 0.5f); break; }
            float wheel = Input.mouseScrollDelta.y;
            if (wheel > 0.01f) s.SelectSlot(s.selectedSlot - 1);
            else if (wheel < -0.01f) s.SelectSlot(s.selectedSlot + 1);
        }
        if (itemName.gameObject.activeSelf && Time.unscaledTime > itemNameUntil) itemName.gameObject.SetActive(false);

        if (talking) return;
        if (Input.GetKeyDown(toggleKey) || Input.GetKeyDown(KeyCode.I) || Pad.Bag) Open(0);
        else if (Input.GetKeyDown(KeyCode.M)) Open(2);
    }

    float nextFightCheck;
    bool fighting;

    bool InFight()
    {
        var hud = PrologueHUD.Instance;
        if (hud != null && hud.EnemyBarVisible) return true;
        if (Time.unscaledTime < nextFightCheck) return fighting;
        nextFightCheck = Time.unscaledTime + 0.3f;
        fighting = false;
        var p = GameObject.FindWithTag("Player");
        if (p == null) return false;
        foreach (var e in FindObjectsByType<EnemyAI>(FindObjectsSortMode.None))
            if (e.Engaged && Vector2.Distance(e.transform.position, p.transform.position) < 9f) { fighting = true; break; }
        if (!fighting)
            foreach (var b in FindObjectsByType<BruteEnemy>(FindObjectsSortMode.None))
                if (b.aiEnabled && b.Current != BruteEnemy.State.Dead) { fighting = true; break; }
        return fighting;
    }

    void FitTracker()
    {
        var srt = (RectTransform)trackerStep.transform;
        srt.sizeDelta = new Vector2(500f, 200f);
        Vector2 st = PixelTextView.Measure(trackerStep), ti = PixelTextView.Measure(trackerTitle);
        float inner = Mathf.Clamp(Mathf.Max(st.x, ti.x), 220f, 500f);
        srt.sizeDelta = new Vector2(inner, st.y + 6f);
        ((RectTransform)trackerTitle.transform).sizeDelta = new Vector2(inner, 36f);
        ((RectTransform)tracker.transform).sizeDelta = new Vector2(inner + TrackerPad * 2f, 66f + st.y + 22f);
    }

    void UpdateGuide(bool talking)
    {
        if (Time.unscaledTime >= nextGuide)
        {
            nextGuide = Time.unscaledTime + 0.4f;
            var o = QuestGuide.Current();
            trackerTitle.text = o.title;
            trackerStep.text = o.step;
            if (trackerSized != o.title + "|" + o.step) { trackerSized = o.title + "|" + o.step; FitTracker(); }
            guideTarget = QuestGuide.FindTarget(o);
        }
        tracker.SetActive(!talking && !panel.activeSelf);
        badge.gameObject.SetActive(!talking);

        var cam = Camera.main;
        var player = GameObject.FindWithTag("Player");
        bool show = !talking && !panel.activeSelf && guideTarget != null && cam != null;
        if (show && guideTarget.GetComponentInParent<BruteEnemy>() != null) show = false;
        if (show && InFight()) show = false;
        if (show && player != null && Vector2.Distance(player.transform.position, guideTarget.position) < 1.3f) show = false;
        arrow.gameObject.SetActive(show);
        if (!show) return;

        Vector3 sp = cam.WorldToScreenPoint(guideTarget.position + new Vector3(0f, 1.6f, 0f));
        float margin = 70f;
        bool onScreen = sp.z > 0f && sp.x > margin && sp.x < Screen.width - margin && sp.y > margin && sp.y < Screen.height - margin;
        Vector2 screen;
        float angle;
        if (onScreen)
        {
            screen = new Vector2(sp.x, sp.y + Mathf.Sin(Time.unscaledTime * 5f) * 8f);
            angle = 180f;
        }
        else
        {
            Vector2 centre = new Vector2(Screen.width, Screen.height) * 0.5f;
            Vector2 dir = ((Vector2)sp - centre);
            if (sp.z < 0f) dir = -dir;
            dir = dir.sqrMagnitude < 0.01f ? Vector2.up : dir.normalized;
            float sx = (centre.x - margin) / Mathf.Max(0.001f, Mathf.Abs(dir.x));
            float sy = (centre.y - margin) / Mathf.Max(0.001f, Mathf.Abs(dir.y));
            screen = centre + dir * Mathf.Min(sx, sy);
            angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
        }
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out var local);
        arrow.anchoredPosition = local;
        arrow.localRotation = Quaternion.Euler(0f, 0f, angle);
        float pulse = 1f + 0.08f * Mathf.Sin(Time.unscaledTime * 6f);
        arrow.localScale = Vector3.one * pulse;
    }

    void OnDestroy() { if (panel != null && panel.activeSelf) Time.timeScale = 1f; }

    void Refresh()
    {
        var s = GameState.Instance;
        if (this == null || goldText == null || s == null) return;
        goldText.text = s.gold.ToString();
        RefreshHotbar(s);

        if (s.potions <= 0 && System.Array.IndexOf(s.hotbar, "potion") >= 0) { s.RemoveFromHotbar("potion"); return; }
        if (panel != null && panel.activeSelf) RefreshWindow(s);

        var q = new StringBuilder();
        if (s.quests.Count == 0) q.Append("No quests yet. Talk to the villagers.");
        foreach (var quest in s.quests)
        {
            string head = quest.done ? "<color=#7aa86a>[Done]</color> " : (quest.side ? "<color=#9ab4dc>[Side]</color> " : "<color=#E0B050>[Main]</color> ");
            q.Append(head).Append(quest.title);
            if (quest.goal > 1) q.Append($"   {quest.progress}/{quest.goal}");
            q.Append('\n').Append("<size=27><color=#C9C2DA>").Append(quest.description).Append("</color></size>\n\n");
        }
        questText.text = q.ToString();
    }

    void RefreshWindow(GameState s)
    {
        invPage.SetActive(page == 0);
        questPage.SetActive(page == 1);
        mapPage.SetActive(page == 2);
        recordsPage.SetActive(page == 3);
        StyleTab(tabRecords, page == 3);
        StyleTab(tabInv, page == 0);
        StyleTab(tabQuest, page == 1);
        StyleTab(tabMap, page == 2);
        titleText.text = page == 0 ? "Bag" : page == 1 ? "Quests" : page == 2 ? AreaMap.AreaName(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name) : "Records";
        bagGold.text = s.gold.ToString();
        for (int i = 0; i < GameState.InventorySize; i++)
        {
            string id = s.GetSlot(i);
            var icon = IconFor(id);
            invIcons[i].sprite = icon;
            invIcons[i].enabled = icon != null;
            int n = id == "potion" || GameState.IsStack(id) ? s.Count(id) : 0;
            invCounts[i].text = n > 1 ? n.ToString() : "";
        }
        PaintSlots(s);
        var p = GameObject.FindWithTag("Player");
        var pc = p != null ? p.GetComponent<PlayerCombat>() : null;
        int food = s.Count("apple") + s.Count("bread");
        statsText.text = $"Gold        {s.gold}\nPotions     {s.potions}\nFood        {food}";
        int max = pc != null ? pc.maxHealth : 0, hp = pc != null ? pc.Health : 0;
        for (int i = 0; i < heartIcons.Count; i++)
        {
            var h = heartIcons[i];
            h.enabled = i < max;
            h.sprite = i < hp ? PixelIcons.HeartFull : PixelIcons.HeartEmpty;
            ((RectTransform)h.transform).anchoredPosition = new Vector2((i - (max - 1) * 0.5f) * 40f, -112f);
        }
        if (held < 0) ShowInfo(hoverSlot >= 0 ? s.GetSlot(hoverSlot) : null);
    }

    void PaintSlots(GameState s)
    {
        for (int i = 0; i < GameState.InventorySize; i++)
        {
            bool sel = i == s.selectedSlot, over = i == hoverSlot;
            invSlots[i].sprite = sel ? PixelIcons.SlotSelected : PixelIcons.Slot;
            invSlots[i].color = over || i == held ? Color.white : new Color(0.86f, 0.86f, 0.92f, 1f);
            invIcons[i].color = i == held ? new Color(1f, 1f, 1f, 0.3f) : Color.white;
            float want = over && held < 0 && !string.IsNullOrEmpty(s.GetSlot(i)) ? 1.06f : 1f;
            invSlots[i].transform.localScale = Vector3.one * want;
        }
    }

    void ShowInfo(string id)
    {
        bool none = string.IsNullOrEmpty(id);
        infoIcon.sprite = none ? null : IconFor(id);
        infoIcon.enabled = infoIcon.sprite != null;
        infoName.text = none ? "Your bag" : SlotName(id);
        infoType.text = none ? "" : ItemType(id);
        infoDesc.text = TouchControls.Adapt(none ? "Hover over an item to see what it is.\nClick one to pick it up, then click a slot to move it there." : Describe(id));
        infoHint.text = none ? "" : TouchControls.Adapt(ActionHint(id));
    }

    static void StyleTab(RectTransform tab, bool on)
    {
        tab.GetComponent<Image>().color = on ? Color.white : new Color(0.62f, 0.6f, 0.72f, 1f);
        tab.anchoredPosition = new Vector2(tab.anchoredPosition.x, on ? 452f : 444f);
        var t = tab.GetComponentInChildren<Text>();
        if (t != null) t.color = on ? GoldText : Muted;
    }

    static string ItemType(string id)
    {
        switch (id)
        {
            case "sword": return "Weapon";
            case "knives": return "Weapon  -  thrown";
            case "shield": return "Gear";
            case "potion": return "Medicine";
            case "apple": case "bread": return "Food";
            default: return ItemBook.Type(id) ?? "Key item";
        }
    }

    static string ActionHint(string id)
    {
        switch (id)
        {
            case "potion": return "Right-click to drink";
            case "apple": case "bread": return "Right-click to eat";
            case "sword": return "Hold it on the hotbar, then left-click to swing";
            case "knives": return "Right-click out in the world to throw";
            case "shield": return "Hold C to block (right as a blow lands: parry!)";
            default: return ItemBook.Hint(id) ?? "Kept safe for the story";
        }
    }

    static string Describe(string id)
    {
        switch (id)
        {
            case "sword": return "An old blade from home, still sharp enough. Three quick swings make a combo; hold and release to charge.";
            case "potion": return "A small red tonic. Restores 2 hearts.";
            case "shield": return "Sturdy planks bound with iron. One extra heart - and hold C to block, or time it to parry.";
            case "locket": return "A silver locket with a tiny portrait inside. Someone in the village must be missing it.";
            case "shrine_lantern_1": return "Shrine Lantern I. Its light burns again, holding the dark back a little.";
            case "shrine_lantern_2": return "Shrine Lantern II, taken back from the Crypt Guardian.";
            case "shrine_lantern_3": return "Shrine Lantern III.";
            case "knives": return "A bundle of balanced throwing knives.";
            case "crypt_key": return "A heavy iron key, cold to the touch. It opens a door somewhere in the crypt.";
            case "apple": return "Crisp and red. Restores 1 heart.";
            case "bread": return "A whole loaf, still soft. Restores half your hearts.";
            default: return ItemBook.Desc(id) ?? "";
        }
    }

    static string DisplayName(string id)
    {
        switch (id)
        {
            case "locket": return "Mother's Locket   (return it to its owner)";
            case "shrine_lantern_1": return "Shrine Lantern I   (burning again)";
            case "shrine_lantern_2": return "Shrine Lantern II";
            case "shrine_lantern_3": return "Shrine Lantern III";
            case "knives": return "Throwing Knives";
            case "crypt_key": return "Crypt Key   (opens an iron door)";
            default: return ItemBook.Name(id) ?? id;
        }
    }

    static string SlotName(string id)
    {
        switch (id)
        {
            case "sword": return GameState.Exists ? Forge.SwordName(GameState.Instance) : "Rusty Sword";
            case "potion": return "Potion";
            case "shield": return "Wooden Shield";
            case "locket": return "Mother's Locket";
            case "knives": return "Throwing Knives";
            case "crypt_key": return "Crypt Key";
            case "apple": return "Apple";
            case "bread": return "Bread";
            case null: case "": return "Fists";
            default: return id.StartsWith("shrine_lantern") ? "Shrine Lantern" : (ItemBook.Name(id) ?? id);
        }
    }

    public static Sprite Icon(string id)
    {
        var m = active != null ? active : FindFirstObjectByType<GameMenuUI>();
        if (m == null) return null;
        return id == "gold" ? m.coinIcon : m.IconFor(id);
    }
    public static string NameOf(string id) => id == "gold" ? "Gold" : SlotName(id);

    Sprite IconFor(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        if (id == "sword") return swordIcon;
        if (id == "potion") return potionIcon;
        if (id == "shield") return shieldIcon;
        if (id == "locket") return locketIcon;
        if (id.StartsWith("shrine_lantern")) return lanternIcon;
        if (id == "knives") return knivesIcon;
        if (id == "crypt_key") return keyIcon;
        if (id == "apple") return PixelIcons.Apple;
        if (id == "bread") return PixelIcons.Bread;
        return ItemBook.Icon(id);
    }

    void RefreshHotbar(GameState s)
    {
        for (int i = 0; i < GameState.HotbarSize; i++)
        {
            if (slotIcons[i] == null || slotFrames[i] == null || slotCounts[i] == null) continue;
            string id = s.hotbar[i];
            var icon = IconFor(id);
            slotIcons[i].sprite = icon;
            slotIcons[i].enabled = icon != null;
            int n = id == "potion" || GameState.IsStack(id) ? s.Count(id) : 0;
            slotCounts[i].text = n > 1 ? n.ToString() : "";
            bool sel = i == s.selectedSlot;
            slotFrames[i].sprite = sel ? PixelIcons.SlotSelected : PixelIcons.Slot;
            slotFrames[i].color = sel ? Color.white : new Color(1f, 1f, 1f, 0.9f);
            slotFrames[i].transform.localScale = sel ? Vector3.one * 1.1f : Vector3.one;
        }
        if (s.selectedSlot != shownSelection)
        {
            if (shownSelection >= 0)
            {
                itemName.text = SlotName(s.SelectedItem);
                itemName.gameObject.SetActive(true);
                itemNameUntil = Time.unscaledTime + 1.6f;
            }
            shownSelection = s.selectedSlot;
        }
    }

    void Build()
    {
        var canvasGo = new GameObject("GameMenuCanvas", typeof(Canvas), typeof(CanvasScaler));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 90;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        var root = canvasGo.transform;
        canvasRect = (RectTransform)root;

        goldText = Counter(root, coinIcon, new Vector2(30, -96));

        var b = new GameObject("QuestBadge", typeof(RectTransform), typeof(Image), typeof(Shadow));
        b.transform.SetParent(root, false);
        badge = (RectTransform)b.transform;
        badge.anchorMin = badge.anchorMax = new Vector2(1f, 1f);
        badge.pivot = new Vector2(1f, 1f);
        badge.anchoredPosition = new Vector2(-30, -28);
        badge.sizeDelta = new Vector2(84, 84);
        var bimg = b.GetComponent<Image>();
        bimg.sprite = PixelIcons.QuestBadge;
        bimg.preserveAspect = true;
        b.GetComponent<Shadow>().effectDistance = new Vector2(3, -4);

        tracker = new GameObject("QuestTracker", typeof(RectTransform), typeof(Image));
        tracker.transform.SetParent(root, false);
        var trt = (RectTransform)tracker.transform;
        trt.anchorMin = trt.anchorMax = new Vector2(1f, 1f);
        trt.pivot = new Vector2(1f, 1f);
        trt.anchoredPosition = new Vector2(-126, -30);
        trt.sizeDelta = new Vector2(560, 120);
        var timg = tracker.GetComponent<Image>();
        timg.sprite = PixelIcons.DialogPanel; timg.type = Image.Type.Sliced;
        timg.color = new Color(1f, 1f, 1f, 0.92f);
        tracker.GetComponent<Image>().raycastTarget = false;
        ParchmentScope.On(tracker);
        trackerTitle = MakeText(tracker.transform, new Vector2(0f, 1f), new Vector2(TrackerPad, -14), new Vector2(500, 36), 30, TextAnchor.UpperLeft);
        ((RectTransform)trackerTitle.transform).pivot = new Vector2(0f, 1f);
        trackerTitle.color = Parchment.Ink;
        trackerTitle.GetComponent<Shadow>().enabled = false;
        var trule = new GameObject("Rule", typeof(RectTransform), typeof(Image));
        trule.transform.SetParent(tracker.transform, false);
        trackerRule = (RectTransform)trule.transform;
        trackerRule.anchorMin = new Vector2(0f, 1f); trackerRule.anchorMax = new Vector2(1f, 1f);
        trackerRule.pivot = new Vector2(0.5f, 1f);
        trackerRule.offsetMin = new Vector2(TrackerPad, -56); trackerRule.offsetMax = new Vector2(-TrackerPad, -52);
        var ri = trule.GetComponent<Image>(); ri.color = new Color(0.47f, 0.33f, 0.2f, 0.55f); ri.raycastTarget = false;
        trackerStep = MakeText(tracker.transform, new Vector2(0f, 1f), new Vector2(TrackerPad, -66), new Vector2(500, 70), 25, TextAnchor.UpperLeft);
        ((RectTransform)trackerStep.transform).pivot = new Vector2(0f, 1f);
        trackerStep.color = new Color(0.36f, 0.26f, 0.17f, 1f);
        trackerStep.GetComponent<Shadow>().enabled = false;

        var a = new GameObject("QuestArrow", typeof(RectTransform), typeof(Image), typeof(Shadow));
        a.transform.SetParent(root, false);
        arrow = (RectTransform)a.transform;
        arrow.anchorMin = arrow.anchorMax = new Vector2(0.5f, 0.5f);
        arrow.sizeDelta = new Vector2(48, 44);
        var aimg = a.GetComponent<Image>();
        aimg.sprite = PixelIcons.Arrow;
        aimg.raycastTarget = false;
        a.GetComponent<Shadow>().effectDistance = new Vector2(2, -3);
        a.SetActive(false);

        hotbarRoot = new GameObject("Hotbar", typeof(RectTransform));
        hotbarRoot.transform.SetParent(root, false);
        var hb = (RectTransform)hotbarRoot.transform;
        hb.anchorMin = hb.anchorMax = new Vector2(0.5f, 0f);
        hb.pivot = new Vector2(0.5f, 0f);
        hb.anchoredPosition = new Vector2(0, 24);
        hb.sizeDelta = new Vector2(10 * 92, 88);
        for (int i = 0; i < GameState.HotbarSize; i++)
        {
            var slot = new GameObject("Slot" + (i + 1), typeof(RectTransform), typeof(Image), typeof(Outline));
            slot.transform.SetParent(hotbarRoot.transform, false);
            var srt = (RectTransform)slot.transform;
            srt.anchorMin = srt.anchorMax = new Vector2(0f, 0.5f);
            srt.pivot = new Vector2(0f, 0.5f);
            srt.anchoredPosition = new Vector2(i * 92 + 2, 0);
            srt.sizeDelta = new Vector2(84, 84);
            slotFrames[i] = slot.GetComponent<Image>();
            slotFrames[i].raycastTarget = false;
            slotFrames[i].sprite = PixelIcons.Slot;
            slotFrames[i].type = Image.Type.Sliced;
            var sol = slot.GetComponent<Outline>();
            sol.effectColor = new Color(0f, 0f, 0f, 0f);

            var ig = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            ig.transform.SetParent(slot.transform, false);
            var irt = (RectTransform)ig.transform;
            irt.anchorMin = Vector2.zero; irt.anchorMax = Vector2.one;
            irt.offsetMin = new Vector2(8, 8); irt.offsetMax = new Vector2(-8, -8);
            slotIcons[i] = ig.GetComponent<Image>();
            slotIcons[i].preserveAspect = true;
            slotIcons[i].raycastTarget = false;

            var num = MakeText(slot.transform, new Vector2(0f, 1f), new Vector2(6, -4), new Vector2(40, 30), 24, TextAnchor.UpperLeft);
            ((RectTransform)num.transform).pivot = new Vector2(0f, 1f);
            num.text = i < 9 ? (i + 1).ToString() : "0";
            num.color = new Color(1f, 1f, 1f, 0.75f);

            slotCounts[i] = MakeText(slot.transform, new Vector2(1f, 0f), new Vector2(-6, 4), new Vector2(60, 30), 26, TextAnchor.LowerRight);
            ((RectTransform)slotCounts[i].transform).pivot = new Vector2(1f, 0f);
        }
        itemName = MakeText(root, new Vector2(0.5f, 0f), new Vector2(0, 140), new Vector2(1200, 44), 30, TextAnchor.MiddleCenter);
        itemName.color = Gold;
        itemName.gameObject.SetActive(false);

        panel = new GameObject("Inventory", typeof(RectTransform));
        panel.transform.SetParent(root, false);
        var prt = (RectTransform)panel.transform;
        prt.anchorMin = Vector2.zero; prt.anchorMax = Vector2.one; prt.offsetMin = prt.offsetMax = Vector2.zero;
        var dim = Panel(panel.transform, "Dim", Vector2.zero, Vector2.zero, null);
        var drt = (RectTransform)dim.transform;
        drt.anchorMin = Vector2.zero; drt.anchorMax = Vector2.one; drt.offsetMin = drt.offsetMax = Vector2.zero;
        dim.color = new Color(0.03f, 0.02f, 0.06f, 0.6f);
        ParchmentScope.On(panel);

        tabInv = TabPlate(panel.transform, "Bag", new Vector2(-530, 452));
        tabQuest = TabPlate(panel.transform, "Quests", new Vector2(-316, 452));
        tabMap = TabPlate(panel.transform, "Map", new Vector2(-102, 452));
        tabRecords = TabPlate(panel.transform, "Records", new Vector2(112, 452));
        var win = Panel(panel.transform, "Window", Vector2.zero, new Vector2(1320, 860), PixelIcons.DialogPanel).transform;
        bagWindow = (RectTransform)win;
        var xb = Panel(panel.transform, "Close", new Vector2(610, 452), new Vector2(96, 96), PixelIcons.DialogPanel);
        xb.type = Image.Type.Sliced;
        bagClose = (RectTransform)xb.transform;
        Label(bagClose, Vector2.zero, new Vector2(96, 96), 56, TextAnchor.MiddleCenter, GoldText, true).text = "X";
        titleText = Label(win, new Vector2(-610, 372), new Vector2(600, 60), 46, TextAnchor.MiddleLeft, GoldText, true);
        var coin = Panel(win, "Coin", new Vector2(488, 372), new Vector2(48, 48), coinIcon);
        coin.preserveAspect = true;
        coin.enabled = coinIcon != null;
        bagGold = Label(win, new Vector2(522, 372), new Vector2(160, 54), 38, TextAnchor.MiddleLeft, Cream, true);

        invPage = new GameObject("BagPage", typeof(RectTransform));
        invPage.transform.SetParent(win, false);
        for (int i = 0; i < GameState.InventorySize; i++)
        {
            bool bar = i < GameState.HotbarSize;
            int col = i % 10, row = bar ? 2 : (i - GameState.HotbarSize) / 10;
            var pos = new Vector2(-495 + col * 110, 270 - row * 110 - (bar ? 40 : 0));
            var slot = Panel(invPage.transform, "Slot" + i, pos, new Vector2(100, 100), PixelIcons.Slot);
            invSlots[i] = slot;
            var ic = Panel(slot.transform, "Icon", Vector2.zero, new Vector2(70, 70), null);
            ic.preserveAspect = true;
            invIcons[i] = ic;
            invCounts[i] = Label(slot.transform, new Vector2(42, -30), new Vector2(70, 36), 28, TextAnchor.MiddleRight, Color.white, true);
            if (bar)
            {
                var num = Label(slot.transform, new Vector2(-42, 32), new Vector2(40, 30), 22, TextAnchor.MiddleLeft, Muted, false);
                num.text = col < 9 ? (col + 1).ToString() : "0";
            }
        }
        var barTag = Label(invPage.transform, new Vector2(-545, 100), new Vector2(200, 34), 24, TextAnchor.MiddleLeft, Muted, true);
        barTag.text = "HOTBAR";
        var rule = Panel(invPage.transform, "Rule", new Vector2(70, 100), new Vector2(950, 4), null);
        rule.color = new Color(Muted.r, Muted.g, Muted.b, 0.35f);

        var card = Panel(invPage.transform, "You", new Vector2(-418, -228), new Vector2(410, 300), PixelIcons.Slot).transform;
        var backdrop = Panel(card, "Backdrop", new Vector2(-98, 30), new Vector2(160, 160), null);
        backdrop.color = new Color(0.36f, 0.31f, 0.47f, 1f);
        portrait = Panel(card, "Player", new Vector2(-98, 36), new Vector2(150, 150), null);
        portrait.preserveAspect = true;
        var who = Label(card, new Vector2(6, 92), new Vector2(190, 44), 32, TextAnchor.MiddleLeft, GoldText, true);
        who.text = "Wanderer";
        statsText = Label(card, new Vector2(6, 64), new Vector2(190, 140), 27, TextAnchor.UpperLeft, Cream, false);
        heartIcons.Clear();
        for (int i = 0; i < 10; i++)
        {
            var h = Panel(card, "Heart" + i, new Vector2(0, -112), new Vector2(36, 36), PixelIcons.HeartFull);
            h.preserveAspect = true;
            heartIcons.Add(h);
        }

        var info = Panel(invPage.transform, "Info", new Vector2(212, -228), new Vector2(810, 300), PixelIcons.Slot).transform;
        var iconBox = Panel(info, "IconBox", new Vector2(-300, 30), new Vector2(150, 150), PixelIcons.SlotSelected).transform;
        infoIcon = Panel(iconBox, "Icon", Vector2.zero, new Vector2(110, 110), null);
        infoIcon.preserveAspect = true;
        infoName = Label(info, new Vector2(-200, 98), new Vector2(570, 50), 38, TextAnchor.MiddleLeft, GoldText, true);
        infoType = Label(info, new Vector2(-200, 62), new Vector2(570, 32), 24, TextAnchor.MiddleLeft, Muted, false);
        infoDesc = Label(info, new Vector2(-200, 40), new Vector2(570, 130), 27, TextAnchor.UpperLeft, Cream, false);
        infoHint = Label(info, new Vector2(-370, -112), new Vector2(740, 34), 25, TextAnchor.MiddleLeft, GoldText, false);

        questPage = new GameObject("QuestsPage", typeof(RectTransform));
        questPage.transform.SetParent(win, false);
        questText = Label(questPage.transform, new Vector2(-600, 300), new Vector2(1200, 680), 32, TextAnchor.UpperLeft, Cream, false);

        mapPage = new GameObject("MapPage", typeof(RectTransform));
        mapPage.transform.SetParent(win, false);
        areaMap = mapPage.AddComponent<AreaMap>();
        areaMap.Build(new Vector2(1220f, 700f), new Vector2(0f, -30f));
        mapPage.SetActive(false);

        recordsPage = new GameObject("RecordsPage", typeof(RectTransform));
        recordsPage.transform.SetParent(win, false);
        var statsHead = Label(recordsPage.transform, new Vector2(-600, 300), new Vector2(460, 44), 32, TextAnchor.UpperLeft, GoldText, true);
        statsHead.text = "Your journey";
        recordsStats = Label(recordsPage.transform, new Vector2(-600, 250), new Vector2(460, 600), 26, TextAnchor.UpperLeft, Cream, false);
        recordsStats.lineSpacing = 1.15f;
        recordsHead = Label(recordsPage.transform, new Vector2(-110, 300), new Vector2(720, 44), 32, TextAnchor.UpperLeft, GoldText, true);
        recordsAch = Label(recordsPage.transform, new Vector2(-110, 250), new Vector2(720, 620), 22, TextAnchor.UpperLeft, Cream, false);
        recordsPage.SetActive(false);

        var hi = new GameObject("Held", typeof(RectTransform), typeof(Image));
        hi.transform.SetParent(root, false);
        var hrt = (RectTransform)hi.transform;
        hrt.anchorMin = hrt.anchorMax = new Vector2(0.5f, 0.5f);
        hrt.sizeDelta = new Vector2(80, 80);
        heldIcon = hi.GetComponent<Image>();
        heldIcon.preserveAspect = true;
        heldIcon.raycastTarget = false;
        hi.SetActive(false);

        panel.SetActive(false);
        SafeArea.Wrap(root, goldText.transform.parent == root ? goldText.transform : goldText.transform.parent, badge, tracker.transform, hotbarRoot.transform);
    }

    public static bool OverHotbar(Vector2 screen)
    {
        if (active == null || active.hotbarRoot == null || !active.hotbarRoot.activeInHierarchy) return false;
        foreach (var f in active.slotFrames)
            if (f != null && RectTransformUtility.RectangleContainsScreenPoint(f.rectTransform, screen, null)) return true;
        return false;
    }

    Image Panel(Transform parent, string name, Vector2 pos, Vector2 size, Sprite sprite)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        if (sprite != null && sprite.border.sqrMagnitude > 0f) img.type = Image.Type.Sliced;
        img.raycastTarget = false;
        return img;
    }

    Text Label(Transform parent, Vector2 pos, Vector2 size, int fontSize, TextAnchor align, Color color, bool bold)
    {
        var t = MakeText(parent, new Vector2(0.5f, 0.5f), pos, size, fontSize, align);
        var rt = (RectTransform)t.transform;
        if (align == TextAnchor.UpperLeft) rt.pivot = new Vector2(0f, 1f);
        else if (align == TextAnchor.MiddleLeft) rt.pivot = new Vector2(0f, 0.5f);
        else if (align == TextAnchor.MiddleRight) rt.pivot = new Vector2(1f, 0.5f);
        t.color = color;
        if (bold) t.fontStyle = FontStyle.Bold;
        t.GetComponent<Shadow>().effectColor = new Color(0.05f, 0.03f, 0.08f, 0.9f);
        t.GetComponent<Shadow>().effectDistance = new Vector2(2, -2);
        return t;
    }

    RectTransform TabPlate(Transform parent, string label, Vector2 pos)
    {
        var img = Panel(parent, "Tab" + label, pos, new Vector2(200, 76), PixelIcons.DialogPanel);
        var t = Label(img.transform, new Vector2(0, 6), new Vector2(190, 50), 30, TextAnchor.MiddleCenter, GoldText, true);
        t.text = label;
        return (RectTransform)img.transform;
    }

    Text Counter(Transform root, Sprite icon, Vector2 pos)
    {
        var bg = new GameObject("Counter", typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(root, false);
        var rt = (RectTransform)bg.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(200, 54);
        bg.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);

        var ig = new GameObject("Icon", typeof(RectTransform), typeof(Image));
        ig.transform.SetParent(bg.transform, false);
        var irt = (RectTransform)ig.transform;
        irt.anchorMin = irt.anchorMax = new Vector2(0f, 0.5f);
        irt.pivot = new Vector2(0f, 0.5f);
        irt.anchoredPosition = new Vector2(4, 0);
        irt.sizeDelta = new Vector2(48, 48);
        var img = ig.GetComponent<Image>();
        img.sprite = icon;
        img.preserveAspect = true;
        img.enabled = icon != null;

        var t = MakeText(bg.transform, new Vector2(0f, 0.5f), new Vector2(58, 0), new Vector2(140, 50), 36, TextAnchor.MiddleLeft);
        ((RectTransform)t.transform).pivot = new Vector2(0f, 0.5f);
        t.color = new Color(1f, 0.93f, 0.7f, 1f);
        t.fontStyle = FontStyle.Bold;
        var sh = t.GetComponent<Shadow>();
        sh.effectDistance = new Vector2(3, -3);
        return t;
    }

    RectTransform Box(Transform parent, string name, Vector2 pos, Vector2 size, Color fill, Color border)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Outline));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        go.GetComponent<Image>().color = fill;
        var o = go.GetComponent<Outline>();
        o.effectColor = border; o.effectDistance = new Vector2(3, 3); o.useGraphicAlpha = false;
        return rt;
    }

    RectTransform Tab(Transform parent, string label, Vector2 pos)
    {
        var t = Box(parent, "Tab" + label, pos, new Vector2(180, 70), Paper, WoodDark);
        var txt = InkText(t, new Vector2(0, 4), new Vector2(170, 60), 30, TextAnchor.MiddleCenter);
        txt.text = "<b>" + label + "</b>";
        return t;
    }

    Text InkText(Transform parent, Vector2 pos, Vector2 size, int fontSize, TextAnchor align)
    {
        var t = MakeText(parent, new Vector2(0.5f, 0.5f), pos, size, fontSize, align);
        t.color = Ink;
        t.GetComponent<Shadow>().effectColor = new Color(0, 0, 0, 0);
        return t;
    }

    Text MakeText(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, int fontSize, TextAnchor align)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(Text), typeof(Shadow));
        go.AddComponent<PixelTextView>();
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var t = go.GetComponent<Text>();
        t.font = font;
        t.fontSize = fontSize;
        t.alignment = align;
        t.color = Color.white;
        t.supportRichText = true;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        go.GetComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.8f);
        return t;
    }
}
