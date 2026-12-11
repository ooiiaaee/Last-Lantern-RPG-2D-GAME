using System;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class SwordPickup : MonoBehaviour
{
    public string foundText = "You found a Rusty Sword.";
    public event Action OnPicked;

    bool taken;

    public bool Asleep { get; private set; }

    void Awake() { if (!Asleep && GetComponent<SwordShine>() == null) gameObject.AddComponent<SwordShine>(); }

    public void Sleep()
    {
        Asleep = true;
        var shine = GetComponent<SwordShine>();
        if (shine != null) shine.enabled = false;
        var col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;
        var sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.color = new Color(0.42f, 0.4f, 0.36f, 1f);
        gameObject.SetActive(true);
    }

    public void Wake()
    {
        Asleep = false;
        if (!gameObject.activeSelf) gameObject.SetActive(true);
        var col = GetComponent<Collider2D>();
        if (col != null) col.enabled = true;
        var shine = GetComponent<SwordShine>();
        if (shine == null) gameObject.AddComponent<SwordShine>();
        else shine.enabled = true;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (taken || !other.CompareTag("Player")) return;
        var combat = other.GetComponentInParent<PlayerCombat>();
        if (combat == null) return;
        taken = true;
        combat.EquipSword();
        GameState.Instance.GiveSword();
        if (PrologueHUD.Instance != null) PrologueHUD.Instance.ShowCaption(foundText, 2.5f);
        OnPicked?.Invoke();
        gameObject.SetActive(false);
    }
}
