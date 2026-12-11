using System.Collections;
using UnityEngine;

public class TransformationSequence : MonoBehaviour
{
    public string speakerName = "???";
    public Sprite portrait;
    [TextArea]
    public string[] stutterLines =
    {
        "I... I f-feel... s-strange...",
        "R-run... b-before it... t-t-takes m-me—",
    };

    [Header("Swap")]
    public SpriteRenderer smallForm;
    public GameObject smallBubble;
    public GameObject hostileForm;

    [Header("\"!!\" over the player")]
    public Sprite[] bangFrames;

    [Header("Next: Scene P5")]
    public CombatTutorial tutorial;

    public void Begin() => StartCoroutine(Run());

    IEnumerator Run()
    {
        var hud = PrologueHUD.Instance;
        var cam = Camera.main;
        var follow = cam != null ? cam.GetComponent<CameraFollow>() : null;
        PlayerLock.Set(true);
        AudioFx.Eerie();
        if (smallBubble != null) smallBubble.SetActive(false);

        bool talking = true;
        if (hud != null) hud.PlayDialogue(speakerName, portrait, stutterLines, () => talking = false, stutter: true);
        else talking = false;
        float next = 0f;
        while (talking)
        {
            if (smallForm != null) smallForm.enabled = Random.value > 0.25f;
            if (follow != null && Time.unscaledTime > next) { follow.Shake(0.06f, 0.25f); next = Time.unscaledTime + 0.2f; }
            yield return new WaitForSecondsRealtime(0.06f);
        }

        if (follow != null) follow.Shake(0.3f, 0.6f);
        if (hud != null) hud.Flash(Color.white, 1.0f);
        if (smallForm != null) smallForm.enabled = false;
        foreach (var col in GetComponentsInChildren<Collider2D>()) col.enabled = false;
        if (hostileForm != null)
        {
            hostileForm.transform.position = transform.position;
            hostileForm.SetActive(true);
        }

        var player = GameObject.FindWithTag("Player");
        if (player != null && bangFrames != null && bangFrames.Length > 0)
        {
            var bang = new GameObject("Bang");
            bang.transform.SetParent(player.transform, false);
            bang.transform.localPosition = new Vector3(0.05f, 1.4f, 0f);
            var sr = bang.AddComponent<SpriteRenderer>();
            sr.sprite = bangFrames[0];
            sr.sortingOrder = 8;
            var a = bang.AddComponent<SpriteFrameAnimator>();
            a.frames = bangFrames;
            a.fps = 4f;
            Destroy(bang, 1.8f);
        }

        yield return new WaitForSecondsRealtime(1.8f);
        if (tutorial != null) tutorial.Begin();
        else PlayerLock.Set(false);
    }
}
