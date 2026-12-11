using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public class EpilogueHome : MonoBehaviour
{
    public Sprite swordSprite;
    public Vector2 swordSpot = new Vector2(3f, -0.3f);
    public Tilemap walls;
    public Vector3Int doorCell = new Vector3Int(0, 2, 0);

    static readonly string[] Team =
    {
        "Jezvy Sibug",
        "Kurt Eduard Laqui",
        "Ana Maria Rachel Medalla",
        "Arriane Joy Lensico",
    };

    [TextArea]
    public string[] epilogue =
    {
        "The wanderer laid the old sword on the table... and, for the first time in a long while, left it there.",
        "On the hill above the village, the three shrine lanterns burned on. They were never allowed to go out again.",
        "The creatures of the forest went back to their small, silly lives. The slimes grew fat on fallen apples. The bats slept through the days.",
        "Deep in the crypt, the old gravekeeper finally rested. High on the last island, the wind carried away what was left of the black flame.",
        "And every autumn, the whole village climbs the hill to light the lanterns together - and they tell the story of the Warden who stood too long alone...",
        "...and of the one who carried the light home.",
    };

    bool rolled;
    Transform sword;
    SpriteRenderer swordRenderer;

    void Start()
    {
        if (!GameState.Instance.HasFlag("curse_lifted")) { enabled = false; return; }
        if (walls != null) walls.SetTile(doorCell, null);
        var go = new GameObject("RestingSword");
        go.transform.position = swordSpot;
        swordRenderer = go.AddComponent<SpriteRenderer>();
        swordRenderer.sprite = swordSprite;
        swordRenderer.sortingOrder = 6000;
        go.transform.rotation = Quaternion.Euler(0f, 0f, -35f);
        sword = go.transform;
        bool done = GameState.Instance.HasFlag("game_complete");
        swordRenderer.color = done ? Color.white : new Color(1f, 1f, 1f, 0.35f);
        rolled = done;
        if (!done && PrologueHUD.Instance != null) PrologueHUD.Instance.ShowCaption("Home. Rest the sword on the table - it's over.", 4f);
    }

    void Update()
    {
        if (sword == null || rolled) return;
        swordRenderer.color = new Color(1f, 1f, 1f, 0.3f + 0.15f * Mathf.Sin(Time.time * 3f));
        var p = GameObject.FindWithTag("Player");
        if (p == null || Vector2.Distance(p.transform.position, sword.position) > 1.6f) return;
        rolled = true;
        StartCoroutine(End(p));
    }

    IEnumerator End(GameObject player)
    {
        var hud = PrologueHUD.Instance;
        var s = GameState.Instance;
        PlayerLock.Set(true);
        AudioFx.Play("door", 1.4f, 0.6f);
        swordRenderer.color = Color.white;
        var cam = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
        if (hud != null) hud.Letterbox(true, 1f);
        if (cam != null) { cam.smoothTime = 0.8f; cam.target = sword; cam.ZoomTo(3.4f); }
        yield return new WaitForSeconds(2.2f);

        s.SetFlag("game_complete");
        PlayerPrefs.SetInt("game_cleared", 1);
        s.Save(player.transform.position);

        if (hud != null)
        {
            yield return hud.StoryEnding(epilogue, PrologueHUD.GameTitle, "The End",
                cutscene: GameState.Instance.HasFlag("ending_keep") ? "home_keep" : "home_light");
            yield return hud.RollCredits(PrologueHUD.GameTitle, "A game by", Team, "Thank you for playing.");
            yield return new WaitForSecondsRealtime(1f);
            while (!Input.anyKeyDown) yield return null;
            hud.FadeOutAndLoad("MainMenu", 1.2f);
        }
        else SceneManager.LoadScene("MainMenu");
    }
}
