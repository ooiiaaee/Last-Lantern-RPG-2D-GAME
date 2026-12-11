using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class SpikeTrap : MonoBehaviour
{
    public Sprite downSprite, upSprite;
    public float period = 2.4f;
    public float upTime = 0.9f;
    public float warnTime = 0.35f;
    public float offset = 0f;
    public int damage = 1;
    public bool armed = true;

    SpriteRenderer sr;
    Vector3 basePos;
    public bool IsUp { get; private set; }

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        basePos = transform.position;
    }

    public void Disarm()
    {
        armed = false;
        IsUp = false;
        if (sr != null) { sr.sprite = downSprite; sr.color = Color.white; }
        transform.position = basePos;
    }

    void Update()
    {
        if (!armed) return;
        float t = Mathf.Repeat(Time.time + offset, period);
        float upStart = period - upTime;
        IsUp = t >= upStart;
        bool warning = !IsUp && t >= upStart - warnTime;
        if (sr != null) sr.sprite = IsUp ? upSprite : downSprite;
        transform.position = basePos + (warning ? new Vector3(Mathf.Sin(Time.time * 90f) * 0.02f, 0f, 0f) : Vector3.zero);
        if (sr != null) sr.color = warning ? new Color(1f, 0.75f, 0.75f) : Color.white;
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (!armed || !IsUp || !other.CompareTag("Player")) return;
        var pc = other.GetComponentInParent<PlayerCombat>();
        if (pc != null) pc.TakeDamage(damage, transform.position);
    }
}
