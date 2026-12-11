using System.Collections;
using UnityEngine;

public class LanternPedestal : Interactable
{
    public string requiredItem = "shrine_lantern_1";
    public string placedFlag = "lantern1_placed";
    public SpriteRenderer pedestal;
    public Sprite unlitSprite, litSprite;
    public GameObject seal;

    [TextArea] public string[] emptyLines =
    {
        "An empty stone pedestal. A lantern shape is carved into its side.",
        "Glowing bars seal the crypt door behind it.",
    };
    [TextArea] public string[] placeLines =
    {
        "You raise Shrine Lantern I to the pedestal.",
        "Its light pours into the carving... and the bars across the crypt door flicker and fade.",
    };
    [TextArea] public string[] litLines = { "The lantern's light holds the crypt door open." };

    void Start()
    {
        if (GameState.Instance.HasFlag(placedFlag)) Apply();
    }

    void Apply()
    {
        if (pedestal != null && litSprite != null) pedestal.sprite = litSprite;
        if (seal != null) seal.SetActive(false);
    }

    protected override IEnumerator Interact()
    {
        if (State.HasFlag(placedFlag)) { yield return Say(litLines); yield break; }
        if (!State.HasItem(requiredItem)) { yield return Say(emptyLines); yield break; }

        yield return Say(placeLines[0]);
        if (Hud != null) Hud.Flash(new Color(1f, 0.9f, 0.6f, 0.8f), 0.8f);
        var cam = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
        if (cam != null) cam.Shake(0.12f, 0.5f);
        Apply();
        State.SetFlag(placedFlag);
        AudioFx.Play("seal");
        yield return new WaitForSeconds(0.6f);
        yield return Say(placeLines[1]);
        if (Hud != null) Hud.ShowCaption("The Undead Crypt is open.", 3f);
    }
}
