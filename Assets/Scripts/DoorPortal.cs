using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class DoorPortal : MonoBehaviour
{
    public enum Direction { Any, Up, Down }

    public Transform destination;
    public Direction requireDirection = Direction.Up;
    public bool destinationUsesBounds = true;
    public Vector2 destinationBoundsMin, destinationBoundsMax;
    public string arriveText = "";

    float cooldownUntil;
    Rigidbody2D inside;
    static bool travelling;

    void OnEnable() { travelling = false; }

    void OnTriggerEnter2D(Collider2D other) { if (other.CompareTag("Player")) inside = other.attachedRigidbody; }
    void OnTriggerStay2D(Collider2D other) { if (other.CompareTag("Player")) inside = other.attachedRigidbody; }
    void OnTriggerExit2D(Collider2D other) { if (other.CompareTag("Player")) inside = null; }

    void Update()
    {
        if (inside == null || destination == null || travelling || Time.unscaledTime < cooldownUntil) return;
        float vy = Input.GetAxisRaw("Vertical");
        Vector2 v = inside.linearVelocity;
        bool pushing = requireDirection == Direction.Any
            || (requireDirection == Direction.Up && (vy > 0.4f || v.y > 0.5f))
            || (requireDirection == Direction.Down && (vy < -0.4f || v.y < -0.5f));
        if (!pushing && !Input.GetKeyDown(KeyCode.E)) return;
        var hud = PrologueHUD.Instance;
        if (hud != null && hud.DialogueOpen) return;
        StartCoroutine(Go(inside));
    }

    IEnumerator Go(Rigidbody2D rb)
    {
        travelling = true;
        cooldownUntil = Time.unscaledTime + 1.2f;
        PlayerLock.Set(true);
        AudioFx.Play("door");
        var hud = PrologueHUD.Instance;
        bool dark = hud == null;
        if (hud != null) hud.FadeThrough(0.25f, () => dark = true);
        float waited = 0f;
        while (!dark && waited < 1.5f) { waited += Time.unscaledDeltaTime; yield return null; }

        rb.position = destination.position;
        rb.transform.position = destination.position;
        inside = null;
        var cam = Camera.main;
        var follow = cam != null ? cam.GetComponent<CameraFollow>() : null;
        if (follow != null)
        {
            follow.useBounds = destinationUsesBounds;
            follow.boundsMin = destinationBoundsMin;
            follow.boundsMax = destinationBoundsMax;
            follow.SnapToTarget();
        }
        yield return new WaitForSecondsRealtime(0.15f);
        PlayerLock.Set(false);
        travelling = false;
        if (hud != null && !string.IsNullOrEmpty(arriveText)) hud.ShowCaption(arriveText, 1.5f);
    }
}
