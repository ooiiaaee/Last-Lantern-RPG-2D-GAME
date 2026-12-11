using System.Collections;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameState : MonoBehaviour
{
    [Serializable]
    public class Quest
    {
        public string id, title, description;
        public int progress, goal;
        public bool done;
        public bool side;
    }

    [Serializable]
    class SaveData
    {
        public int gold, potions;
        public bool hasSword, hasShield;
        public List<string> items = new List<string>();
        public List<string> flags = new List<string>();
        public List<Quest> quests = new List<Quest>();
        public List<string> hotbar = new List<string>();
        public List<string> backpack = new List<string>();
        public List<string> stackIds = new List<string>();
        public List<int> stackCounts = new List<int>();
        public List<ChestSlot> chests = new List<ChestSlot>();
        public List<string> statIds = new List<string>();
        public List<int> statVals = new List<int>();
        public int selected;
        public string scene;
        public float x, y;
        public long savedAt;
    }

    static GameState instance;
    public static bool Exists => instance != null;
    public static GameState Instance
    {
        get
        {
            if (instance == null)
            {
                var go = new GameObject("GameState");
                instance = go.AddComponent<GameState>();
                DontDestroyOnLoad(go);
            }
            return instance;
        }
    }

    public int gold = 0;
    public int potions = 0;
    public int playerHealth = -1;
    public bool hasSword = false;
    public bool hasShield = false;
    public readonly List<string> items = new List<string>();
    public readonly List<string> flags = new List<string>();
    public readonly List<Quest> quests = new List<Quest>();

    public const int HotbarSize = 10;
    public readonly string[] hotbar = new string[HotbarSize];
    public int selectedSlot = 0;
    public string SelectedItem => hotbar[Mathf.Clamp(selectedSlot, 0, HotbarSize - 1)];

    public const int BackpackSize = 20;
    public const int InventorySize = HotbarSize + BackpackSize;
    public readonly string[] backpack = new string[BackpackSize];

    public string GetSlot(int i) => i < HotbarSize ? hotbar[i] : backpack[i - HotbarSize];
    void SetSlotRaw(int i, string id) { if (i < HotbarSize) hotbar[i] = id; else backpack[i - HotbarSize] = id; }

    public void SwapSlots(int a, int b)
    {
        if (a == b || a < 0 || b < 0 || a >= InventorySize || b >= InventorySize) return;
        string t = GetSlot(a);
        SetSlotRaw(a, GetSlot(b));
        SetSlotRaw(b, t);
        Changed();
    }

    int FindSlot(string id)
    {
        for (int i = 0; i < InventorySize; i++) if (GetSlot(i) == id) return i;
        return -1;
    }

    public int AddToHotbar(string id)
    {
        int existing = FindSlot(id);
        if (existing >= 0) return existing;
        if (id != null && (id.StartsWith("charm_") || id == "song_sheet" || id == "locket" || id.StartsWith("shrine_lantern") || id == "crypt_key"))
            for (int i = HotbarSize; i < InventorySize; i++)
                if (string.IsNullOrEmpty(GetSlot(i))) { SetSlotRaw(i, id); Changed(); return i; }
        for (int i = 0; i < InventorySize; i++)
            if (string.IsNullOrEmpty(GetSlot(i))) { SetSlotRaw(i, id); Changed(); return i; }
        return -1;
    }

    public void RemoveFromHotbar(string id)
    {
        int i = FindSlot(id);
        if (i >= 0) { SetSlotRaw(i, null); Changed(); }
    }

    public void SelectSlot(int slot)
    {
        slot = (slot % HotbarSize + HotbarSize) % HotbarSize;
        if (slot == selectedSlot) return;
        selectedSlot = slot;
        Changed();
    }

    public event Action OnChanged;

    public const int SlotCount = 3;
    int slot = -1;
    public int Slot
    {
        get { if (slot < 0) slot = Mathf.Clamp(PlayerPrefs.GetInt("save_last_slot", 0), 0, SlotCount - 1); return slot; }
        set { slot = Mathf.Clamp(value, 0, SlotCount - 1); PlayerPrefs.SetInt("save_last_slot", slot); PlayerPrefs.Save(); }
    }
    static string KeyFor(int s) => s == 0 ? "rpg_save_v1" : "rpg_save_v1_s" + s;
    string SaveKey => KeyFor(Slot);
    public static bool SlotHasSave(int s) => PlayerPrefs.HasKey(KeyFor(s));
    public static bool AnySave { get { for (int i = 0; i < SlotCount; i++) if (SlotHasSave(i)) return true; return false; } }

    static SaveData ReadSlot(int s)
    {
        if (!SlotHasSave(s)) return null;
        try { return JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(KeyFor(s))); } catch { return null; }
    }

    public static int LatestSlot
    {
        get
        {
            int best = -1; long when = long.MinValue;
            for (int i = 0; i < SlotCount; i++)
            {
                var d = ReadSlot(i);
                if (d == null) continue;
                if (best < 0 || d.savedAt > when) { best = i; when = d.savedAt; }
            }
            return best < 0 ? 0 : best;
        }
    }

    public static string SlotSummary(int s)
    {
        var d = ReadSlot(s);
        if (d == null) return "";
        string place;
        switch (d.scene)
        {
            case "House": place = "Home"; break;
            case "ForestPath": place = "Forest Path"; break;
            case "CursedLand": place = "Cursed Land"; break;
            case "SkyIslands": place = "Sky Islands"; break;
            default: place = d.scene ?? "?"; break;
        }
        int lanterns = 0;
        if (d.items != null) foreach (var i in d.items) if (i.StartsWith("shrine_lantern")) lanterns++;
        return place + "   " + d.gold + " G" + (lanterns > 0 ? "   lanterns " + lanterns : "");
    }

    public static string SlotTime(int s)
    {
        var d = ReadSlot(s);
        if (d == null || d.savedAt <= 0) return "";
        return new DateTime(d.savedAt).ToString("dd/MM HH:mm");
    }

    public static void DeleteSlot(int s) { PlayerPrefs.DeleteKey(KeyFor(s)); PlayerPrefs.Save(); }
    Vector2? pendingSpawn;

    void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    float playClock;
    void Update()
    {
        if (Time.timeScale == 0f || SceneManager.GetActiveScene().name == "MainMenu") return;
        playClock += Time.unscaledDeltaTime;
        if (playClock < 1f) return;
        playClock -= 1f;
        stats["time"] = Stat("time") + 1;
    }

    void OnDestroy() { if (instance == this) SceneManager.sceneLoaded -= OnSceneLoaded; }

    void Changed() => OnChanged?.Invoke();

    public void AddGold(int amount) { gold += amount; if (amount > 0) AddStat("gold_earned", amount); Changed(); }
    public bool SpendGold(int amount)
    {
        if (gold < amount) return false;
        gold -= amount;
        Changed();
        return true;
    }
    public void AddPotion(int n = 1) { potions += n; AddToHotbar("potion"); Changed(); }
    public bool UsePotion()
    {
        if (potions <= 0) return false;
        potions--;
        if (potions <= 0) RemoveFromHotbar("potion");
        Changed();
        return true;
    }
    readonly Dictionary<string, int> stacks = new Dictionary<string, int>();
    public int Count(string id) => id == "potion" ? potions : (stacks.TryGetValue(id, out var n) ? n : 0);
    public static bool IsStack(string id) => id == "apple" || id == "bread" || ItemBook.IsFish(id) || id == "iron_ore";
    public void AddStack(string id, int n = 1)
    {
        stacks[id] = Count(id) + n;
        AddToHotbar(id);
        Changed();
    }
    public bool UseStack(string id)
    {
        int n = Count(id);
        if (n <= 0) return false;
        if (n == 1) { stacks.Remove(id); RemoveFromHotbar(id); } else stacks[id] = n - 1;
        Changed();
        return true;
    }

    public void AddItem(string item) { if (!items.Contains(item)) { items.Add(item); AddToHotbar(item); Changed(); } }
    public bool HasItem(string item) => items.Contains(item);
    public void RemoveItem(string item) { if (items.Remove(item)) { RemoveFromHotbar(item); Changed(); } }

    public void GiveSword()
    {
        hasSword = true;
        int slot = AddToHotbar("sword");
        if (slot >= 0) selectedSlot = slot;
        Changed();
    }

    public void GiveShield() { hasShield = true; AddToHotbar("shield"); Changed(); }

    [Serializable]
    public class ChestSlot { public string chest; public int slot; public string id; public int count; }
    public const int ChestSize = 20;
    public readonly List<ChestSlot> chestSlots = new List<ChestSlot>();

    public ChestSlot ChestGet(string chest, int slot) => chestSlots.Find(c => c.chest == chest && c.slot == slot);

    public bool ChestHasRoom(string chest, string id)
    {
        int used = 0;
        foreach (var c in chestSlots) if (c.chest == chest) { if (c.id == id) return true; used++; }
        return used < ChestSize;
    }

    public bool ChestAdd(string chest, string id, int count)
    {
        if (count <= 0) return false;
        var same = chestSlots.Find(c => c.chest == chest && c.id == id);
        if (same != null) { same.count += count; Changed(); return true; }
        for (int i = 0; i < ChestSize; i++)
            if (ChestGet(chest, i) == null)
            {
                chestSlots.Add(new ChestSlot { chest = chest, slot = i, id = id, count = count });
                Changed();
                return true;
            }
        return false;
    }

    public void ChestRemove(string chest, int slot, int count)
    {
        var c = ChestGet(chest, slot);
        if (c == null) return;
        c.count -= count;
        if (c.count <= 0) chestSlots.Remove(c);
        Changed();
    }

    public bool CanReceive(string id)
    {
        if (id == "gold" || FindSlot(id) >= 0) return true;
        for (int i = 0; i < InventorySize; i++) if (string.IsNullOrEmpty(GetSlot(i))) return true;
        return false;
    }

    public void Receive(string id, int count)
    {
        switch (id)
        {
            case "gold": AddGold(count); break;
            case "potion": AddPotion(count); break;
            case "shield": GiveShield(); break;
            case "sword": GiveSword(); break;
            default: if (IsStack(id)) AddStack(id, count); else AddItem(id); break;
        }
    }

    public static bool CanStore(string id) => id == "potion" || id == "knives" || IsStack(id);

    public int RemoveFromPlayer(string id, bool all)
    {
        if (!CanStore(id)) return 0;
        if (id == "knives") { if (!HasItem(id)) return 0; RemoveItem(id); return 1; }
        int have = Count(id);
        if (have <= 0) return 0;
        int n = all ? have : 1;
        if (id == "potion") { potions -= n; if (potions <= 0) RemoveFromHotbar("potion"); }
        else if (have - n <= 0) { stacks.Remove(id); RemoveFromHotbar(id); }
        else stacks[id] = have - n;
        Changed();
        return n;
    }

    public void SetFlag(string flag) { if (!flags.Contains(flag)) { flags.Add(flag); Changed(); } }
    public void ClearFlag(string flag) { if (flags.Remove(flag)) Changed(); }

    public void RepairProgress()
    {
        if (HasFlag("prologue_done")) return;
        bool past = (hasSword && HasFlag("tut_aim")) || HasFlag("lantern_quest") || HasItem("shrine_lantern_1")
                    || SceneManager.GetActiveScene().name == "Village";
        if (past) { flags.Add("prologue_done"); flags.Add("tut_run"); }
    }
    public bool HasFlag(string flag) => flags.Contains(flag);

    public Quest GetQuest(string id) => quests.Find(q => q.id == id);

    public void StartQuest(string id, string title, string description, int goal = 1, bool side = false)
    {
        if (GetQuest(id) != null) return;
        quests.Add(new Quest { id = id, title = title, description = description, goal = goal, side = side });
        Changed();
        if (PrologueHUD.Instance != null) PrologueHUD.Instance.ShowCaption((side ? "Side quest: " : "New quest: ") + title, 3f);
    }

    public void ProgressQuest(string id, int amount = 1)
    {
        var q = GetQuest(id);
        if (q == null || q.done) return;
        q.progress = Mathf.Min(q.goal, q.progress + amount);
        Changed();
        if (PrologueHUD.Instance != null) PrologueHUD.Instance.ShowCaption($"{q.title}  ({q.progress}/{q.goal})", 2.5f);
    }

    public void CompleteQuest(string id)
    {
        var q = GetQuest(id);
        if (q == null || q.done) return;
        q.done = true;
        q.progress = q.goal;
        Changed();
        if (PrologueHUD.Instance != null) PrologueHUD.Instance.ShowCaption("Quest complete: " + q.title, 3f);
    }

    public bool HasSave => PlayerPrefs.HasKey(SaveKey);

    public string SavedScene
    {
        get
        {
            if (!HasSave) return null;
            var d = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(SaveKey));
            return d != null ? d.scene : null;
        }
    }

    public void Save(Vector2 position)
    {
        if (SavesDisabled) return;
        var d = new SaveData
        {
            gold = gold, potions = potions, hasSword = hasSword, hasShield = hasShield,
            items = new List<string>(items), flags = new List<string>(flags), quests = new List<Quest>(quests),
            hotbar = new List<string>(hotbar), backpack = new List<string>(backpack), selected = selectedSlot,
            stackIds = new List<string>(stacks.Keys), stackCounts = new List<int>(stacks.Values), chests = new List<ChestSlot>(chestSlots),
            statIds = new List<string>(stats.Keys), statVals = new List<int>(stats.Values),
            scene = SceneManager.GetActiveScene().name, x = position.x, y = position.y,
            savedAt = DateTime.Now.Ticks,
        };
        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(d));
        PlayerPrefs.SetInt("save_last_slot", Slot);
        PlayerPrefs.Save();
    }

    public string SaveSummary() => SlotSummary(Slot);

    public void NewGame()
    {
        ResetInMemory();
        PlayerPrefs.DeleteKey(SaveKey);
        PlayerPrefs.Save();
        Changed();
    }

    public void ResetInMemory()
    {
        gold = 0; potions = 0; hasSword = false; hasShield = false; playerHealth = -1; selectedSlot = 0;
        items.Clear(); flags.Clear(); quests.Clear(); stacks.Clear(); chestSlots.Clear(); stats.Clear();
        for (int i = 0; i < HotbarSize; i++) hotbar[i] = null;
        for (int i = 0; i < BackpackSize; i++) backpack[i] = null;
        pendingSpawn = null; nextSpawn = null;
        Changed();
    }

    public void NewGamePlus()
    {
        var keepFlags = new List<string>();
        foreach (var f in flags) if (f.StartsWith("forge_") || f.StartsWith("ach_")) keepFlags.Add(f);
        var keepItems = new List<string>();
        foreach (var it in items) if (it.StartsWith("charm_")) keepItems.Add(it);
        var keepStats = new Dictionary<string, int>(stats);
        bool shield = hasShield; int purse = gold;
        int round = Stat("ng_round") + 1;
        NewGame();
        foreach (var f in keepFlags) flags.Add(f);
        foreach (var it in keepItems) AddItem(it);
        foreach (var kv in keepStats) if (!kv.Key.StartsWith("bounty_")) stats[kv.Key] = kv.Value;
        stats["ng_round"] = round;
        hasShield = shield; gold = purse;
        flags.Add("ngplus");
        Changed();
    }

    readonly Dictionary<string, int> stats = new Dictionary<string, int>();
    public int Stat(string key) => stats.TryGetValue(key, out var v) ? v : 0;
    public void SetStat(string key, int value) => stats[key] = value;
    public static event Action<string> StatChanged;
    public void AddStat(string key, int amount = 1)
    {
        stats[key] = Stat(key) + amount;
        StatChanged?.Invoke(key);
    }
    public IEnumerable<KeyValuePair<string, int>> AllStats => stats;

    public bool SavesDisabled;

    public static bool SlotFlag(int s, string flag)
    {
        if (!SlotHasSave(s)) return false;
        var d = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(KeyFor(s)));
        return d != null && d.flags != null && d.flags.Contains(flag);
    }

    public bool ReadSave() => LoadSave(false);

    public bool LoadSave() => LoadSave(true);

    bool LoadSave(bool travel)
    {
        if (!HasSave) return false;
        var d = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(SaveKey));
        if (d == null || string.IsNullOrEmpty(d.scene)) return false;
        if (d.scene == "Scene1" + "_House") d.scene = "House";
        gold = d.gold; potions = d.potions; hasSword = d.hasSword; hasShield = d.hasShield;
        items.Clear(); items.AddRange(d.items);
        flags.Clear(); flags.AddRange(d.flags);
        quests.Clear(); quests.AddRange(d.quests);
        for (int i = 0; i < HotbarSize; i++) hotbar[i] = d.hotbar != null && i < d.hotbar.Count ? d.hotbar[i] : null;
        for (int i = 0; i < BackpackSize; i++) backpack[i] = d.backpack != null && i < d.backpack.Count ? d.backpack[i] : null;
        if (potions <= 0) { int pi = FindSlot("potion"); if (pi >= 0) SetSlotRaw(pi, null); }
        selectedSlot = d.selected;
        playerHealth = -1;
        stacks.Clear();
        if (d.stackIds != null) for (int i = 0; i < d.stackIds.Count && i < d.stackCounts.Count; i++) stacks[d.stackIds[i]] = d.stackCounts[i];
        chestSlots.Clear();
        if (d.chests != null) chestSlots.AddRange(d.chests);
        stats.Clear();
        if (d.statIds != null) for (int i = 0; i < d.statIds.Count && i < d.statVals.Count; i++) stats[d.statIds[i]] = d.statVals[i];
        pendingSpawn = travel ? new Vector2(d.x, d.y) : (Vector2?)null;
        Changed();
        if (travel) SceneManager.LoadScene(d.scene);
        return true;
    }

    public string nextSpawn;

    [NonSerialized] public bool diedPenalty;

    public int LoseConsumables()
    {
        int lost = potions + Count("apple") + Count("bread");
        potions = 0;
        RemoveFromHotbar("potion");
        foreach (var id in new[] { "apple", "bread" }) { stacks.Remove(id); RemoveFromHotbar(id); }
        Changed();
        StripSavedConsumables();
        return lost;
    }

    void StripSavedConsumables()
    {
        if (!HasSave) return;
        var d = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(SaveKey));
        if (d == null) return;
        d.potions = 0;
        bool Consumable(string id) => id == "potion" || id == "apple" || id == "bread";
        if (d.hotbar != null) for (int i = 0; i < d.hotbar.Count; i++) if (Consumable(d.hotbar[i])) d.hotbar[i] = null;
        if (d.backpack != null) for (int i = 0; i < d.backpack.Count; i++) if (Consumable(d.backpack[i])) d.backpack[i] = null;
        if (d.stackIds != null && d.stackCounts != null)
            for (int i = d.stackIds.Count - 1; i >= 0; i--)
                if (Consumable(d.stackIds[i])) { d.stackIds.RemoveAt(i); if (i < d.stackCounts.Count) d.stackCounts.RemoveAt(i); }
        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(d));
        PlayerPrefs.Save();
    }

    System.Collections.IEnumerator LostCaption(int lost)
    {
        yield return new WaitForSecondsRealtime(1.2f);
        if (lost > 0 && PrologueHUD.Instance != null) PrologueHUD.Instance.ShowCaption("Your potions and food were lost.", 3f);
    }

    IEnumerator AutoSave()
    {
        yield return new WaitForSecondsRealtime(0.8f);
        if (!HasFlag("prologue_done")) yield break;
        if (SceneManager.GetActiveScene().name == "Summit") yield break;
        var p = GameObject.FindWithTag("Player");
        var pc = p != null ? p.GetComponent<PlayerCombat>() : null;
        if (p == null || (pc != null && pc.Health <= 0)) yield break;
        Save(p.transform.position);
        if (PrologueHUD.Instance != null) PrologueHUD.Instance.ShowSaving();
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "Village") RepairProgress();
        if (scene.name != "MainMenu") StartCoroutine(AutoSave());
        if (diedPenalty)
        {
            diedPenalty = false;
            StartCoroutine(LostCaption(LoseConsumables()));
        }
        var player = GameObject.FindWithTag("Player");
        Vector3? target = null;
        if (pendingSpawn != null) target = pendingSpawn.Value;
        else if (!string.IsNullOrEmpty(nextSpawn))
        {
            foreach (var sp in FindObjectsByType<SpawnPoint>(FindObjectsSortMode.None))
                if (sp.id == nextSpawn) { target = sp.transform.position; break; }
        }
        pendingSpawn = null;
        nextSpawn = null;
        if (scene.name != "MainMenu" && (HasFlag("prologue_done") || HasFlag(HouseTutorial.DoneFlag)) && FindFirstObjectByType<GameMenuUI>() == null)
            new GameObject("GameMenu").AddComponent<GameMenuUI>();
        if (player == null || target == null) return;

        player.transform.position = target.Value;
        var rb = player.GetComponent<Rigidbody2D>();
        if (rb != null) rb.position = target.Value;
        var cam = Camera.main;
        var follow = cam != null ? cam.GetComponent<CameraFollow>() : null;
        if (follow != null) follow.SnapToTarget();

        Vector2 here = target.Value, best = Vector2.zero; float bestD = 6f;
        foreach (var c in FindObjectsByType<BoxCollider2D>(FindObjectsSortMode.None))
        {
            if (c.GetComponent<SceneExit>() == null && c.GetComponent<DoorPortal>() == null && c.GetComponent<DoorTrigger>() == null) continue;
            float d = Vector2.Distance(here, c.bounds.center);
            if (d < bestD) { bestD = d; best = here - (Vector2)c.bounds.center; }
        }
        var anim = player.GetComponentInChildren<PlayerAnimator>();
        if (anim != null && best.sqrMagnitude > 0.01f) anim.FaceTowards(best);
    }
}
