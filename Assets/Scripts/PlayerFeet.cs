using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerFeet : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded += (s, m) => Attach();
        Attach();
    }

    static void Attach()
    {
        var p = GameObject.FindWithTag("Player");
        if (p != null && p.GetComponent<PlayerFeet>() == null) p.AddComponent<PlayerFeet>();
    }

    Rigidbody2D rb;
    PlayerMovement move;
    PlayerCombat combat;
    float nextStep;
    bool left;
    Color dust;
    static Sprite dot;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        move = GetComponent<PlayerMovement>();
        combat = GetComponent<PlayerCombat>();
        if (combat != null) combat.OnRoll += RollPuff;
        switch (SceneManager.GetActiveScene().name)
        {
            case "CursedLand": dust = new Color(0.78f, 0.5f, 0.4f); break;
            case "SkyIslands": case "Summit": dust = new Color(0.92f, 0.94f, 1f); break;
            case "Crypt": case "Graveyard": dust = new Color(0.62f, 0.6f, 0.58f); break;
            case "House": dust = new Color(0.72f, 0.6f, 0.46f); break;
            default: dust = new Color(0.8f, 0.72f, 0.55f); break;
        }
    }

    void OnDestroy() { if (combat != null) combat.OnRoll -= RollPuff; }

    void Update()
    {
        if (rb == null) return;
        float speed = rb.linearVelocity.magnitude;
        if (speed < 0.6f || (move != null && !move.enabled)) { nextStep = Time.time + 0.08f; return; }
        bool running = move != null && move.IsRunning;
        if (Time.time < nextStep) return;
        nextStep = Time.time + (running ? 0.22f : 0.34f);
        left = !left;
        AudioFx.Play("step", Random.Range(0.85f, 1.15f) * (left ? 1f : 1.06f), running ? 0.55f : 0.35f);
        if (running) Puff(rb.position + new Vector2(left ? -0.12f : 0.12f, 0.05f), -rb.linearVelocity.normalized, 2);
    }

    void RollPuff() { if (rb != null) Puff(rb.position + new Vector2(0f, 0.05f), Vector2.zero, 6); }

    void Puff(Vector2 at, Vector2 back, int n)
    {
        if (dot == null)
        {
            var tex = new Texture2D(1, 1) { filterMode = FilterMode.Point };
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            dot = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 16f);
        }
        for (int i = 0; i < n; i++)
        {
            var go = new GameObject("Dust");
            go.transform.position = at + Random.insideUnitCircle * 0.12f;
            go.transform.localScale = Vector3.one * Random.Range(2f, 3.5f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = dot;
            sr.color = new Color(dust.r, dust.g, dust.b, 0.7f);
            sr.sortingOrder = 1;
            var d = go.AddComponent<DustPuff>();
            d.vel = back * 0.5f + Random.insideUnitCircle * 0.5f + new Vector2(0f, 0.25f);
        }
    }

    class DustPuff : MonoBehaviour
    {
        public Vector2 vel;
        float t;
        SpriteRenderer sr;
        void Start() => sr = GetComponent<SpriteRenderer>();
        void Update()
        {
            t += Time.deltaTime;
            transform.position += (Vector3)(vel * Time.deltaTime);
            vel *= 1f - 3f * Time.deltaTime;
            var c = sr.color; c.a = 0.7f * (1f - t / 0.45f); sr.color = c;
            if (t >= 0.45f) Destroy(gameObject);
        }
    }
}
