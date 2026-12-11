using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ExitMarkers : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        SceneManager.sceneLoaded += (s, m) => Decorate();
        Decorate();
    }

    static void Decorate()
    {
        foreach (var e in Object.FindObjectsByType<SceneExit>(FindObjectsSortMode.None)) Add(e.gameObject, DirectionOf(e.gameObject, e.pushBack, true));
        foreach (var d in Object.FindObjectsByType<DoorPortal>(FindObjectsSortMode.None))
            Add(d.gameObject, d.requireDirection == DoorPortal.Direction.Down ? Vector2.down : Vector2.up);
        foreach (var t in Object.FindObjectsByType<DoorTrigger>(FindObjectsSortMode.None)) Add(t.gameObject, Vector2.up);
    }

    static Vector2 DirectionOf(GameObject go, Vector2 pushBack, bool hasPush)
    {
        var col = go.GetComponent<BoxCollider2D>();
        Vector2 c = col != null ? (Vector2)col.bounds.center : (Vector2)go.transform.position;
        var cam = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
        Vector2 mid = cam != null && cam.useBounds ? (cam.boundsMin + cam.boundsMax) * 0.5f : Vector2.zero;
        Vector2 away = c - mid;
        bool wide = col == null || col.bounds.size.x >= col.bounds.size.y;
        Vector2 guess = wide ? new Vector2(0f, Mathf.Sign(away.y)) : new Vector2(Mathf.Sign(away.x), 0f);
        if (hasPush && pushBack != Vector2.left && pushBack.sqrMagnitude > 0.01f) return -pushBack.normalized;
        return guess;
    }

    static void Add(GameObject host, Vector2 dir)
    {
        if (host.transform.Find("ExitMarker") != null) return;
        var col = host.GetComponent<BoxCollider2D>();
        var m = new GameObject("ExitMarker");
        m.transform.SetParent(host.transform, false);
        m.transform.position = col != null ? (Vector3)(Vector2)col.bounds.center : host.transform.position;
        var marker = m.AddComponent<ExitMarker>();
        marker.Setup(host, dir, col != null ? (Vector2)col.bounds.size : Vector2.one);
    }
}

public class ExitMarker : MonoBehaviour
{
    SpriteRenderer glow, arrow;
    SceneExit exit;
    DoorTrigger door;
    Vector2 dir;
    Vector3 arrowHome;

    public void Setup(GameObject host, Vector2 direction, Vector2 size)
    {
        exit = host.GetComponent<SceneExit>();
        door = host.GetComponent<DoorTrigger>();
        dir = direction;
        var g = new GameObject("Glow");
        g.transform.SetParent(transform, false);
        glow = g.AddComponent<SpriteRenderer>();
        glow.sprite = PixelIcons.ExitGlow;
        glow.sortingOrder = 3;
        bool across = Mathf.Abs(dir.y) > 0.5f;
        float w = Mathf.Clamp(across ? size.x : size.y, 0.9f, 3.2f) + 0.4f;
        g.transform.localScale = new Vector3(w, 0.9f, 1f);
        g.transform.localRotation = Quaternion.Euler(0f, 0f, across ? 0f : 90f);
        var a = new GameObject("Arrow");
        a.transform.SetParent(transform, false);
        arrow = a.AddComponent<SpriteRenderer>();
        arrow.sprite = PixelIcons.ExitArrow;
        arrow.sortingOrder = 4;
        a.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);
        arrowHome = (Vector3)(-dir * 0.35f);
        a.transform.localPosition = arrowHome;
        var ls = transform.lossyScale;
        transform.localScale = new Vector3(1f / Mathf.Max(0.01f, ls.x), 1f / Mathf.Max(0.01f, ls.y), 1f);
    }

    bool Locked()
    {
        if (door != null) return door.locked;
        if (exit != null && !string.IsNullOrEmpty(exit.requireFlag)) return !GameState.Instance.HasFlag(exit.requireFlag);
        return false;
    }

    void Update()
    {
        bool locked = Locked();
        float t = Time.time;
        float pulse = 0.5f + 0.5f * Mathf.Sin(t * 3f);
        glow.color = locked ? new Color(0.6f, 0.6f, 0.7f, 0.18f) : new Color(1f, 0.93f, 0.7f, 0.35f + 0.3f * pulse);
        arrow.enabled = !locked;
        arrow.transform.localPosition = arrowHome + (Vector3)(dir * (0.12f * Mathf.Sin(t * 4f)));
        arrow.color = new Color(1f, 1f, 1f, 0.7f + 0.3f * pulse);
    }
}
