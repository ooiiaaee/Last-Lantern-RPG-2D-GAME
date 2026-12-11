using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class SceneExit : MonoBehaviour
{
    public string targetScene;
    public string spawnId;
    public string requireFlag = "";
    public string blockedText = "";
    public Vector2 pushBack = Vector2.left;

    bool used;

    System.Collections.IEnumerator Start()
    {
        yield return null;
        var box = GetComponent<BoxCollider2D>();
        if (box == null || transform.lossyScale.x != 1f || transform.lossyScale.y != 1f) yield break;
        Vector2 centre = box.bounds.center;
        if (!Solid(centre)) yield break;
        foreach (float step in new[] { 0.5f, 0.8f, 1.1f })
            foreach (var d in new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right })
                if (!Solid(centre + d * step))
                {
                    box.offset += d * (step * 0.5f);
                    box.size += new Vector2(Mathf.Abs(d.x), Mathf.Abs(d.y)) * step;
                    yield break;
                }
    }

    static bool Solid(Vector2 p)
    {
        foreach (var c in Physics2D.OverlapPointAll(p))
            if (!c.isTrigger && !c.CompareTag("Player") && (c.attachedRigidbody == null || c.attachedRigidbody.bodyType == RigidbodyType2D.Static))
                return true;
        return false;
    }

    float nextTry;

    void OnTriggerStay2D(Collider2D other)
    {
        if (Time.unscaledTime < nextTry) return;
        nextTry = Time.unscaledTime + 0.5f;
        OnTriggerEnter2D(other);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (used || !other.CompareTag("Player")) return;
        var hud = PrologueHUD.Instance;
        if (!string.IsNullOrEmpty(requireFlag) && !GameState.Instance.HasFlag(requireFlag))
        {
            if (hud != null && !string.IsNullOrEmpty(blockedText)) hud.ShowCaption(blockedText, 2.5f);
            var rb = other.attachedRigidbody;
            if (rb != null) rb.position += pushBack.normalized * 0.8f;
            return;
        }
        used = true;
        AudioFx.Play("door", 0.9f, 0.8f);
        PlayerLock.Set(true);
        GameState.Instance.nextSpawn = spawnId;
        if (hud != null) hud.FadeOutAndLoad(targetScene, 0.6f);
        else UnityEngine.SceneManagement.SceneManager.LoadScene(targetScene);
    }
}
