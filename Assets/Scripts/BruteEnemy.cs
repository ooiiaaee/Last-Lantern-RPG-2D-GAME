using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class BruteEnemy : MonoBehaviour, IDamageable
{
    public enum State { Idle, Chase, Telegraph, Attack, Recover, Dead }

    public string displayName = "Corrupted Sporeling";
    public Sprite[] idleFrames, telegraphFrames, slamFrames, hurtFrames;

    [Header("Stats")]
    public int maxHealth = 60;
    public int healthFloor = 0;
    public int maxHitDamage = 0;
    public float moveSpeed = 1.1f;
    public float attackRange = 1.8f;
    public float slamRadius = 1.5f;
    public int slamDamage = 1;

    [Header("Timing")]
    public float telegraphTime = 0.9f;
    public float recoverTime = 1.0f;
    public float attackCooldown = 1.2f;

    [Header("Charge attack")]
    public bool chargeEnabled = false;
    public float chargeTelegraphTime = 0.9f;
    public float chargeSpeed = 7f;
    public float chargeDuration = 0.55f;
    public float chargeMinDistance = 2.6f;
    public float chargeMaxDistance = 7f;
    public int chargeDamage = 1;

    [Header("Spore burst: every third attack fires a ring of bolts")]
    public bool burstEnabled = false;
    public int burstFromPhase = 1;
    public Sprite boltSprite;
    public Color boltTint = Color.white;
    public int burstCount = 10;
    public float burstTelegraphTime = 0.8f;
    public float boltSpeed = 4.5f;

    [Header("Leap: jumps onto a marked ring")]
    public bool leapEnabled = false;
    public int leapFromPhase = 1;
    public Sprite ringSprite;
    public float leapTelegraphTime = 1.0f;
    public float leapAirTime = 0.55f;
    public float leapRadius = 1.5f;
    public float leapMinDistance = 2.4f;
    public float leapMaxDistance = 9f;
    public int leapDamage = 1;

    [Header("Area slam: a big ring around itself")]
    public bool areaSlamEnabled = false;
    public int areaSlamFromPhase = 1;
    public float areaSlamRadius = 3.2f;
    public float areaSlamTelegraphTime = 1.2f;
    public int areaSlamDamage = 1;

    [Header("Summon minions")]
    public GameObject minionPrefab;
    public GameObject[] minionPool;
    public int summonFromPhase = 2;
    public int summonCount = 2;
    public int maxMinions = 4;
    public float summonCooldown = 9f;

    [Header("Phases (fraction of max health, 0 = off)")]
    [Range(0f, 1f)] public float phase2At = 0f;
    [Range(0f, 1f)] public float phase3At = 0f;
    public int enragePhase = 0;
    public float enragePace = 1.35f;
    public Color enrageColor = new Color(1f, 0.55f, 0.55f);
    public Sprite[] enrageIdleFrames;

    [Header("Defeat")]
    public bool vanishOnDeath = true;
    public Sprite defeatedSprite;

    [Header("Look")]
    public Color baseColor = Color.white;

    [Header("Control (the tutorial / fight director toggles these)")]
    public bool aiEnabled = false;
    public bool attacksEnabled = true;

    public State Current { get; private set; } = State.Idle;
    public int Health { get; private set; }
    public int Phase { get; private set; } = 1;
    public bool Acting => acting;

    public event Action OnTelegraph;
    public event Action<bool> OnSlam;
    public event Action<int, int> OnHealthChanged;
    public event Action<int> OnPhaseChanged;
    public event Action OnDied;

    Rigidbody2D rb;
    SpriteFrameAnimator anim;
    SpriteRenderer sr;
    PlayerCombat player;
    float nextAttack;
    float nextSummon;
    bool acting;
    bool roaring;
    int pendingPhase;
    Coroutine attack;
    int attackCount;
    readonly List<GameObject> minions = new List<GameObject>();
    readonly List<GameObject> rings = new List<GameObject>();

    float Pace => enragePhase > 0 && Phase >= enragePhase ? enragePace : 1f;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<SpriteFrameAnimator>();
        sr = GetComponent<SpriteRenderer>();
        Health = maxHealth;
        if (sr != null) sr.color = baseColor;
        if (GameState.Exists && GameState.Instance.HasFlag("ngplus")) { maxHealth = Mathf.CeilToInt(maxHealth * 1.4f); Health = maxHealth; }
    }

    void Start()
    {
        var p = GameObject.FindWithTag("Player");
        if (p != null) player = p.GetComponent<PlayerCombat>();
        Play(Idle, 3f);
    }

    Sprite[] Idle => Pace > 1f && enrageIdleFrames != null && enrageIdleFrames.Length > 0 ? enrageIdleFrames : idleFrames;

    void Play(Sprite[] set, float fps)
    {
        if (anim != null && set != null && set.Length > 0) anim.Play(set, fps * Pace);
    }

    Vector2 Center => (Vector2)transform.position + new Vector2(0f, 0.4f);

    void FixedUpdate()
    {
        if (acting || Current == State.Dead) return;
        if (!aiEnabled || player == null)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }
        if (pendingPhase > Phase) { attack = StartCoroutine(PhaseShift(pendingPhase)); return; }

        Vector2 to = (Vector2)player.transform.position - rb.position;
        float dist = to.magnitude;
        if (attacksEnabled && Time.time >= nextAttack && ChooseAttack(dist)) return;

        if (dist > attackRange * 0.8f)
        {
            rb.linearVelocity = to.normalized * moveSpeed * Pace;
            Current = State.Chase;
            Play(Idle, 5f);
        }
        else
        {
            rb.linearVelocity = Vector2.zero;
            Current = State.Idle;
            Play(Idle, 3f);
        }
    }

    bool ChooseAttack(float dist)
    {
        minions.RemoveAll(m => m == null);
        if ((minionPrefab != null || (minionPool != null && minionPool.Length > 0)) && Phase >= summonFromPhase && Time.time >= nextSummon && minions.Count < maxMinions)
            return Begin(SummonRoutine());
        if (burstEnabled && Phase >= burstFromPhase && boltSprite != null && attackCount % 3 == 2 && dist <= chargeMaxDistance + 2f)
            return Begin(BurstRoutine());
        if (dist <= attackRange)
        {
            bool area = areaSlamEnabled && Phase >= areaSlamFromPhase && UnityEngine.Random.value < 0.5f;
            return Begin(area ? AreaSlamRoutine() : SlamRoutine());
        }
        bool canLeap = leapEnabled && Phase >= leapFromPhase && dist >= leapMinDistance && dist <= leapMaxDistance;
        bool canCharge = chargeEnabled && dist >= chargeMinDistance && dist <= chargeMaxDistance;
        if (canLeap && (!canCharge || UnityEngine.Random.value < 0.55f)) return Begin(LeapRoutine());
        if (canCharge) return Begin(ChargeRoutine());
        if (areaSlamEnabled && Phase >= areaSlamFromPhase && dist <= areaSlamRadius * 0.8f) return Begin(AreaSlamRoutine());
        return false;
    }

    bool Begin(IEnumerator routine)
    {
        attackCount++;
        attack = StartCoroutine(routine);
        return true;
    }

    public void ForceAttack()
    {
        if (!acting && Current != State.Dead) attack = StartCoroutine(SlamRoutine());
    }

    IEnumerator Telegraph(float time, Color glow, float flashSpeed, Sprite[] frames = null)
    {
        acting = true;
        rb.linearVelocity = Vector2.zero;
        Current = State.Telegraph;
        Play(frames ?? telegraphFrames, 5f);
        AudioFx.Play("enemy", 0.55f, 0.7f);
        OnTelegraph?.Invoke();
        time /= Pace;
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            if (sr != null) sr.color = Color.Lerp(CurrentBase, glow, Mathf.PingPong(t * flashSpeed, 1f));
            yield return null;
        }
        if (sr != null) sr.color = CurrentBase;
    }

    Color CurrentBase => Pace > 1f ? enrageColor : baseColor;

    IEnumerator SlamRoutine()
    {
        yield return Telegraph(telegraphTime, Color.Lerp(CurrentBase, Color.white, 0.25f), 4f);

        Current = State.Attack;
        Play(slamFrames, 8f);
        bool hit = false;
        if (player != null && Vector2.Distance(Center, player.transform.position) <= slamRadius)
            hit = player.TakeDamage(slamDamage, Center);
        Shake(0.15f, 0.25f);
        OnSlam?.Invoke(hit);
        AudioFx.Play("slam", 1.1f, 0.8f);
        yield return new WaitForSeconds(0.3f);

        yield return Recover();
    }

    IEnumerator ChargeRoutine()
    {
        yield return Telegraph(chargeTelegraphTime, new Color(1f, 0.45f, 0.45f), 6f);

        Current = State.Attack;
        Play(slamFrames, 10f);
        Vector2 dir = player != null ? ((Vector2)player.transform.position - rb.position).normalized : Vector2.down;
        bool hit = false;
        for (float t = 0f; t < chargeDuration && Current != State.Dead; t += Time.fixedDeltaTime)
        {
            rb.linearVelocity = dir * chargeSpeed * Pace;
            if (!hit && player != null && Vector2.Distance(Center, player.transform.position) < 1.0f)
                hit = player.TakeDamage(chargeDamage, Center);
            yield return new WaitForFixedUpdate();
        }
        rb.linearVelocity = Vector2.zero;
        Shake(0.1f, 0.2f);
        OnSlam?.Invoke(hit);

        yield return Recover();
    }

    IEnumerator BurstRoutine()
    {
        yield return Telegraph(burstTelegraphTime, new Color(0.85f, 0.5f, 1f), 8f);

        Current = State.Attack;
        Play(slamFrames, 8f);
        float offset = UnityEngine.Random.Range(0f, 360f);
        for (int i = 0; i < burstCount; i++)
        {
            float a = (offset + i * 360f / burstCount) * Mathf.Deg2Rad;
            var bolt = Projectile.Fire(boltSprite, Center + new Vector2(0f, 0.3f), new Vector2(Mathf.Cos(a), Mathf.Sin(a)), boltSpeed);
            bolt.GetComponent<SpriteRenderer>().color = boltTint;
        }
        Shake(0.12f, 0.2f);
        yield return new WaitForSeconds(0.3f);
        yield return Recover();
    }

    IEnumerator LeapRoutine()
    {
        acting = true;
        rb.linearVelocity = Vector2.zero;
        Current = State.Telegraph;
        Play(telegraphFrames, 6f);
        OnTelegraph?.Invoke();

        Vector2 target = player != null ? (Vector2)player.transform.position : rb.position;
        var ring = Ring(target, leapRadius);
        float time = leapTelegraphTime / Pace;
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            if (player != null && t < time * 0.55f)
                target = Vector2.MoveTowards(target, player.transform.position, 5f * Time.deltaTime);
            PulseRing(ring, target, leapRadius, t / time);
            if (sr != null) sr.color = Color.Lerp(CurrentBase, new Color(1f, 0.5f, 0.4f), Mathf.PingPong(t * 6f, 1f));
            yield return null;
        }
        if (sr != null) sr.color = CurrentBase;

        Current = State.Attack;
        Play(slamFrames != null && slamFrames.Length > 0 ? new[] { slamFrames[0] } : telegraphFrames, 1f);
        var cols = GetComponents<Collider2D>();
        foreach (var c in cols) c.enabled = false;
        rb.bodyType = RigidbodyType2D.Kinematic;
        Vector2 start = rb.position;
        float air = leapAirTime / Pace;
        for (float t = 0f; t < air && Current != State.Dead; t += Time.fixedDeltaTime)
        {
            float k = t / air;
            rb.MovePosition(Vector2.Lerp(start, target, k) + new Vector2(0f, Mathf.Sin(k * Mathf.PI) * 1.6f));
            yield return new WaitForFixedUpdate();
        }
        rb.position = target;
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.linearVelocity = Vector2.zero;
        foreach (var c in cols) c.enabled = Current != State.Dead;

        Play(slamFrames, 8f);
        bool hit = player != null && Vector2.Distance(target, player.transform.position) <= leapRadius
                   && player.TakeDamage(leapDamage, target);
        KillRing(ring);
        StartCoroutine(Shockwave(target, leapRadius));
        AudioFx.Play("slam");
        Shake(0.22f, 0.3f);
        OnSlam?.Invoke(hit);
        yield return new WaitForSeconds(0.35f);
        yield return Recover();
    }

    IEnumerator AreaSlamRoutine()
    {
        acting = true;
        rb.linearVelocity = Vector2.zero;
        Current = State.Telegraph;
        Play(telegraphFrames, 4f);
        OnTelegraph?.Invoke();
        var ring = Ring(rb.position, areaSlamRadius);
        float time = areaSlamTelegraphTime / Pace;
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            PulseRing(ring, rb.position, areaSlamRadius, t / time);
            if (sr != null) sr.color = Color.Lerp(CurrentBase, new Color(1f, 0.85f, 0.5f), Mathf.PingPong(t * 7f, 1f));
            yield return null;
        }
        if (sr != null) sr.color = CurrentBase;

        Current = State.Attack;
        Play(slamFrames, 8f);
        bool hit = player != null && Vector2.Distance(rb.position, player.transform.position) <= areaSlamRadius
                   && player.TakeDamage(areaSlamDamage, rb.position);
        KillRing(ring);
        StartCoroutine(Shockwave(rb.position, areaSlamRadius));
        AudioFx.Play("slam", 0.85f);
        Shake(0.3f, 0.4f);
        OnSlam?.Invoke(hit);
        yield return new WaitForSeconds(0.45f);
        yield return Recover();
    }

    IEnumerator SummonRoutine()
    {
        nextSummon = Time.time + summonCooldown;
        yield return Telegraph(0.9f, new Color(0.55f, 0.85f, 1f), 5f);
        Current = State.Attack;
        Play(slamFrames, 8f);
        Shake(0.12f, 0.3f);
        for (int i = 0; i < summonCount && minions.Count < maxMinions; i++)
        {
            Vector2 spot = FreeSpotNear(rb.position, 1.6f, 2.8f);
            var prefab = minionPool != null && minionPool.Length > 0 ? minionPool[UnityEngine.Random.Range(0, minionPool.Length)] : minionPrefab;
            if (prefab == null) continue;
            var m = Instantiate(prefab, spot, Quaternion.identity);
            m.AddComponent<RiseFromGround>();
            minions.Add(m);
            StartCoroutine(Shockwave(spot, 0.6f));
        }
        yield return new WaitForSeconds(0.4f);
        yield return Recover();
    }

    static Vector2 FreeSpotNear(Vector2 around, float min, float max)
    {
        for (int i = 0; i < 12; i++)
        {
            float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            Vector2 p = around + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * UnityEngine.Random.Range(min, max);
            bool blocked = false;
            foreach (var c in Physics2D.OverlapCircleAll(p + new Vector2(0f, 0.3f), 0.35f))
                if (!c.isTrigger) { blocked = true; break; }
            if (!blocked) return p;
        }
        return around + Vector2.down;
    }

    IEnumerator PhaseShift(int phase)
    {
        acting = true;
        roaring = true;
        rb.linearVelocity = Vector2.zero;
        Current = State.Telegraph;
        Phase = phase;
        OnPhaseChanged?.Invoke(phase);
        AudioFx.Play("roar");
        Play(telegraphFrames, 10f);
        Shake(0.25f, 0.9f);
        if (PrologueHUD.Instance != null) PrologueHUD.Instance.Flash(new Color(1f, 1f, 1f, 0.35f), 0.4f);
        for (float t = 0f; t < 1.1f; t += Time.deltaTime)
        {
            if (sr != null) sr.color = Color.Lerp(CurrentBase, Color.white, Mathf.PingPong(t * 10f, 1f));
            yield return null;
        }
        if (sr != null) sr.color = CurrentBase;
        roaring = false;
        nextSummon = Time.time;
        nextAttack = Time.time + 0.4f;
        Current = State.Idle;
        acting = false;
    }

    IEnumerator Recover()
    {
        Current = State.Recover;
        Play(Idle, 2f);
        yield return new WaitForSeconds(recoverTime / Pace);
        nextAttack = Time.time + attackCooldown / Pace;
        if (Current != State.Dead) Current = State.Idle;
        acting = false;
    }

    GameObject Ring(Vector2 at, float radius)
    {
        var go = new GameObject("TargetRing");
        go.transform.position = at;
        var r = go.AddComponent<SpriteRenderer>();
        r.sprite = ringSprite;
        r.sortingOrder = 3;
        r.color = new Color(1f, 0.3f, 0.3f, 0.5f);
        go.transform.localScale = Vector3.one * radius * 2f;
        rings.Add(go);
        return go;
    }

    static void PulseRing(GameObject ring, Vector2 at, float radius, float k)
    {
        if (ring == null) return;
        ring.transform.position = at;
        float pulse = 1f + 0.06f * Mathf.Sin(Time.time * (10f + 20f * k));
        ring.transform.localScale = Vector3.one * radius * 2f * pulse;
        var r = ring.GetComponent<SpriteRenderer>();
        r.color = new Color(1f, 0.3f, 0.25f, Mathf.Lerp(0.45f, 1f, k));
    }

    void KillRing(GameObject ring)
    {
        rings.Remove(ring);
        if (ring != null) Destroy(ring);
    }

    IEnumerator Shockwave(Vector2 at, float radius)
    {
        if (ringSprite == null) yield break;
        var go = new GameObject("Shockwave");
        go.transform.position = at;
        var r = go.AddComponent<SpriteRenderer>();
        r.sprite = ringSprite;
        r.sortingOrder = 3;
        for (float t = 0f; t < 0.3f; t += Time.deltaTime)
        {
            float k = t / 0.3f;
            go.transform.localScale = Vector3.one * radius * 2f * Mathf.Lerp(0.4f, 1.15f, k);
            r.color = new Color(1f, 0.95f, 0.8f, 1f - k);
            yield return null;
        }
        Destroy(go);
    }

    static void Shake(float amount, float time)
    {
        var cam = Camera.main;
        var follow = cam != null ? cam.GetComponent<CameraFollow>() : null;
        if (follow != null) follow.Shake(amount, time);
    }

    public bool TakeHit(int damage, Vector2 direction)
    {
        if (Current == State.Dead || roaring) return false;
        if (maxHitDamage > 0) damage = Mathf.Min(damage, maxHitDamage);
        Health = Mathf.Max(healthFloor, Health - damage);
        OnHealthChanged?.Invoke(Health, maxHealth);
        float f = (float)Health / maxHealth;
        if (phase3At > 0f && f <= phase3At) pendingPhase = Mathf.Max(pendingPhase, 3);
        else if (phase2At > 0f && f <= phase2At) pendingPhase = Mathf.Max(pendingPhase, 2);
        StartCoroutine(HurtFlash());
        if (Health <= 0) StartCoroutine(Die());
        return true;
    }

    IEnumerator HurtFlash()
    {
        if (sr == null) yield break;
        if (!acting && hurtFrames != null && hurtFrames.Length > 0) sr.sprite = hurtFrames[0];
        sr.color = new Color(1f, 0.7f, 0.7f, 1f);
        yield return new WaitForSeconds(0.1f);
        if (Current != State.Dead) sr.color = CurrentBase;
    }

    IEnumerator Die()
    {
        Current = State.Dead;
        if (attack != null) StopCoroutine(attack);
        acting = true;
        foreach (var r in rings) if (r != null) Destroy(r);
        rings.Clear();
        foreach (var m in minions)
        {
            if (m == null) continue;
            var h = m.GetComponent<IDamageable>();
            if (h != null) h.TakeHit(999, Vector2.zero);
        }
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.linearVelocity = Vector2.zero;
        foreach (var c in GetComponents<Collider2D>()) c.enabled = false;
        OnDied?.Invoke();
        AudioFx.Play("roar", 1.3f, 0.8f);
        Play(hurtFrames, 6f);
        Shake(0.2f, 0.4f);
        if (!vanishOnDeath)
        {
            if (anim != null) anim.enabled = false;
            if (sr != null) { if (defeatedSprite != null) sr.sprite = defeatedSprite; sr.color = Color.white; }
            yield break;
        }
        Vector3 scale = transform.localScale;
        for (float t = 0f; t < 1.4f; t += Time.deltaTime)
        {
            float k = t / 1.4f;
            if (sr != null) sr.color = new Color(1f, 1f, 1f, (Mathf.Repeat(t * 12f, 1f) > 0.5f ? 1f : 0.4f) * (1f - k));
            transform.localScale = new Vector3(scale.x * (1f + 0.2f * k), scale.y * (1f - 0.6f * k), scale.z);
            yield return null;
        }
        gameObject.SetActive(false);
    }
}
