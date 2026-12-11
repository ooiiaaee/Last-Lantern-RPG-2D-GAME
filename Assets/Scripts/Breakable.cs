using System.Collections;
using UnityEngine;

public class Breakable : MonoBehaviour, IDamageable
{
    public int hits = 1;
    public int goldMin = 0, goldMax = 3;
    [Range(0f, 1f)] public float potionChance = 0.1f;
    public Sprite[] coinFrames;
    public Sprite potionSprite;
    public Color debrisColor = new Color(0.48f, 0.3f, 0.18f);

    [Header("Enemies released when broken")]
    public GameObject spawnOnBreak;
    public int spawnCount = 0;

    protected bool broken;
    public event System.Action<Vector3> OnBroken;
    protected SpriteRenderer sr;
    Vector3 home;

    protected virtual void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        home = transform.position;
    }

    public virtual bool TakeHit(int damage, Vector2 direction)
    {
        if (broken) return false;
        hits -= 1;
        OnHit(direction);
        if (hits <= 0) Break();
        else StartCoroutine(Wobble());
        return true;
    }

    protected virtual void OnHit(Vector2 direction) { }

    IEnumerator Wobble()
    {
        for (int i = 0; i < 6; i++)
        {
            transform.position = home + new Vector3((i % 2 == 0 ? 0.06f : -0.06f), 0f, 0f);
            if (sr != null) sr.color = i % 2 == 0 ? new Color(1f, 0.8f, 0.8f) : Color.white;
            yield return new WaitForSeconds(0.03f);
        }
        transform.position = home;
        if (sr != null) sr.color = Color.white;
    }

    protected void Break()
    {
        AudioFx.PlayVaried("break");
        broken = true;
        foreach (var c in GetComponents<Collider2D>()) c.enabled = false;
        Vector3 p = transform.position;

        int gold = Mathf.RoundToInt(Random.Range(goldMin, goldMax + 1) * Charms.Gold);
        if (gold > 0) ItemPickup.Spawn(p + new Vector3(-0.15f, -0.2f, 0f), ItemPickup.Kind.Gold, gold, coinFrames);
        if (potionSprite != null && Random.value < potionChance)
            ItemPickup.Spawn(p + new Vector3(0.25f, -0.15f, 0f), ItemPickup.Kind.Potion, 1, new[] { potionSprite });
        for (int i = 0; i < spawnCount && spawnOnBreak != null; i++)
            Instantiate(spawnOnBreak, p + (Vector3)(Random.insideUnitCircle * 0.6f), Quaternion.identity);

        Debris.Burst(p, debrisColor, 8);
        OnBroken?.Invoke(p);
        if (GameState.Exists) GameState.Instance.AddStat("smashed");
        var cam = Camera.main;
        var follow = cam != null ? cam.GetComponent<CameraFollow>() : null;
        if (follow != null) follow.Shake(0.05f, 0.1f);
        Destroy(gameObject);
    }
}

public static class Debris
{
    static Sprite pixel;

    public static void Burst(Vector3 at, Color color, int count)
    {
        if (pixel == null)
        {
            var tex = new Texture2D(3, 3) { filterMode = FilterMode.Point };
            var px = new Color[9];
            for (int i = 0; i < 9; i++) px[i] = Color.white;
            tex.SetPixels(px);
            tex.Apply();
            pixel = Sprite.Create(tex, new Rect(0, 0, 3, 3), new Vector2(0.5f, 0.5f), 32f);
        }
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject("Debris");
            go.transform.position = at;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = pixel;
            sr.color = Color.Lerp(color, Color.black, Random.Range(0f, 0.35f));
            sr.sortingOrder = 9000;
            var piece = go.AddComponent<DebrisPiece>();
            piece.velocity = new Vector2(Random.Range(-2.5f, 2.5f), Random.Range(1.5f, 4f));
        }
    }
}
