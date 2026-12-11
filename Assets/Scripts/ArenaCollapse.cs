using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class ArenaCollapse : MonoBehaviour
{
    public BruteEnemy boss;
    public int startPhase = 3;
    public Tilemap floor, under, blockers;
    public TileBase blockerTile;
    public Vector2 centre;
    public float[] ringRadii = { 6.5f, 4.6f };
    public Vector3Int[] alsoFirst;
    public float warnTime = 2.2f, gap = 9f;
    public int minX = -12, maxX = 12, minY = -14, maxY = 12;

    bool started;

    void Start() { if (boss != null) boss.OnPhaseChanged += p => { if (p >= startPhase && !started) StartCoroutine(Collapse()); }; }

    IEnumerator Collapse()
    {
        started = true;
        var hud = PrologueHUD.Instance;
        bool first = true;
        foreach (float r in ringRadii)
        {
            var cells = new List<Vector3Int>();
            for (int x = minX; x <= maxX; x++)
                for (int y = minY; y <= maxY; y++)
                {
                    var c = new Vector3Int(x, y, 0);
                    if (!floor.HasTile(c)) continue;
                    if (Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), centre) > r) cells.Add(c);
                }
            if (first && alsoFirst != null) cells.AddRange(alsoFirst);
            first = false;
            if (hud != null) hud.ShowCaption("The island is breaking apart! Get to the middle!", 2.5f);
            AudioFx.Play("stone", 0.6f);
            foreach (var c in cells) floor.SetTileFlags(c, TileFlags.None);
            for (float t = 0f; t < warnTime; t += Time.deltaTime)
            {
                var col = Color.Lerp(Color.white, new Color(1f, 0.35f, 0.35f), Mathf.PingPong(t * 6f, 1f));
                foreach (var c in cells) floor.SetColor(c, col);
                yield return null;
            }
            foreach (var c in cells)
            {
                floor.SetTile(c, null);
                if (under != null) { under.SetTile(c, null); under.SetTile(c + Vector3Int.down, null); under.SetTile(c + Vector3Int.down * 2, null); }
                blockers.SetTile(c, blockerTile);
            }
            AudioFx.Play("slam", 0.7f);
            var cam = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
            if (cam != null) cam.Shake(0.25f, 0.8f);
            var p = GameObject.FindWithTag("Player");
            if (p != null && !floor.HasTile(floor.WorldToCell(p.transform.position)))
            {
                var pc = p.GetComponent<PlayerCombat>();
                var rb = p.GetComponent<Rigidbody2D>();
                if (rb != null) rb.position = centre + Vector2.down * 1.5f;
                p.transform.position = centre + Vector2.down * 1.5f;
                if (pc != null) pc.TakeDamage(1, centre + Vector2.down * 3f);
            }
            if (boss != null && boss.Current == BruteEnemy.State.Dead) yield break;
            yield return new WaitForSeconds(gap);
        }
    }
}
