using System.Collections;
using UnityEngine;

public class GhostNPC : Interactable
{
    public string toldFlag = "ghost_told";

    [TextArea] public string[] intro =
    {
        "...You can see me? Then you carry a lantern's light. It has been so long since anyone did.",
        "I kept this graveyard once. I was still keeping it, the night the lanterns began to go out.",
    };
    public string question = "Do you know who did this?";
    public string[] options = { "Who started the curse?", "Why are you still here?" };
    [TextArea] public string[] whyHere =
    {
        "Because someone has to remember what happened down here. And now I can tell it to someone.",
    };
    [TextArea] public string[] reveal =
    {
        "The lanterns did not fail on their own. They were put out, one by one.",
        "It was the one who swore to guard them. The village's own protector - the one who watched over all of us.",
        "He came down here with a light that burned black. He couldn't carry this lantern away... so he twisted the crypt's Guardian to keep it.",
        "I won't speak his name. Not here. But if you light all three lanterns, you will meet him. Be ready.",
    };
    [TextArea] public string[] after =
    {
        "The Guardian waits beyond the next hall. Rest at the stone first.",
        "Strike when it lowers its mace. And when the ground glows red... don't be standing there.",
    };

    SpriteRenderer sr;
    Vector3 basePos;

    void Start()
    {
        sr = GetComponentInParent<SpriteRenderer>();
        if (portrait == null && sr != null) portrait = sr.sprite;
        basePos = transform.parent != null ? transform.parent.position : transform.position;
    }

    void LateUpdate()
    {
        if (transform.parent == null) return;
        transform.parent.position = basePos + new Vector3(0f, Mathf.Sin(Time.time * 2f) * 0.08f, 0f);
        if (sr != null) sr.color = new Color(0.75f, 0.95f, 1f, 0.6f + 0.15f * Mathf.Sin(Time.time * 3f));
    }

    protected override IEnumerator Interact()
    {
        if (State.HasFlag(toldFlag)) { yield return Say(after); yield break; }
        yield return Say(intro);
        int choice = 0;
        yield return Ask(question, options, i => choice = i);
        if (choice == 1) yield return Say(whyHere);
        yield return Say(reveal);
        State.SetFlag(toldFlag);
        yield return Say(after);
    }
}
