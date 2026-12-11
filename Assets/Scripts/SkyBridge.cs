using UnityEngine;
using UnityEngine.Tilemaps;

public class SkyBridge : MonoBehaviour
{
    public PressurePlate[] plates;
    public RuneStone[] runes;
    public string requireFlag = "";
    public string doneFlag = "sky_bridge";
    public Tilemap floor, blockers;
    public TileBase bridgeTile;
    public Vector3Int[] cells;
    public string openText = "A bridge of light stretches across the void!";

    bool open;

    void Start()
    {
        if (GameState.Instance.HasFlag(doneFlag)) Open(false);
    }

    void Update()
    {
        if (open) return;
        if (plates != null) foreach (var p in plates) if (p == null || !p.IsActive) return;
        if (runes != null) foreach (var r in runes) if (r == null || !r.Lit) return;
        if (!string.IsNullOrEmpty(requireFlag) && !GameState.Instance.HasFlag(requireFlag)) return;
        Open(true);
    }

    void Open(bool announce)
    {
        open = true;
        GameState.Instance.SetFlag(doneFlag);
        var turn = Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, 90f));
        foreach (var c in cells)
        {
            floor.SetTile(c, bridgeTile);
            floor.SetTileFlags(c, TileFlags.None);
            floor.SetTransformMatrix(c, turn);
            if (blockers != null) blockers.SetTile(c, null);
        }
        if (!announce) return;
        AudioFx.Play("seal");
        AudioFx.Play("solve");
        var cam = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
        if (cam != null) cam.Shake(0.1f, 0.6f);
        if (PrologueHUD.Instance != null) PrologueHUD.Instance.ShowCaption(openText, 3f);
    }
}
