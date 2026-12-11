using UnityEngine;
using UnityEngine.Tilemaps;

public class PuzzleGate : MonoBehaviour
{
    public PressurePlate[] plates;
    public Tilemap walls;
    public Vector3Int[] gateCells;
    public string openText = "Somewhere ahead, a gate grinds open.";
    public bool IsOpen { get; private set; }

    void Start()
    {
        if (plates == null) return;
        foreach (var p in plates)
            if (p != null) p.OnChanged += on => { if (on && !IsOpen) Click(); };
    }

    void Click()
    {
        int down = 0;
        foreach (var p in plates) if (p != null && p.IsActive) down++;
        if (down >= plates.Length) return;
        var follow = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
        if (follow != null) follow.Shake(0.05f, 0.2f);
        if (PrologueHUD.Instance != null) PrologueHUD.Instance.ShowCaption($"Click! A plate sinks into the floor.  ({down}/{plates.Length})", 2f);
    }

    void Update()
    {
        if (IsOpen || plates == null || plates.Length == 0) return;
        foreach (var p in plates) if (p == null || !p.IsActive) return;
        Open();
    }

    public void Open()
    {
        IsOpen = true;
        AudioFx.Play("solve");
        AudioFx.Play("stone", 0.7f);
        foreach (var c in gateCells) walls.SetTile(c, null);
        var cam = Camera.main;
        var follow = cam != null ? cam.GetComponent<CameraFollow>() : null;
        if (follow != null) follow.Shake(0.12f, 0.5f);
        if (PrologueHUD.Instance != null) PrologueHUD.Instance.ShowCaption(openText, 3f);
    }
}
