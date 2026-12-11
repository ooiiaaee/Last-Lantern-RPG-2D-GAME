using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Collider2D))]
public class DoorTrigger : MonoBehaviour
{
    public string targetScene = "ForestPath";
    public string spawnId = "";
    public bool autoEnter = true;
    public string promptText = "Press E to open";
    public GameObject marker;

    public bool locked;
    public string lockedText = "";

    bool playerInside;
    bool used;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player") || used) return;
        playerInside = true;
        if (locked)
        {
            if (PrologueHUD.Instance != null && !string.IsNullOrEmpty(lockedText)) PrologueHUD.Instance.ShowCaption(lockedText, 2.6f);
            StartCoroutine(StepBack(other.attachedRigidbody));
            return;
        }
        if (autoEnter) { Open(); return; }
        if (PrologueHUD.Instance != null) PrologueHUD.Instance.ShowPrompt(promptText);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        playerInside = false;
        if (PrologueHUD.Instance != null) PrologueHUD.Instance.HidePrompt();
    }

    void Update()
    {
        if (used || !playerInside || locked) return;
        if (autoEnter) { Open(); return; }
        if (PrologueHUD.InteractPressed()) Open();
    }

    System.Collections.IEnumerator StepBack(Rigidbody2D rb)
    {
        if (rb == null) yield break;
        var col = GetComponent<Collider2D>();
        Vector2 away = rb.position - (Vector2)col.bounds.center;
        away = col.bounds.size.x > col.bounds.size.y ? new Vector2(0f, Mathf.Sign(away.y)) : new Vector2(Mathf.Sign(away.x), 0f);
        PlayerLock.Set(true);
        Vector2 from = rb.position, to = from + away * 0.7f;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.18f)
        {
            rb.MovePosition(Vector2.Lerp(from, to, 1f - (1f - t) * (1f - t)));
            yield return new WaitForFixedUpdate();
        }
        PlayerLock.Set(false);
    }

    void Open()
    {
        if (used) return;
        used = true;
        AudioFx.Play("door");
        if (marker != null) marker.SetActive(false);
        PlayerLock.Set(true);
        if (!string.IsNullOrEmpty(spawnId)) GameState.Instance.nextSpawn = spawnId;
        if (PrologueHUD.Instance != null)
        {
            PrologueHUD.Instance.HidePrompt();
            PrologueHUD.Instance.FadeOutAndLoad(targetScene);
        }
        else
        {
            SceneManager.LoadScene(targetScene);
        }
    }
}
