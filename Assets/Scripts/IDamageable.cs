using UnityEngine;

public interface IDamageable
{
    bool TakeHit(int damage, Vector2 direction);
}
