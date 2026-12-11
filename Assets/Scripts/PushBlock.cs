using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PushBlock : MonoBehaviour
{
    public float pushDelay = 0.2f;
    public float slideTime = 0.22f;
    public Vector3 StartPosition { get; private set; }

    Rigidbody2D rb;
    bool sliding;
    float pushTimer;
    Vector2 pushDir;
    float nextBumpText;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.useFullKinematicContacts = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        var col = GetComponent<BoxCollider2D>();
        if (col != null) { col.offset = Vector2.zero; col.size = new Vector2(0.92f, 0.92f); }
        var ys = GetComponent<YSort>();
        if (ys != null) ys.yOffset = -0.5f;
        Vector2 cell = Snap(transform.position);
        transform.position = cell;
        rb.position = cell;
        StartPosition = cell;
    }

    static Vector2 Snap(Vector2 p) => new Vector2(Mathf.Floor(p.x) + 0.5f, Mathf.Floor(p.y) + 0.5f);

    void OnCollisionStay2D(Collision2D c)
    {
        if (sliding || !c.collider.CompareTag("Player")) return;
        Vector2 input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        if (TouchControls.Active && TouchControls.Move != Vector2.zero) input = TouchControls.Move;
        Vector2 d = Vector2.zero;
        if (Mathf.Abs(input.x) > 0.1f && Mathf.Abs(input.x) >= Mathf.Abs(input.y)) d = new Vector2(Mathf.Sign(input.x), 0f);
        else if (Mathf.Abs(input.y) > 0.1f) d = new Vector2(0f, Mathf.Sign(input.y));
        Vector2 toBlock = (Vector2)transform.position - (Vector2)c.collider.bounds.center;
        if (d == Vector2.zero || Vector2.Dot(toBlock.normalized, d) < 0.5f) { pushTimer = 0f; return; }
        if (d != pushDir) { pushDir = d; pushTimer = 0f; }
        pushTimer += Time.fixedDeltaTime;
        if (pushTimer >= pushDelay) TrySlide(d);
    }

    void OnCollisionExit2D(Collision2D c)
    {
        if (c.collider.CompareTag("Player")) pushTimer = 0f;
    }

    void TrySlide(Vector2 d)
    {
        pushTimer = 0f;
        Vector2 target = Snap(rb.position) + d;
        foreach (var hit in Physics2D.OverlapBoxAll(target, new Vector2(0.8f, 0.8f), 0f))
        {
            if (hit.isTrigger || hit.attachedRigidbody == rb) continue;
            if (PrologueHUD.Instance != null && Time.time >= nextBumpText)
            {
                PrologueHUD.Instance.ShowCaption("The stone won't budge that way.", 1.2f);
                nextBumpText = Time.time + 2f;
            }
            return;
        }
        StartCoroutine(Slide(target));
    }

    IEnumerator Slide(Vector2 target)
    {
        sliding = true;
        AudioFx.PlayVaried("stone", 0.06f);
        Vector2 from = rb.position;
        for (float t = 0f; t < slideTime; t += Time.fixedDeltaTime)
        {
            rb.MovePosition(Vector2.Lerp(from, target, Mathf.SmoothStep(0f, 1f, t / slideTime)));
            yield return new WaitForFixedUpdate();
        }
        rb.position = target;
        transform.position = target;
        var follow = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
        if (follow != null) follow.Shake(0.03f, 0.1f);
        sliding = false;
    }

    public Vector2 Footprint => transform.position;

    public void ResetToStart()
    {
        StopAllCoroutines();
        sliding = false;
        pushTimer = 0f;
        rb.position = StartPosition;
        transform.position = StartPosition;
    }
}
