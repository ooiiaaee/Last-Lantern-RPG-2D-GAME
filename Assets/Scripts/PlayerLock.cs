using UnityEngine;

public static class PlayerLock
{
    public static void Set(bool locked)
    {
        var player = GameObject.FindWithTag("Player");
        if (player == null) return;
        var move = player.GetComponent<PlayerMovement>();
        if (move != null) move.enabled = !locked;
        var combat = player.GetComponent<PlayerCombat>();
        if (combat != null) combat.InputLocked = locked;
        var rb = player.GetComponent<Rigidbody2D>();
        if (rb != null) rb.linearVelocity = Vector2.zero;
    }
}
