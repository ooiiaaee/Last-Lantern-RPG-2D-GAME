using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class EpilogueVillage : MonoBehaviour
{
    const string WelcomeFlag = "epilogue_welcome";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded += (s, m) => Attach();
        Attach();
    }

    static void Attach()
    {
        if (SceneManager.GetActiveScene().name != "Village" || !GameState.Exists) return;
        if (!GameState.Instance.HasFlag("curse_lifted")) return;
        if (FindFirstObjectByType<EpilogueVillage>() != null) return;
        new GameObject("EpilogueVillage").AddComponent<EpilogueVillage>();
    }

    static string[] Welcome => StoryScript.KeptBrother ? WelcomeKeep : WelcomeLight;

    static readonly string[] WelcomeKeep =
    {
        "The hill's dark. All three lanterns, cold for good. So the children made paper ones - look at them go.",
        "The little ones came back out of the forest this morning. A sporeling fell asleep on my doorstep. A sporeling!",
        "...And you brought him home. He walked right past me. I can't blame him.",
        "Go on, child. Go home. He'll be there.",
    };

    static readonly string[] WelcomeLight =
    {
        "Look - look up at the hill! All three of them, burning together. They'll never need feeding again.",
        "Maren woke up singing. Pip's father walked in at dawn. Everything came back. Everything.",
        "...You look tired, child. Like you've lost something and can't think what.",
        "Go home. Rest. You've earned the quiet.",
    };

    static readonly string[] WelcomeOld =
    {
        "Look - look up at the hill! All three of them, burning together. I heard the bells before I saw you.",
        "The little ones came back out of the forest this morning. A sporeling fell asleep on my doorstep. A sporeling!",
        "And the Warden... I knew him when we were young. He was always the bravest of us. Too brave to ask for help.",
        "I'm glad it was you who found him. Now - go home. Rest. You've earned the quiet.",
    };

    Sprite lanternSprite;
    float nextLantern;

    IEnumerator Start()
    {
        lanternSprite = MakeLantern();
        for (int i = 0; i < 10; i++) SpawnLantern(Random.Range(0f, 1f));
        if (GameState.Instance.HasFlag(WelcomeFlag)) yield break;
        yield return new WaitForSeconds(0.9f);
        yield return Welcome_();
    }

    IEnumerator Welcome_()
    {
        var hud = PrologueHUD.Instance;
        var elder = FindFirstObjectByType<ElderNPC>();
        var cam = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
        PlayerLock.Set(true);
        AudioFx.Music("home");
        if (hud != null) hud.Letterbox(true, 0.8f);
        Transform back = cam != null ? cam.target : null;
        float smooth = cam != null ? cam.smoothTime : 0.15f;
        if (cam != null && elder != null)
        {
            cam.smoothTime = 1.1f;
            cam.target = elder.transform;
        }
        if (hud != null) hud.ShowCaption("The bells are ringing in the village.", 3f);
        yield return new WaitForSeconds(2.6f);
        if (hud != null) hud.Letterbox(false, 0.4f);
        yield return new WaitForSeconds(0.4f);
        if (hud != null && elder != null)
        {
            bool done = false;
            hud.PlayDialogue(elder.speakerName, elder.portrait, Welcome, () => done = true);
            while (!done) yield return null;
        }
        GameState.Instance.SetFlag(WelcomeFlag);
        GameState.Instance.SetFlag("epilogue_elder");
        if (cam != null) { cam.target = back; cam.smoothTime = 0.6f; }
        yield return new WaitForSeconds(0.8f);
        if (cam != null) cam.smoothTime = smooth;
        PlayerLock.Set(false);
        if (hud != null) hud.ShowCaption("Home is south, down the forest path.", 3.5f);
    }

    void Update()
    {
        if (Time.time >= nextLantern)
        {
            nextLantern = Time.time + Random.Range(0.5f, 1.2f);
            SpawnLantern(0f);
        }
    }

    static Sprite MakeLantern()
    {
        string[] rows =
        {
            ".XXX.",
            "XOOOX",
            "XOWOX",
            "XOWOX",
            "XOOOX",
            ".XXX.",
            "..F..",
        };
        int w = 5, h = rows.Length;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                char c = rows[h - 1 - y][x];
                tex.SetPixel(x, y, c == 'X' ? new Color(0.62f, 0.26f, 0.16f) : c == 'O' ? new Color(1f, 0.6f, 0.26f) :
                                   c == 'W' ? new Color(1f, 0.93f, 0.62f) : c == 'F' ? new Color(1f, 0.78f, 0.36f, 0.8f) : new Color(0, 0, 0, 0));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
    }

    void SpawnLantern(float head)
    {
        var c = Camera.main;
        if (c == null) return;
        float hh = c.orthographicSize, hw = hh * c.aspect;
        Vector3 at = c.transform.position + new Vector3(Random.Range(-hw, hw), -hh - 0.5f + head * hh * 2f, 0f);
        at.z = 0f;
        var go = new GameObject("SkyLantern");
        go.transform.position = at;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = lanternSprite;
        sr.sortingOrder = 9000;
        float s = Random.Range(0.7f, 1.3f);
        go.transform.localScale = Vector3.one * s;
        var l = go.AddComponent<SkyLantern>();
        l.speed = Random.Range(0.45f, 0.8f) * s;
        l.life = (hh * 2f + 1f) / l.speed * (1f - head) + 1f;
    }

    class SkyLantern : MonoBehaviour
    {
        public float speed, life;
        float t, phase;
        SpriteRenderer sr;
        void Start() { sr = GetComponent<SpriteRenderer>(); phase = Random.value * 6.3f; }
        void Update()
        {
            t += Time.deltaTime;
            transform.position += new Vector3(Mathf.Sin(t * 0.9f + phase) * 0.15f * Time.deltaTime, speed * Time.deltaTime, 0f);
            float a = Mathf.Clamp01(t / 0.8f) * Mathf.Clamp01((life - t) / 1.5f);
            float flicker = 0.85f + 0.15f * Mathf.Sin(t * 9f + phase);
            sr.color = new Color(flicker, flicker, flicker, a);
            if (t >= life) Destroy(gameObject);
        }
    }
}
