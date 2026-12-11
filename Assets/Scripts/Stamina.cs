using UnityEngine;
using UnityEngine.SceneManagement;

public class Stamina : MonoBehaviour
{
    public float max = 100f;
    public float runCostPerSecond = 18f;
    public float regenPerSecond = 36f;
    public float regenDelay = 0.6f;
    public const float RollCost = 26f, DashCost = 32f;

    public float Value { get; private set; }
    public bool Winded { get; private set; }
    public bool CanRun => !Winded && Value > 0f;

    PlayerMovement move;
    float lastUse = -99f, nextTired, alpha, fullSince;
    Transform bar;
    SpriteRenderer back, fill;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        SceneManager.sceneLoaded += (s, m) => Attach();
        Attach();
    }

    static void Attach()
    {
        var p = GameObject.FindWithTag("Player");
        if (p != null && p.GetComponent<Stamina>() == null) p.AddComponent<Stamina>();
    }

    void Awake()
    {
        Value = max;
        move = GetComponent<PlayerMovement>();
        BuildBar();
    }

    public bool TrySpend(float amount)
    {
        if (Winded || Value <= 0f) { Tired(); return false; }
        Value = Mathf.Max(0f, Value - amount);
        lastUse = Time.time;
        if (Value <= 0f) Winded = true;
        return true;
    }

    void Tired()
    {
        if (Time.time < nextTired) return;
        nextTired = Time.time + 0.7f;
        AudioFx.Play("hurt", 1.7f, 0.25f);
    }

    void Update()
    {
        if (move != null && move.IsRunning)
        {
            Value = Mathf.Max(0f, Value - runCostPerSecond * Time.deltaTime);
            lastUse = Time.time;
            if (Value <= 0f) Winded = true;
        }
        else if (Time.time - lastUse > regenDelay)
            Value = Mathf.Min(max, Value + regenPerSecond * Charms.StaminaRegen * Time.deltaTime);
        if (Winded && Value >= max * 0.34f) Winded = false;
        if (Value < max) fullSince = Time.time;
        UpdateBar();
    }

    static Sprite pixel;

    void BuildBar()
    {
        if (pixel == null)
        {
            var tex = new Texture2D(1, 1) { filterMode = FilterMode.Point };
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            pixel = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0f, 0.5f), 1f);
        }
        var go = new GameObject("StaminaBar");
        bar = go.transform;
        bar.SetParent(transform, false);
        bar.localPosition = new Vector3(0f, 1.18f, 0f);
        back = Part("Back", -0.38f, 0.76f, 0.13f, 32000);
        fill = Part("Fill", -0.35f, 0.70f, 0.07f, 32001);
    }

    SpriteRenderer Part(string name, float x, float w, float h, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(bar, false);
        go.transform.localPosition = new Vector3(x, 0f, 0f);
        go.transform.localScale = new Vector3(w, h, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = pixel;
        sr.sortingOrder = order;
        return sr;
    }

    void UpdateBar()
    {
        float want = Time.time - fullSince < 0.6f ? 1f : 0f;
        alpha = Mathf.MoveTowards(alpha, want, Time.deltaTime * 4f);
        float f = Value / max;
        fill.transform.localScale = new Vector3(0.70f * f, 0.07f, 1f);
        Color c = Winded ? Color.Lerp(new Color(0.95f, 0.38f, 0.28f), new Color(1f, 0.7f, 0.4f), Mathf.PingPong(Time.time * 4f, 1f))
                         : f < 0.3f ? new Color(0.98f, 0.78f, 0.3f) : new Color(0.5f, 0.88f, 0.42f);
        c.a = alpha;
        fill.color = c;
        back.color = new Color(0.07f, 0.05f, 0.1f, 0.85f * alpha);
        var s = transform.lossyScale;
        bar.localScale = new Vector3(Mathf.Sign(s.x) < 0 ? -1f : 1f, 1f, 1f);
    }
}
