using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerCombat : MonoBehaviour
{
    [Header("Health")]
    public int maxHealth = 5;
    public float invulnerableAfterHit = 0.8f;

    [Header("Dodge roll (Space)")]
    public bool canRoll = false;
    public float rollSpeed = 9f;
    public float rollTime = 0.28f;
    public float rollCooldown = 0.35f;
    public Sprite[] rollFrames;

    [Header("Unarmed punch (J / Left Mouse)")]
    public bool canPunch = false;
    public int punchDamage = 1;
    public float punchReach = 0.55f;
    public float punchRadius = 0.45f;
    public float punchTime = 0.25f;
    public Sprite[] punchDown, punchUp, punchLeft, punchRight;

    [Header("Sword (after picking up the Rusty Sword)")]
    public bool hasSword = false;
    public int slashDamage = 4;
    public float slashReach = 0.75f;
    public float slashRadius = 0.7f;
    public float slashTime = 0.28f;
    public int chargedDamage = 10;
    public float chargedRadius = 1.3f;
    public float chargeHoldTime = 0.55f;
    public Sprite[] slashDown, slashUp, slashLeft, slashRight;
    public Sprite[] chargedDown, chargedUp, chargedLeft, chargedRight;
    public Sprite[] swordWalkSet;

    [Header("Throwing knives (Chapter 3 reward): Right Mouse / K, or attack with them selected")]
    public Sprite knifeSprite;
    public int knifeDamage = 2;
    public float knifeSpeed = 12f;
    public float knifeCooldown = 0.35f;
    float nextKnife;

    public int Health { get; private set; }
    public bool IsRolling { get; private set; }
    public static System.Func<PlayerCombat, Vector2, bool> BlockHook;
    public void GrantCrit() { critReady = true; critUntil = Time.time + 3f; }
    public bool InputLocked { get; set; }
    public bool Invulnerable { get; set; }
    public float LastRollTime { get; private set; } = -99f;

    public event Action OnRoll;
    public event Action OnPunchHit;
    public event Action OnAttackHit;
    public event Action OnFinisherHit;
    public event Action OnChargedHit;
    public event Action OnSlash, OnFinisherSwing, OnChargedSwing;
    public event Action<int, int> OnHealthChanged;
    public event Action OnDied;

    Rigidbody2D rb;
    PlayerMovement move;
    PlayerAnimator animator;
    SpriteFrameAnimator frames;
    SpriteRenderer sr;
    bool busy;
    float invulnerableUntil;
    bool charging;
    float chargeStart;
    bool chargeChimed;
    Coroutine dying;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        move = GetComponent<PlayerMovement>();
        animator = GetComponent<PlayerAnimator>();
        frames = GetComponent<SpriteFrameAnimator>();
        sr = GetComponent<SpriteRenderer>();
        Health = maxHealth;
        UseHeroArt();
    }

    int baseMaxHealth;
    int baseSlash, baseCharged, baseKnife;
    float baseChargeTime;
    public int potionHeal = 2;

    Sprite[][] unarmedSet;

    void Start()
    {
        baseMaxHealth = maxHealth;
        baseSlash = slashDamage; baseCharged = chargedDamage; baseChargeTime = chargeHoldTime; baseKnife = knifeDamage;
        if (animator != null)
            unarmedSet = new[] { animator.idleDown, animator.idleUp, animator.idleLeft, animator.idleRight,
                                 animator.walkDown, animator.walkUp, animator.walkLeft, animator.walkRight };
        ApplyGameState();
        int carried = GameState.Instance.playerHealth;
        Health = carried > 0 ? Mathf.Min(carried, maxHealth) : maxHealth;
        OnHealthChanged += (h, m) => GameState.Instance.playerHealth = h;
        GameState.Instance.playerHealth = Health;
        GameState.Instance.OnChanged += ApplyGameState;
        OnHealthChanged?.Invoke(Health, maxHealth);
        if (hasSword) ApplySwordAnimations();
    }

    void OnDestroy()
    {
        if (GameState.Exists) GameState.Instance.OnChanged -= ApplyGameState;
    }

    void ApplyGameState()
    {
        var s = GameState.Instance;
        bool armed = s.hasSword && s.SelectedItem == "sword";
        if (armed && !hasSword) EquipSword();
        else if (!armed && hasSword) UnequipSword();
        int sword = Forge.SwordLevel(s) - 1;
        slashDamage = baseSlash + sword;
        chargedDamage = baseCharged + sword * 3;
        chargeHoldTime = baseChargeTime * (1f - 0.1f * sword);
        knifeDamage = baseKnife + Forge.KnifeLevel(s);
        int newMax = baseMaxHealth + (s.hasShield ? 1 : 0) + (s.HasFlag(LanternShards.CompleteFlag) ? 1 : 0)
                     + Forge.ArmorLevel(s);
        if (newMax != maxHealth)
        {
            int gained = newMax - maxHealth;
            maxHealth = newMax;
            Health = Mathf.Clamp(Health + Mathf.Max(0, gained), 0, maxHealth);
            OnHealthChanged?.Invoke(Health, maxHealth);
        }
    }

    public void Heal(int amount)
    {
        if (Health <= 0) return;
        Health = Mathf.Min(maxHealth, Health + amount);
        OnHealthChanged?.Invoke(Health, maxHealth);
    }

    void TryDrinkPotion()
    {
        var hud = PrologueHUD.Instance;
        if (Health >= maxHealth) { if (hud != null) hud.ShowCaption("Already at full health.", 1.2f); return; }
        if (!GameState.Instance.UsePotion()) { if (hud != null) hud.ShowCaption("No potions left.", 1.2f); return; }
        Heal(potionHeal);
        AudioFx.Play("potion");
        if (hud != null) hud.ShowCaption("You drink a potion.", 1.2f);
    }

    public bool UseItem(string id)
    {
        if (id == "potion") { TryDrinkPotion(); return true; }
        if (GameState.IsStack(id)) { TryEat(id); return true; }
        return false;
    }

    void TryEat(string food)
    {
        var hud = PrologueHUD.Instance;
        if (Health >= maxHealth) { if (hud != null) hud.ShowCaption("You're not hungry - already at full health.", 1.4f); return; }
        if (!GameState.Instance.UseStack(food)) return;
        int amount = food == "bread" ? Mathf.Max(1, Mathf.CeilToInt(maxHealth / 2f)) : food == "silverfin" ? 2 : food == "koi" ? maxHealth : 1;
        Heal(amount);
        AudioFx.Play("eat");
        if (hud != null) hud.ShowCaption("You eat the " + GameMenuUI.NameOf(food).ToLowerInvariant() + ".", 1.2f);
    }

    Vector2 Facing => animator != null ? animator.Facing : Vector2.down;
    Vector2 Aim
    {
        get
        {
            var held = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if (TouchControls.Active && TouchControls.Move != Vector2.zero) held = TouchControls.Move;
            if (held.sqrMagnitude > 0.01f) return held.normalized;
            return animator != null ? animator.Aim : Facing;
        }
    }

    bool aimFromMouse;

    Vector2 AimAssist(Vector2 aim)
    {
        Vector2 me = (Vector2)transform.position + new Vector2(0f, 0.45f);
        bool moving = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")).sqrMagnitude > 0.01f || (TouchControls.Active && TouchControls.Move != Vector2.zero);
        Vector2 best = aim; float bestScore = float.MaxValue;
        foreach (var f in Foes.Near(me, 3.2f))
        {
            Vector2 to = (Vector2)f.t.position + new Vector2(0f, 0.3f) - me;
            float ang = Vector2.Angle(aim, to);
            if (moving && ang > 70f) continue;
            float score = to.magnitude + ang * 0.02f;
            if (score < bestScore) { bestScore = score; best = to.normalized; }
        }
        return best;
    }

    Vector2 MouseAim()
    {
        var cam = Camera.main;
        if (cam == null) return Aim;
        Vector2 m = cam.ScreenToWorldPoint(Input.mousePosition);
        Vector2 d = m - ((Vector2)transform.position + new Vector2(0f, 0.45f));
        return d.sqrMagnitude < 0.0001f ? Aim : d.normalized;
    }

    Vector2 CurrentAim()
    {
        Vector2 a = aimFromMouse ? MouseAim() : Aim;
        if (!aimFromMouse) a = AimAssist(a);
        if (animator != null) animator.FaceTowards(a);
        return a;
    }

    static bool AttackDown => Input.GetKeyDown(KeyCode.J) || Pad.Attack || TouchControls.AttackDown ||
        (!TouchControls.Enabled && Input.GetMouseButtonDown(0) && !GameMenuUI.PointerOverUI() && Time.frameCount - PrologueHUD.DialogueClosedFrame > 2);
    static bool AttackHeld => Input.GetKey(KeyCode.J) || (!TouchControls.Enabled && Input.GetMouseButton(0)) || Pad.AttackHeld || TouchControls.AttackHeld;

    void Update()
    {
        if (InputLocked || Health <= 0) { CancelCharge(); return; }
        if (busy) return;
        if (Input.GetKeyDown(KeyCode.H)) TryDrinkPotion();

        if (charging)
        {
            float held = Time.time - chargeStart;
            if (held >= chargeHoldTime && !chargeChimed) { chargeChimed = true; AudioFx.Play("charge_ready", 1f, 0.7f); }
            if (sr != null) sr.color = held >= chargeHoldTime
                ? Color.Lerp(Color.white, new Color(1f, 0.85f, 0.4f), Mathf.PingPong(Time.time * 8f, 1f))
                : Color.white;
            if (Input.GetKeyDown(KeyCode.Space) || Pad.Roll || TouchControls.RollDown) CancelCharge();
            else if (!AttackHeld)
            {
                CancelCharge();
                if (held >= chargeHoldTime) StartCoroutine(SwordAttack(true));
                else StartCoroutine(SwordAttack(false));
                return;
            }
        }

        if (canRoll && (Input.GetKeyDown(KeyCode.Space) || Pad.Roll || TouchControls.RollDown) && Time.time - LastRollTime > rollCooldown)
        {
            var st = GetComponent<Stamina>();
            if (st == null || st.TrySpend(Stamina.RollCost)) StartCoroutine(Roll());
            return;
        }

        if (((Input.GetMouseButtonDown(1) && !GameMenuUI.PointerOverUI()) || Pad.UseItem || TouchControls.UseDown) && GameState.Exists && UseItem(GameState.Instance.SelectedItem)) return;

        bool hasKnives = GameState.Exists && GameState.Instance.HasItem("knives");
        if (hasKnives && (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.K) || Pad.UseItem || TouchControls.UseDown))
        {
            aimFromMouse = !TouchControls.Enabled && Input.GetMouseButtonDown(1);
            TryThrowKnife();
            return;
        }

        if (AttackDown)
        {
            aimFromMouse = !TouchControls.Enabled && Input.GetMouseButtonDown(0);
            string held = GameState.Exists ? GameState.Instance.SelectedItem : null;
            var mover = GetComponent<PlayerMovement>();
            if (held == "knives" && hasKnives) TryThrowKnife();
            else if (GameState.Exists && GameState.Instance.HasFlag("dash_attack") && mover != null && mover.IsRunning && Time.time >= nextDash
                     && (GetComponent<Stamina>() == null || GetComponent<Stamina>().TrySpend(Stamina.DashCost)))
                StartCoroutine(DashAttack());
            else if (hasSword) { charging = true; chargeStart = Time.time; chargeChimed = false; }
            else if (canPunch) StartCoroutine(Punch());
        }
    }

    void CancelCharge()
    {
        if (!charging) return;
        charging = false;
        if (sr != null) sr.color = Color.white;
    }

    public void EquipSword()
    {
        hasSword = true;
        ApplySwordAnimations();
    }

    public void UnequipSword()
    {
        hasSword = false;
        CancelCharge();
        if (animator == null || unarmedSet == null) return;
        animator.idleDown = unarmedSet[0]; animator.idleUp = unarmedSet[1];
        animator.idleLeft = unarmedSet[2]; animator.idleRight = unarmedSet[3];
        animator.walkDown = unarmedSet[4]; animator.walkUp = unarmedSet[5];
        animator.walkLeft = unarmedSet[6]; animator.walkRight = unarmedSet[7];
    }

    void UseHeroArt()
    {
        if (!HeroArt.Available) return;
        rollFrames = HeroArt.Roll() ?? rollFrames;
        punchDown = HeroArt.Punch(0) ?? punchDown; punchUp = HeroArt.Punch(1) ?? punchUp;
        punchLeft = HeroArt.Punch(2) ?? punchLeft; punchRight = HeroArt.Punch(3) ?? punchRight;
        slashDown = HeroArt.Slash(0) ?? slashDown; slashUp = HeroArt.Slash(1) ?? slashUp;
        slashLeft = HeroArt.Slash(2) ?? slashLeft; slashRight = HeroArt.Slash(3) ?? slashRight;
        chargedDown = HeroArt.Charged(0) ?? chargedDown; chargedUp = HeroArt.Charged(1) ?? chargedUp;
        chargedLeft = HeroArt.Charged(2) ?? chargedLeft; chargedRight = HeroArt.Charged(3) ?? chargedRight;
    }

    void ApplySwordAnimations()
    {
        var hero = HeroArt.MoveSet(true);
        if (animator != null && hero != null) { animator.ApplyMoveSet(hero); return; }
        if (animator == null || swordWalkSet == null || swordWalkSet.Length < 24) return;
        animator.idleDown = Slice(swordWalkSet, 0, 2); animator.idleUp = Slice(swordWalkSet, 2, 2);
        animator.idleLeft = Slice(swordWalkSet, 4, 2); animator.idleRight = Slice(swordWalkSet, 6, 2);
        animator.walkDown = Slice(swordWalkSet, 8, 4); animator.walkUp = Slice(swordWalkSet, 12, 4);
        animator.walkLeft = Slice(swordWalkSet, 16, 4); animator.walkRight = Slice(swordWalkSet, 20, 4);
    }

    static Sprite[] Slice(Sprite[] all, int start, int count)
    {
        var r = new Sprite[count];
        Array.Copy(all, start, r, 0, count);
        return r;
    }

    IEnumerator SwordAttack(bool charged)
    {
        CurrentAim();
        Vector2 f = Facing;
        Sprite[] set;
        if (charged)
        {
            Sprite c = PickDir(f, chargedDown, chargedUp, chargedLeft, chargedRight);
            Sprite windup = PickDir(f, slashDown, slashUp, slashLeft, slashRight, 0);
            set = c != null && windup != null ? new[] { windup, c } : PickSet(f, slashDown, slashUp, slashLeft, slashRight);
        }
        else set = PickSet(f, slashDown, slashUp, slashLeft, slashRight);

        int step = 0;
        if (!charged) { combo = Time.time <= comboUntil ? combo + 1 : 1; step = combo; }
        bool finisher = step >= 3;
        if (finisher) combo = 0;
        OnSlash?.Invoke();
        if (finisher) OnFinisherSwing?.Invoke();
        if (charged) OnChargedSwing?.Invoke();

        float time = charged ? slashTime * 1.4f : finisher ? slashTime * 1.15f : slashTime;
        busy = true;
        rb.linearVelocity = Vector2.zero;
        BeginAction(set, set != null && set.Length > 0 ? set.Length / time : 8f);
        if (charged) AudioFx.Play("slash_heavy", 0.85f, 1.1f);
        else if (finisher) AudioFx.Play("slash_heavy", 1f, 1.1f);
        else AudioFx.Play("slash", (step == 2 ? 1.1f : 1f) + UnityEngine.Random.Range(-0.05f, 0.05f), 0.9f);
        yield return new WaitForSeconds(time * 0.5f);

        Vector2 aim = CurrentAim();
        if (finisher) rb.linearVelocity = aim * 3.5f;
        Vector2 center = (Vector2)transform.position + new Vector2(0f, 0.45f) + (charged ? Vector2.zero : aim * slashReach);
        float radius = charged ? chargedRadius : finisher ? slashRadius * 1.35f : slashRadius;
        int damage = charged ? chargedDamage : finisher ? slashDamage * 2 : slashDamage;
        if (HitAt(center, radius, damage, aim, finisher ? DamagePopup.Finisher : DamagePopup.Normal))
        {
            var follow = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
            if (follow != null) follow.Shake(charged || finisher ? 0.18f : 0.08f, 0.15f);
            if (finisher) { StartCoroutine(HitStop(0.06f)); OnFinisherHit?.Invoke(); }
            if (charged) OnChargedHit?.Invoke();
        }
        rb.linearVelocity = Vector2.zero;

        yield return new WaitForSeconds(time * 0.5f);
        if (!charged) comboUntil = finisher ? 0f : Time.time + 0.55f;
        EndAction();
    }

    static Sprite[] PickSet(Vector2 f, Sprite[] d, Sprite[] u, Sprite[] l, Sprite[] r) =>
        f.x > 0 ? r : f.x < 0 ? l : f.y > 0 ? u : d;

    static Sprite PickDir(Vector2 f, Sprite[] d, Sprite[] u, Sprite[] l, Sprite[] r, int index = 0)
    {
        var set = PickSet(f, d, u, l, r);
        return set != null && set.Length > index ? set[index] : null;
    }

    bool HitAt(Vector2 center, float radius, int damage, Vector2 dir) => HitAt(center, radius, damage, dir, DamagePopup.Normal);

    bool HitAt(Vector2 center, float radius, int damage, Vector2 dir, Color popup)
    {
        bool crit = (critReady && Time.time < critUntil) || UnityEngine.Random.value < Charms.CritChance;
        if (crit) damage *= 2;
        foreach (var col in Physics2D.OverlapCircleAll(center, radius))
        {
            if (col.attachedRigidbody == rb) continue;
            var target = col.GetComponentInParent<IDamageable>();
            if (target != null && target.TakeHit(damage, dir))
            {
                if (!hasSword) AudioFx.PlayVaried("hit");
                else AudioFx.PlayVaried(damage >= slashDamage * 2 ? "sword_hit_heavy" : "sword_hit", 0.06f);
                if (crit) AudioFx.Play("crit", 1f, 0.8f);
                OnAttackHit?.Invoke();
                Vector3 at = col.bounds.center + new Vector3(0f, 0.45f, 0f);
                if (crit)
                {
                    critReady = false;
                    DamagePopup.Show(at, damage + "!", DamagePopup.Critical, 1.5f);
                    StartCoroutine(HitStop(0.08f));
                }
                else DamagePopup.Show(at, damage.ToString(), popup, popup == DamagePopup.Finisher ? 1.3f : 1f);
                return true;
            }
        }
        return false;
    }

    int combo;
    float comboUntil;
    bool critReady;
    float critUntil;
    int rollCount, perfectRoll = -1;
    bool inRoll;

    IEnumerator HitStop(float seconds)
    {
        if (Time.timeScale != 1f) yield break;
        Time.timeScale = 0.05f;
        yield return new WaitForSecondsRealtime(seconds);
        if (Mathf.Approximately(Time.timeScale, 0.05f)) Time.timeScale = 1f;
    }

    void PerfectDodge()
    {
        if (GameState.Exists) GameState.Instance.AddStat("dodges");
        perfectRoll = rollCount;
        critReady = true;
        critUntil = Time.time + 3f;
        AudioFx.Play("solve", 1.5f, 0.5f);
        DamagePopup.Show(transform.position + new Vector3(0f, 1.5f, 0f), "Perfect!", DamagePopup.Dodge, 1.2f);
        var s = GameState.Instance;
        if (!s.HasFlag("perfect_dodged"))
        {
            s.SetFlag("perfect_dodged");
            if (PrologueHUD.Instance != null) PrologueHUD.Instance.ShowCaption("Perfect dodge! Your next hit is a critical.", 2.2f);
        }
        StartCoroutine(SlowMotion());
    }

    IEnumerator SlowMotion()
    {
        if (Time.timeScale != 1f) yield break;
        float fixedStep = Time.fixedDeltaTime;
        Time.timeScale = 0.3f;
        Time.fixedDeltaTime = fixedStep * 0.3f;
        if (sr != null) sr.color = new Color(0.7f, 0.9f, 1f, 1f);
        yield return new WaitForSecondsRealtime(0.45f);
        if (Mathf.Approximately(Time.timeScale, 0.3f)) Time.timeScale = 1f;
        Time.fixedDeltaTime = fixedStep;
        if (sr != null) sr.color = Color.white;
    }

    [Header("Dash attack (Chapter 2): attack while running")]
    public float dashSpeed = 8.5f;
    public float dashTime = 0.3f;
    public float dashCooldown = 0.7f;
    float nextDash;

    IEnumerator DashAttack()
    {
        busy = true;
        nextDash = Time.time + dashCooldown;
        Vector2 f = Facing;
        Vector2 v = rb.linearVelocity;
        Vector2 dir = v.sqrMagnitude > 0.01f ? v.normalized : f;
        var set = hasSword ? new[] { PickDir(f, chargedDown, chargedUp, chargedLeft, chargedRight) }
                           : PickSet(f, punchDown, punchUp, punchLeft, punchRight);
        if (set == null || set.Length == 0 || set[0] == null) set = rollFrames;

        BeginAction(set, 6f);
        for (float t = 0f; t < 0.1f; t += Time.deltaTime)
        {
            rb.linearVelocity = Vector2.Lerp(rb.linearVelocity, Vector2.zero, 0.4f);
            yield return null;
        }

        IsRolling = true;
        AudioFx.Play(hasSword ? "dash" : "swing", 1f, 1f);
        var hit = new System.Collections.Generic.HashSet<IDamageable>();
        int damage = hasSword ? 6 + Forge.SwordLevel(GameState.Instance) - 1 : 3;
        for (float t = 0f; t < dashTime; t += Time.deltaTime)
        {
            rb.linearVelocity = dir * dashSpeed * Mathf.Lerp(1.2f, 0.5f, t / dashTime);
            foreach (var col in Physics2D.OverlapCircleAll((Vector2)transform.position + new Vector2(0f, 0.45f), 0.8f))
            {
                if (col.attachedRigidbody == rb) continue;
                var target = col.GetComponentInParent<IDamageable>();
                if (target != null && hit.Add(target) && target.TakeHit(damage, dir))
                {
                    AudioFx.PlayVaried(hasSword ? "sword_hit_heavy" : "hit", 0.06f);
                    OnAttackHit?.Invoke();
                    DamagePopup.Show(col.bounds.center + new Vector3(0f, 0.45f, 0f), damage.ToString(), DamagePopup.Finisher, 1.2f);
                }
            }
            yield return null;
        }
        rb.linearVelocity = Vector2.zero;
        IsRolling = false;
        yield return new WaitForSeconds(0.15f);
        EndAction();
    }

    void TryThrowKnife()
    {
        if (knifeSprite == null || Time.time < nextKnife) return;
        nextKnife = Time.time + knifeCooldown;
        StartCoroutine(ThrowKnife());
    }

    IEnumerator ThrowKnife()
    {
        CurrentAim();
        busy = true;
        rb.linearVelocity = Vector2.zero;
        Vector2 f = Facing;
        var set = PickSet(f, punchDown, punchUp, punchLeft, punchRight);
        BeginAction(set, 14f);
        yield return new WaitForSeconds(0.06f);
        Vector2 aim = CurrentAim();
AudioFx.PlayVaried("knife");
                PlayerProjectile.Throw(knifeSprite, (Vector2)transform.position + new Vector2(0f, 0.45f) + aim * 0.4f, aim, knifeSpeed, knifeDamage);
        yield return new WaitForSeconds(0.1f);
        EndAction();
    }

    IEnumerator Roll()
    {
        busy = true;
        IsRolling = true;
        inRoll = true;
        rollCount++;
        LastRollTime = Time.time;
        OnRoll?.Invoke();
        Vector2 v = rb.linearVelocity;
        Vector2 dir = v.sqrMagnitude > 0.01f ? v.normalized : Aim;
        BeginAction(rollFrames, rollFrames != null && rollFrames.Length > 0 ? rollFrames.Length / rollTime : 10f);
        AudioFx.Play("swing", 0.7f, 0.6f);
        for (float t = 0f; t < rollTime; t += Time.deltaTime)
        {
            rb.linearVelocity = dir * rollSpeed;
            yield return null;
        }
        rb.linearVelocity = Vector2.zero;
        IsRolling = false;
        inRoll = false;
        EndAction();
    }

    IEnumerator Punch()
    {
        CurrentAim();
        busy = true;
        rb.linearVelocity = Vector2.zero;
        Vector2 f = Facing;
        var set = PickSet(f, punchDown, punchUp, punchLeft, punchRight);
        BeginAction(set, set != null && set.Length > 0 ? set.Length / punchTime : 8f);
        AudioFx.PlayVaried("swing", 0.1f, 0.6f);
        yield return new WaitForSeconds(punchTime * 0.5f);

        Vector2 aim = CurrentAim();
        Vector2 center = (Vector2)transform.position + new Vector2(0f, 0.45f) + aim * punchReach;
        if (HitAt(center, punchRadius, punchDamage, aim)) OnPunchHit?.Invoke();

        yield return new WaitForSeconds(punchTime * 0.5f);
        EndAction();
    }

    void BeginAction(Sprite[] set, float fps)
    {
        if (move != null) move.enabled = false;
        if (animator != null) animator.suspended = true;
        if (frames != null && set != null && set.Length > 0) frames.Play(set, fps);
    }

    void EndAction()
    {
        if (animator != null) animator.suspended = false;
        if (move != null && !InputLocked && Health > 0) move.enabled = true;
        busy = false;
    }

    public bool TakeDamage(int damage, Vector2 sourcePosition)
    {
        if (inRoll && perfectRoll != rollCount && Time.time - LastRollTime < 0.2f && Health > 0) PerfectDodge();
        if (Invulnerable || IsRolling || Time.time < invulnerableUntil || Health <= 0) return false;
        if (BlockHook != null && BlockHook(this, sourcePosition)) { invulnerableUntil = Time.time + 0.25f; return false; }
        CancelCharge();
        Health = Mathf.Max(0, Health - damage);
        AudioFx.Play("hurt");
        invulnerableUntil = Time.time + invulnerableAfterHit;
        OnHealthChanged?.Invoke(Health, maxHealth);
        StartCoroutine(Flicker());
        StartCoroutine(Knockback(((Vector2)transform.position - sourcePosition).normalized));
        if (Health == 0) dying = StartCoroutine(Die());
        return true;
    }

    public void ForgiveDeath()
    {
        Invulnerable = true;
        if (dying == null || Health > 0) return;
        StopCoroutine(dying);
        dying = null;
        Health = 1;
        OnHealthChanged?.Invoke(Health, maxHealth);
        if (sr != null) sr.color = Color.white;
    }

    IEnumerator Flicker()
    {
        for (int i = 0; i < 6 && sr != null; i++)
        {
            sr.color = (i % 2 == 0) ? new Color(1f, 0.5f, 0.5f, 0.6f) : Color.white;
            yield return new WaitForSeconds(0.08f);
        }
        if (sr != null) sr.color = Color.white;
    }

    IEnumerator Knockback(Vector2 dir)
    {
        if (busy) yield break;
        busy = true;
        if (move != null) move.enabled = false;
        for (float t = 0f; t < 0.15f; t += Time.deltaTime)
        {
            rb.linearVelocity = dir * 6f;
            yield return null;
        }
        rb.linearVelocity = Vector2.zero;
        EndAction();
    }

    IEnumerator Die()
    {
        InputLocked = true;
        if (move != null) move.enabled = false;
        rb.linearVelocity = Vector2.zero;
        yield return new WaitForSeconds(0.3f);
        OnDied?.Invoke();
        if (PrologueHUD.Instance != null) PrologueHUD.Instance.ShowCaption("You collapsed...", 2f);
        yield return new WaitForSeconds(2.2f);
        var state = GameState.Instance;
        state.AddStat("deaths");
        if (BossRush.Active) { BossRush.Fail(); yield break; }
        state.diedPenalty = true;
        string here = SceneManager.GetActiveScene().name;
        bool checkpoint = state.HasSave && (state.HasFlag("prologue_done") || state.SavedScene == here);
        if (!checkpoint || !state.LoadSave())
            SceneManager.LoadScene(here);
    }
}
