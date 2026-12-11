using UnityEngine;
using UnityEngine.SceneManagement;

public class AmbientFX : MonoBehaviour
{
    enum Kind { Firefly, Ember, Dust, Wisp, Wind }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded += (s, m) => Attach();
        Attach();
    }

    static void Attach()
    {
        if (FindFirstObjectByType<AmbientFX>() != null) return;
        switch (SceneManager.GetActiveScene().name)
        {
            case "ForestPath": Make(Kind.Firefly, 22); break;
            case "Village": Make(Kind.Firefly, 12); break;
            case "CursedLand": Make(Kind.Ember, 26); break;
            case "Graveyard": Make(Kind.Wisp, 10); break;
            case "Crypt": Make(Kind.Dust, 24); break;
            case "House": Make(Kind.Dust, 14); break;
            case "SkyIslands": Make(Kind.Wind, 12); break;
            case "Summit": Make(Kind.Wind, 16); break;
        }
    }

    static void Make(Kind kind, int count)
    {
        var fx = new GameObject("AmbientFX").AddComponent<AmbientFX>();
        fx.kind = kind;
        fx.count = count;
    }

    Kind kind;
    int count;
    static Sprite dot;

    struct Mote
    {
        public Transform t;
        public SpriteRenderer sr;
        public Vector2 vel;
        public float age, life, phase, size;
    }
    Mote[] motes;
    Camera cam;

    void Start()
    {
        if (dot == null)
        {
            var tex = new Texture2D(1, 1) { filterMode = FilterMode.Point };
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            dot = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 16f);
        }
        cam = Camera.main;
        motes = new Mote[count];
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject("Mote");
            go.transform.SetParent(transform, false);
            motes[i].t = go.transform;
            motes[i].sr = go.AddComponent<SpriteRenderer>();
            motes[i].sr.sprite = dot;
            motes[i].sr.sortingOrder = 8500;
            Respawn(ref motes[i], true);
        }
    }

    void Respawn(ref Mote m, bool anywhere)
    {
        if (cam == null) cam = Camera.main;
        float hh = cam != null ? cam.orthographicSize : 6f, hw = hh * (cam != null ? cam.aspect : 1.7f);
        Vector2 c = cam != null ? (Vector2)cam.transform.position : Vector2.zero;
        Vector2 p = c + new Vector2(Random.Range(-hw, hw), Random.Range(-hh, hh));
        m.age = 0f;
        m.phase = Random.value * 6.3f;
        switch (kind)
        {
            case Kind.Firefly:
                m.vel = Random.insideUnitCircle * 0.3f; m.life = Random.Range(4f, 8f); m.size = 2f;
                m.sr.color = new Color(0.85f, 1f, 0.45f, 0f);
                break;
            case Kind.Ember:
                if (!anywhere) p.y = c.y - hh - 0.3f;
                m.vel = new Vector2(Random.Range(-0.2f, 0.2f), Random.Range(0.5f, 1.1f)); m.life = Random.Range(5f, 9f); m.size = Random.value < 0.3f ? 3f : 2f;
                m.sr.color = new Color(1f, Random.Range(0.4f, 0.7f), 0.2f, 0f);
                break;
            case Kind.Dust:
                m.vel = new Vector2(Random.Range(-0.08f, 0.08f), Random.Range(-0.06f, 0.04f)); m.life = Random.Range(6f, 11f); m.size = 1.5f;
                m.sr.color = new Color(1f, 0.95f, 0.82f, 0f);
                break;
            case Kind.Wisp:
                m.vel = new Vector2(Random.Range(-0.15f, 0.15f), Random.Range(0.05f, 0.2f)); m.life = Random.Range(6f, 10f); m.size = 3f;
                m.sr.color = new Color(0.65f, 1f, 0.85f, 0f);
                break;
            case Kind.Wind:
                if (!anywhere) p.x = c.x - hw - 1f;
                m.vel = new Vector2(Random.Range(5f, 8f), Random.Range(-0.3f, 0.1f)); m.life = (hw * 2f + 2f) / m.vel.x; m.size = 1f;
                m.sr.color = new Color(1f, 1f, 1f, 0f);
                break;
        }
        if (anywhere) m.age = Random.Range(0f, m.life * 0.8f);
        m.t.position = p;
        m.t.localScale = kind == Kind.Wind ? new Vector3(Random.Range(10f, 22f), 1f, 1f) : Vector3.one * m.size;
    }

    void Update()
    {
        if (motes == null) return;
        float dt = Time.deltaTime;
        for (int i = 0; i < motes.Length; i++)
        {
            ref var m = ref motes[i];
            m.age += dt;
            if (m.age >= m.life) { Respawn(ref m, false); continue; }
            float k = m.age / m.life;
            float fade = Mathf.Clamp01(k * 5f) * Mathf.Clamp01((1f - k) * 5f);
            float a;
            switch (kind)
            {
                case Kind.Firefly:
                    m.vel += new Vector2(Mathf.Sin(m.age * 1.3f + m.phase), Mathf.Cos(m.age * 1.1f + m.phase)) * 0.25f * dt;
                    m.vel = Vector2.ClampMagnitude(m.vel, 0.4f);
                    a = fade * (0.25f + 0.75f * Mathf.Max(0f, Mathf.Sin(m.age * 2.2f + m.phase)));
                    break;
                case Kind.Ember:
                    m.vel.x = Mathf.Sin(m.age * 1.6f + m.phase) * 0.3f;
                    a = fade * (0.6f + 0.4f * Mathf.Sin(m.age * 9f + m.phase));
                    break;
                case Kind.Dust: a = fade * 0.35f; break;
                case Kind.Wisp:
                    m.vel.x = Mathf.Sin(m.age * 0.8f + m.phase) * 0.2f;
                    a = fade * 0.3f;
                    break;
                default: a = fade * 0.28f; break;
            }
            m.t.position += (Vector3)(m.vel * dt);
            var col = m.sr.color; col.a = a; m.sr.color = col;
        }
    }
}
