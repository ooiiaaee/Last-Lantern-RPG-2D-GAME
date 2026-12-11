using UnityEngine;
using UnityEngine.SceneManagement;

public class LanternShards : MonoBehaviour
{
    public static readonly string[] Places = { "Village", "CursedLand", "Graveyard", "Crypt" };
    public const string CompleteFlag = "shards_complete";

    public static string FlagFor(string scene) => "shard_" + scene;

    public static int Found()
    {
        if (!GameState.Exists) return 0;
        int n = 0;
        foreach (var p in Places) if (GameState.Instance.HasFlag(FlagFor(p))) n++;
        return n;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded += (s, m) => Attach();
        Attach();
    }

    static void Attach()
    {
        string scene = SceneManager.GetActiveScene().name;
        if (System.Array.IndexOf(Places, scene) < 0 || !GameState.Exists) return;
        if (GameState.Instance.HasFlag(FlagFor(scene))) return;
        if (FindFirstObjectByType<LanternShards>() != null) return;
        new GameObject("LanternShards").AddComponent<LanternShards>();
    }

    Breakable host;
    SpriteRenderer twinkle;
    float nextTwinkle;
    static Sprite star, shardSprite;

    void Start()
    {
        var all = FindObjectsByType<Breakable>(FindObjectsSortMode.InstanceID);
        Vector2 mid = Vector2.zero; int n = 0;
        foreach (var b in all) if (!(b is Beehive)) { mid += (Vector2)b.transform.position; n++; }
        if (n == 0) { Destroy(gameObject); return; }
        mid /= n;
        float best = -1f;
        foreach (var b in all)
        {
            if (b is Beehive) continue;
            float d = ((Vector2)b.transform.position - mid).sqrMagnitude;
            if (d > best) { best = d; host = b; }
        }
        host.OnBroken += Release;
        MakeSprites();
        var tw = new GameObject("ShardTwinkle");
        tw.transform.SetParent(host.transform, false);
        tw.transform.localPosition = new Vector3(0.15f, 0.45f, 0f);
        twinkle = tw.AddComponent<SpriteRenderer>();
        twinkle.sprite = star;
        twinkle.sortingOrder = 9000;
        twinkle.color = new Color(1f, 0.9f, 0.5f, 0f);
    }

    void Update()
    {
        if (twinkle == null) return;
        float t = Time.time - nextTwinkle;
        if (t > 0.6f) { nextTwinkle = Time.time + Random.Range(2.5f, 4.5f); t = -1f; }
        float a = t >= 0f ? Mathf.Sin(t / 0.6f * Mathf.PI) : 0f;
        twinkle.color = new Color(1f, 0.9f, 0.5f, a);
        twinkle.transform.localScale = Vector3.one * (0.6f + 0.6f * a);
    }

    void Release(Vector3 at)
    {
        var go = new GameObject("LanternShard");
        go.transform.position = at;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = shardSprite;
        sr.sortingOrder = 6000;
        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true; col.radius = 0.45f;
        go.AddComponent<ShardPickup>().scene = SceneManager.GetActiveScene().name;
        Destroy(gameObject);
    }

    static void MakeSprites()
    {
        if (star != null) return;
        string[] s = { "..X..", "..X..", "XXWXX", "..X..", "..X.." };
        star = Draw(s);
        string[] shard = { "...X..", "..XWX.", ".XWOX.", ".XOOX.", "XOOOX.", ".XOX..", "..X..." };
        shardSprite = Draw(shard);
    }

    static Sprite Draw(string[] rows)
    {
        int h = rows.Length, w = rows[0].Length;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                char c = rows[h - 1 - y][x];
                tex.SetPixel(x, y, c == 'X' ? new Color(0.98f, 0.72f, 0.3f) : c == 'W' ? Color.white : c == 'O' ? new Color(1f, 0.88f, 0.55f) : new Color(0, 0, 0, 0));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
    }

    class ShardPickup : MonoBehaviour
    {
        public string scene;
        Vector3 home;
        bool taken;
        SpriteRenderer sr;
        void Start() { home = transform.position + new Vector3(0f, 0.2f, 0f); sr = GetComponent<SpriteRenderer>(); transform.localScale = Vector3.one * 1.6f; }
        void Update()
        {
            transform.position = home + new Vector3(0f, Mathf.Sin(Time.time * 3f) * 0.08f, 0f);
            sr.color = Color.Lerp(Color.white, new Color(1f, 0.95f, 0.75f), Mathf.PingPong(Time.time * 2f, 1f));
        }
        void OnTriggerEnter2D(Collider2D other)
        {
            if (taken || !other.CompareTag("Player")) return;
            taken = true;
            var s = GameState.Instance;
            s.SetFlag(FlagFor(scene));
            int found = Found();
            AudioFx.Play("solve");
            var hud = PrologueHUD.Instance;
            if (found >= Places.Length && !s.HasFlag(CompleteFlag))
            {
                s.SetFlag(CompleteFlag);
                if (hud != null) { hud.Flash(new Color(1f, 0.9f, 0.6f, 0.4f), 0.6f); hud.ShowCaption("All four Lantern Shards! They fuse into a Heart Lantern - one more heart.", 4.5f); }
            }
            else if (hud != null) hud.ShowCaption("Lantern Shard  (" + found + " / " + Places.Length + ")", 3f);
            Destroy(gameObject);
        }
    }
}
