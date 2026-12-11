using System;
using System.Collections;
using UnityEngine;

public class HouseTutorial : MonoBehaviour
{
    public const string DoneFlag = "house_tutorial_done";
    const string K0 = "<color=#F2C462>", K1 = "</color>";

    DoorTrigger door;
    GameObject chestMarker;

    void Awake()
    {
        gameObject.AddComponent<WakeInBed>();
        var hud = FindFirstObjectByType<PrologueHUD>();
        if (hud != null) hud.showMovementTutorial = false;
        door = FindFirstObjectByType<DoorTrigger>();
        if (door != null)
        {
            door.locked = true;
            door.lockedText = "Not yet... I'm still half asleep.";
            if (door.marker != null) door.marker.SetActive(false);
        }
    }

    IEnumerator Start()
    {
        yield return new WaitForSeconds(1.6f);
        var hud = PrologueHUD.Instance;
        var s = GameState.Instance;
        var player = GameObject.FindWithTag("Player");
        if (hud == null || player == null) { Finish(); yield break; }
        if (FindFirstObjectByType<GameMenuUI>() == null) new GameObject("GameMenu").AddComponent<GameMenuUI>();

        float walked = 0f;
        Vector3 last = player.transform.position;
        yield return Step(hud, "Walk around with " + K0 + "W A S D" + K1 + ".", () =>
        {
            walked += Vector3.Distance(player.transform.position, last);
            last = player.transform.position;
            return walked > 3f;
        });

        var chest = FindFirstObjectByType<LootChest>();
        if (door != null) door.lockedText = "Wait - I shouldn't head out empty-handed. My old chest...";
        if (FindFirstObjectByType<GameMenuUI>() == null) new GameObject("GameMenu").AddComponent<GameMenuUI>();
        if (chest != null && !chest.Opened)
        {
            if (door != null && door.marker != null)
            {
                chestMarker = Instantiate(door.marker, chest.transform.position + new Vector3(0f, 1.1f, 0f), Quaternion.identity);
                chestMarker.SetActive(true);
            }
            yield return Step(hud, "Your old chest! Walk up to it and press " + K0 + "E" + K1 + " to open it.",
                () => chest.Opened && !ChestUI.IsOpen && !hud.DialogueOpen);
            if (chestMarker != null) Destroy(chestMarker);
        }

        if (!s.HasFlag("tut_tab"))
        {
            if (door != null) door.lockedText = "Let me check my bag first. (TAB)";
            yield return Step(hud, "Press " + K0 + "TAB" + K1 + " to look in your bag. Press it again to close.",
                () => s.HasFlag("tut_tab") && Time.timeScale > 0f);
        }

        Finish();
        while (hud.DialogueOpen || ChestUI.IsOpen) yield return null;
        hud.ShowStep("All set! Head out the front door.");
    }

    IEnumerator Step(PrologueHUD hud, string text, Func<bool> done, float minTime = 1.8f)
    {
        while (hud.DialogueOpen || ChestUI.IsOpen) yield return null;
        hud.ShowStep(text);
        while (hud.StepText != text) yield return null;
        float shown = Time.unscaledTime;
        bool did = false;
        while (true)
        {
            if (!did) did = done();
            if (did && Time.unscaledTime - shown >= minTime) break;
            yield return null;
        }
        hud.CompleteStep();
        while (hud.Completing) yield return null;
        yield return new WaitForSecondsRealtime(0.4f);
    }

    void Finish()
    {
        GameState.Instance.SetFlag(DoneFlag);
        if (door != null)
        {
            door.locked = false;
            if (door.marker != null) door.marker.SetActive(true);
        }
    }
}
