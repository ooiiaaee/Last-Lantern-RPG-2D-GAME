using System.Collections;
using UnityEngine;
using UnityEngine.Tilemaps;

public class Lever : Interactable
{
    public SpriteRenderer lever;
    public Sprite offSprite, onSprite;
    public string pulledFlag = "crypt_lever";
    public Tilemap walls;
    public Vector3Int[] openCells;
    public SpikeTrap[] disarm;
    public string pulledText = "Somewhere ahead, iron bars grind open... and the spikes sink into the floor.";

    void Start()
    {
        if (GameState.Instance.HasFlag(pulledFlag)) Apply();
    }

    void Apply()
    {
        if (lever != null) lever.sprite = onSprite;
        if (walls != null) foreach (var c in openCells) walls.SetTile(c, null);
        if (disarm != null) foreach (var s in disarm) if (s != null) s.Disarm();
    }

    protected override IEnumerator Interact()
    {
        if (State.HasFlag(pulledFlag)) { yield return Say("The lever is stuck in place now."); yield break; }
        State.SetFlag(pulledFlag);
        AudioFx.Play("lever");
        Apply();
        AudioFx.Play("solve", 1f, 0.7f);
        var cam = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
        if (cam != null) cam.Shake(0.1f, 0.5f);
        if (Hud != null) Hud.ShowCaption(pulledText, 3f);
        yield return new WaitForSeconds(0.5f);
    }
}
