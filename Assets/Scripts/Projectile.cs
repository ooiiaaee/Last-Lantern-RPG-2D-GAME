using UnityEngine;

public class Projectile : MonoBehaviour
{
    public int damage = 1;
    public float life = 4f;
    public float slowSeconds = 0f;

    void Update()
    {
        life -= Time.deltaTime;
        if (life <= 0f) Destroy(gameObject);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.isTrigger) return;
        var player = other.GetComponentInParent<PlayerCombat>();
        if (player != null)
        {
            if (damage > 0) player.TakeDamage(damage, transform.position);
            if (slowSeconds > 0f && !player.IsRolling)
            {
                var move = player.GetComponent<PlayerMovement>();
                if (move != null) move.Slow(0.5f, slowSeconds);
                DamagePopup.Show(player.transform.position + new Vector3(0f, 1.4f, 0f), "Slowed!", new Color(0.85f, 0.9f, 1f), 0.9f);
                AudioFx.Play("hurt", 0.7f, 0.4f);
            }
            Destroy(gameObject);
            return;
        }
        if (other.GetComponentInParent<EnemyHealth>() != null || other.GetComponentInParent<BruteEnemy>() != null) return;
        Destroy(gameObject);
    }

    public static Projectile Fire(Sprite sprite, Vector2 from, Vector2 direction, float speed, int damage = 1)
    {
        var go = new GameObject("Bolt");
        go.transform.position = from;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 9000;
        var rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.linearVelocity = direction.normalized * speed;
        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.18f;
        var p = go.AddComponent<Projectile>();
        p.damage = damage;
        return p;
    }
}
