using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class CaptionTrigger : MonoBehaviour
{
    [TextArea] public string text;
    public float seconds = 4f;
    bool shown;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (shown || !other.CompareTag("Player") || PrologueHUD.Instance == null) return;
        shown = true;
        PrologueHUD.Instance.ShowCaption(text, seconds);
    }
}
