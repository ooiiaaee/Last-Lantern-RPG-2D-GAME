using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class ShooterAI : MonoBehaviour
{
    public Sprite boltSprite;
    public float noticeRange = 8f;
    public float preferredDistance = 4.5f;
    public float moveSpeed = 1.6f;
    public float fireInterval = 2.2f;
    public float boltSpeed = 5f;
    public float telegraphTime = 0.35f;

    Rigidbody2D rb;
    SpriteRenderer sr;
    Transform player;
    float nextShot;
    bool firing;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
    }

    void Start()
    {
        var p = GameObject.FindWithTag("Player");
        if (p != null) player = p.transform;
        nextShot = Time.time + Random.Range(1f, fireInterval);
    }

    void FixedUpdate()
    {
        if (player == null || firing) { rb.linearVelocity = Vector2.zero; return; }
        Vector2 to = (Vector2)player.position - rb.position;
        float d = to.magnitude;
        if (d > noticeRange) { rb.linearVelocity = Vector2.zero; return; }
        if (d < preferredDistance - 0.7f) rb.linearVelocity = -to.normalized * moveSpeed;
        else if (d > preferredDistance + 0.7f) rb.linearVelocity = to.normalized * moveSpeed;
        else rb.linearVelocity = new Vector2(-to.y, to.x).normalized * moveSpeed * 0.5f;
        if (Time.time >= nextShot) StartCoroutine(Shoot());
    }

    IEnumerator Shoot()
    {
        firing = true;
        nextShot = Time.time + fireInterval;
        Color baseColor = sr != null ? sr.color : Color.white;
        for (float t = 0f; t < telegraphTime; t += Time.deltaTime)
        {
            if (sr != null) sr.color = Color.Lerp(baseColor, new Color(1f, 0.3f, 0.6f), Mathf.PingPong(t * 10f, 1f));
            yield return null;
        }
        if (sr != null) sr.color = baseColor;
        if (player != null && boltSprite != null)
        {
            Vector2 from = (Vector2)transform.position + new Vector2(0f, 0.5f);
            Vector2 at = (Vector2)player.position + new Vector2(0f, 0.4f);
            Projectile.Fire(boltSprite, from, at - from, boltSpeed);
        }
        firing = false;
    }
}
