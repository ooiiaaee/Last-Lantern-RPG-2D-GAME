using System.Collections;
using UnityEngine;

public class EnemyHealth : MonoBehaviour, IDamageable
{
    public int maxHealth = 3;
    public int goldDrop = 3;
    [Range(0f, 1f)] public float potionChance = 0.15f;
    [Range(0f, 1f)] public float appleChance = 0.12f;
    public Sprite[] coinFrames;
    public Sprite potionSprite;

    public int Health { get; private set; }
    public event System.Action OnDied;
    public static event System.Action<EnemyHealth> AnyDied;

    public void ResetHealth(int hp) { maxHealth = hp; Health = hp; dead = false; }
    bool dead;
    SpriteRenderer sr;
    Rigidbody2D rb;
    EnemyAI ai;

    void Start()
    {
        if (GameState.Exists && GameState.Instance.HasFlag("ngplus") && Health == maxHealth) { ResetHealth(Mathf.CeilToInt(maxHealth * 1.6f)); goldDrop += 1; }
    }

    void Awake()
    {
        Health = maxHealth;
        sr = GetComponent<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();
        ai = GetComponent<EnemyAI>();
    }

    public bool TakeHit(int damage, Vector2 direction)
    {
        if (dead) return false;
        Health -= damage;
        AudioFx.PlayVaried("enemyhit", 0.12f, 0.8f);
        StartCoroutine(Hurt(direction));
        if (Health <= 0) StartCoroutine(Die());
        return true;
    }

    IEnumerator Hurt(Vector2 dir)
    {
        if (ai != null) ai.enabled = false;
        if (sr != null) sr.color = new Color(1f, 0.5f, 0.5f);
        for (float t = 0f; t < 0.15f && rb != null; t += Time.deltaTime)
        {
            rb.linearVelocity = dir.normalized * 5f;
            yield return null;
        }
        if (rb != null) rb.linearVelocity = Vector2.zero;
        if (sr != null && !dead) sr.color = Color.white;
        var ms = GetComponent<MobSpecial>();
        if (ai != null && !dead && (ms == null || !ms.Busy)) ai.enabled = true;
    }

    IEnumerator Die()
    {
        dead = true;
        OnDied?.Invoke();
        AudioFx.PlayVaried("enemydie");
        if (ai != null) ai.enabled = false;
        foreach (var c in GetComponents<Collider2D>()) c.enabled = false;
        if (rb != null) { rb.linearVelocity = Vector2.zero; rb.bodyType = RigidbodyType2D.Kinematic; }

        Vector3 p = transform.position;
        Debris.Burst(p + new Vector3(0f, 0.3f, 0f), new Color(0.92f, 0.9f, 0.84f), 7);
        Debris.Burst(p + new Vector3(0f, 0.3f, 0f), new Color(0.42f, 0.36f, 0.48f), 5);
        if (goldDrop > 0) ItemPickup.Spawn(p + new Vector3(-0.2f, 0f, 0f), ItemPickup.Kind.Gold, Mathf.RoundToInt(goldDrop * Charms.Gold), coinFrames);
        AnyDied?.Invoke(this);
        if (Random.value < potionChance)
            ItemPickup.Spawn(p + new Vector3(0.3f, 0.1f, 0f), ItemPickup.Kind.Potion, 1, potionSprite != null ? new[] { potionSprite } : null);
        else if (Random.value < appleChance)
        {
            var apple = ItemPickup.Spawn(p + new Vector3(0.3f, 0.1f, 0f), ItemPickup.Kind.Food, 1, new[] { PixelIcons.Apple });
            apple.itemId = "apple";
            apple.transform.localScale = Vector3.one * 0.6f;
        }

        Vector3 size = transform.localScale;
        for (float t = 0f; t < 0.4f; t += Time.deltaTime)
        {
            if (sr != null) sr.color = new Color(1f, 1f, 1f, 1f - t / 0.4f);
            transform.localScale = size * (1f - 0.5f * t / 0.4f);
            yield return null;
        }
        Destroy(gameObject);
    }
}
