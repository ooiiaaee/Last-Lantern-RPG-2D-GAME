using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

public class AreaMap : MonoBehaviour
{
    public static string AreaName(string scene)
    {
        switch (scene)
        {
            case "House": return "Home";
            case "ForestPath": return "The Forest Path";
            case "Village": return "The Village";
            case "CursedLand": return "The Cursed Land";
            case "Graveyard": return "The Old Graveyard";
            case "Crypt": return "The Undead Crypt";
            case "SkyIslands": return "The Flying Islands";
            case "Summit": return "The Summit";
            default: return scene;
        }
    }

    static readonly Color32 Floor = new Color32(214, 196, 150, 255), FloorEdge = new Color32(176, 154, 108, 255),
                            Wall = new Color32(96, 72, 50, 255), Water = new Color32(112, 152, 172, 255),
                            Block = new Color32(122, 98, 70, 255), Prop = new Color32(190, 168, 122, 255);

    RectTransform box, mapRt, player, goal;
    Image mapImg, playerImg, goalImg;
    Text empty, legend;
    readonly List<GameObject> marks = new List<GameObject>();
    Font font;
    Vector2 boxSize;

    BoundsInt bounds;
    Grid grid;
    float scale;
    string drawnFor;
    Transform playerT;

    public void Build(Vector2 size, Vector2 centre)
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        boxSize = size;
        box = (RectTransform)transform;
        box.anchorMin = box.anchorMax = new Vector2(0.5f, 0.5f);
        box.sizeDelta = size;
        box.anchoredPosition = centre;

        var frame = NewImage(box, "Frame", new Color(0.2f, 0.14f, 0.09f, 1f));
        frame.rectTransform.sizeDelta = size;
        var paper = NewImage(box, "Paper", new Color(0.93f, 0.86f, 0.68f, 1f));
        paper.rectTransform.sizeDelta = size - new Vector2(12f, 12f);

        mapImg = NewImage(box, "Map", Color.white);
        mapRt = mapImg.rectTransform;
        goalImg = NewImage(mapRt, "Goal", new Color(0.95f, 0.72f, 0.2f, 1f));
        goal = goalImg.rectTransform;
        goal.sizeDelta = new Vector2(20f, 20f);
        goal.localRotation = Quaternion.Euler(0f, 0f, 45f);
        playerImg = NewImage(mapRt, "You", new Color(0.86f, 0.22f, 0.18f, 1f));
        player = playerImg.rectTransform;
        player.sizeDelta = new Vector2(18f, 18f);
        playerImg.gameObject.AddComponent<Outline>().effectColor = new Color(0.15f, 0.08f, 0.05f, 1f);

        empty = NewText(box, "", Vector2.zero, 34, TextAnchor.MiddleCenter, new Color(0.35f, 0.26f, 0.18f, 1f));
        legend = NewText(box, "<color=#DB382E>■</color> You     <color=#F2B833>◆</color> Goal     <color=#3E6B3A>■</color> Exit     <color=#3A5D8C>■</color> Waystone",
                         new Vector2(0f, -size.y * 0.5f + 26f), 24, TextAnchor.MiddleCenter, new Color(0.3f, 0.22f, 0.15f, 1f));
        legend.supportRichText = true;
    }

    public void Show()
    {
        string scene = SceneManager.GetActiveScene().name;
        Draw(scene);
        PlaceMarks();
    }

    void Draw(string scene)
    {
        drawnFor = scene;
        var maps = FindObjectsByType<Tilemap>(FindObjectsSortMode.None);
        var walls = new List<Tilemap>(); var floors = new List<Tilemap>(); var water = new List<Tilemap>();
        var blocks = new List<Tilemap>(); var props = new List<Tilemap>();
        foreach (var tm in maps)
        {
            string n = tm.name.ToLowerInvariant();
            if (n.Contains("decor") || n.Contains("detail") || n.Contains("overlay") || n.Contains("shadow") || n.Contains("underside")) continue;
            if (n.Contains("wall") || n.Contains("cliff") || n.Contains("collision")) walls.Add(tm);
            else if (n.Contains("blocker")) blocks.Add(tm);
            else if (n.Contains("furniture")) props.Add(tm);
            else if (n.Contains("water")) water.Add(tm);
            else floors.Add(tm);
        }
        grid = maps.Length > 0 ? maps[0].layoutGrid : null;

        bool any = false;
        int xMin = int.MaxValue, yMin = int.MaxValue, xMax = int.MinValue, yMax = int.MinValue;
        foreach (var list in new[] { walls, floors, water, blocks, props })
            foreach (var tm in list)
            {
                tm.CompressBounds();
                var b = tm.cellBounds;
                if (b.size.x <= 0 || b.size.y <= 0) continue;
                any = true;
                xMin = Mathf.Min(xMin, b.xMin); yMin = Mathf.Min(yMin, b.yMin);
                xMax = Mathf.Max(xMax, b.xMax); yMax = Mathf.Max(yMax, b.yMax);
            }
        mapImg.enabled = any;
        empty.text = any ? "" : "No map of this place.";
        if (!any || grid == null) { mapImg.sprite = null; return; }

        bounds = new BoundsInt(xMin, yMin, 0, xMax - xMin, yMax - yMin, 1);
        int w = bounds.size.x, h = bounds.size.y;
        var kind = new byte[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var c = new Vector3Int(xMin + x, yMin + y, 0);
                byte k = 0;
                foreach (var tm in floors) if (tm.HasTile(c)) { k = 1; break; }
                foreach (var tm in water) if (tm.HasTile(c)) { k = 3; break; }
                foreach (var tm in props) if (tm.HasTile(c)) { k = 5; break; }
                foreach (var tm in blocks) if (tm.HasTile(c)) { k = 4; break; }
                foreach (var tm in walls) if (tm.HasTile(c)) { k = 2; break; }
                kind[y * w + x] = k;
            }

        var p = GameObject.FindWithTag("Player");
        if (p != null)
        {
            var pc = grid.WorldToCell(p.transform.position);
            int sx = pc.x - xMin, sy = pc.y - yMin;
            if (sx >= 0 && sy >= 0 && sx < w && sy < h && kind[sy * w + sx] != 0)
            {
                var seen = new bool[w * h];
                var queue = new Queue<int>();
                queue.Enqueue(sy * w + sx); seen[sy * w + sx] = true;
                int cx0 = sx, cy0 = sy, cx1 = sx, cy1 = sy;
                while (queue.Count > 0)
                {
                    int i = queue.Dequeue(), x = i % w, y = i / w;
                    cx0 = Mathf.Min(cx0, x); cy0 = Mathf.Min(cy0, y); cx1 = Mathf.Max(cx1, x); cy1 = Mathf.Max(cy1, y);
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int nx = x + dx, ny = y + dy;
                            if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                            int j = ny * w + nx;
                            if (seen[j] || kind[j] == 0) continue;
                            seen[j] = true; queue.Enqueue(j);
                        }
                }
                int nw = cx1 - cx0 + 1, nh = cy1 - cy0 + 1;
                var cropped = new byte[nw * nh];
                for (int y = 0; y < nh; y++)
                    for (int x = 0; x < nw; x++)
                    {
                        int j = (cy0 + y) * w + cx0 + x;
                        cropped[y * nw + x] = seen[j] ? kind[j] : (byte)0;
                    }
                kind = cropped; w = nw; h = nh; xMin += cx0; yMin += cy0;
                bounds = new BoundsInt(xMin, yMin, 0, w, h, 1);
            }
        }
        var reach = new bool[w * h];
        bool haveReach = false;
        var me = GameObject.FindWithTag("Player");
        if (me != null)
        {
            var mc = grid.WorldToCell(me.transform.position);
            int sx = mc.x - xMin, sy = mc.y - yMin;
            if (sx >= 0 && sy >= 0 && sx < w && sy < h)
            {
                bool Walk(int i) => kind[i] == 1 || kind[i] == 5;
                var q = new Queue<int>();
                int s0 = sy * w + sx;
                if (Walk(s0)) { q.Enqueue(s0); reach[s0] = true; haveReach = true; }
                while (q.Count > 0)
                {
                    int i = q.Dequeue(), x = i % w, y = i / w;
                    foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    {
                        int nx = x + dx, ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                        int j = ny * w + nx;
                        if (reach[j] || !Walk(j)) continue;
                        reach[j] = true; q.Enqueue(j);
                    }
                }
            }
        }

        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                byte k = kind[y * w + x];
                Color32 c = new Color32(0, 0, 0, 0);
                if (k == 2) c = Wall;
                else if (k == 3) c = Water;
                else if (k == 4) c = Block;
                else if (k == 5) c = Prop;
                else if (k == 1)
                {
                    bool rim = x == 0 || y == 0 || x == w - 1 || y == h - 1 || kind[y * w + x - 1] == 0 || kind[y * w + x + 1] == 0 || kind[(y - 1) * w + x] == 0 || kind[(y + 1) * w + x] == 0;
                    c = rim ? FloorEdge : Floor;
                }
                if (haveReach && (k == 1 || k == 5) && !reach[y * w + x]) c.a = 70;
                px[y * w + x] = c;
            }
        if (mapImg.sprite != null) { Destroy(mapImg.sprite.texture); Destroy(mapImg.sprite); }
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        tex.SetPixels32(px);
        tex.Apply();
        mapImg.sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);

        Vector2 room = boxSize - new Vector2(60f, 110f);
        float fit = Mathf.Min(room.x / w, room.y / h);
        scale = fit >= 1f ? Mathf.Floor(fit) : fit;
        mapRt.sizeDelta = new Vector2(w * scale, h * scale);
        mapRt.anchoredPosition = new Vector2(0f, 14f);
    }

    Vector2 ToMap(Vector3 world)
    {
        var c = grid.WorldToCell(world);
        return new Vector2((c.x - bounds.xMin + 0.5f) * scale - mapRt.sizeDelta.x * 0.5f, (c.y - bounds.yMin + 0.5f) * scale - mapRt.sizeDelta.y * 0.5f);
    }

    void PlaceMarks()
    {
        foreach (var m in marks) Destroy(m);
        marks.Clear();
        bool ok = mapImg.enabled && grid != null;
        player.gameObject.SetActive(ok);
        goal.gameObject.SetActive(false);
        if (!ok) return;

        var p = GameObject.FindWithTag("Player");
        playerT = p != null ? p.transform : null;
        if (playerT != null) player.anchoredPosition = ToMap(playerT.position);

        var target = QuestGuide.FindTarget(QuestGuide.Current());
        if (target != null) { goal.gameObject.SetActive(true); goal.anchoredPosition = ToMap(target.position); }

        foreach (var exit in FindObjectsByType<SceneExit>(FindObjectsSortMode.None))
        {
            if (string.IsNullOrEmpty(exit.targetScene)) continue;
            Vector2 at = ToMap(exit.transform.position);
            var dot = NewImage(mapRt, "Exit", new Color(0.24f, 0.42f, 0.23f, 1f));
            dot.rectTransform.sizeDelta = new Vector2(16f, 16f);
            dot.rectTransform.anchoredPosition = at;
            marks.Add(dot.gameObject);
            Vector2 inward = -at.normalized;
            var label = NewText(mapRt, AreaName(exit.targetScene), at + inward * 30f, 22, TextAnchor.MiddleCenter, new Color(0.18f, 0.3f, 0.16f, 1f));
            label.rectTransform.sizeDelta = new Vector2(300f, 30f);
            marks.Add(label.gameObject);
        }
        foreach (var save in FindObjectsByType<SavePoint>(FindObjectsSortMode.None))
        {
            var dot = NewImage(mapRt, "Waystone", new Color(0.23f, 0.36f, 0.55f, 1f));
            dot.rectTransform.sizeDelta = new Vector2(16f, 16f);
            dot.rectTransform.anchoredPosition = ToMap(save.transform.position);
            marks.Add(dot.gameObject);
        }
        player.SetAsLastSibling();
        goal.SetSiblingIndex(player.GetSiblingIndex());
    }

    void Update()
    {
        float t = Time.unscaledTime;
        if (playerImg != null) playerImg.color = new Color(0.86f, 0.22f, 0.18f, 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(t * 4f)));
        if (goal != null) goal.localScale = Vector3.one * (1f + 0.15f * Mathf.Sin(t * 5f));
    }

    Image NewImage(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        return img;
    }

    Text NewText(Transform parent, string text, Vector2 pos, int size, TextAnchor align, Color color)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
        go.AddComponent<PixelTextView>();
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<Text>();
        t.font = font; t.fontSize = size; t.alignment = align; t.color = color; t.text = text;
        t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        var rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(900f, 40f);
        return t;
    }
}
