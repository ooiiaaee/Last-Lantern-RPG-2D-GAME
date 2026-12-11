using System.Collections;
using UnityEngine;

public class LanternAltar : Interactable
{
    public SpriteRenderer[] lanternSpots;
    public Sprite litSprite;
    public GameObject wayOpen;
    public string doneFlag = "altar_lit";

    void Start()
    {
        if (GameState.Instance.HasFlag(doneFlag)) Apply();
    }

    void Apply()
    {
        if (lanternSpots != null) foreach (var s in lanternSpots) if (s != null && litSprite != null) s.sprite = litSprite;
        if (wayOpen != null) wayOpen.SetActive(true);
    }

    protected override IEnumerator Interact()
    {
        if (State.HasFlag(doneFlag)) { yield return Say("Three lights burn together. The way ahead stands open."); yield break; }
        bool all = State.HasItem("shrine_lantern_1") && State.HasItem("shrine_lantern_2") && State.HasItem("shrine_lantern_3");
        if (!all) { yield return Say("An old altar with three empty hollows, each the shape of a lantern."); yield break; }
        yield return Say("You set the three shrine lanterns into the altar.");
        AudioFx.Play("seal");
        if (Hud != null) Hud.Flash(new Color(1f, 0.95f, 0.7f, 0.9f), 1.2f);
        var cam = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
        if (cam != null) cam.Shake(0.15f, 1.2f);
        State.SetFlag(doneFlag);
        State.CompleteQuest("lanterns");
        Apply();
        yield return new WaitForSeconds(1f);
        yield return Say("Their light rises as one... and far above, something answers it.",
                         "A road of light opens toward the highest island - where the lantern-keeper is waiting. Where he has always been waiting.");
        if (Hud != null) Hud.ShowCaption("The way to the final confrontation is open.", 4f);
    }
}
