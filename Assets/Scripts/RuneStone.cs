using System.Collections;
using UnityEngine;

public class RuneStone : Interactable
{
    public string litFlag = "rune";
    public SpriteRenderer stone;
    public Color dim = new Color(0.55f, 0.6f, 0.75f), lit = new Color(0.6f, 1f, 1f);
    public bool Lit { get; private set; }

    void Start()
    {
        Lit = GameState.Instance.HasFlag(litFlag);
        if (stone != null) stone.color = Lit ? lit : dim;
    }

    void LateUpdate()
    {
        if (Lit && stone != null) stone.color = Color.Lerp(lit, Color.white, 0.25f + 0.25f * Mathf.Sin(Time.time * 3f));
    }

    protected override IEnumerator Interact()
    {
        if (Lit) { yield return Say("The rune hums softly. It's already awake."); yield break; }
        Lit = true;
        State.SetFlag(litFlag);
        AudioFx.Play("pickup");
        if (Hud != null) Hud.Flash(new Color(0.6f, 1f, 1f, 0.35f), 0.4f);
        yield return Say("You touch the rune. It flares with pale blue light.");
    }
}
