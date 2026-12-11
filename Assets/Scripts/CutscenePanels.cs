using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CutscenePanels : MonoBehaviour
{
    public enum Glow { None, Heartbeat, Slow, Flicker }
    public enum Flame { None, Flicker, FlickerThenOut, Black }

    public class Panel
    {
        public string art;
        public int line;
        public Glow glow;
        public Flame flame;
        public Vector2 pan;
        public Color dust;
        public Rect dustArea;
        public Vector2 dustVel;
        public float dustRate;
        public Rect flameArea;
        public Color smoke = new Color(0.42f, 0.42f, 0.48f);
        public int outLine = -1;
        public bool flashIn;
        public bool dark;
    }

    const int PW = 320, PH = 180;
    const float Lift = 9f;
    float maxX, maxY;

    public static readonly Dictionary<string, Panel[]> Sets = new Dictionary<string, Panel[]>
    {
        ["prologue"] = new[]
        {
            new Panel { art = "pro_mark", line = 0, glow = Glow.Heartbeat, pan = new Vector2(0f, 10f),
                        dust = new Color(1f, 0.36f, 0.3f), dustArea = new Rect(150, 128, 92, 20), dustVel = new Vector2(0f, -9f), dustRate = 5f },
            new Panel { art = "pro_east", line = 1, glow = Glow.Slow, pan = new Vector2(36f, 0f),
                        dust = new Color(0.45f, 0.3f, 0.34f), dustArea = new Rect(0, 20, 320, 140), dustVel = new Vector2(7f, 2f), dustRate = 4f },
            new Panel { art = "pro_shrine", line = 2, glow = Glow.Flicker, flame = Flame.FlickerThenOut, pan = new Vector2(0f, -10f),
                        flameArea = new Rect(138, 40, 22, 26) },
            new Panel { art = "pro_keeper", line = 3, glow = Glow.Flicker, flame = Flame.Black, pan = new Vector2(16f, 0f),
                        dust = new Color(0.55f, 0.3f, 0.85f), dustArea = new Rect(180, 96, 20, 16), dustVel = new Vector2(0f, -8f), dustRate = 3f },
        },

        ["ending_light"] = new[]
        {
            new Panel { art = "end_valley", line = 0, glow = Glow.Flicker, flame = Flame.Flicker, flashIn = true, pan = new Vector2(0f, 8f),
                        dust = new Color(1f, 0.82f, 0.45f), dustArea = new Rect(40, 60, 240, 50), dustVel = new Vector2(0f, -7f), dustRate = 6f },
            new Panel { art = "end_gate", line = 1, glow = Glow.Slow, pan = new Vector2(20f, 0f),
                        dust = new Color(1f, 0.9f, 0.6f), dustArea = new Rect(0, 40, 320, 110), dustVel = new Vector2(2f, -2f), dustRate = 3f },
            new Panel { art = "end_cloak", line = 2, pan = new Vector2(0f, 8f),
                        dust = new Color(0.94f, 0.94f, 0.98f), dustArea = new Rect(0, 0, 320, 80), dustVel = new Vector2(2f, 10f), dustRate = 6f },
            new Panel { art = "end_stair", line = 3, pan = new Vector2(0f, 14f) },
        },

        ["ending_keep"] = new[]
        {
            new Panel { art = "end_valley", line = 0, glow = Glow.Flicker, flame = Flame.FlickerThenOut, pan = new Vector2(0f, 8f),
                        flameArea = new Rect(60, 70, 190, 20) },
            new Panel { art = "end_creatures", line = 1, pan = new Vector2(0f, 10f),
                        dust = new Color(0.8f, 0.95f, 0.5f), dustArea = new Rect(40, 90, 240, 70), dustVel = new Vector2(0f, -2f), dustRate = 3f },
            new Panel { art = "end_calm", line = 2, glow = Glow.Flicker, flame = Flame.Flicker, pan = new Vector2(24f, 0f) },
            new Panel { art = "end_stair_two", line = 3, pan = new Vector2(0f, 14f) },
        },

        ["home_light"] = new[]
        {
            new Panel { art = "home_table", line = 0, glow = Glow.Slow,
                        dust = new Color(1f, 0.95f, 0.8f), dustArea = new Rect(80, 50, 90, 70), dustVel = new Vector2(2f, 3f), dustRate = 3f },
            new Panel { art = "home_bed", line = 1, glow = Glow.Flicker, flame = Flame.Flicker, pan = new Vector2(12f, 0f) },
            new Panel { art = "end_valley", line = 2, glow = Glow.Flicker, flame = Flame.Flicker, pan = new Vector2(0f, 8f),
                        dust = new Color(1f, 0.82f, 0.45f), dustArea = new Rect(40, 60, 240, 50), dustVel = new Vector2(0f, -6f), dustRate = 3f },
            new Panel { art = "home_hill", line = 3, glow = Glow.Flicker, flame = Flame.Flicker, pan = new Vector2(24f, 0f),
                        dust = new Color(0.9f, 0.5f, 0.24f), dustArea = new Rect(0, 40, 90, 60), dustVel = new Vector2(5f, 9f), dustRate = 3f },
            new Panel { art = "home_memory", line = 4, glow = Glow.Flicker, flame = Flame.FlickerThenOut, outLine = 5, pan = new Vector2(10f, 0f),
                        flameArea = new Rect(138, 94, 26, 50), smoke = new Color(0.8f, 0.83f, 0.92f) },
        },

        ["home_keep"] = new[]
        {
            new Panel { art = "home_table", line = 0, glow = Glow.Slow,
                        dust = new Color(1f, 0.95f, 0.8f), dustArea = new Rect(80, 50, 90, 70), dustVel = new Vector2(2f, 3f), dustRate = 3f },
            new Panel { art = "home_door", line = 1, glow = Glow.Slow,
                        dust = new Color(1f, 0.95f, 0.8f), dustArea = new Rect(170, 50, 80, 70), dustVel = new Vector2(-2f, 3f), dustRate = 3f },
            new Panel { art = "end_valley", line = 2, dark = true, pan = new Vector2(0f, 8f) },
            new Panel { art = "end_creatures", line = 3, pan = new Vector2(0f, 10f),
                        dust = new Color(0.8f, 0.95f, 0.5f), dustArea = new Rect(40, 90, 240, 70), dustVel = new Vector2(0f, -2f), dustRate = 3f },
            new Panel { art = "home_two", line = 4, glow = Glow.Flicker, flame = Flame.Flicker, pan = new Vector2(10f, 0f) },
        },
    };

    Panel[] panels;
    Panel current;
    CanvasGroup group;
    RectTransform frame;
    Image baseImg, glowImg, flameImg, flashImg;
    float flashAt = -10f;
    int scale;
    float shownAt, flameOutAt = -1f, shakeUntil, flareAt = -10f;
    Vector2 jitter;
    float nextJitter;
    float dustDebt;
    readonly List<Mote> motes = new List<Mote>();

    class Mote { public RectTransform rt; public Image img; public Vector2 pos, vel; public float age, life; public Color col; }

    public static CutscenePanels Create(Transform canvasRoot, int siblingIndex, string set)
    {
        if (string.IsNullOrEmpty(set) || !Sets.TryGetValue(set, out var list)) return null;
        if (Resources.Load<Sprite>("Art/cut/" + list[0].art) == null) return null;
        var go = new GameObject("Cutscene", typeof(RectTransform), typeof(CanvasGroup));
        go.transform.SetParent(canvasRoot, false);
        go.transform.SetSiblingIndex(siblingIndex);
        var c = go.AddComponent<CutscenePanels>();
        c.panels = list;
        c.Build((RectTransform)canvasRoot);
        return c;
    }

    void Build(RectTransform canvas)
    {
        var rt = (RectTransform)transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        group = GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        scale = Mathf.CeilToInt(Mathf.Max(canvas.rect.width / PW, canvas.rect.height / PH)) + 1;
        maxX = Mathf.Floor((PW * scale - canvas.rect.width) / 2f / scale);
        maxY = Mathf.Floor((PH * scale - canvas.rect.height) / 2f / scale);
        var f = new GameObject("Frame", typeof(RectTransform));
        f.transform.SetParent(transform, false);
        frame = (RectTransform)f.transform;
        frame.anchorMin = frame.anchorMax = new Vector2(0.5f, 0.5f);
        frame.sizeDelta = new Vector2(PW * scale, PH * scale);
        baseImg = Layer("Picture");
        glowImg = Layer("Glow");
        flameImg = Layer("Flame");

        var fl = new GameObject("Flash", typeof(RectTransform), typeof(Image));
        fl.transform.SetParent(transform, false);
        var flrt = (RectTransform)fl.transform;
        flrt.anchorMin = Vector2.zero; flrt.anchorMax = Vector2.one; flrt.offsetMin = flrt.offsetMax = Vector2.zero;
        flashImg = fl.GetComponent<Image>();
        flashImg.raycastTarget = false;
        flashImg.color = new Color(1f, 0.97f, 0.86f, 0f);

        var tex = new Texture2D(1, 6) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 6; y++) tex.SetPixel(0, y, new Color(0.02f, 0.02f, 0.04f, Mathf.Lerp(0.88f, 0f, y / 5f)));
        tex.Apply();
        var band = new GameObject("TextBand", typeof(RectTransform), typeof(Image));
        band.transform.SetParent(transform, false);
        var bi = band.GetComponent<Image>();
        bi.sprite = Sprite.Create(tex, new Rect(0, 0, 1, 6), new Vector2(0.5f, 0.5f));
        bi.raycastTarget = false;
        var brt = (RectTransform)band.transform;
        brt.anchorMin = new Vector2(0f, 0f); brt.anchorMax = new Vector2(1f, 0f);
        brt.pivot = new Vector2(0.5f, 0f);
        brt.sizeDelta = new Vector2(0f, 250f);
        brt.anchoredPosition = Vector2.zero;
    }

    Image Layer(string name)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(frame, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        var img = go.GetComponent<Image>();
        img.raycastTarget = false;
        img.enabled = false;
        return img;
    }

    static Sprite Load(string name) => Resources.Load<Sprite>("Art/cut/" + name);

    public IEnumerator Show(int line)
    {
        Panel next = null;
        foreach (var p in panels) if (p.line == line) next = p;
        if (next == null)
        {
            if (current != null && current.flame == Flame.Black) flareAt = Time.unscaledTime;
            yield break;
        }
        if (current != null) yield return FadeGroup(0f, 0.6f);
        current = next;
        baseImg.sprite = Load(next.art); baseImg.enabled = baseImg.sprite != null;
        glowImg.sprite = next.dark ? null : Load(next.art + "_glow"); glowImg.enabled = glowImg.sprite != null;
        flameImg.sprite = next.dark ? null : Load(next.art + "_flame"); flameImg.enabled = flameImg.sprite != null;
        flameImg.color = glowImg.color = Color.white;
        foreach (var m in motes) Destroy(m.rt.gameObject);
        motes.Clear();
        flameOutAt = -1f;
        shownAt = Time.unscaledTime;
        Place(0f);
        if (next.flashIn) flashAt = Time.unscaledTime + 0.5f;
        yield return FadeGroup(1f, 0.9f);
    }

    public void LineTyped(int line)
    {
        if (current != null && current.flame == Flame.FlickerThenOut && line == (current.outLine >= 0 ? current.outLine : current.line) && flameOutAt < 0f)
        {
            flameOutAt = Time.unscaledTime + 0.3f;
            for (int i = 0; i < 26; i++)
            {
                var a = current.flameArea;
                Spawn(new Vector2(Random.Range(a.xMin, a.xMax), Random.Range(a.yMin, a.yMax)),
                      new Vector2(Random.Range(-3f, 3f), Random.Range(-16f, -7f)), current.smoke,
                      Random.Range(1.5f, 3f), Random.Range(0.3f, 1.1f));
            }
        }
    }

    public IEnumerator Close()
    {
        yield return FadeGroup(0f, 1f);
        Destroy(gameObject);
    }

    IEnumerator FadeGroup(float to, float time)
    {
        float from = group.alpha;
        for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.Lerp(from, to, t / time);
            yield return null;
        }
        group.alpha = to;
    }

    void Place(float k)
    {
        if (current == null) return;
        Vector2 p = Vector2.Lerp(-current.pan * 0.5f, current.pan * 0.5f, Mathf.SmoothStep(0f, 1f, k));
        p += jitter;
        float y = Mathf.Clamp(Mathf.Round(p.y) + Lift, -maxY, maxY), x = Mathf.Clamp(Mathf.Round(p.x), -maxX, maxX);
        frame.anchoredPosition = new Vector2(-x * scale, y * scale);
    }

    void Update()
    {
        if (current == null) return;
        float now = Time.unscaledTime, since = now - shownAt;
        jitter = now < shakeUntil ? new Vector2(Random.Range(-1, 2), Random.Range(-1, 2)) : Vector2.zero;
        Place(since / 11f);

        float fk = (now - flashAt) / 1.6f;
        flashImg.color = new Color(1f, 0.97f, 0.86f, fk >= 0f && fk < 1f ? Quant(1f - fk) * 0.9f * GameOptions.Flash : 0f);

        float g = 1f;
        switch (current.glow)
        {
            case Glow.Heartbeat:
                float b = (since % 1.5f);
                g = 0.45f + 0.55f * Mathf.Max(Pulse(b, 0.0f), 0.8f * Pulse(b, 0.28f));
                break;
            case Glow.Slow: g = 0.7f + 0.3f * Mathf.Sin(since * 1.3f); break;
            case Glow.Flicker:
                if (now >= nextJitter) { nextJitter = now + Random.Range(0.06f, 0.14f); flick = Random.Range(0.78f, 1f); }
                g = flick;
                break;
        }
        if (now - flareAt < 1.2f) g *= 1f + 0.8f * (1f - (now - flareAt) / 1.2f);
        float flameA = 1f;
        if (flameOutAt > 0f && now >= flameOutAt)
        {
            float k = Mathf.Clamp01((now - flameOutAt) / 1.1f);
            flameA = k >= 1f ? 0f : (1f - k) * (Mathf.Repeat(k * 9f, 1f) < 0.35f ? 0.3f : 1f);
            g *= flameA;
            if (k >= 1f && shakeUntil < flameOutAt)
            {
                shakeUntil = now + 0.35f;
                AudioFx.Play("swing", 0.45f, 0.35f);
            }
        }
        glowImg.color = new Color(1f, 1f, 1f, Mathf.Clamp01(Quant(g)));
        if (current.flame == Flame.Flicker || current.flame == Flame.FlickerThenOut || current.flame == Flame.Black)
        {
            var frt = (RectTransform)flameImg.transform;
            frt.anchoredPosition = new Vector2((flick > 0.93f ? 1 : 0) * scale, 0f);
            flameImg.color = new Color(1f, 1f, 1f, flameA * (0.85f + 0.15f * flick));
        }

        if (current.dust.a > 0f && current.dustRate > 0f)
        {
            dustDebt += current.dustRate * Time.unscaledDeltaTime;
            while (dustDebt >= 1f)
            {
                dustDebt -= 1f;
                var a = current.dustArea;
                Spawn(new Vector2(Random.Range(a.xMin, a.xMax), Random.Range(a.yMin, a.yMax)),
                      current.dustVel + new Vector2(Random.Range(-2f, 2f), Random.Range(-2f, 2f)), current.dust,
                      Random.Range(2f, 4f), 0f);
            }
        }
        for (int i = motes.Count - 1; i >= 0; i--)
        {
            var m = motes[i];
            m.age += Time.unscaledDeltaTime;
            if (m.age >= m.life) { Destroy(m.rt.gameObject); motes.RemoveAt(i); continue; }
            if (m.age < 0f) { m.img.enabled = false; continue; }
            m.img.enabled = true;
            m.pos += m.vel * Time.unscaledDeltaTime;
            m.pos.x += Mathf.Sin(m.age * 3f + m.life * 7f) * 3f * Time.unscaledDeltaTime;
            m.rt.anchoredPosition = new Vector2((Mathf.Round(m.pos.x) - PW / 2f + 0.5f) * scale, (PH / 2f - Mathf.Round(m.pos.y) - 0.5f) * scale);
            float t = m.age / m.life;
            m.img.color = new Color(m.col.r, m.col.g, m.col.b, Quant(t < 0.2f ? t / 0.2f : 1f - (t - 0.2f) / 0.8f));
        }
    }

    float flick = 1f;

    static float Pulse(float t, float at) { float d = t - at; return d < 0f ? 0f : Mathf.Exp(-d * 7f); }
    static float Quant(float a) => Mathf.Round(Mathf.Clamp01(a) * 4f) / 4f;

    void Spawn(Vector2 pos, Vector2 vel, Color col, float life, float delay)
    {
        var go = new GameObject("Mote", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(frame, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(scale, scale);
        var img = go.GetComponent<Image>();
        img.raycastTarget = false;
        img.enabled = false;
        motes.Add(new Mote { rt = rt, img = img, pos = pos, vel = vel, life = life, age = -delay, col = col });
    }
}
