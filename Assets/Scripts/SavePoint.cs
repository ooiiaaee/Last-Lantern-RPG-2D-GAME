using System.Collections;
using UnityEngine;

public class SavePoint : Interactable
{
    protected override IEnumerator Interact()
    {
        var player = Player();
        if (player != null) player.Heal(999);
        State.Save(player != null ? (Vector2)player.transform.position : (Vector2)transform.position);
        if (Hud != null) Hud.ShowCaption("Game saved.  Health restored.", 2.5f);
        yield return new WaitForSeconds(0.3f);
    }

    void Reset() { promptText = "Press E to rest and save"; speakerName = "Waystone"; }
}
