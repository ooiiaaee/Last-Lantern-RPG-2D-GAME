using UnityEngine;

public class EnemyContactDamage : MonoBehaviour
{
    public int damage = 1;
    EnemyAI ai;

    void Awake() => ai = GetComponent<EnemyAI>();

    void OnCollisionEnter2D(Collision2D c) => TryHit(c);
    void OnCollisionStay2D(Collision2D c) => TryHit(c);

    void TryHit(Collision2D collision)
    {
        if (GameState.Exists && GameState.Instance.HasFlag("curse_lifted")) return;
        if (!enabled || ai == null || !ai.IsAttacking || !collision.collider.CompareTag("Player")) return;
        var player = collision.collider.GetComponentInParent<PlayerCombat>();
        if (player != null && player.TakeDamage(damage, transform.position)) ai.OnHitPlayer();
    }
}
