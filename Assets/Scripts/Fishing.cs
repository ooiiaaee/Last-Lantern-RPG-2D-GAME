using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

public class FishingPond : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded += (s, m) => Attach();
        Attach();
    }

    static void Attach()
    {
        if (SceneManager.GetActiveScene().name != "Village" || FindFirstObjectByType<FishingPond>() != null) return;
        new GameObject("FishingPondFinder").AddComponent<FishingPond>();
    }

    const int PW = 5, PH = 3;

    IEnumerator Start()
    {
        yield return null;
        var spot = FindOpenSpot(PW, PH, 0.25f);
        if (spot == null) { Destroy(gameObject); yield break; }
        Build(spot.Value);
    }

    public static Vector3? FindOpenSpot(int w, int h, float aimY, IEnumerable<Vector2> extraAvoid = null)
    {
        Tilemap floor = null; var solid = new List<Tilemap>();
        foreach (var tm in FindObjectsByType<Tilemap>(FindObjectsSortMode.None))
        {
            string n = tm.name.ToLowerInvariant();
            if (n == "floor") floor = tm;
            else if (n.Contains("wall") || n.Contains("blocker") || n.Contains("furniture") || n.Contains("water")) solid.Add(tm);
        }
        var player = GameObject.FindWithTag("Player");
        if (floor == null || player == null) return null;
        floor.CompressBounds();
        var b = floor.cellBounds;
        bool Open(Vector3Int c)
        {
            if (!floor.HasTile(c)) return false;
            foreach (var s in solid) if (s.HasTile(c)) return false;
            return true;
        }
        var reach = new HashSet<Vector3Int>();
        var start = floor.WorldToCell(player.transform.position);
        var q = new Queue<Vector3Int>();
        if (Open(start)) { q.Enqueue(start); reach.Add(start); }
        while (q.Count > 0 && reach.Count < 20000)
        {
            var c = q.Dequeue();
            foreach (var d in new[] { Vector3Int.right, Vector3Int.left, Vector3Int.up, Vector3Int.down })
            {
                var n = c + d;
                if (n.x < b.xMin || n.y < b.yMin || n.x >= b.xMax || n.y >= b.yMax || reach.Contains(n) || !Open(n)) continue;
                reach.Add(n); q.Enqueue(n);
            }
        }
        var avoid = new List<Vector2>();
        foreach (var e in FindObjectsByType<SceneExit>(FindObjectsSortMode.None)) avoid.Add(e.transform.position);
        foreach (var s in FindObjectsByType<SpawnPoint>(FindObjectsSortMode.None)) avoid.Add(s.transform.position);
        foreach (var i in FindObjectsByType<Interactable>(FindObjectsSortMode.None)) avoid.Add(i.transform.position);
        if (extraAvoid != null) avoid.AddRange(extraAvoid);
        Vector2 aim = floor.GetCellCenterWorld(new Vector3Int((b.xMin + b.xMax) / 2, b.yMin + Mathf.RoundToInt((b.yMax - b.yMin) * aimY), 0));
        Vector3? best = null; float bestD = float.MaxValue;
        foreach (var c in reach)
        {
            bool fits = true;
            for (int x = -1; x <= w && fits; x++)
                for (int y = -1; y <= h && fits; y++)
                    if (!reach.Contains(new Vector3Int(c.x + x, c.y + y, 0))) fits = false;
            if (!fits) continue;
            Vector2 centre = (Vector2)floor.CellToWorld(c) + new Vector2(w * 0.5f, h * 0.5f);
            bool clear = true;
            foreach (var a in avoid) if (Vector2.Distance(a, centre) < 5f) { clear = false; break; }
            if (!clear) continue;
            if (Physics2D.OverlapBox(centre, new Vector2(w + 1f, h + 1f), 0f) is Collider2D hit && !hit.isTrigger) continue;
            float d = Vector2.Distance(centre, aim);
            if (d < bestD) { bestD = d; best = centre; }
        }
        return best;
    }

    void Build(Vector3 at)
    {
        transform.position = at;
        var sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = PondSprite();
        sr.sortingOrder = 2;
        var col = gameObject.AddComponent<BoxCollider2D>();
        col.size = new Vector2(PW - 0.6f, PH - 0.7f);
        var spot = new GameObject("FishingSpot");
        spot.transform.SetParent(transform, false);
        var trig = spot.AddComponent<BoxCollider2D>();
        trig.isTrigger = true;
        trig.size = new Vector2(PW + 2f, PH + 2f);
        var f = spot.AddComponent<FishingSpot>();
        f.speakerName = "Pond";
        f.promptText = "Press E to fish";
        f.pond = this;
        var woods = GameObject.Find("Woods");
        if (woods != null)
            foreach (Transform t in woods.transform)
            {
                Vector2 d = t.position - at;
                if (Mathf.Abs(d.x) < PW * 0.5f + 1f && d.y > -PH * 0.5f - 0.6f && d.y < PH * 0.5f + 1.6f) t.gameObject.SetActive(false);
            }
    }

    static Sprite PondSprite()
    {
        int w = PW * 16, h = PH * 16;
        var px = new Color32[w * h];
        var rng = new System.Random(5);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float nx = (x + 0.5f - w / 2f) / (w / 2f - 3f), ny = (y + 0.5f - h / 2f) / (h / 2f - 3f);
                float d = nx * nx + ny * ny;
                Color32 c = new Color32(0, 0, 0, 0);
                if (d < 1f)
                {
                    c = d > 0.7f ? new Color32(38, 72, 104, 255) : d > 0.35f ? new Color32(52, 98, 136, 255) : new Color32(66, 120, 160, 255);
                    if ((x * 7 + y * 13) % 41 == 0 && d < 0.6f) c = new Color32(150, 196, 220, 255);
                }
                else if (d < 1.35f)
                {
                    bool stone = (x / 4 + y / 3) % 3 != 0;
                    c = stone ? ((x + y) % 5 == 0 ? new Color32(150, 146, 136, 255) : new Color32(118, 114, 108, 255)) : new Color32(0, 0, 0, 0);
                }
                px[y * w + x] = c;
            }
        foreach (int rx in new[] { 6, 9, w - 8, w - 11 })
        {
            int top = rng.Next(10, 16);
            for (int y = 8; y < 8 + top && y < h; y++) px[y * w + rx] = new Color32(70, 120, 60, 255);
            px[Mathf.Min(h - 1, 8 + top) * w + rx] = new Color32(120, 80, 50, 255);
        }
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
    }
}

public class FishingSpot : Interactable
{
    public FishingPond pond;

    struct Fish { public string id; public float band, speed; }
    static readonly Fish Minnow = new Fish { id = "minnow", band = 0.26f, speed = 0.9f };
    static readonly Fish Silverfin = new Fish { id = "silverfin", band = 0.17f, speed = 1.3f };
    static readonly Fish Koi = new Fish { id = "koi", band = 0.09f, speed = 1.8f };

    static bool Pressed => PrologueHUD.InteractPressed() || Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space) || Pad.Confirm;

    protected override IEnumerator Interact()
    {
        var hud = Hud;
        if (!State.HasItem("fishing_rod"))
        {
            yield return Say("Fish flicker under the surface... but you've nothing to catch them with.",
                             "The shop in the village might sell a fishing rod.");
            yield break;
        }
        if (hud != null) hud.ShowCaption("You cast your line...", 2f);
        AudioFx.Play("swing", 0.7f, 0.6f);
        var bob = new GameObject("Bobber");
        bob.transform.position = pond.transform.position + new Vector3(Random.Range(-1f, 1f), Random.Range(-0.3f, 0.3f), 0f);
        var bsr = bob.AddComponent<SpriteRenderer>();
        bsr.sprite = BobberSprite();
        bsr.sortingOrder = 5;
        Vector3 home = bob.transform.position;
        float wait = Random.Range(1.5f, 4f);
        for (float t = 0f; t < wait; t += Time.deltaTime)
        {
            bob.transform.position = home + new Vector3(0f, Mathf.Sin(t * 3f) * 0.04f, 0f);
            yield return null;
        }
        AudioFx.Play("enemy", 1.4f, 0.8f);
        DamagePopup.Show(home + new Vector3(0f, 0.6f, 0f), "!", DamagePopup.Critical, 1.6f);
        bob.transform.position = home + new Vector3(0f, -0.12f, 0f);
        float r = Random.value;
        var fish = r < 0.08f ? Koi : r < 0.4f ? Silverfin : Minnow;
        bool caught = false;
        yield return Reel(fish, v => caught = v);
        Destroy(bob);
        if (caught)
        {
            State.AddStack(fish.id, 1);
            State.AddStat("fish"); State.AddStat("fish_" + fish.id);
            AudioFx.Play(fish.id == "koi" ? "solve" : "pickup");
            if (hud != null) hud.ShowCaption("You caught a " + ItemBook.Name(fish.id) + "!" + (fish.id == "koi" ? "   It glows like a little lantern." : ""), 3f);
        }
        else
        {
            AudioFx.Play("hurt", 1.5f, 0.4f);
            if (hud != null) hud.ShowCaption("It got away...", 2f);
        }
        yield return new WaitForSeconds(0.4f);
    }

    IEnumerator Reel(Fish fish, System.Action<bool> done)
    {
        var canvasGo = new GameObject("FishingUI", typeof(Canvas), typeof(CanvasScaler));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 150;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        Image Box(Transform parent, Vector2 pos, Vector2 size, Color c, Sprite sp = null)
        {
            var go = new GameObject("Box", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sp; img.color = c; img.raycastTarget = false;
            if (sp != null) img.type = Image.Type.Sliced;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return img;
        }
        var panel = Box(canvasGo.transform, new Vector2(0f, 300f), new Vector2(860f, 190f), Color.white, PixelIcons.DialogPanel);
        ParchmentScope.On(canvasGo);
        const float barW = 700f;
        var track = Box(panel.transform, Vector2.zero, new Vector2(barW, 36f), new Color(0.12f, 0.1f, 0.16f, 1f));
        var trt = track.rectTransform; trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 0.5f); trt.anchoredPosition = new Vector2(0f, -18f);
        float bandCentre = Random.Range(0.2f, 0.8f);
        var band = Box(track.transform, Vector2.zero, new Vector2(barW * fish.band, 36f), new Color(0.95f, 0.72f, 0.25f, 1f));
        var brt = band.rectTransform; brt.anchorMin = brt.anchorMax = new Vector2(0f, 0.5f); brt.anchoredPosition = new Vector2(barW * bandCentre, 0f);
        var needle = Box(track.transform, Vector2.zero, new Vector2(10f, 60f), new Color(0.95f, 0.92f, 0.85f, 1f));
        var nrt = needle.rectTransform; nrt.anchorMin = nrt.anchorMax = new Vector2(0f, 0.5f);
        var label = new GameObject("Label", typeof(RectTransform), typeof(Text));
        label.transform.SetParent(panel.transform, false);
        label.AddComponent<PixelTextView>();
        var t = label.GetComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = 30; t.alignment = TextAnchor.MiddleCenter; t.color = new Color(0.95f, 0.91f, 0.82f, 1f);
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.text = TouchControls.Enabled ? "A bite!   Tap when the needle is in the gold." : "A bite!   Press E (or click) when the needle is in the gold.";
        var lrt = t.rectTransform; lrt.anchorMin = lrt.anchorMax = new Vector2(0.5f, 0.5f); lrt.anchoredPosition = new Vector2(0f, 48f); lrt.sizeDelta = new Vector2(820f, 40f);

        yield return null;
        bool result = false;
        float pos = 0f, dir = 1f;
        for (float time = 0f; time < 5f; time += Time.deltaTime)
        {
            pos += dir * fish.speed * Time.deltaTime;
            if (pos > 1f) { pos = 1f; dir = -1f; }
            if (pos < 0f) { pos = 0f; dir = 1f; }
            nrt.anchoredPosition = new Vector2(barW * pos, 0f);
            if (Pressed)
            {
                result = Mathf.Abs(pos - bandCentre) <= fish.band * 0.5f;
                band.color = result ? new Color(0.55f, 0.9f, 0.45f, 1f) : new Color(0.85f, 0.3f, 0.25f, 1f);
                yield return new WaitForSeconds(0.35f);
                break;
            }
            yield return null;
        }
        Destroy(canvasGo);
        done(result);
    }

    static Sprite bobber;
    static Sprite BobberSprite()
    {
        if (bobber != null) return bobber;
        string[] rows = { ".X.", "XRX", "XWX", ".X." };
        var tex = new Texture2D(3, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        for (int y = 0; y < 4; y++)
            for (int x = 0; x < 3; x++)
            {
                char c = rows[3 - y][x];
                tex.SetPixel(x, y, c == 'X' ? new Color(0.15f, 0.1f, 0.1f) : c == 'R' ? new Color(0.9f, 0.25f, 0.2f) : c == 'W' ? Color.white : new Color(0, 0, 0, 0));
            }
        tex.Apply();
        return bobber = Sprite.Create(tex, new Rect(0, 0, 3, 4), new Vector2(0.5f, 0.5f), 16f);
    }
}
