using UnityEngine;

public class StartingKit : MonoBehaviour
{
    public bool sword = true;
    public string[] flags = { };
    public string[] items = { };

    void Awake()
    {
        var s = GameState.Instance;
        if (sword && !s.hasSword) s.GiveSword();
        s.SetFlag("prologue_done");
        foreach (var f in flags) s.SetFlag(f);
        foreach (var i in items) if (!s.HasItem(i)) s.AddItem(i);
    }
}
