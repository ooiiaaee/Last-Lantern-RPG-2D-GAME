using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public class SecretRooms : MonoBehaviour
{
    static readonly Dictionary<string, int> RoomsPerScene = new Dictionary<string, int> { { "Crypt", 2 } };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded += (s, m) => Attach();
        Attach();
    }

    static void Attach()
    {
        string scene = SceneManager.GetActiveScene().name;
        if (!RoomsPerScene.ContainsKey(scene) || FindFirstObjectByType<SecretRooms>() != null) return;
        new GameObject("SecretRooms").AddComponent<SecretRooms>();
    }

    Tilemap floor, walls;

    System.Collections.IEnumerator Start()
    {
        yield return null;
        string scene = SceneManager.GetActiveScene().name;
        foreach (var tm in FindObjectsByType<Tilemap>(FindObjectsSortMode.None))
        {
            string n = tm.name.ToLowerInvariant();
            if (n == "floor") floor = tm;
            else if (n == "walls") walls = tm;
        }
        var player = GameObject.FindWithTag("Player");
        if (floor == null || walls == null || player == null) yield break;
        floor.CompressBounds(); walls.CompressBounds();

        var reach = new HashSet<Vector3Int>();
        var q = new Queue<Vector3Int>();
        var s0 = floor.WorldToCell(player.transform.position);
        if (floor.HasTile(s0) && !walls.HasTile(s0)) { reach.Add(s0); q.Enqueue(s0); }
        var dirs = new[] { Vector3Int.up, Vector3Int.down, Vector3Int.left, Vector3Int.right };
        while (q.Count > 0 && reach.Count < 30000)
        {
            var c = q.Dequeue();
            foreach (var d in dirs)
            {
                var n = c + d;
                if (reach.Contains(n) || !floor.HasTile(n) || walls.HasTile(n)) continue;
                reach.Add(n); q.Enqueue(n);
            }
        }

        var picks = new List<(Vector3Int wall, Vector3Int dir)>();
        var all = new List<Vector3Int>();
        foreach (var c in walls.cellBounds.allPositionsWithin) if (walls.HasTile(c)) all.Add(c);
        all.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
        foreach (var w in all)
            foreach (var d in dirs)
            {
                if (!reach.Contains(w - d)) continue;
                var perp = new Vector3Int(d.y, d.x, 0);
                if (!walls.HasTile(w + perp) || !walls.HasTile(w - perp)) continue;
                bool empty = true;
                var centre = w + d * 3;
                for (int x = -2; x <= 2 && empty; x++)
                    for (int y = -2; y <= 2 && empty; y++)
                    {
                        var cell = centre + new Vector3Int(x, y, 0);
                        if (floor.HasTile(cell) || walls.HasTile(cell)) empty = false;
                    }
                if (!empty) continue;
                bool far = Vector3Int.Distance(w, s0) > 8f;
                foreach (var p in picks) if (Vector3Int.Distance(p.wall, w) < 12f) far = false;
                if (far) picks.Add((w, d));
            }
        int want = RoomsPerScene[scene];
        for (int i = 0; i < want && picks.Count > 0; i++)
        {
            int k = Mathf.Min(picks.Count - 1, i * picks.Count / Mathf.Max(1, want));
            Build(scene, i, picks[k].wall, picks[k].dir);
        }
    }

    void Build(string scene, int index, Vector3Int wall, Vector3Int d)
    {
        var s = GameState.Instance;
        string id = "secret_" + scene + "_" + index;
        var floorTile = floor.GetTile(wall - d);
        var wallTile = walls.GetTile(wall);
        var centre = wall + d * 3;
        for (int x = -2; x <= 2; x++)
            for (int y = -2; y <= 2; y++)
            {
                var cell = centre + new Vector3Int(x, y, 0);
                bool ring = Mathf.Abs(x) == 2 || Mathf.Abs(y) == 2;
                if (cell == wall + d) ring = false;
                floor.SetTile(cell, floorTile);
                if (ring) walls.SetTile(cell, wallTile);
            }
        floor.SetTile(wall + d, floorTile);
        floor.SetTile(wall, floorTile);
        var wallSprite = walls.GetSprite(wall);
        walls.SetTile(wall, null);

        if (!s.HasFlag(id))
        {
            var go = new GameObject("CrackedWall");
            go.transform.position = walls.GetCellCenterWorld(wall);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = wallSprite;
            sr.sortingOrder = 5;
            var cracks = new GameObject("Cracks");
            cracks.transform.SetParent(go.transform, false);
            var csr = cracks.AddComponent<SpriteRenderer>();
            csr.sprite = CrackSprite();
            csr.sortingOrder = 6;
            float k = wallSprite != null ? wallSprite.bounds.size.x : 1f;
            cracks.transform.localScale = Vector3.one * k;
            var col = go.AddComponent<BoxCollider2D>();
            col.size = Vector2.one * 0.98f;
            var b = go.AddComponent<CrackedWall>();
            b.hits = 3; b.goldMin = 0; b.goldMax = 0; b.potionChance = 0f;
            b.debrisColor = new Color(0.45f, 0.42f, 0.4f);
            b.flag = id;
        }

        Vector3 at = floor.GetCellCenterWorld(centre);
        if (index == 0 && !s.HasItem("charm_feather")) Charms.Drop(at, "charm_feather");
        if (!s.HasFlag(id + "_gold"))
        {
            var g = ItemPickup.Spawn(at + new Vector3(index == 0 ? 0.8f : 0f, 0f, 0f), ItemPickup.Kind.Gold, index == 0 ? 25 : 45, null);
            g.unlockFlag = id + "_gold";
            g.message = "A forgotten stash!  +" + (index == 0 ? 25 : 45) + " gold";
            var icon = g.GetComponent<SpriteRenderer>();
            if (icon != null) icon.sprite = GameMenuUI.Icon("gold");
        }
        if (index == 1 && !s.HasFlag(id + "_potion"))
        {
            var p = ItemPickup.Spawn(at + new Vector3(-0.8f, 0f, 0f), ItemPickup.Kind.Potion, 1, null);
            p.unlockFlag = id + "_potion";
            var icon = p.GetComponent<SpriteRenderer>();
            if (icon != null) icon.sprite = GameMenuUI.Icon("potion");
        }
    }

    static Sprite cracks;
    static Sprite CrackSprite()
    {
        if (cracks != null) return cracks;
        string[] rows =
        {
            "................",
            ".......X........",
            "......X.........",
            "......XX........",
            ".....X..X.......",
            "....X....X......",
            "...X......X.....",
            "..........X.....",
            "...........XX...",
            "..........X..X..",
            ".........X......",
            "....XX..X.......",
            "...X..XX........",
            "..X.............",
            "................",
            "................",
        };
        var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
                tex.SetPixel(x, y, rows[15 - y][x] == 'X' ? new Color(0.08f, 0.06f, 0.07f, 0.9f) : new Color(0, 0, 0, 0));
        tex.Apply();
        return cracks = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
    }
}

public class CrackedWall : Breakable
{
    public string flag;
    protected override void OnHit(Vector2 direction)
    {
        var cam = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
        if (cam != null) cam.Shake(0.06f, 0.12f);
        AudioFx.Play("stone", 1.2f, 0.7f);
        if (hits <= 0)
        {
            GameState.Instance.SetFlag(flag);
            if (PrologueHUD.Instance != null) PrologueHUD.Instance.ShowCaption("The wall crumbles... a hidden room!", 3f);
            AudioFx.Play("solve");
        }
    }
}
