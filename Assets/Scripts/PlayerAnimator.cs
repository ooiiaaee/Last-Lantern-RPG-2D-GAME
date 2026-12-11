using UnityEngine;

[RequireComponent(typeof(SpriteFrameAnimator))]
public class PlayerAnimator : MonoBehaviour
{
    public Sprite[] idleDown, idleUp, idleLeft, idleRight;
    public Sprite[] walkDown, walkUp, walkLeft, walkRight;
    public float idleFps = 2f;
    public float walkFps = 7f;
    public float runFpsMultiplier = 1.7f;

    public float size = 1.25f;

    public bool suspended;

    Rigidbody2D rb;
    PlayerMovement move;
    SpriteFrameAnimator anim;
    Vector2 facing = Vector2.down;

    Vector2 aim = Vector2.down;

    public Vector2 Facing => facing;
    public Vector2 Aim => aim;

    public void FaceTowards(Vector2 d)
    {
        if (d.sqrMagnitude < 0.0001f) return;
        facing = Mathf.Abs(d.x) > Mathf.Abs(d.y) ? new Vector2(Mathf.Sign(d.x), 0f) : new Vector2(0f, Mathf.Sign(d.y));
        aim = d.normalized;
    }

    public void ApplyMoveSet(Sprite[][] set)
    {
        if (set == null || set.Length < 8) return;
        idleDown = set[0]; idleUp = set[1]; idleLeft = set[2]; idleRight = set[3];
        walkDown = set[4]; walkUp = set[5]; walkLeft = set[6]; walkRight = set[7];
        if (idleDown.Length >= 4) idleFps = 4f;
        if (walkDown.Length >= 6) walkFps = 10f;
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        move = GetComponent<PlayerMovement>();
        anim = GetComponent<SpriteFrameAnimator>();
        ApplyMoveSet(HeroArt.MoveSet(false));
        transform.localScale = new Vector3(size, size, 1f);
    }

    void Update()
    {
        if (suspended) return;
        Vector2 v = rb != null ? rb.linearVelocity : Vector2.zero;
        bool moving = v.sqrMagnitude > 0.01f;
        if (moving)
        {
            facing = Mathf.Abs(v.x) > Mathf.Abs(v.y) ? new Vector2(Mathf.Sign(v.x), 0f) : new Vector2(0f, Mathf.Sign(v.y));
            float a = Mathf.Round(Mathf.Atan2(v.y, v.x) / (Mathf.PI / 4f)) * (Mathf.PI / 4f);
            aim = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        }

        Sprite[] set;
        if (facing.x > 0f) set = moving ? walkRight : idleRight;
        else if (facing.x < 0f) set = moving ? walkLeft : idleLeft;
        else if (facing.y > 0f) set = moving ? walkUp : idleUp;
        else set = moving ? walkDown : idleDown;

        bool running = moving && move != null && move.IsRunning;
        anim.Play(set, moving ? walkFps * (running ? runFpsMultiplier : 1f) : idleFps);
    }
}
