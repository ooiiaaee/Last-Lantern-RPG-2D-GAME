using UnityEngine;

public class PlayerProjectile : MonoBehaviour
{
    public int damage = 2;
    public float life = 1.2f;
    Vector2 dir;

    void Update()
    {
        life -= Time.deltaTime;
        if (life <= 0f) Destroy(gameObject);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.isTrigger || other.CompareTag("Player")) return;
        var target = other.GetComponentInParent<IDamageable>();
        if (target != null) target.TakeHit(damage, dir);
        Destroy(gameObject);
    }

    public static PlayerProjectile Throw(Sprite sprite, Vector2 from, Vector2 direction, float speed, int damage)
    {
        var go = new GameObject("Knife");
        go.transform.position = from;
        go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 9000;
        var rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.linearVelocity = direction.normalized * speed;
        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.15f;
        var p = go.AddComponent<PlayerProjectile>();
        p.damage = damage;
        p.dir = direction.normalized;
        return p;
    }
}
