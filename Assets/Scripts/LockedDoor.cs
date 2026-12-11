using UnityEngine;
using UnityEngine.Tilemaps;

[RequireComponent(typeof(Collider2D))]
public class LockedDoor : MonoBehaviour
{
    public string keyItem = "crypt_key";
    public string openFlag = "crypt_door_open";
    public Tilemap walls;
    public Vector3Int[] doorCells;
    public string lockedText = "Locked. There must be a key somewhere in the crypt.";
    public string openText = "The key turns with a heavy clunk. The door grinds open.";

    bool open;
    float nextMessage;

    void Start()
    {
        if (GameState.Instance.HasFlag(openFlag)) Open();
    }

    void Open()
    {
        open = true;
        foreach (var c in doorCells) walls.SetTile(c, null);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (open || !other.CompareTag("Player")) return;
        var s = GameState.Instance;
        var hud = PrologueHUD.Instance;
        if (!s.HasItem(keyItem))
        {
            if (hud != null && Time.time >= nextMessage) { hud.ShowCaption(lockedText, 2.5f); nextMessage = Time.time + 3f; }
            return;
        }
        s.RemoveItem(keyItem);
        AudioFx.Play("lever", 0.8f);
        AudioFx.Play("door");
        s.SetFlag(openFlag);
        Open();
        if (hud != null) hud.ShowCaption(openText, 3f);
        var cam = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
        if (cam != null) cam.Shake(0.08f, 0.4f);
    }
}
