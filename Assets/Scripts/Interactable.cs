using System;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public abstract class Interactable : MonoBehaviour
{
    public string promptText = "Press E to talk";
    public string speakerName = "Villager";
    public Sprite portrait;

    bool playerInside;
    bool busy;

    protected PrologueHUD Hud => PrologueHUD.Instance;
    protected GameState State => GameState.Instance;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        playerInside = true;
        if (!busy && Hud != null) Hud.ShowPrompt(promptText);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        playerInside = false;
        if (Hud != null) Hud.HidePrompt();
    }

    void Update()
    {
        if (!playerInside || busy || !PrologueHUD.InteractPressed()) return;
        if (Hud != null && Hud.DialogueOpen) return;
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        busy = true;
        if (Hud != null) Hud.HidePrompt();
        PlayerLock.Set(true);
        yield return Interact();
        PlayerLock.Set(false);
        busy = false;
        if (playerInside && Hud != null) Hud.ShowPrompt(promptText);
    }

    protected abstract IEnumerator Interact();

    protected IEnumerator Say(params string[] lines)
    {
        if (Hud == null) yield break;
        bool done = false;
        Hud.PlayDialogue(speakerName, portrait, lines, () => done = true);
        while (!done) yield return null;
    }

    protected IEnumerator Ask(string question, string[] options, Action<int> result)
    {
        if (Hud == null) { result(0); yield break; }
        bool done = false;
        Hud.PlayChoice(speakerName, portrait, question, options, i => { result(i); done = true; });
        while (!done) yield return null;
    }

    protected static PlayerCombat Player()
    {
        var p = GameObject.FindWithTag("Player");
        return p != null ? p.GetComponent<PlayerCombat>() : null;
    }
}
