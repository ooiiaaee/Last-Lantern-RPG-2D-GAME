using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class EncounterTrigger : MonoBehaviour
{
    public string promptText = "Press E to talk";
    public string speakerName = "???";
    public Sprite portrait;
    [TextArea] public string[] lines =
    {
        "...!",
        "A traveler... you shouldn't be out here alone.",
    };
    public float zoomSize = 4.5f;
    public string afterText = "To be continued...";
    public TransformationSequence next;

    public float noticeDistance = 10f;

    bool playerInside;
    bool started, noticed, noticing;
    float originalSize = -1f;

    System.Collections.IEnumerator Notice(Transform player)
    {
        noticing = true;
        var cam = Camera.main;
        var follow = cam != null ? cam.GetComponent<CameraFollow>() : null;
        var creature = GameObject.Find("Creature");
        Transform look = creature != null ? creature.transform : transform;
        PlayerLock.Set(true);
        AudioFx.Play("enemy", 0.7f, 0.5f);
        DamagePopup.Show(player.position + new Vector3(0f, 1.1f, 0f), "?", DamagePopup.Critical, 1.4f);
        yield return new WaitForSeconds(0.6f);
        float size = cam != null ? cam.orthographicSize : 6f;
        var smooth = follow != null ? follow.smoothTime : 0.15f;
        if (follow != null) { follow.smoothTime = 0.6f; follow.target = look; follow.ZoomTo(Mathf.Min(size, 4.2f)); }
        if (PrologueHUD.Instance != null) PrologueHUD.Instance.ShowCaption("Something small is huddled in the clearing...", 2.8f);
        yield return new WaitForSeconds(2.6f);
        if (follow != null) { follow.target = player; follow.ZoomTo(size); }
        yield return new WaitForSeconds(0.8f);
        if (follow != null) follow.smoothTime = smooth;
        PlayerLock.Set(false);
        noticing = false;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player") || started) return;
        playerInside = true;
        if (PrologueHUD.Instance != null) PrologueHUD.Instance.ShowPrompt(promptText);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        playerInside = false;
        if (!started && PrologueHUD.Instance != null) PrologueHUD.Instance.HidePrompt();
    }

    void Update()
    {
        if (!noticed && !started)
        {
            var p = GameObject.FindWithTag("Player");
            if (p != null && Vector2.Distance(p.transform.position, transform.position) < noticeDistance)
            {
                noticed = true;
                if (!GameState.Instance.HasFlag("prologue_encounter")) StartCoroutine(Notice(p.transform));
            }
        }
        if (noticing || !playerInside || started || !PrologueHUD.InteractPressed()) return;
        started = true;
        PlayerLock.Set(true);
        GameState.Instance.SetFlag("prologue_encounter");

        var cam = Camera.main;
        var follow = cam != null ? cam.GetComponent<CameraFollow>() : null;
        if (follow != null)
        {
            originalSize = cam.orthographicSize;
            follow.ZoomTo(zoomSize);
        }

        var hud = PrologueHUD.Instance;
        if (hud == null) { Finish(follow); return; }
        hud.HidePrompt();
        hud.PlayDialogue(speakerName, portrait, lines, () => Finish(follow));
    }

    void Finish(CameraFollow follow)
    {
        if (next != null) { next.Begin(); return; }
        if (follow != null && originalSize > 0f) follow.ZoomTo(originalSize);
        PlayerLock.Set(false);
        if (PrologueHUD.Instance != null && !string.IsNullOrEmpty(afterText))
            PrologueHUD.Instance.ShowCaption(afterText);
    }
}
