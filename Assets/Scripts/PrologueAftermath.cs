using UnityEngine;
using UnityEngine.Tilemaps;

public class PrologueAftermath : MonoBehaviour
{
    public string doneFlag = "prologue_done";
    public GameObject[] disable;
    public Tilemap[] maps;
    public Vector3Int[] openCells;
    public GameObject doorMarker;
    [TextArea] public string returnCaption = "";

    void Awake()
    {
        GameState.Instance.RepairProgress();
        if (!GameState.Instance.HasFlag(doneFlag))
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "House" && !GameState.Instance.HasFlag(HouseTutorial.DoneFlag))
                gameObject.AddComponent<HouseTutorial>();
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "ForestPath") gameObject.AddComponent<RunTutorial>();
            return;
        }
        foreach (var go in disable) if (go != null) go.SetActive(false);
        if (maps != null) foreach (var m in maps) if (m != null) foreach (var c in openCells) m.SetTile(c, null);
        if (doorMarker != null) doorMarker.SetActive(false);
        var hud = FindFirstObjectByType<PrologueHUD>();
        if (hud != null)
        {
            hud.showMovementTutorial = false;
            hud.showHealthOnStart = true;
            if (!string.IsNullOrEmpty(returnCaption)) hud.startCaption = returnCaption;
        }
    }

    void Start()
    {
        if (!GameState.Instance.HasFlag(doneFlag)) return;
        var p = GameObject.FindWithTag("Player");
        var pc = p != null ? p.GetComponent<PlayerCombat>() : null;
        if (pc != null) { pc.canRoll = true; pc.canPunch = true; }
    }
}
