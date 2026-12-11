using UnityEngine;

public class PressurePlate : MonoBehaviour
{
    public Sprite offSprite, onSprite;
    public float radius = 0.4f;
    public bool IsActive { get; private set; }
    public event System.Action<bool> OnChanged;

    SpriteRenderer sr;
    PushBlock[] blocks;

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        blocks = FindObjectsByType<PushBlock>(FindObjectsSortMode.None);
    }

    void Update()
    {
        bool on = false;
        foreach (var b in blocks)
            if (b != null && Vector2.Distance(b.Footprint, transform.position) < radius) { on = true; break; }
        if (on == IsActive) return;
        IsActive = on;
        if (sr != null) sr.sprite = on ? onSprite : offSprite;
        OnChanged?.Invoke(on);
        if (on) AudioFx.Play("click");
    }
}
