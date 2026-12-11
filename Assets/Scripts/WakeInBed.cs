using UnityEngine;

public class WakeInBed : MonoBehaviour
{
    Collider2D[] bedCols;
    YSort playerSort;
    Transform player;
    float bedBottom, bedX;
    float oldOffset;

    void Start()
    {
        var p = GameObject.FindWithTag("Player");
        GameObject bed = null;
        foreach (var sr in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            if (sr.sprite != null && sr.gameObject.name != "SecondBed" && (sr.gameObject.name == "props_7" || sr.sprite.name == "props_7")) { bed = sr.gameObject; break; }
        if (p == null || bed == null) { Destroy(this); return; }
        player = p.transform;
        var bsr = bed.GetComponent<SpriteRenderer>();
        bedBottom = bsr.bounds.min.y;
        bedX = bsr.bounds.center.x;
        bedCols = bed.GetComponents<Collider2D>();
        foreach (var c in bedCols) c.enabled = false;
        Vector3 spot = new Vector3(bedX, bedBottom + bsr.bounds.size.y * 0.32f, 0f);
        var rb = p.GetComponent<Rigidbody2D>();
        if (rb != null) rb.position = spot;
        player.position = spot;
        playerSort = p.GetComponent<YSort>();
        if (playerSort != null) { oldOffset = playerSort.yOffset; playerSort.yOffset = -(spot.y - bedBottom) - 0.2f; }
    }

    void Update()
    {
        if (player == null) return;
        bool off = player.position.y < bedBottom - 0.15f || Mathf.Abs(player.position.x - bedX) > 1.1f;
        if (!off) return;
        foreach (var c in bedCols) if (c != null) c.enabled = true;
        if (playerSort != null) playerSort.yOffset = oldOffset;
        Destroy(this);
    }
}
