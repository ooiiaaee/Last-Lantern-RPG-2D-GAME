using System.Collections;
using UnityEngine;

public class PuzzleReset : Interactable
{
    protected override IEnumerator Interact()
    {
        int choice = 0;
        yield return Ask("Return the stones to where they began?", new[] { "Yes", "No" }, i => choice = i);
        if (choice != 0) yield break;
        foreach (var b in FindObjectsByType<PushBlock>(FindObjectsSortMode.None)) b.ResetToStart();
        if (Hud != null) Hud.ShowCaption("The stones slide back into place.", 2f);
    }

    void Reset() { promptText = "Press E to touch the rune stone"; speakerName = "Rune Stone"; }
}
