using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class ItemPickup : MonoBehaviour
{
    public enum Kind { Gold, Potion, Item, Food }
    public Kind kind = Kind.Gold;
    public int amount = 1;
    public string itemId = "";
    public string message = "";
    public string questId = "";
    public string unlockFlag = "";

    public bool hideIfOwned = false;

    bool taken;

    bool dropped;
    float age;
    Vector3 hopFrom, hopTo;
    Transform player;
    const float HopTime = 0.35f;
    static float MagnetRange => 2.4f * Charms.MagnetRange;

    void Update()
    {
        age += Time.deltaTime;
        if (dropped && age < HopTime)
        {
            float k = age / HopTime;
            transform.position = Vector3.Lerp(hopFrom, hopTo, k) + new Vector3(0f, Mathf.Sin(k * Mathf.PI) * 0.6f, 0f);
            return;
        }
        if (kind == Kind.Item || taken) return;
        if (player == null) { var p = GameObject.FindWithTag("Player"); if (p == null) return; player = p.transform; }
        Vector3 target = player.position + new Vector3(0f, 0.3f, 0f);
        float d = Vector2.Distance(transform.position, target);
        if (d > MagnetRange) return;
        float speed = Mathf.Lerp(9f, 2.5f, d / MagnetRange);
        transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
    }

    string TakenFlag => "picked_" + itemId;

    void Start()
    {
        if (kind != Kind.Item || string.IsNullOrEmpty(itemId)) return;
        var s = GameState.Instance;
        bool gone = s.HasFlag(TakenFlag) || (hideIfOwned && s.HasItem(itemId));
        if (itemId == "locket" && (s.HasItem("locket") || s.HasFlag("locket_returned"))) gone = true;
        if (gone) Destroy(gameObject);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (taken || !other.CompareTag("Player")) return;
        taken = true;
        var state = GameState.Instance;
        string text = message;
        switch (kind)
        {
            case Kind.Gold:
                state.AddGold(amount);
                if (string.IsNullOrEmpty(text)) text = $"+{amount} gold";
                break;
            case Kind.Potion:
                state.AddPotion(amount);
                if (string.IsNullOrEmpty(text)) text = "Found a potion";
                break;
            case Kind.Food:
                {
                    string food = string.IsNullOrEmpty(itemId) ? "apple" : itemId;
                    state.AddStack(food, amount);
                    if (string.IsNullOrEmpty(text)) text = "+" + amount + " " + food;
                    break;
                }
            case Kind.Item:
                state.AddItem(itemId);
                state.SetFlag(TakenFlag);
                if (string.IsNullOrEmpty(text)) text = "Found: " + itemId;
                break;
        }
        if (!string.IsNullOrEmpty(unlockFlag)) state.SetFlag(unlockFlag);
        AudioFx.Play(kind == Kind.Gold ? "coin" : "pickup");
        if (PrologueHUD.Instance != null) PrologueHUD.Instance.ShowCaption(text, kind == Kind.Item ? 4f : 1.2f);
        if (!string.IsNullOrEmpty(questId)) state.ProgressQuest(questId);
        Destroy(gameObject);
    }

    public static ItemPickup Spawn(Vector3 position, Kind kind, int amount, Sprite[] frames)
    {
        var go = new GameObject(kind + "Pickup");
        go.transform.position = position;
        var sr = go.AddComponent<SpriteRenderer>();
        if (frames != null && frames.Length > 0) sr.sprite = frames[0];
        if (frames != null && frames.Length > 1)
        {
            var a = go.AddComponent<SpriteFrameAnimator>();
            a.frames = frames;
            a.fps = 4f;
        }
        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.4f;
        go.AddComponent<YSort>();
        var p = go.AddComponent<ItemPickup>();
        p.kind = kind;
        p.amount = amount;
        p.dropped = true;
        p.hopFrom = position;
        p.hopTo = position + (Vector3)(Random.insideUnitCircle.normalized * Random.Range(0.4f, 0.8f));
        return p;
    }
}
