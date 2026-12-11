using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyAI : MonoBehaviour
{
    enum State { Wander, Chase, Windup, Lunge, Recover }

    public float moveSpeed = 1.5f;
    public float chaseRadius = 4f;
    public float wanderRadius = 2.5f;
    public bool flipToFaceMovement = false;

    [Header("Attack")]
    public float attackRange = 1.3f;
    public float windupTime = 0.45f;
    public float lungeSpeedMultiplier = 3.2f;
    public float lungeTime = 0.22f;
    public float recoverTime = 0.9f;
    public float keepDistance = 1.1f;

    public bool Engaged => enabled && state != State.Wander;

    public bool IsAttacking => state == State.Lunge;

    Rigidbody2D rb;
    SpriteRenderer sr;
    Transform player;
    Vector2 home, wanderTarget, lungeDir;
    float wanderTimer, stateTimer;
    State state = State.Wander;
    Color baseColor = Color.white;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponentInChildren<SpriteRenderer>();
        home = transform.position;
        if (sr != null) baseColor = sr.color;
    }

    void Start()
    {
        var p = GameObject.FindWithTag("Player");
        if (p != null) player = p.transform;
        PickWanderTarget();
        if (GetComponent<MobSpecial>() == null) { gameObject.AddComponent<MobSpecial>(); EliteMob.Roll(gameObject); }
    }

    void OnDisable()
    {
        if (state == State.Windup || state == State.Lunge) { state = State.Recover; stateTimer = recoverTime * 0.5f; }
        if (sr != null) sr.color = baseColor;
    }

    bool Harmless => GameState.Exists && GameState.Instance.HasFlag("curse_lifted");

    void PickWanderTarget()
    {
        wanderTarget = home + Random.insideUnitCircle * wanderRadius;
        wanderTimer = Random.Range(2f, 4f);
    }

    public void OnHitPlayer()
    {
        if (state != State.Lunge) return;
        state = State.Recover;
        stateTimer = recoverTime;
        rb.linearVelocity = -lungeDir * moveSpeed * 2f;
    }

    void FixedUpdate()
    {
        Vector2 pos = rb.position;
        Vector2 toPlayer = player != null ? (Vector2)player.position - pos : Vector2.zero;
        float dist = player != null ? toPlayer.magnitude : float.MaxValue;
        stateTimer -= Time.fixedDeltaTime;

        switch (state)
        {
            case State.Wander:
            case State.Chase:
                if (dist < chaseRadius && !Harmless)
                {
                    state = State.Chase;
                    if (dist <= attackRange)
                    {
                        state = State.Windup;
                        AudioFx.Play("enemy", Random.Range(0.85f, 1.25f), 0.6f);
                        stateTimer = windupTime;
                        lungeDir = toPlayer.normalized;
                        rb.linearVelocity = Vector2.zero;
                        break;
                    }
                    Move(toPlayer.normalized * moveSpeed);
                }
                else
                {
                    state = State.Wander;
                    wanderTimer -= Time.fixedDeltaTime;
                    if (wanderTimer <= 0f || Vector2.Distance(pos, wanderTarget) < 0.1f) PickWanderTarget();
                    Vector2 d = wanderTarget - pos;
                    Move(d.sqrMagnitude > 0.01f ? d.normalized * moveSpeed * 0.6f : Vector2.zero);
                }
                break;

            case State.Windup:
                rb.linearVelocity = -lungeDir * 0.3f;
                if (sr != null) sr.color = Color.Lerp(baseColor, new Color(1f, 0.35f, 0.35f), Mathf.PingPong(stateTimer * 12f, 1f));
                if (player != null) lungeDir = Vector2.Lerp(lungeDir, toPlayer.normalized, 0.15f).normalized;
                if (stateTimer <= 0f)
                {
                    if (sr != null) sr.color = baseColor;
                    state = State.Lunge;
                    stateTimer = lungeTime;
                }
                break;

            case State.Lunge:
                rb.linearVelocity = lungeDir * moveSpeed * lungeSpeedMultiplier;
                if (stateTimer <= 0f) { state = State.Recover; stateTimer = recoverTime; }
                break;

            case State.Recover:
                if (player != null && dist < keepDistance) Move(-toPlayer.normalized * moveSpeed * 0.8f);
                else rb.linearVelocity = Vector2.Lerp(rb.linearVelocity, Vector2.zero, 0.2f);
                if (stateTimer <= 0f) state = State.Chase;
                break;
        }
    }

    void Move(Vector2 velocity)
    {
        rb.linearVelocity = velocity;
        if (flipToFaceMovement && sr != null && Mathf.Abs(velocity.x) > 0.05f) sr.flipX = velocity.x < 0f;
    }
}
